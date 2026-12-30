using System;
using System.Collections.Generic;
using UnityEngine;

namespace Branchbound
{
    /// <summary>Other players in the room: snapshot interpolation, name tags and positional voice.</summary>
    public class RemotePlayers
    {
        const float Delay = 0.12f;   // render slightly in the past so there is always something to interpolate to

        internal struct Snapshot { public float time; public float[] v; }

        public class Remote
        {
            public ProfileDto profile;
            public MonkeyAvatar avatar;
            public TextMesh tag;
            public VoicePlayer voice;
            public bool muted;
            internal readonly List<Snapshot> snapshots = new List<Snapshot>();
        }

        public readonly Dictionary<int, Remote> All = new Dictionary<int, Remote>();

        public void Add(ProfileDto p)
        {
            Remote r;
            if (!All.TryGetValue(p.id, out r))
            {
                r = new Remote { avatar = MonkeyAvatar.Create("Remote " + p.id, false) };
                r.tag = World.Label(r.avatar.transform, Vector3.zero, "", 0.09f, Color.white);
                var voice = new GameObject("Voice " + p.id);
                voice.transform.SetParent(r.avatar.transform, false);
                r.voice = voice.AddComponent<VoicePlayer>();
                r.avatar.SetPose(Vector3.down * 100, Quaternion.identity, Vector3.down * 100, Quaternion.identity, Vector3.down * 100, Quaternion.identity);
                All[p.id] = r;
            }
            r.profile = p;
            r.avatar.SetLook(p.color, p.hat, p.glasses, p.accessory, p.gear, p.buddy, p.back, p.aura, p.hands, p.suit, p.pet, p.gifts);
            r.tag.anchor = TextAnchor.LowerCenter;   // rank lines stack above the name
            string rank = "";
            if ((p.flags & 1) != 0) rank += "<size=84><color=#ffc933><b>• OWNER •</b></color></size>\n";
            if ((p.flags & 64) != 0) rank += "<color=#ff9f43><b>• CO-OWNER •</b></color>\n";
            if ((p.flags & 128) != 0) rank += "<color=#7ddc3c><b>ABSOLUTE APE</b></color>\n";
            if ((p.flags & 256) != 0) rank += "<color=#ff7ac8>[MODELER]</color>\n";
            if ((p.flags & 2) != 0) rank += "<color=#d27bff><b>• CONTENT CREATOR •</b></color>\n";
            if ((p.flags & 16) != 0) rank += "<color=#4dff9a>[TESTER]</color>\n";
            if ((p.flags & 32) != 0) rank += "<color=#53c8ff>[MOD]</color>\n";
            r.tag.text = rank + p.name;
            r.avatar.SetHidden((p.flags & 4) != 0);
            r.avatar.Size = p.scale / 100f;
        }

        public void Remove(int id)
        {
            Remote r;
            if (!All.TryGetValue(id, out r)) return;
            UnityEngine.Object.Destroy(r.avatar.gameObject);
            All.Remove(id);
        }

        public void Clear()
        {
            foreach (var id in new List<int>(All.Keys)) Remove(id);
        }

        public void OnState(byte[] body)
        {
            Remote r;
            if (body.Length != 86 || !All.TryGetValue(BitConverter.ToUInt16(body, 0), out r)) return;
            var v = new float[21];
            Buffer.BlockCopy(body, 2, v, 0, 84);
            r.snapshots.Add(new Snapshot { time = Time.unscaledTime, v = v });
            if (r.snapshots.Count > 20) r.snapshots.RemoveAt(0);
        }

        public void OnVoice(byte[] body)
        {
            Remote r;
            if (body.Length > 2 && All.TryGetValue(BitConverter.ToUInt16(body, 0), out r) && !r.muted)
                r.voice.Push(body, 2);
        }

        static Vector3 V(float[] a, float[] b, int i, float t)
        {
            return Vector3.Lerp(new Vector3(a[i], a[i + 1], a[i + 2]), new Vector3(b[i], b[i + 1], b[i + 2]), t);
        }

        static Quaternion Q(float[] a, float[] b, int i, float t)
        {
            return Quaternion.Slerp(new Quaternion(a[i], a[i + 1], a[i + 2], a[i + 3]), new Quaternion(b[i], b[i + 1], b[i + 2], b[i + 3]), t);
        }

        public void Tick(Transform camera)
        {
            float time = Time.unscaledTime - Delay;
            foreach (var r in All.Values)
            {
                var s = r.snapshots;
                if (s.Count == 0) continue;
                while (s.Count > 2 && s[1].time <= time) s.RemoveAt(0);
                var a = s[0];
                var b = s.Count > 1 ? s[1] : s[0];
                float t = b.time > a.time ? Mathf.Clamp01((time - a.time) / (b.time - a.time)) : 1f;
                Vector3 head = V(a.v, b.v, 0, t);
                r.avatar.SetPose(head, Q(a.v, b.v, 3, t), V(a.v, b.v, 7, t), Q(a.v, b.v, 10, t), V(a.v, b.v, 14, t), Q(a.v, b.v, 17, t));
                r.tag.transform.position = head + Vector3.up * 0.42f;
                r.tag.transform.rotation = Quaternion.LookRotation(r.tag.transform.position - camera.position);
                r.voice.transform.position = head;
                r.voice.Volume = SaveData.Current.voiceVolume;
            }
        }
    }
}
