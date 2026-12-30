using System;
using UnityEngine;

namespace Branchbound
{
    /// <summary>The in-world menu board: multiplayer, modes, maps, shop, settings and more.</summary>
    public class MenuBoard
    {
        public enum Page { Main, Online, Join, Create, Lobbies, Play, Shop, Colors, Players, Settings, Name, Server, Help, Owner, OwnerCode, OwnerStyle, OwnerMods, GiveTags, Console, Meeting, ModTools, GiveItems, MyGifts }

        static readonly Color Blue = World.Hex(0x2f6fd6), Green = World.Hex(0x1f9d63), Red = World.Hex(0xc8434a),
            Purple = World.Hex(0x7647c4), Gray = World.Hex(0x50566b), Gold = World.Hex(0xc08a12);

        readonly GameManager game;
        readonly Transform root;
        Transform content;
        Page page = Page.Main;
        bool dirty = true;
        string typed = "";
        int shopCategory, shopPage, givePick, tagPage, commandPage, namePage;
        string line = "";
        bool keyboard;

        static readonly string[] Commands =
        {
            "kick", "ban", "unban", "tempban", "freeze", "unfreeze", "goto", "bring", "respawn", "mute", "unmute", "blind",
            "invisible", "speed", "announce", "shutdown", "restart", "lockroom", "unlockroom", "setgamemode", "setmap",
            "clearroom", "setgravity", "timescale", "rainbananas", "lowgravity", "highgravity", "giant", "tiny", "rainbow",
            "launch", "explode", "confetti", "disco", "godmode", "noclip", "fly", "givecoins", "setcoins", "givecosmetic",
            "removecosmetic", "setname", "setcolor", "ownerjoin", "players", "serverinfo", "logs", "saveconfig", "resetserver",
        };
        bool createPublic;
        int createMap, createMode, createRound = 180;

        public MenuBoard(GameManager game)
        {
            this.game = game;
            root = new GameObject("MenuBoard").transform;
            root.localScale = Vector3.one * 0.6f;   // small enough to sit within arm's reach
        }

        public void Show(Page p) { page = p; typed = ""; root.gameObject.SetActive(true); dirty = true; }
        public void Refresh() { dirty = true; }

        public void Place(Vector3 headPosition, float yaw)
        {
            var rotation = Quaternion.Euler(0, yaw, 0);
            root.SetPositionAndRotation(headPosition + rotation * new Vector3(0, -0.2f, 0.65f), rotation);
        }

        public void Toggle(PlayerRig rig)
        {
            if (root.gameObject.activeSelf) root.gameObject.SetActive(false);
            else { Place(rig.HeadPosition, rig.HeadRotation.eulerAngles.y); Show(Page.Main); }
        }

        public void Tick()
        {
            if (!dirty) return;
            dirty = false;
            if (content != null) UnityEngine.Object.DestroyImmediate(content.gameObject);
            content = new GameObject("Page").transform;
            content.SetParent(root, false);
            World.Box(content, new Vector3(0, 0, 0.08f), new Vector3(1.5f, 1.25f, 0.05f), World.Hex(0x1b2033), false);
            Build();
            TouchButton.Lock();
        }

        // ---- layout helpers: a 3 column grid ----
        void Title(string text) { World.Label(content, new Vector3(0, 0.52f, 0), text, 0.08f, Color.white); }
        void Text(float y, string text) { World.Label(content, new Vector3(0, y, 0), text, 0.05f, Color.white); }

        void Button(int column, int row, string label, Color color, Action action)
        {
            TouchButton.Create(content, new Vector3((column - 1) * 0.47f, 0.32f - row * 0.18f, 0), new Vector2(0.44f, 0.15f),
                label, color, () => { action(); dirty = true; });
        }

        void Back(Page to) { Button(0, 5, "< Back", Gray, () => { page = to; typed = ""; }); }
        void Go(int column, int row, string label, Color color, Page to) { Button(column, row, label, color, () => { page = to; typed = ""; }); }

        void Keys(string characters, int perRow, int max)
        {
            for (int i = 0; i < characters.Length; i++)
            {
                char c = characters[i];
                var p = new Vector3((i % perRow - (perRow - 1) / 2f) * 0.14f, 0.24f - i / perRow * 0.13f, 0);
                TouchButton.Create(content, p, new Vector2(0.12f, 0.11f), c.ToString(), Blue,
                    () => { if (typed.Length < max) typed += c; dirty = true; });
            }
            Button(2, 4, "Delete", Red, () => { if (typed.Length > 0) typed = typed.Substring(0, typed.Length - 1); });
        }

        void Mini(float x, float y, string label, Color color, Action action)
        {
            TouchButton.Create(content, new Vector3(x, y, 0), new Vector2(0.32f, 0.14f), label, color, () => { action(); dirty = true; });
        }

        void Tag(float x, float y, string label, int flags, int bit, Color color, int id)
        {
            bool on = (flags & bit) != 0;
            Mini(x, y, label + (on ? " On" : " Off"), on ? color : Gray, () => game.OwnerAction(id, false, false, bit));
        }

        void Append(string word) { if (line.Length + word.Length < 100) line += word; }

        /// <summary>Tap a command, then a player, then type anything else.</summary>
        void BuildConsole()
        {
            Title("/" + line + "_");
            if (game.CommandReply.Length > 0)
            {
                var reply = World.Label(content, new Vector3(0.8f, 0.1f, 0), game.CommandReply, 0.045f, Color.white);
                reply.anchor = TextAnchor.MiddleLeft;    // sits beside the board, never over the buttons
                reply.alignment = TextAlignment.Left;
            }
            if (keyboard)
            {
                const string keys = "abcdefghijklmnopqrstuvwxyz0123456789#-";
                for (int i = 0; i < keys.Length; i++)
                {
                    char c = keys[i];
                    var p = new Vector3((i % 10 - 4.5f) * 0.14f, 0.32f - i / 10 * 0.14f, 0);
                    TouchButton.Create(content, p, new Vector2(0.12f, 0.12f), c.ToString(), Blue, () => { Append(c.ToString()); dirty = true; });
                }
            }
            else
            {
                for (int i = 0; i < 9 && commandPage * 9 + i < Commands.Length; i++)
                {
                    string word = Commands[commandPage * 9 + i];
                    Button(i % 3, i / 3, word, Purple, () => line = word + " ");
                }
                var names = new System.Collections.Generic.List<string> { SaveData.Current.name };
                foreach (var r in game.Others.All.Values) names.Add(r.profile.name.Contains(" ") ? "#" + r.profile.id : r.profile.name);
                namePage %= (names.Count + 1) / 2;
                for (int i = 0; i < 2 && namePage * 2 + i < names.Count; i++)
                {
                    string who = names[namePage * 2 + i];
                    Button(i, 3, who, Gold, () => Append(who + " "));
                }
                Button(2, 3, "More names", Gray, () => namePage++);
            }
            Button(0, 4, "Space", Gray, () => Append(" "));
            Button(1, 4, "Delete", Red, () => { if (line.Length > 0) line = line.Substring(0, line.Length - 1); });
            Button(2, 4, "RUN", Green, () => { game.Command("/" + line); line = ""; });
            Button(0, 5, "< Back", Gray, () => page = Page.Owner);
            Button(1, 5, keyboard ? "Commands" : "Keyboard", Blue, () => keyboard = !keyboard);
            if (!keyboard) Button(2, 5, "Next " + (commandPage + 1) + "/6", Blue, () => commandPage = (commandPage + 1) % 6);
        }

        void Build()
        {
            var save = SaveData.Current;
            switch (page)
            {
                case Page.Main:
                    Title("BANANA TAGERS");
                    Text(0.43f, save.name + "  |  " + save.coins + " coins");
                    Go(0, 1, "Multiplayer", Green, Page.Online);
                    Go(1, 1, "Maps & Modes", Blue, Page.Play);
                    Go(2, 1, "Shop", Gold, Page.Shop);
                    Go(0, 2, "Fur Color", Purple, Page.Colors);
                    Go(1, 2, "Players", Blue, Page.Players);
                    Go(2, 2, "Settings", Gray, Page.Settings);
                    Button(0, 3, "Daily Reward", Gold, () =>
                    {
                        int got = save.ClaimDaily();
                        game.Hud.Toast(got > 0 ? "Daily reward +" + got + " (day " + save.streak + ")" : "Come back tomorrow!");
                    });
                    Go(1, 3, "How to Play", Gray, Page.Help);
                    Button(2, 3, "Respawn", Gray, () => game.Rig.Respawn());
                    Button(1, 5, "Close", Red, () => root.gameObject.SetActive(false));
                    Button(1, 4, "Meet the Owner", Gold, () => { game.MeetTheOwner(); root.gameObject.SetActive(false); });
                    if (!game.IsOwner && save.granted != 0) Go(2, 4, "My Gifts", Purple, Page.MyGifts);
                    if (game.IsMod && !game.IsOwner) Go(0, 4, "Mod Tools", Blue, Page.ModTools);
                    Go(2, 5, "Owner", Gold, game.IsOwner ? Page.Owner : Page.OwnerCode);
                    break;

                case Page.Owner:
                    if (!game.IsOwner) { Title("OWNER ONLY"); Back(Page.Main); break; }
                    Title("OWNER PANEL");
                    var rig = game.Rig;
                    Button(0, 0, rig.Fly ? "Fly: On" : "Fly: Off", rig.Fly ? Green : Gray, () => rig.Fly = !rig.Fly);
                    Button(1, 0, rig.NoClip ? "Noclip: On" : "Noclip: Off", rig.NoClip ? Green : Gray, () => rig.NoClip = !rig.NoClip);
                    Button(2, 0, rig.SpeedBoost ? "Speed: On" : "Speed: Off", rig.SpeedBoost ? Green : Gray, () => rig.SpeedBoost = !rig.SpeedBoost);
                    Button(0, 1, rig.LongArms ? "Long Arms: On" : "Long Arms: Off", rig.LongArms ? Green : Gray, () => rig.LongArms = !rig.LongArms);
                    Button(1, 1, "Kick Hammer", Blue, () => game.Owner.Equip(1));
                    Button(2, 1, "Ban Hammer", Red, () => game.Owner.Equip(2));
                    Button(0, 2, "Owner Room", Purple, () => game.Owner.EnterRoom());
                    Button(1, 2, "Leave Room", Gray, () => rig.Respawn());
                    Button(2, 2, "Unban All", Gold, () => game.OwnerAction(0, false, true));
                    Go(0, 3, "Mods & Tags", Green, Page.OwnerMods);
                    Go(1, 3, "Give Tags", Gold, Page.GiveTags);
                    Go(2, 3, "Commands", Red, Page.Console);
                    Go(1, 5, "Meeting", Gold, Page.Meeting);
                    Go(2, 5, "Owner Style", Gold, Page.OwnerStyle);
                    Go(1, 4, "Give Items", Gold, Page.GiveItems);
                    Back(Page.Main);
                    break;

                case Page.OwnerStyle:
                    if (!game.IsOwner) { Title("OWNER ONLY"); Back(Page.Main); break; }
                    Title("OWNER COSMETICS");
                    string[] crowns = { "Owner Crown", "Banana Hat", "Diamond Hat" };
                    for (int i = 0; i < crowns.Length; i++)
                    {
                        int id = OwnerGear.FirstHat + i;
                        Button(i, 0, crowns[i], save.hat == id ? Green : Gray,
                            () => { save.hat = save.hat == id ? 0 : id; game.ProfileChanged(); });
                    }
                    string[] extras = { "Angel Wings", "Owner Badge", "Yellow Aura", "God Aura" };
                    int[] bits = { OwnerGear.Wings, OwnerGear.Badge, OwnerGear.YellowGlow, OwnerGear.GodAura };
                    for (int i = 0; i < extras.Length; i++)
                    {
                        int bit = bits[i];
                        Button(i % 3, 1 + i / 3, extras[i], (save.gear & bit) != 0 ? Green : Gray,
                            () => { save.gear ^= bit; game.ProfileChanged(); });
                    }
                    Button(1, 2, "Owner Tag", save.ownerTag ? Green : Gray, () => { save.ownerTag = !save.ownerTag; game.ProfileChanged(); });
                    Button(2, 2, "Take All Off", Red, () =>
                    {
                        if (OwnerGear.IsOwnerHat(save.hat)) save.hat = 0;
                        save.gear = 0;
                        save.ownerTag = save.coOwnerTag = save.apeTag = save.modelerTag = false;
                        save.gifts = 0;
                        game.ProfileChanged();
                    });
                    Back(Page.Owner);
                    break;

                case Page.OwnerMods:
                    if (!game.IsOwner) { Title("OWNER ONLY"); Back(Page.Main); break; }
                    Title("MODS & TAGS");
                    Button(0, 0, game.Invisible ? "Invisible: On" : "Invisible: Off", game.Invisible ? Green : Gray,
                        () => { game.Invisible = !game.Invisible; game.ProfileChanged(); });
                    Button(2, 0, game.Ghost ? "Ghost: On" : "Ghost: Off", game.Ghost ? Green : Gray,
                        () => { game.Ghost = !game.Ghost; game.ProfileChanged(); });
                    Button(0, 1, save.ownerTag ? "Owner Tag: On" : "Owner Tag: Off", save.ownerTag ? Gold : Gray,
                        () => { save.ownerTag = !save.ownerTag; game.ProfileChanged(); });
                    Button(2, 1, save.creatorTag ? "Creator Tag: On" : "Creator Tag: Off", save.creatorTag ? Purple : Gray,
                        () => { save.creatorTag = !save.creatorTag; game.ProfileChanged(); });
                    Button(1, 1, save.testerTag ? "Tester Tag: On" : "Tester Tag: Off", save.testerTag ? Green : Gray,
                        () => { save.testerTag = !save.testerTag; game.ProfileChanged(); });
                    Button(1, 2, "Go Undercover", Red,
                        () => { save.ownerTag = save.creatorTag = save.testerTag = save.coOwnerTag = save.apeTag = save.modelerTag = false; game.ProfileChanged(); });
                    Button(1, 3, "Tester Hammer", Green, () => game.Owner.Equip(3));
                    Back(Page.Owner);
                    break;

                case Page.GiveItems:
                    if (!game.IsOwner) { Title("OWNER ONLY"); Back(Page.Main); break; }
                    Title("GIVE ITEMS");
                    // Entry 0 is yourself; the rest are the other players in the room.
                    var targets = new System.Collections.Generic.List<int>(game.Others.All.Keys);
                    givePick %= targets.Count + 1;
                    bool me = givePick == 0;
                    var them = me ? null : game.Others.All[targets[givePick - 1]].profile;
                    Button(1, 0, "To: " + (me ? "Me" : them.name), Gold, () => givePick++);
                    string[] tagNames = { "Co-Owner", "Absolute Ape", "Modeler" };
                    for (int i = 0; i < 7; i++)
                    {
                        int k = i;
                        string label = k < 4 ? Cosmetics.GiftNames[k] : tagNames[k - 4];
                        bool has;
                        if (k < 4) has = ((me ? save.gifts : them.granted) & (1 << k)) != 0;
                        else if (me) has = k == 4 ? save.coOwnerTag : k == 5 ? save.apeTag : save.modelerTag;
                        else has = (them.flags & (64 << (k - 4))) != 0;
                        Button(k % 3, 1 + k / 3, label, has ? Green : Gray, () =>
                        {
                            if (!me) { game.OwnerAction(them.id, false, false, k < 4 ? 1024 << k : 64 << (k - 4)); return; }
                            if (k < 4) save.gifts ^= 1 << k;
                            else if (k == 4) save.coOwnerTag = !save.coOwnerTag;
                            else if (k == 5) save.apeTag = !save.apeTag;
                            else save.modelerTag = !save.modelerTag;
                            game.ProfileChanged();
                        });
                    }
                    Back(Page.Owner);
                    break;

                case Page.MyGifts:
                    Title("MY GIFTS");
                    int slot = 0;
                    for (int i = 0; i < Cosmetics.GiftNames.Length; i++)
                    {
                        int bit = 1 << i;
                        if ((save.granted & bit) == 0) continue;
                        Button(slot % 3, slot / 3, Cosmetics.GiftNames[i], (save.giftsOff & bit) == 0 ? Green : Gray,
                            () => { save.giftsOff ^= bit; game.ProfileChanged(); });
                        slot++;
                    }
                    Back(Page.Main);
                    break;

                case Page.GiveTags:
                    if (!game.IsOwner) { Title("OWNER ONLY"); Back(Page.Main); break; }
                    Title("GIVE TAGS");
                    var people = new System.Collections.Generic.List<int>(game.Others.All.Keys);
                    if (people.Count == 0) Text(0.1f, "Join a room with other players.");
                    int pages = Mathf.Max(1, (people.Count + 3) / 4);
                    tagPage %= pages;
                    for (int row = 0; row < 4 && tagPage * 4 + row < people.Count; row++)
                    {
                        int id = people[tagPage * 4 + row];
                        var person = game.Others.All[id].profile;
                        float y = 0.32f - row * 0.18f;
                        World.Label(content, new Vector3(-0.54f, y, 0), person.name, 0.045f, Color.white);
                        Tag(-0.17f, y, "Creator", person.flags, 2, Purple, id);
                        Tag(0.18f, y, "Tester", person.flags, 16, Green, id);
                        Tag(0.53f, y, "Mod", person.flags, 32, Blue, id);
                    }
                    if (pages > 1) Button(1, 4, "More players", Blue, () => tagPage++);
                    Back(Page.Owner);
                    break;

                case Page.Console:
                    if (!game.IsOwner) { Title("OWNER ONLY"); Back(Page.Main); break; }
                    BuildConsole();
                    break;

                case Page.Meeting:
                    if (!game.IsOwner) { Title("OWNER ONLY"); Back(Page.Main); break; }
                    Title("MEET & GREET");
                    if (game.MapIndex != Maps.Paradise) Text(-0.25f, "Open Meet the Owner first.");
                    Button(0, 0, "Welcome", Green, () => game.Command("/welcome"));
                    Button(1, 0, "Photo Time", Gold, () => game.Command("/photo"));
                    Button(2, 0, "Q&A On/Off", Purple, () => game.Command("/qa"));
                    Button(0, 1, "Next Player", Blue, () => game.Command("/nextplayer"));
                    Button(1, 1, "End Meeting", Red, () => game.Command("/endmeeting"));
                    if (game.CommandReply.Length > 0) Text(-0.1f, game.CommandReply);
                    Back(Page.Owner);
                    break;

                case Page.ModTools:
                    if (!game.IsMod) { Title("MODS ONLY"); Back(Page.Main); break; }
                    Title("MOD TOOLS");
                    int shown = 0;
                    foreach (var other in game.Others.All.Values)
                    {
                        if (shown == 4 || (other.profile.flags & 5) != 0) continue;   // not the owner, not invisible
                        string who = "#" + other.profile.id;
                        float y = 0.32f - shown++ * 0.18f;
                        World.Label(content, new Vector3(-0.54f, y, 0), other.profile.name, 0.045f, Color.white);
                        Mini(-0.17f, y, "Mute", Purple, () => game.Command("/mute " + who));
                        Mini(0.18f, y, "Kick", Blue, () => game.Command("/kick " + who));
                        Mini(0.53f, y, "Ban 1h", Red, () => game.Command("/tempban " + who + " 1h"));
                    }
                    if (game.CommandReply.Length > 0) Text(-0.42f, game.CommandReply);
                    Back(Page.Main);
                    break;

                case Page.OwnerCode:
                    Title("Code: " + new string('*', typed.Length));
                    Keys("1234567890", 3, 12);
                    Button(1, 4, "Unlock", Green, () => { if (typed.Length >= 6) game.OwnerLogin(typed); page = Page.Main; });
                    Back(Page.Main);
                    break;

                case Page.Online:
                    Title("MULTIPLAYER");
                    Text(0.43f, game.ConnectionText);
                    Button(0, 1, "Quick Play", Green, () => game.QuickJoin());
                    Go(1, 1, "Lobbies", Blue, Page.Lobbies);
                    Go(2, 1, "Join Code", Blue, Page.Join);
                    Go(0, 2, "Create Room", Purple, Page.Create);
                    Go(1, 2, "Server IP", Gray, Page.Server);
                    Button(2, 2, "Leave", Red, () => game.Disconnect());
                    if (game.InRoom)
                    {
                        Text(-0.25f, "Room code: " + game.RoomCode + (game.IsHost ? "  (you are host)" : ""));
                        if (game.IsHost) Button(1, 4, "Start Round", Green, () => game.StartRound());
                    }
                    Back(Page.Main);
                    break;

                case Page.Join:
                    Title("Code: " + typed.PadRight(4, '_'));
                    Keys("ABCDEFGHJKLMNPQRSTUVWXYZ", 8, 4);
                    Button(1, 4, "Join", Green, () => { game.Join(typed); page = Page.Online; });
                    Back(Page.Online);
                    break;

                case Page.Create:
                    Title("CREATE ROOM");
                    Button(1, 0, createPublic ? "Public" : "Private", Purple, () => createPublic = !createPublic);
                    Button(1, 1, "Map: " + Maps.Names[createMap], Blue, () => createMap = (createMap + 1) % Maps.Names.Length);
                    Button(1, 2, ModeController.Names[createMode], Blue, () => createMode = (createMode + 1) % 5);
                    Button(1, 3, "Round: " + createRound + "s", Gray, () => createRound = createRound >= 300 ? 60 : createRound + 60);
                    Button(1, 4, "Create", Green, () => { game.CreateRoom(createMap, createMode, createPublic, createRound); page = Page.Online; });
                    Back(Page.Online);
                    break;

                case Page.Lobbies:
                    Title("PUBLIC LOBBIES");
                    if (game.Lobbies.Length == 0) Text(0.1f, "No public rooms listed. Tap Refresh.");
                    for (int i = 0; i < game.Lobbies.Length && i < 4; i++)
                    {
                        var room = game.Lobbies[i];
                        Button(1, i, room.code + " " + Maps.Names[room.map % Maps.Names.Length] + " " + room.players + "/10", Blue,
                            () => { game.Join(room.code); page = Page.Online; });
                    }
                    Button(1, 5, "Refresh", Green, () => game.ListRooms());
                    Back(Page.Online);
                    break;

                case Page.Play:
                    Title("MAPS & MODES");
                    int[] mapOrder = { 0, 2, 6, 4, 1, 3 };   // forest, mountain, beach, zero gravity, city, lava
                    for (int i = 0; i < mapOrder.Length; i++)
                    {
                        int m = mapOrder[i];
                        Button(i < 4 ? 0 : 1, i < 4 ? i : i - 2, Maps.Names[m], game.MapIndex == m ? Green : Blue, () => game.ChooseMap(m));
                    }
                    for (int i = 0; i < 5; i++)
                    {
                        int m = i;
                        Button(2, i, ModeController.Names[i], game.Mode.Mode == i ? Green : Purple, () => game.ChooseMode(m));
                    }
                    if (game.InRoom && game.IsHost) Button(1, 1, "Start Round", Green, () => game.StartRound());
                    Button(1, 5, "Close", Red, () => root.gameObject.SetActive(false));
                    Back(Page.Main);
                    break;

                case Page.Shop:
                    Title("SHOP - " + save.coins + " coins");
                    Button(1, 0, Cosmetics.Categories[shopCategory] + " >", Purple,
                        () => { shopCategory = (shopCategory + 1) % Cosmetics.Categories.Length; shopPage = 0; });
                    Button(2, 0, save.buddy ? "Buddy: On" : "Buddy: Off", save.buddy ? Green : Gray,
                        () => { save.buddy = !save.buddy; game.ProfileChanged(); });
                    var names = Cosmetics.Names[shopCategory];
                    var forSale = new System.Collections.Generic.List<int>();
                    for (int i = 0; i < names.Length; i++)
                        if (shopCategory != Cosmetics.Hat || !OwnerGear.IsOwnerHat(i)) forSale.Add(i);   // owner hats are not sold
                    int shopPages = Mathf.Max(1, (forSale.Count + 11) / 12);
                    shopPage %= shopPages;
                    for (int n2 = 0; n2 < 12 && shopPage * 12 + n2 < forSale.Count; n2++)
                    {
                        int item = forSale[shopPage * 12 + n2], category = shopCategory, price = Cosmetics.Prices[shopCategory][item];
                        string key = category + ":" + item;
                        bool owned = price == 0 || save.Owns(key);
                        Button(n2 % 3, 1 + n2 / 3, owned ? names[item] : names[item] + " " + price,
                            save.Worn(category) == item ? Green : owned ? Blue : Gold, () =>
                        {
                            if (!owned && !save.Buy(key, price)) { game.Hud.Toast("Not enough coins"); return; }
                            save.Wear(category, item);
                            game.ProfileChanged();
                        });
                    }
                    if (shopPages > 1) Button(1, 5, "More " + (shopPage + 1) + "/" + shopPages, Blue, () => shopPage++);
                    Back(Page.Main);
                    break;

                case Page.Colors:
                    Title("FUR COLOR");
                    for (int i = 0; i < Cosmetics.FurNames.Length; i++)
                    {
                        int c = i;
                        Button(i % 3, i / 3, (save.color == i ? "> " : "") + Cosmetics.FurNames[i], Cosmetics.Fur(i) * 0.75f,
                            () => { save.color = c; game.ProfileChanged(); });
                    }
                    Back(Page.Main);
                    break;

                case Page.Players:
                    Title("PLAYERS (tap to mute)");
                    if (game.Others.All.Count == 0) Text(0.1f, "Nobody else here yet.");
                    int n = 0;
                    foreach (var r in game.Others.All.Values)
                    {
                        if ((r.profile.flags & 4) != 0) continue;   // invisible players are not listed
                        var remote = r;
                        Button(n % 3, n / 3, r.profile.name + (r.muted ? " (muted)" : ""), r.muted ? Red : Blue, () => remote.muted = !remote.muted);
                        n++;
                    }
                    Back(Page.Main);
                    break;

                case Page.Settings:
                    Title("SETTINGS");
                    Button(1, 0, save.smoothTurn ? "Smooth Turn" : "Snap Turn", Blue, () => save.smoothTurn = !save.smoothTurn);
                    Button(1, 1, save.micOn ? "Mic: On" : "Mic: Off", save.micOn ? Green : Red, () => save.micOn = !save.micOn);
                    Button(1, 2, "Voice: " + Mathf.RoundToInt(save.voiceVolume * 100) + "%", Blue,
                        () => save.voiceVolume = save.voiceVolume >= 1 ? 0 : save.voiceVolume + 0.25f);
                    Go(1, 3, "Change Name", Purple, Page.Name);
                    Button(1, 4, "Replay Tutorial", Gray, () => save.tutorialStep = 0);
                    Button(1, 5, "Save", Green, () => { SaveData.Save(); page = Page.Main; });
                    Back(Page.Main);
                    break;

                case Page.Name:
                    Title("Name: " + typed);
                    Keys("ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789", 9, 14);
                    Button(1, 4, "Use Name", Green, () => { if (typed.Length > 1) { save.name = typed; game.ProfileChanged(); } page = Page.Settings; });
                    Back(Page.Settings);
                    break;

                case Page.Server:
                    Title("IP: " + (typed.Length > 0 ? typed : save.server));
                    Keys("1234567890.", 3, 15);
                    Button(1, 4, "Use IP", Green, () => { if (typed.Length > 6) { save.server = typed; SaveData.Save(); game.Disconnect(); } page = Page.Online; });
                    Back(Page.Online);
                    break;

                case Page.Help:
                    Title("HOW TO PLAY");
                    Text(0.12f, "Your arms are your legs.\nPush off the ground and walls.\nBoth hands down = jump.\nGrip to climb. Hit walls fast to bounce.\n\nVR: left menu or Y = this board,\nright stick = turn.\nPhone: swipe lower left/right = arms,\ndrag upper screen = look.");
                    Back(Page.Main);
                    break;
            }
        }
    }
}
