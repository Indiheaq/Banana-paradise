using System;
using System.Collections.Concurrent;
using System.IO;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using UnityEngine;

namespace Branchbound
{
    public enum Msg : byte
    {
        Hello = 1, Welcome, Create, Join, Quick, List, ListResult, Joined, PlayerJoin, PlayerLeft, State, RemoteState,
        Voice, RemoteVoice, Leave, Profile, Error, Mode, SetMode, Start, Ping, Pong, Finish, Board, OwnerAuth, OwnerOk, OwnerAction, Kicked, OwnerCmd, Reply, Effect, QueueSet, Queue, Disconnected = 255
    }

    [Serializable] public class ProfileDto { public int version = 1; public int id; public string name, device, ownerKey; public int color, hat, glasses, accessory, back, aura, hands, suit, pet, gifts, giftsOff, granted, gear, flags, scale = 100; public bool buddy; }
    [Serializable] public class TextDto { public string text; }
    [Serializable] public class EffectDto
    {
        public string name, text;
        public int gifts;
        public float value, x, y, z, gravity, time = 1, speed = 1;
        public int scale = 100;
        public bool rainbow, disco, frozen, god, mod;
    }
    [Serializable] public class JoinDto { public bool join; }
    [Serializable] public class QueueEntry { public int id; public string name; }
    [Serializable] public class QueueDto { public QueueEntry[] entries; public int current; public string currentName; public bool qa; }
    [Serializable] public class KeyDto { public string key; }
    [Serializable] public class OkDto { public bool ok; }
    [Serializable] public class OwnerActionDto { public int target; public bool ban, unbanAll; public int tag; }
    [Serializable] public class IdDto { public int id; }
    [Serializable] public class RoomOptions { public int map, mode; public bool isPublic; public int roundSeconds = 180; }
    [Serializable] public class CodeDto { public string code; }
    [Serializable] public class ErrorDto { public string message; }
    [Serializable] public class RoomInfo { public string code; public int map, mode, players; }
    [Serializable] public class ListDto { public RoomInfo[] rooms; }
    [Serializable] public class JoinedDto { public string code; public int map, mode, host; public bool isPublic; public ProfileDto[] players; }
    [Serializable] public class RoleDto { public int id, role; }
    [Serializable] public class ModeDto { public int mode, map, phase, host; public float timeLeft; public string message; public RoleDto[] roles; }
    [Serializable] public class TimeDto { public string name; public float time; }
    [Serializable] public class BoardDto { public TimeDto[] entries; }

    /// <summary>TCP client. Sockets run on background threads; messages are consumed on the main thread.</summary>
    public class NetClient
    {
        public struct Packet { public Msg type; public byte[] body; }

        public const int Port = 7777;
        readonly ConcurrentQueue<Packet> inbox = new ConcurrentQueue<Packet>();
        readonly BlockingCollection<byte[]> outbox = new BlockingCollection<byte[]>(200);
        TcpClient tcp;
        volatile bool closed;
        public volatile bool Connected;

        public void Connect(string host, ProfileDto profile)
        {
            var hello = Encoding.UTF8.GetBytes(JsonUtility.ToJson(profile));
            new Thread(() =>
            {
                try
                {
                    tcp = new TcpClient { NoDelay = true, SendTimeout = 5000 };
                    var pending = tcp.BeginConnect(host, Port, null, null);
                    if (!pending.AsyncWaitHandle.WaitOne(5000)) throw new IOException("timed out");
                    tcp.EndConnect(pending);
                    if (closed) { tcp.Close(); return; }
                    var stream = tcp.GetStream();
                    Connected = true;
                    Send(Msg.Hello, hello);
                    new Thread(() => Write(stream)) { IsBackground = true }.Start();
                    Read(stream);
                }
                catch (Exception e) { Fail(e.Message); }
            }) { IsBackground = true }.Start();
        }

        void Read(Stream stream)
        {
            var header = new byte[3];
            while (!closed)
            {
                Fill(stream, header, 3);
                int length = header[0] | (header[1] << 8);
                var body = new byte[length - 1];
                Fill(stream, body, body.Length);
                inbox.Enqueue(new Packet { type = (Msg)header[2], body = body });
            }
        }

        static void Fill(Stream s, byte[] buffer, int count)
        {
            for (int got = 0; got < count;)
            {
                int n = s.Read(buffer, got, count - got);
                if (n <= 0) throw new IOException("server closed the connection");
                got += n;
            }
        }

        void Write(Stream stream)
        {
            try
            {
                while (!closed)
                {
                    byte[] data;
                    if (outbox.TryTake(out data, 100)) stream.Write(data, 0, data.Length);
                }
            }
            catch (Exception e) { Fail(e.Message); }
        }

        void Fail(string why)
        {
            if (closed) return;
            Close();
            inbox.Enqueue(new Packet { type = Msg.Disconnected, body = Encoding.UTF8.GetBytes(why) });
        }

        public void Send(Msg type, byte[] body = null)
        {
            if (!Connected || closed) return;
            int n = body != null ? body.Length : 0;
            var frame = new byte[3 + n];
            frame[0] = (byte)(n + 1);
            frame[1] = (byte)((n + 1) >> 8);
            frame[2] = (byte)type;
            if (n > 0) Buffer.BlockCopy(body, 0, frame, 3, n);
            outbox.TryAdd(frame);   // drops when backed up rather than stalling the game
        }

        public void SendJson(Msg type, object dto) { Send(type, Encoding.UTF8.GetBytes(JsonUtility.ToJson(dto))); }

        public bool TryReceive(out Packet packet) { return inbox.TryDequeue(out packet); }

        public static T Parse<T>(byte[] body) { return JsonUtility.FromJson<T>(Encoding.UTF8.GetString(body)); }

        public void Close()
        {
            closed = true;
            Connected = false;
            if (tcp != null) tcp.Close();
        }
    }
}
