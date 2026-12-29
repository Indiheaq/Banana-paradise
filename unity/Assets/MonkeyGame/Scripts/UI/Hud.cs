using UnityEngine;

namespace Branchbound
{
    /// <summary>Head-locked status text, toasts and the step-by-step tutorial.</summary>
    public class Hud
    {
        readonly TextMesh status, toast, tutorial;
        float toastUntil;

        static readonly string[] Steps =
        {
            "No sticks here! Put a hand on the ground.",
            "Push the ground backwards to move. (Phone: swipe down.)",
            "Push down hard with BOTH hands to jump.",
            "Grab a wall or branch (grip / hold finger still) and climb.",
            "Turn around: right stick (phone: drag top of screen).",
        };

        public Hud(Transform camera)
        {
            status = World.Label(camera, new Vector3(0, 0.33f, 1.2f), "", 0.04f, Color.white);
            toast = World.Label(camera, new Vector3(0, -0.22f, 1.2f), "", 0.045f, World.Hex(0xffe36e));
            tutorial = World.Label(camera, new Vector3(0, 0.22f, 1.2f), "", 0.038f, World.Hex(0xa8ffcf));
        }

        public void Toast(string message)
        {
            toast.text = message;
            toastUntil = Time.time + 3f;
        }

        public void Tick(string statusText, PlayerRig rig)
        {
            status.text = statusText;
            if (Time.time > toastUntil) toast.text = "";

            var save = SaveData.Current;
            if (save.tutorialStep >= Steps.Length) { tutorial.text = ""; return; }
            tutorial.text = "Tutorial " + (save.tutorialStep + 1) + "/" + Steps.Length + "\n" + Steps[save.tutorialStep];
            var move = rig.Locomotion;
            bool left = move.hands[0].touching, right = move.hands[1].touching;
            bool done = false;
            switch (save.tutorialStep)
            {
                case 0: done = left || right; break;
                case 1: done = new Vector2(move.velocity.x, move.velocity.z).magnitude > 1.5f; break;
                case 2: done = move.velocity.y > 2f; break;
                case 3: done = move.hands[0].grabbing || move.hands[1].grabbing; break;
                case 4: done = rig.TotalTurned > 60f; break;
            }
            if (!done) return;
            save.tutorialStep++;
            SaveData.Save();
            if (save.tutorialStep >= Steps.Length) { save.AddCoins(75); Toast("Tutorial complete! +75 coins"); }
            else Toast("Nice!");
        }
    }
}
