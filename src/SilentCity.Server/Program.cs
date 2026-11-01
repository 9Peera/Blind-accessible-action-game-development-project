using System.Diagnostics;
using SilentCity.Core;
using SilentCity.Core.Net;

// Silent City online server.
//   SilentCityServer [--port 27015] [--save <folder>]
// The weekly survival leaderboards are kept in the save folder (default: "save" next to the server,
// or SILENTCITY_SAVE).
// Runs until Ctrl+C (or SIGTERM in Docker). Every room is one mission for up to 4 players.

var port = Protocol.DefaultPort;
var saveDir = Environment.GetEnvironmentVariable("SILENTCITY_SAVE") is { Length: > 0 } envSave
    ? envSave
    : Path.Combine(AppContext.BaseDirectory, "save");
for (var i = 0; i < args.Length; i++)
{
    if (args[i] is "--port" or "-p" && i + 1 < args.Length && int.TryParse(args[++i], out var p) && p is > 0 and < 65536) port = p;
    else if (args[i] is "--save" && i + 1 < args.Length) saveDir = args[++i];
    else if (args[i] is "--help" or "-h")
    {
        Console.WriteLine("SilentCityServer [--port 27015] [--save <folder>]");
        return 0;
    }
}
if (Environment.GetEnvironmentVariable("SILENTCITY_PORT") is { } envPort && int.TryParse(envPort, out var ep)) port = ep;

void Log(string message) => Console.WriteLine($"{DateTime.Now:yyyy-MM-dd HH:mm:ss} {message}");

GameData data;
string dataDir;
try
{
    dataDir = GameData.FindDataDir();
    data = GameData.Load(dataDir);
}
catch (Exception ex)
{
    Log("Could not load the game data: " + ex.Message);
    return 1;
}

using var stop = new CancellationTokenSource();
Console.CancelKeyPress += (_, e) => { e.Cancel = true; stop.Cancel(); };
// docker stop sends SIGTERM: finish the loop and close cleanly.
using var term = System.Runtime.InteropServices.PosixSignalRegistration.Create(
    System.Runtime.InteropServices.PosixSignal.SIGTERM, c => { c.Cancel = true; stop.Cancel(); });

GameServer server;
try
{
    server = new GameServer(data, dataDir, port, Log, saveDir);
}
catch (System.Net.Sockets.SocketException ex)
{
    Log($"Could not listen on port {port}: {ex.Message}");
    return 1;
}

Log($"Silent City server, protocol {Protocol.Version}. Leaderboards in {saveDir}. Ctrl+C to stop.");
var clock = Stopwatch.StartNew();
var next = 0.0;
var lastStatus = 0.0;
while (!stop.IsCancellationRequested)
{
    var now = clock.Elapsed.TotalSeconds;
    if (now < next)
    {
        Thread.Sleep(Math.Max(1, (int)((next - now) * 1000)));
        continue;
    }
    // Fixed steps; if the machine stalled, catch up a little but never spiral.
    var steps = 0;
    while (next <= now && steps++ < 5)
    {
        try { server.Tick(); }
        catch (Exception ex) { Log("Tick failed: " + ex); }
        next += GameServer.TickSeconds;
    }
    if (next < now) next = now;
    if (now - lastStatus >= 300)
    {
        lastStatus = now;
        Log($"{server.ClientCount} connected, {server.RoomCount} room(s), {server.Worlds.Count} playing");
    }
}

Log("Stopping");
server.Dispose();
return 0;
