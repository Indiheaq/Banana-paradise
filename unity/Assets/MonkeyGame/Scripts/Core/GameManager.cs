using System;
using System.Text;
using UnityEngine;
using UnityEngine.Rendering;

namespace Branchbound
{
    /// <summary>Entry point and glue. Starts itself in any scene, so pressing Play is enough.</summary>
    public class GameManager : MonoBehaviour
    {
        public PlayerRig Rig { get; private set; }
        public Hud Hud { get; private set; }
        public readonly RemotePlayers Others = new RemotePlayers();
        public readonly ModeController Mode = new ModeController();
        public RoomInfo[] Lobbies = new RoomInfo[0];
        public int MapIndex { get; private set; }
        public string RoomCode { get; private set; }
        public string ConnectionText = "Offline";
        public bool InRoom { get { return !string.IsNullOrEmpty(RoomCode); } }
        public bool IsHost { get { return InRoom && Mode.Host == myId; } }

        public bool IsOwner { get; private set; }
        public OwnerTools Owner { get; private set; }
        public bool Invisible, Ghost;   // owner mods; the server ignores them from anyone else
        public string CommandReply = "";
        readonly AdminEffects effects = new AdminEffects();
        MeetingArea meeting;
        public bool IsMod { get; private set; }
        float mapGravity = 9.81f, roomGravity;
        Color sunColor = Color.white;
        NetClient net;
        Action pending;
        int myId;
        bool welcomed;
        float sendTimer, pingTimer;
        readonly VoiceCapture voice = new VoiceCapture();
        readonly Pickups pickups = new Pickups();
        readonly float[] state = new float[21];
        MenuBoard menu;
        Light sun;
        GameObject mapRoot, dynamicRoot;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            // Baked preview scenes are for looking at in the editor; do not build a second map on top.
            if (UnityEngine.SceneManagement.SceneManager.GetActiveScene().name.EndsWith("Preview")) return;
            new GameObject("Branchbound").AddComponent<GameManager>();
        }

        void Awake()
        {
            SaveData.Load();
            foreach (var cam in Camera.allCameras) cam.gameObject.SetActive(false);
            foreach (var l in FindObjectsByType<Light>(FindObjectsSortMode.None)) l.enabled = false;

            sun = new GameObject("Sun").AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = 0.65f;
            QualitySettings.shadowDistance = 30f;
            QualitySettings.antiAliasing = 4;
            Screen.sleepTimeout = SleepTimeout.NeverSleep;

            Rig = PlayerRig.Create();
            if (!Rig.Source.IsVR) Application.targetFrameRate = 60;
            Hud = new Hud(Rig.Cam.transform);
            menu = new MenuBoard(this);
            Mode.OnFinish = time => { if (InRoom) net.SendJson(Msg.Finish, new TimeDto { time = time }); };

            if (!Rig.Source.IsVR)
                TouchButton.Create(Rig.Cam.transform, new Vector3(0, 0.47f, 1.2f), new Vector2(0.24f, 0.09f), "MENU",
                    World.Hex(0x50566b), () => menu.Toggle(Rig));

            Owner = new OwnerTools(this);
            meeting = new MeetingArea(this);
            LoadMap(0);
        }

        void LoadMap(int index)
        {
            MapIndex = Mathf.Clamp(index, 0, Maps.Names.Length - 1);
            if (mapRoot != null) DestroyImmediate(mapRoot);
            if (dynamicRoot != null) DestroyImmediate(dynamicRoot);
            mapRoot = new GameObject("Map " + Maps.Names[MapIndex]);
            dynamicRoot = new GameObject("Dynamic");
            var info = Maps.Build(MapIndex, mapRoot.transform);
            Physics.SyncTransforms();
            StaticBatchingUtility.Combine(mapRoot);
            pickups.Build(dynamicRoot.transform, MapIndex, info);
            Mode.SetMap(MapIndex, info, dynamicRoot.transform);
            if (MapIndex == Maps.Paradise) meeting.Build(dynamicRoot.transform);

            sun.color = sunColor = info.sun;
            mapGravity = info.gravity;
            sun.transform.rotation = Quaternion.Euler(info.sunAngles);
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = info.ambient;
            RenderSettings.fog = info.fogDensity > 0;
            RenderSettings.fogMode = FogMode.Exponential;
            RenderSettings.fogDensity = info.fogDensity;
            RenderSettings.fogColor = info.sky;
            Rig.Cam.clearFlags = CameraClearFlags.SolidColor;
            Rig.Cam.backgroundColor = info.sky;

            Rig.SetSpawn(info.spawn, info.killY, roomGravity > 0 ? roomGravity : info.gravity);
            menu.Place(info.spawn, 0);
            menu.Show(MenuBoard.Page.Main);
        }

        // ---- menu actions ----
        public void ChooseMap(int map)
        {
            if (InRoom && !IsHost) { Hud.Toast("Only the host picks the map"); return; }
            if (InRoom) net.SendJson(Msg.SetMode, new RoomOptions { map = map, mode = Mode.Mode });
            else LoadMap(map);
        }

        public void ChooseMode(int mode)
        {
            if (InRoom && !IsHost) { Hud.Toast("Only the host picks the mode"); return; }
            if (InRoom) net.SendJson(Msg.SetMode, new RoomOptions { map = MapIndex, mode = mode });
            else
            {
                Mode.SetLocalMode(mode);
                if (mode != ModeController.Casual && mode != ModeController.Parkour) Hud.Toast("Needs a multiplayer room");
            }
        }

        public void StartRound() { if (net != null) net.Send(Msg.Start); }

        public void ProfileChanged()
        {
            SaveData.Save();
            var s = SaveData.Current;
            ApplyLook();
            if (net != null) net.SendJson(Msg.Profile, Profile());
        }

        void ApplyLook()
        {
            var s = SaveData.Current;
            // Owner cosmetics only show while the server has confirmed you are the owner.
            int hat = !IsOwner && OwnerGear.IsOwnerHat(s.hat) ? 0 : s.hat;
            Rig.Avatar.SetLook(s.color, hat, s.glasses, s.accessory, IsOwner ? s.gear : 0, s.buddy, s.back, s.aura, s.hands, s.suit, s.pet,
                IsOwner ? s.gifts : s.granted & ~s.giftsOff);
        }

        ProfileDto Profile()
        {
            var s = SaveData.Current;
            int flags = (s.ownerTag ? 1 : 0) | (s.creatorTag ? 2 : 0) | (Invisible ? 4 : 0) | (Ghost ? 8 : 0) | (s.testerTag ? 16 : 0)
                | (s.coOwnerTag ? 64 : 0) | (s.apeTag ? 128 : 0) | (s.modelerTag ? 256 : 0);
            return new ProfileDto { flags = flags, device = s.deviceId, ownerKey = s.ownerKey, name = s.name, color = s.color, hat = s.hat, glasses = s.glasses, accessory = s.accessory, gear = s.gear, buddy = s.buddy, back = s.back, aura = s.aura, hands = s.hands, suit = s.suit, pet = s.pet, gifts = s.gifts, giftsOff = s.giftsOff };
        }

        void WhenOnline(Action action)
        {
            if (net != null && welcomed) { action(); return; }
            pending = action;
            if (net != null) return;    // already connecting
            ConnectionText = "Connecting to " + SaveData.Current.server + "...";
            net = new NetClient();
            net.Connect(SaveData.Current.server, Profile());
        }

        public void Command(string text)
        {
            if ((!IsOwner && !IsMod) || net == null) { Hud.Toast("Unlock owner mode first"); return; }
            net.SendJson(Msg.OwnerCmd, new TextDto { text = text });
        }

        public void MeetTheOwner()
        {
            WhenOnline(() => net.SendJson(Msg.Quick, new RoomOptions { map = Maps.Paradise, mode = 0 }));
            if (net == null || !welcomed) LoadMap(Maps.Paradise);   // you can look around while connecting
        }

        public void SetQueue(bool join)
        {
            if (!InRoom) { Hud.Toast("Choose Meet the Owner in the menu to join online"); return; }
            if (IsOwner) { Hud.Toast("You are the owner: use Next Player"); return; }
            net.SendJson(Msg.QueueSet, new JoinDto { join = join });
        }

        void ResetRoomEffects()
        {
            Time.timeScale = 1f;
            roomGravity = 0;
            Rig.Locomotion.gravity = mapGravity;
            Mode.Rainbow = Mode.Frozen = false;
            Mode.BlindUntil = 0;
            effects.Disco = false;
            IsMod = false;
            meeting.Reset();
            Rig.SpeedScale = 1f;
            Rig.Avatar.Size = 1f;
        }

        void Apply(EffectDto e)
        {
            var save = SaveData.Current;
            switch (e.name)
            {
                case "room":
                    roomGravity = e.gravity;
                    Rig.Locomotion.gravity = roomGravity > 0 ? roomGravity : mapGravity;
                    Time.timeScale = Mathf.Clamp(e.time, 0.25f, 2f);
                    Mode.Rainbow = e.rainbow;
                    effects.Disco = e.disco;
                    break;
                case "me":
                    Mode.Frozen = e.frozen;
                    Rig.SpeedScale = e.speed;
                    Rig.Avatar.Size = e.scale / 100f;
                    Rig.GodMode = e.god;
                    IsMod = e.mod;
                    if (!IsOwner && save.granted != e.gifts) { save.granted = e.gifts; SaveData.Save(); ApplyLook(); }
                    break;
                case "teleport":
                    Rig.Teleport(new Vector3(e.x, e.y, e.z), Rig.transform.eulerAngles.y);
                    Rig.Locomotion.velocity = Vector3.zero;
                    break;
                case "respawn": Rig.Respawn(); break;
                case "launch": Rig.Locomotion.velocity = Vector3.up * 11f; break;
                case "blind": Mode.BlindUntil = Time.unscaledTime + e.value; break;
                case "explode": effects.Explode(new Vector3(e.x, e.y, e.z)); break;
                case "confetti": effects.Confetti(Rig.HeadPosition); break;
                case "bananas": effects.Bananas(Rig.HeadPosition); break;
                case "announce": Hud.Toast("ANNOUNCEMENT: " + e.text); break;
                case "givecoins": save.AddCoins((int)e.value); Hud.Toast("You got " + (int)e.value + " coins"); break;
                case "setcoins": save.coins = (int)e.value; SaveData.Save(); break;
                case "givecosmetic":
                    if (!save.Owns(e.text)) save.owned.Add(e.text);
                    SaveData.Save();
                    Hud.Toast("You got a new cosmetic!");
                    break;
                case "removecosmetic":
                    save.owned.Remove(e.text);
                    if (e.text == "0:" + save.hat) save.hat = 0;
                    if (e.text == "1:" + save.glasses) save.glasses = 0;
                    if (e.text == "2:" + save.accessory) save.accessory = 0;
                    if (e.text == "3:" + save.back) save.back = 0;
                    if (e.text == "4:" + save.aura) save.aura = 0;
                    if (e.text == "5:" + save.hands) save.hands = 0;
                    if (e.text == "6:" + save.suit) save.suit = 0;
                    if (e.text == "7:" + save.pet) save.pet = 0;
                    ProfileChanged();
                    break;
                case "setname": save.name = e.text; ProfileChanged(); break;
                case "setcolor": save.color = (int)e.value; ProfileChanged(); break;
                case "toggle":
                    if (e.text == "fly") Rig.Fly = !Rig.Fly;
                    else if (e.text == "noclip") Rig.NoClip = !Rig.NoClip;
                    else if (e.text == "invisible") { Invisible = !Invisible; ProfileChanged(); }
                    break;
                case "ownerroom": Owner.EnterRoom(); break;
                case "arrived":
                    Hud.Toast("THE OWNER HAS ARRIVED!");
                    effects.Gold(new Vector3(0, 0.8f, 3));
                    meeting.Chime();
                    break;
                case "photo": meeting.StartPhoto(); break;
                case "yourturn":
                    Hud.Toast("IT'S YOUR TURN! Step on the golden circle.");
                    meeting.Chime();
                    break;
            }
            menu.Refresh();
        }

        public void UnlockEverything()
        {
            if (!IsOwner) return;
            var save = SaveData.Current;
            for (int c = 0; c < Cosmetics.Names.Length; c++)
                for (int i = 0; i < Cosmetics.Names[c].Length; i++)
                    if (!save.Owns(c + ":" + i)) save.owned.Add(c + ":" + i);
            save.coins = 999999;
            SaveData.Save();
            Hud.Toast("Everything unlocked!");
            menu.Refresh();
        }

        public void OwnerLogin(string code)
        {
            SaveData.Current.ownerKey = code;
            SaveData.Save();
            WhenOnline(() => net.SendJson(Msg.OwnerAuth, new KeyDto { key = code }));
        }

        public void OwnerAction(int target, bool ban, bool unbanAll = false, int tag = 0)
        {
            if (IsOwner && net != null) net.SendJson(Msg.OwnerAction, new OwnerActionDto { target = target, ban = ban, unbanAll = unbanAll, tag = tag });
        }

        void SetOwner(bool owner)
        {
            IsOwner = owner;
            if (!owner) { Invisible = Ghost = false; Rig.ClearPowers(); Owner.Clear(); ApplyLook(); }
            else
            {
                if (SaveData.Current.name.StartsWith("Monkey")) SaveData.Current.name = "Defied_Banana";
                ProfileChanged();
            }
            menu.Refresh();
        }

        public void QuickJoin() { WhenOnline(() => net.SendJson(Msg.Quick, new RoomOptions { map = -1, mode = -1 })); }
        public void Join(string code) { WhenOnline(() => net.SendJson(Msg.Join, new CodeDto { code = code })); }
        public void ListRooms() { WhenOnline(() => net.Send(Msg.List)); }
        public void CreateRoom(int map, int mode, bool isPublic, int seconds)
        {
            WhenOnline(() => net.SendJson(Msg.Create, new RoomOptions { map = map, mode = mode, isPublic = isPublic, roundSeconds = seconds }));
        }

        public void Disconnect()
        {
            if (net != null) net.Close();
            net = null;
            welcomed = false;
            SetOwner(false);
            ResetRoomEffects();

            RoomCode = null;
            ConnectionText = "Offline";
            Others.Clear();
            voice.Stop();
            Mode.Board = "";
            Mode.SetLocalMode(ModeController.Casual);
            menu.Refresh();
        }

        void HandleNetwork()
        {
            NetClient.Packet p;
            var client = net;
            while (client != null && client == net && client.TryReceive(out p))
            {
                switch (p.type)
                {
                    case Msg.Welcome:
                        myId = NetClient.Parse<IdDto>(p.body).id;
                        meeting.MyId = myId;
                        welcomed = true;
                        ConnectionText = "Online";
                        if (pending != null) pending();
                        pending = null;
                        menu.Refresh();
                        break;
                    case Msg.OwnerOk:
                        SetOwner(NetClient.Parse<OkDto>(p.body).ok);
                        if (IsOwner) Hud.Toast("Owner mode unlocked");
                        else if (SaveData.Current.ownerKey.Length > 0) Hud.Toast("Owner code rejected");
                        break;
                    case Msg.Queue: meeting.Apply(NetClient.Parse<QueueDto>(p.body)); break;
                    case Msg.Effect: Apply(NetClient.Parse<EffectDto>(p.body)); break;
                    case Msg.Reply:
                        CommandReply = NetClient.Parse<TextDto>(p.body).text;
                        menu.Refresh();
                        break;
                    case Msg.Kicked:
                        Disconnect();
                        Hud.Toast(NetClient.Parse<ErrorDto>(p.body).message);
                        break;
                    case Msg.Joined:
                    {
                        var j = NetClient.Parse<JoinedDto>(p.body);
                        Others.Clear();
                        ResetRoomEffects();
                        RoomCode = j.code;
                        Mode.Host = j.host;
                        Mode.Board = "";
                        LoadMap(j.map);
                        Mode.SetLocalMode(j.mode);
                        foreach (var player in j.players) if (player.id != myId) Others.Add(player);
                        ConnectionText = "Room " + j.code + (j.isPublic ? " (public)" : " (private)");
                        Hud.Toast("Joined room " + j.code);
                        menu.Show(MenuBoard.Page.Online);
                        break;
                    }
                    case Msg.PlayerJoin:
                    {
                        var player = NetClient.Parse<ProfileDto>(p.body);
                        if (player.id != myId) { Others.Add(player); menu.Refresh(); }
                        break;
                    }
                    case Msg.PlayerLeft:
                        Others.Remove(BitConverter.ToUInt16(p.body, 0));
                        menu.Refresh();
                        break;
                    case Msg.RemoteState: Others.OnState(p.body); break;
                    case Msg.RemoteVoice: Others.OnVoice(p.body); break;
                    case Msg.Mode:
                    {
                        var m = NetClient.Parse<ModeDto>(p.body);
                        if (m.map != MapIndex) LoadMap(m.map);
                        bool hostChanged = Mode.Host != m.host;
                        Mode.Apply(m, myId, Hud);
                        if (hostChanged) menu.Refresh();
                        break;
                    }
                    case Msg.Board:
                    {
                        var b = NetClient.Parse<BoardDto>(p.body);
                        var text = new StringBuilder();
                        if (b.entries != null)
                            for (int i = 0; i < b.entries.Length; i++)
                                text.Append(i + 1).Append(". ").Append(b.entries[i].name).Append(' ').Append(b.entries[i].time.ToString("0.00")).Append('\n');
                        Mode.Board = text.ToString();
                        break;
                    }
                    case Msg.ListResult:
                        Lobbies = NetClient.Parse<ListDto>(p.body).rooms ?? new RoomInfo[0];
                        menu.Refresh();
                        break;
                    case Msg.Error:
                        Hud.Toast(NetClient.Parse<ErrorDto>(p.body).message);
                        break;
                    case Msg.Disconnected:
                        Hud.Toast("Disconnected: " + Encoding.UTF8.GetString(p.body));
                        Disconnect();
                        break;
                }
            }
        }

        void SendState()
        {
            Write(0, Rig.HeadPosition, Rig.HeadRotation);
            Write(7, Rig.HandPosition(0), Rig.HandRotation(0));
            Write(14, Rig.HandPosition(1), Rig.HandRotation(1));
            var bytes = new byte[84];
            Buffer.BlockCopy(state, 0, bytes, 0, 84);
            net.Send(Msg.State, bytes);
        }

        void Write(int i, Vector3 p, Quaternion q)
        {
            state[i] = p.x; state[i + 1] = p.y; state[i + 2] = p.z;
            state[i + 3] = q.x; state[i + 4] = q.y; state[i + 5] = q.z; state[i + 6] = q.w;
        }

        void Update()
        {
            float dt = Mathf.Min(Time.deltaTime, 1f / 30f);
            if (dt <= 0) return;
            HandleNetwork();
            Rig.Tick(dt);

            Vector2 tap;
            if (Rig.Source.TryGetTap(out tap) && TouchButton.Tap(Rig.Cam, tap))
            {
                var touch = Rig.Source as TouchInputSource;
                if (touch != null) touch.CancelTap(tap);
            }
            TouchButton.CheckHands(Rig);
            if (Rig.Pose.menu) menu.Toggle(Rig);
            menu.Tick();

            Others.Tick(Rig.Cam.transform);
            Owner.Tick(dt);
            effects.Tick(sun, sunColor, dt);
            meeting.Tick();
            Mode.Tick(Rig, Others, myId, Hud, dt, Ghost);
            pickups.Tick(Rig, Hud);
            Hud.Tick(Mode.Status(myId) + (InRoom ? "\nRoom " + RoomCode : ""), Rig);

            if (net != null)
            {
                sendTimer += Time.unscaledDeltaTime;
                if (InRoom && sendTimer >= 0.05f) { sendTimer = 0; SendState(); }   // 20 Hz
                pingTimer += Time.unscaledDeltaTime;
                if (pingTimer >= 3f) { pingTimer = 0; net.Send(Msg.Ping); }
                voice.Tick(net, InRoom && SaveData.Current.micOn);
            }
        }

        void Start() { ProfileChanged(); }

        void OnApplicationPause(bool paused)
        {
            if (!paused) return;
            SaveData.Save();
            if (net != null) Disconnect();
        }

        void OnDestroy()
        {
            voice.Stop();
            if (net != null) net.Close();
        }
    }
}
