using System.Text;

namespace SilentCity.Core.Net;

/// <summary>Message types. 1-99 client → server, 100+ server → client.</summary>
public enum Msg : byte
{
    // client → server
    Hello = 1,
    ListRooms = 2,
    CreateRoom = 3,
    JoinRoom = 4,
    SetReady = 5,
    StartGame = 6,
    LeaveRoom = 7,
    Input = 8,
    Chat = 9,
    QuickChat = 10,
    Voice = 11,
    Query = 12,
    UseItem = 13,
    EnterCity = 14,
    LeaveCity = 15,
    UpdateLoadout = 16,
    GetLeaderboard = 17,

    // server → client
    Welcome = 101,
    RoomList = 102,
    RoomState = 103,
    Error = 104,
    MissionStart = 105,
    Snapshot = 106,
    Events = 107,
    ChatMessage = 108,
    VoiceData = 109,
    MissionEnd = 110,
    CityWelcome = 111,
    Roster = 112,
    BagSync = 113,
    ContractUpdate = 114,
    CityContracts = 115,
    Leaderboard = 116,
    SurvivalEnd = 117,
}

/// <summary>What a Query asks for (keys C, T, A, J, P).</summary>
public enum QueryKind : byte { Surroundings, Position, Status, Objective, Team }

public static class Protocol
{
    /// <summary>Bump when the wire format changes; client and server must match.</summary>
    public const int Version = 4;
    public const int DefaultPort = 27015;
    public const int MaxMessage = 60_000;
    public const int MaxChat = 200;
    public const int MaxName = 24;

    /// <summary>Quick messages (F6-F9), sent as keys so each player hears them in their language.</summary>
    public static readonly string[] QuickChats = { "quick.help", "quick.follow", "quick.retreat", "quick.ammo" };
}

/// <summary>Builds one message: type byte + payload.</summary>
public sealed class MsgWriter
{
    private readonly MemoryStream _ms = new();
    private readonly BinaryWriter _w;

    public MsgWriter(Msg type)
    {
        _w = new BinaryWriter(_ms, Encoding.UTF8, leaveOpen: true);
        _w.Write((byte)type);
    }

    public MsgWriter Byte(byte v) { _w.Write(v); return this; }
    public MsgWriter Bool(bool v) { _w.Write(v); return this; }
    public MsgWriter Short(short v) { _w.Write(v); return this; }
    public MsgWriter Int(int v) { _w.Write(v); return this; }
    public MsgWriter Float(float v) { _w.Write(v); return this; }
    public MsgWriter Str(string? v) { _w.Write(v ?? ""); return this; }
    public MsgWriter Vec(Vec2 v) { _w.Write(v.X); _w.Write(v.Y); return this; }
    public MsgWriter Bytes(byte[] v) { _w.Write((ushort)v.Length); _w.Write(v); return this; }

    public MsgWriter Inv(Inventory inv)
    {
        _w.Write((ushort)inv.Items.Count);
        foreach (var (id, n) in inv.Items) { _w.Write(id); _w.Write(n); }
        return this;
    }

    public byte[] ToArray()
    {
        _w.Flush();
        return _ms.ToArray();
    }
}

/// <summary>Reads one message. Throws <see cref="InvalidDataException"/> on malformed input.</summary>
public sealed class MsgReader
{
    private readonly BinaryReader _r;
    public Msg Type { get; }

    public MsgReader(byte[] data)
    {
        if (data.Length == 0) throw new InvalidDataException("Empty message.");
        _r = new BinaryReader(new MemoryStream(data), Encoding.UTF8);
        Type = (Msg)_r.ReadByte();
    }

    private T Guard<T>(Func<T> read)
    {
        try { return read(); }
        catch (EndOfStreamException) { throw new InvalidDataException("Message too short."); }
    }

    public byte Byte() => Guard(_r.ReadByte);
    public bool Bool() => Guard(_r.ReadBoolean);
    public short Short() => Guard(_r.ReadInt16);
    public int Int() => Guard(_r.ReadInt32);
    public float Float()
    {
        var f = Guard(_r.ReadSingle);
        return float.IsFinite(f) ? f : throw new InvalidDataException("Bad number.");
    }
    public string Str(int maxLength = 1000)
    {
        var s = Guard(_r.ReadString);
        return s.Length <= maxLength ? s : s[..maxLength];
    }
    public Vec2 Vec() => new(Float(), Float());
    public byte[] Bytes()
    {
        var n = Guard(_r.ReadUInt16);
        var b = Guard(() => _r.ReadBytes(n));
        return b.Length == n ? b : throw new InvalidDataException("Message too short.");
    }

    public Inventory Inv(int maxEntries = 200)
    {
        var inv = new Inventory();
        var n = Guard(_r.ReadUInt16);
        if (n > maxEntries) throw new InvalidDataException("Too many items.");
        for (var i = 0; i < n; i++)
        {
            var id = Str(40);
            var count = Int();
            if (count > 0 && count < 1_000_000) inv.Add(id, count);
        }
        return inv;
    }
}

/// <summary>G.711 µ-law: halves voice data (16-bit → 8-bit) with telephone-like quality, no codec needed.</summary>
public static class MuLaw
{
    private const int Bias = 0x84;
    private const int Clip = 32635;

    public static byte Encode(short sample)
    {
        var s = (int)sample;
        var sign = (s >> 8) & 0x80;
        if (sign != 0) s = -s;
        if (s > Clip) s = Clip;
        s += Bias;
        var exponent = 7;
        for (var mask = 0x4000; (s & mask) == 0 && exponent > 0; mask >>= 1) exponent--;
        var mantissa = (s >> (exponent + 3)) & 0x0F;
        return (byte)~(sign | (exponent << 4) | mantissa);
    }

    public static short Decode(byte b)
    {
        var u = ~b & 0xFF;
        var sign = u & 0x80;
        var exponent = (u >> 4) & 0x07;
        var mantissa = u & 0x0F;
        var s = ((mantissa << 3) + Bias) << exponent;
        s -= Bias;
        return (short)(sign != 0 ? -s : s);
    }

    public static byte[] Encode(short[] pcm, int count)
    {
        var o = new byte[count];
        for (var i = 0; i < count; i++) o[i] = Encode(pcm[i]);
        return o;
    }

    public static short[] Decode(byte[] data)
    {
        var o = new short[data.Length];
        for (var i = 0; i < data.Length; i++) o[i] = Decode(data[i]);
        return o;
    }
}
