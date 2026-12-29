using UnityEngine;
#if UNITY_ANDROID
using UnityEngine.Android;
#endif

namespace Branchbound
{
    /// <summary>G.711 style mu-law: one byte per sample at 8 kHz (about 8 KB/s per talker).</summary>
    public static class MuLaw
    {
        public static byte Encode(float s)
        {
            float m = Mathf.Log(1f + 255f * Mathf.Min(1f, Mathf.Abs(s))) / Mathf.Log(256f);
            return (byte)((s < 0 ? 0 : 128) + Mathf.RoundToInt(m * 127f));
        }

        public static float Decode(byte b)
        {
            float m = (b & 127) / 127f;
            float v = (Mathf.Pow(256f, m) - 1f) / 255f;
            return b >= 128 ? v : -v;
        }
    }

    /// <summary>Captures the microphone in 40 ms packets, sending only while you are making noise.</summary>
    public class VoiceCapture
    {
        const int Rate = 8000, PacketSamples = 320;
        AudioClip clip;
        float[] buffer;
        int readPosition;
        float hangover;
        bool asked;

        public void Tick(NetClient net, bool enabled)
        {
            if (!enabled || net == null || !net.Connected) { Stop(); return; }
#if UNITY_ANDROID
            if (!Permission.HasUserAuthorizedPermission(Permission.Microphone))
            {
                if (!asked) Permission.RequestUserPermission(Permission.Microphone);
                asked = true;
                return;
            }
#endif
            if (clip == null)
            {
                if (Microphone.devices.Length == 0) return;
                int min, max;
                Microphone.GetDeviceCaps(null, out min, out max);
                int rate = max == 0 ? Rate : Mathf.Clamp(Rate, min, max);
                clip = Microphone.Start(null, true, 1, rate);
                if (clip == null) return;
                buffer = new float[PacketSamples * clip.frequency / Rate];
                readPosition = 0;
            }

            int write = Microphone.GetPosition(null);
            while ((write - readPosition + clip.samples) % clip.samples >= buffer.Length)
            {
                clip.GetData(buffer, readPosition);
                readPosition = (readPosition + buffer.Length) % clip.samples;
                float peak = 0;
                foreach (var s in buffer) peak = Mathf.Max(peak, Mathf.Abs(s));
                if (peak > 0.02f) hangover = 0.4f; else hangover -= 0.04f;
                if (hangover <= 0) continue;
                var packet = new byte[PacketSamples];
                for (int i = 0; i < PacketSamples; i++) packet[i] = MuLaw.Encode(buffer[i * buffer.Length / PacketSamples]);
                net.Send(Msg.Voice, packet);
            }
        }

        public void Stop()
        {
            if (clip == null) return;
            Microphone.End(null);
            clip = null;
        }
    }

    /// <summary>Plays one remote player's voice from their head position.</summary>
    public class VoicePlayer : MonoBehaviour
    {
        const int Rate = 8000;
        readonly float[] ring = new float[Rate * 2];
        readonly object gate = new object();
        int read, write, available;
        bool playing;
        AudioSource source;

        public float Volume { set { if (source != null) source.volume = value; } }

        void Awake()
        {
            source = gameObject.AddComponent<AudioSource>();
            source.clip = AudioClip.Create("voice", Rate, 1, Rate, true, Fill);
            source.loop = true;
            source.spatialBlend = 1f;
            source.minDistance = 2f;
            source.maxDistance = 30f;
            source.rolloffMode = AudioRolloffMode.Linear;
            source.Play();
        }

        public void Push(byte[] data, int offset)
        {
            lock (gate)
            {
                for (int i = offset; i < data.Length; i++)
                {
                    ring[write] = MuLaw.Decode(data[i]);
                    write = (write + 1) % ring.Length;
                    if (available < ring.Length) available++; else read = (read + 1) % ring.Length;
                }
            }
        }

        void Fill(float[] output)   // audio thread
        {
            lock (gate)
            {
                if (!playing && available >= Rate / 10) playing = true;   // 100 ms jitter buffer
                for (int i = 0; i < output.Length; i++)
                {
                    if (playing && available > 0)
                    {
                        output[i] = ring[read];
                        read = (read + 1) % ring.Length;
                        available--;
                    }
                    else { output[i] = 0; playing = false; }
                }
            }
        }
    }
}
