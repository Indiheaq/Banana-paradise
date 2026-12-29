using System.Collections.Generic;
using UnityEngine;

namespace Branchbound
{
    /// <summary>Harmless party visuals: confetti, banana rain, pops and disco lights.</summary>
    public class AdminEffects
    {
        class Bit { public Transform t; public Vector3 velocity; public float dies; }
        readonly List<Bit> bits = new List<Bit>();
        public bool Disco;

        static Color Bright() { return Color.HSVToRGB(Random.Range(0, 8) / 8f, 0.85f, 1f); }

        void Add(Vector3 position, Vector3 scale, Color color, Vector3 velocity, float life)
        {
            if (bits.Count > 200) return;   // keep the frame rate safe
            var go = World.Box(null, position, scale, color, false, Random.Range(0f, 360f), 0.5f);
            bits.Add(new Bit { t = go.transform, velocity = velocity, dies = Time.time + life });
        }

        public void Confetti(Vector3 around)
        {
            for (int i = 0; i < 120; i++)
                Add(around + new Vector3(Random.Range(-5f, 5f), Random.Range(2f, 6f), Random.Range(-5f, 5f)),
                    new Vector3(0.08f, 0.01f, 0.05f), Bright(), Vector3.down * Random.Range(0.6f, 1.4f), 6f);
        }

        public void Bananas(Vector3 around)
        {
            for (int i = 0; i < 60; i++)
                Add(around + new Vector3(Random.Range(-7f, 7f), Random.Range(4f, 12f), Random.Range(-7f, 7f)),
                    new Vector3(0.3f, 0.08f, 0.08f), World.Hex(0xffd21e), Vector3.down * Random.Range(2f, 4f), 5f);
        }

        public void Gold(Vector3 around)
        {
            for (int i = 0; i < 70; i++)
                Add(around + new Vector3(Random.Range(-3f, 3f), Random.Range(1.5f, 4f), Random.Range(-2f, 2f)),
                    Vector3.one * 0.035f, World.Hex(0xffd21e), Vector3.down * Random.Range(0.4f, 0.9f), 4f);
        }

        public void Explode(Vector3 at)
        {
            for (int i = 0; i < 50; i++)
                Add(at, Vector3.one * 0.12f, i % 2 == 0 ? World.Hex(0xff8a1f) : World.Hex(0xffe14a), Random.onUnitSphere * 4f, 0.8f);
        }

        public void Tick(Light sun, Color normal, float dt)
        {
            sun.color = Disco ? Color.HSVToRGB(Time.unscaledTime * 0.7f % 1f, 0.6f, 1f) : normal;
            for (int i = bits.Count - 1; i >= 0; i--)
            {
                var b = bits[i];
                if (Time.time > b.dies) { Object.Destroy(b.t.gameObject); bits.RemoveAt(i); continue; }
                b.t.position += b.velocity * dt;
                b.t.Rotate(120f * dt, 200f * dt, 0);
            }
        }
    }
}
