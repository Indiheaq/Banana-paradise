using System.Text;
using UnityEngine;

namespace Branchbound
{
    /// <summary>Live parts of Meet the Owner: queue board and buttons, throne guard, chime and photo countdown.</summary>
    public class MeetingArea
    {
        readonly GameManager game;
        TextMesh board;
        QueueDto queue = new QueueDto();
        float photoAt = -1;
        int lastCount;
        AudioSource chime;
        public int MyId;

        public MeetingArea(GameManager game) { this.game = game; }

        public void Build(Transform root)
        {
            var at = new Vector3(3.2f, 1.2f, -5.5f);
            World.Box(root, at + new Vector3(0, 0.75f, 0.1f), new Vector3(2.2f, 1.2f, 0.1f), World.Hex(0x4a2e14), false);
            board = World.Label(root, at + new Vector3(0, 0.75f, 0), "", 0.12f, World.Hex(0xfff0c2));
            TouchButton.Create(root, at + new Vector3(-0.55f, -0.1f, 0), new Vector2(1f, 0.3f), "JOIN QUEUE",
                World.Hex(0x1f9d63), () => game.SetQueue(true));
            TouchButton.Create(root, at + new Vector3(0.55f, -0.1f, 0), new Vector2(1f, 0.3f), "LEAVE QUEUE",
                World.Hex(0xc0392f), () => game.SetQueue(false));
            Show();
        }

        public void Apply(QueueDto dto) { queue = dto; Show(); }
        public void Reset() { queue = new QueueDto(); photoAt = -1; Show(); }

        void Show()
        {
            if (board == null) return;
            var text = new StringBuilder("MEETING QUEUE\n");
            if (queue.qa) text.Append("Q&A is open!\n");
            if (queue.current != 0) text.Append("Now: ").Append(queue.currentName).Append('\n');
            var list = queue.entries ?? new QueueEntry[0];
            int mine = -1;
            for (int i = 0; i < list.Length; i++)
            {
                if (list[i].id == MyId) mine = i + 1;
                if (i < 4) text.Append(i + 1).Append(". ").Append(list[i].name).Append('\n');
            }
            if (mine > 0) text.Append("You are number ").Append(mine);
            else if (list.Length == 0) text.Append(game.InRoom ? "Nobody waiting" : "Join online to queue");
            board.text = text.ToString();
        }

        /// <summary>A soft three note chime, generated so no audio file is needed.</summary>
        public void Chime()
        {
            if (chime == null)
            {
                const int rate = 22050;
                var samples = new float[rate];
                float[] notes = { 523.25f, 659.25f, 783.99f };
                for (int n = 0; n < notes.Length; n++)
                    for (int i = 0, start = n * rate / 8; start + i < rate; i++)
                    {
                        float t = i / (float)rate;
                        samples[start + i] += Mathf.Sin(2 * Mathf.PI * notes[n] * t) * Mathf.Exp(-5f * t) * Mathf.Min(1f, t * 100f) * 0.12f;
                    }
                var clip = AudioClip.Create("chime", rate, 1, rate, false);
                clip.SetData(samples, 0);
                chime = game.Rig.Cam.gameObject.AddComponent<AudioSource>();
                chime.clip = clip;
                chime.spatialBlend = 0;
            }
            chime.Play();
        }

        public void StartPhoto() { photoAt = Time.unscaledTime + 3f; lastCount = 0; }

        public void Tick()
        {
            if (photoAt > 0)
            {
                int left = Mathf.CeilToInt(photoAt - Time.unscaledTime);
                if (left <= 0) { game.Hud.Toast("SMILE!"); Chime(); photoAt = -1; }
                else if (left != lastCount) { lastCount = left; game.Hud.Toast("Photo in " + left + "... gather round!"); }
            }
            // The throne is the owner's alone.
            if (game.MapIndex == Maps.Paradise && !game.IsOwner && Vector3.Distance(game.Rig.HeadPosition, ParadiseMap.Throne) < 1.1f)
            {
                game.Rig.Teleport(ParadiseMap.MeetingSpot, 0);
                game.Hud.Toast("That seat is for the owner only");
            }
        }
    }
}
