using System.Collections.Generic;
using UnityEngine;

namespace Branchbound
{
    /// <summary>Client side of the game modes. The server decides tags and rounds; parkour is timed here.</summary>
    public class ModeController
    {
        public static readonly string[] Names = { "Casual", "Tag", "Infection", "Hide and Seek", "Parkour" };
        public const int Casual = 0, Tag = 1, Infection = 2, HideSeek = 3, Parkour = 4;

        public int Mode, Phase, Host;
        public bool Frozen, Rainbow;        // set by owner commands
        public float BlindUntil;
        public string Message = "", Board = "";
        float timeLeft;
        readonly Dictionary<int, int> roles = new Dictionary<int, int>();

        List<Vector3> course = new List<Vector3>();
        int next;
        float started = -1;
        GameObject marker, blindfold;
        int map;

        public void SetMap(int mapIndex, MapInfo info, Transform root)
        {
            map = mapIndex;
            course = info.course;
            marker = World.Ball(root, Vector3.zero, Vector3.one * 0.4f, World.Hex(0x44ff99), false, 1f);
            ResetCourse();
        }

        public void SetLocalMode(int mode)
        {
            Mode = mode; Phase = 0; timeLeft = 0; Message = ""; roles.Clear();
            ResetCourse();
        }

        void ResetCourse()
        {
            next = 0;
            started = -1;
            if (marker == null) return;
            marker.SetActive(Mode == Parkour);
            if (course.Count > 0) marker.transform.position = course[0];
        }

        public void Apply(ModeDto m, int myId, Hud hud)
        {
            if (m.mode != Mode) SetLocalMode(m.mode);
            if (m.phase == 3 && Phase != 3 && m.roles != null)
            {
                SaveData.Current.AddCoins(20);
                hud.Toast("Round over! +20 coins");
            }
            Phase = m.phase; Host = m.host; timeLeft = m.timeLeft; Message = m.message ?? "";
            roles.Clear();
            if (m.roles != null) foreach (var r in m.roles) roles[r.id] = r.role;
        }

        int Role(int id) { int r; return roles.TryGetValue(id, out r) ? r : 0; }

        Color? TintFor(int id)
        {
            if (Phase == 0 || Role(id) != 1) return null;
            return Mode == Infection ? World.Hex(0x7dff3a) : World.Hex(0xff2b2b);
        }

        public void Tick(PlayerRig rig, RemotePlayers others, int myId, Hud hud, float dt, bool ghost)
        {
            timeLeft = Mathf.Max(0, timeLeft - dt);
            Color pale = World.Hex(0xdff6ff);
            Color? hue = null;
            if (Rainbow) hue = Color.HSVToRGB((int)(Time.unscaledTime * 3) % 8 / 8f, 0.8f, 1f);
            rig.Avatar.SetTint(hue ?? (ghost ? pale : TintFor(myId)));
            foreach (var pair in others.All)
                pair.Value.avatar.SetTint(hue ?? ((pair.Value.profile.flags & 8) != 0 ? pale : TintFor(pair.Key)));

            // Hide and seek: the seeker is frozen and blindfolded while others hide.
            bool seeking = Mode == HideSeek && Phase == 1 && Role(myId) == 1;
            rig.Frozen = seeking || Frozen;
            bool blind = seeking || Time.unscaledTime < BlindUntil;
            if (blind && blindfold == null) blindfold = MakeBlindfold(rig.Cam.transform);
            if (blindfold != null) blindfold.SetActive(blind);
            // Name tags would give hiders away.
            foreach (var pair in others.All) pair.Value.tag.gameObject.SetActive((pair.Value.profile.flags & 8) == 0 &&   // ghosts have no name tag
                !(Mode == HideSeek && Phase == 2 && Role(pair.Key) == 0));

            if (Mode == Parkour) TickParkour(rig, hud);
        }

        static GameObject MakeBlindfold(Transform camera)
        {
            var go = new GameObject("Blindfold");
            go.transform.SetParent(camera, false);
            Vector3[] axes = { Vector3.forward, Vector3.back, Vector3.left, Vector3.right, Vector3.up, Vector3.down };
            foreach (var a in axes)
            {
                var size = new Vector3(a.x != 0 ? 0.01f : 0.8f, a.y != 0 ? 0.01f : 0.8f, a.z != 0 ? 0.01f : 0.8f);
                World.Box(go.transform, a * 0.4f, size, Color.black, false);
            }
            return go;
        }

        void TickParkour(PlayerRig rig, Hud hud)
        {
            if (next >= course.Count) return;
            if (Vector3.Distance(rig.HeadPosition, course[next]) > 1.3f) return;
            if (next == 0) started = Time.time;
            next++;
            if (next < course.Count)
            {
                marker.transform.position = course[next];
                hud.Toast("Checkpoint " + next + "/" + course.Count);
                return;
            }
            float time = Time.time - started;
            float best = SaveData.Current.bestTimes[map];
            if (best <= 0 || time < best) SaveData.Current.bestTimes[map] = time;
            SaveData.Current.AddCoins(30);
            hud.Toast("Finished in " + time.ToString("0.00") + "s  +30 coins");
            if (OnFinish != null) OnFinish(time);
            ResetCourse();
        }

        public System.Action<float> OnFinish;

        public string Status(int myId)
        {
            string s = Names[Mode];
            if (Mode == Parkour)
            {
                if (started >= 0) s += "  " + (Time.time - started).ToString("0.0") + "s";
                float best = SaveData.Current.bestTimes[map];
                if (best > 0) s += "  best " + best.ToString("0.00");
                if (Board.Length > 0) s += "\n" + Board;
                return s;
            }
            if (Phase != 0)
            {
                s += "  " + Mathf.CeilToInt(timeLeft) + "s";
                if (Mode == Tag) s += Role(myId) == 1 ? "  YOU ARE IT" : "  run!";
                if (Mode == Infection) s += Role(myId) == 1 ? "  INFECTED" : "  survive";
                if (Mode == HideSeek) s += Role(myId) == 1 ? "  SEEK" : "  HIDE";
            }
            return Message.Length > 0 ? s + "\n" + Message : s;
        }
    }
}
