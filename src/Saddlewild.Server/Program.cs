using System.Diagnostics;
using System.Globalization;
using System.Runtime.InteropServices;
using Saddlewild.Net;
using Saddlewild.Sim.Actors;
using Saddlewild.Sim.Core;
using Saddlewild.Sim.Net;

const string help = """
    saddlewild-server [--port 28001] [--seed 7] [--address 203.0.113.5] [--key 4EA5-EFG]
        Hosts a world for up to four players and prints an invite for them. Type "players", "remove name" or "stop".
        --address is where friends elsewhere reach this machine. Without it the invite works on the same network only.
        --key keeps the same key each time, so an invite goes on working. Use one the server made up.
    saddlewild-server --join "invite" [--name Rider] [--seconds 30]
        Joins as a scripted player and reports how the connection behaved.
    saddlewild-server --bad-line 28002 [--port 28001] [--ping 150] [--jitter 20] [--loss 2]
        Passes players on to a host on this machine over a deliberately poor line. Loss is a percentage.
    """;
string? Option(string name) { int i = Array.IndexOf(args, name); return i < 0 ? null : i + 1 < args.Length ? args[i + 1] : throw new FormatException($"{name} needs a value."); }
float Number(string name, float otherwise, float least, float most)
{
    if (Option(name) is not { } text) return otherwise;
    return float.TryParse(text, CultureInfo.InvariantCulture, out float v) && v >= least && v <= most ? v : throw new FormatException($"{name} must be from {least} to {most}.");
}

string[] known = ["--port", "--seed", "--address", "--key", "--join", "--name", "--seconds", "--bad-line", "--ping", "--jitter", "--loss"];
for (int i = 0; i < args.Length; i += 2)
    if (!known.Contains(args[i])) { bool asked = args[i] is "--help" or "-h"; (asked ? Console.Out : Console.Error).WriteLine(asked ? help : $"Unknown option {args[i]}\n{help}"); return asked ? 0 : 2; }

using var stop = new CancellationTokenSource();
Console.CancelKeyPress += (_, e) => { e.Cancel = true; stop.Cancel(); };
using var term = PosixSignalRegistration.Create(PosixSignal.SIGTERM, c => { c.Cancel = true; stop.Cancel(); });
try
{
    int port = (int)Number("--port", Protocol.DefaultPort, 1, 65535);
    return Option("--bad-line") is not null ? BadLine(port) : Option("--join") is { } to ? Join(to) : Host(port);
}
catch (Exception e) when (e is IOException or FormatException or System.Net.Sockets.SocketException) { Console.Error.WriteLine(e.Message); return 1; }

// Runs one tick for every sixtieth of a second that passes, and gives up on catching up after a long pause.
void Run(Func<float> rate, Action tick, Func<bool> done)
{
    var clock = Stopwatch.StartNew(); double due = 0, last = 0;
    while (!stop.IsCancellationRequested && !done())
    {
        double now = clock.Elapsed.TotalSeconds; due += (now - last) * rate(); last = now; if (due > 0.25) due = 0.25;
        while (due >= SimConst.Dt) { tick(); due -= SimConst.Dt; }
        Thread.Sleep(1);
    }
}

int Host(int port)
{
    uint seed = (uint)Number("--seed", FirstField.Seed, 0, 16777216); var (world, _, _) = FirstField.Create(seed); world.Context.Loot = new((ulong)DateTime.UtcNow.Ticks); world.Context.Actors.RemoveAll(a => a is Hero or Mount);
    var places = new List<System.Net.IPEndPoint>();
    if (Option("--address") is { } told) places.Add(new(System.Net.IPAddress.TryParse(told, out var ip) && ip.AddressFamily == System.Net.Sockets.AddressFamily.InterNetwork ? ip : throw new FormatException("--address must look like 203.0.113.5."), port));
    if (HomeAddress.Local() is { } near && places.All(p => !p.Address.Equals(near))) places.Add(new(near, port));
    using var host = new NetHost(world, null, UdpTransport.Listen(port)) { Key = Option("--key") is { } kept ? Invite.ReadKey(kept) is not 0 and var k ? k : throw new FormatException("--key must be one the server made up, such as 4EA5-EFG.") : Invite.NewKey() }; host.Log += Say;
    Say($"World {seed} is open on port {port}. Type \"players\", \"remove name\" or \"stop\".");
    if (places.Count > 0) Say($"Invite: {new Invite(places, host.Key)}"); Say($"Or by address, with this key after it: {Invite.KeyText(host.Key)}");
    var typed = new System.Collections.Concurrent.ConcurrentQueue<string>();
    new Thread(() => { while (Console.ReadLine() is { } line) typed.Enqueue(line.Trim().ToLowerInvariant()); }) { IsBackground = true }.Start();
    var step = new Stopwatch(); double worst = 0; int ticks = 0;
    Run(() => 1, () =>
    {
        step.Restart(); host.Step(default); if (++ticks > 60) worst = Math.Max(worst, step.Elapsed.TotalMilliseconds);
        while (typed.TryDequeue(out var line))
            switch (line)
            {
                case "stop": stop.Cancel(); break;
                case "players": { var all = host.Players.ToList(); Say(all.Count == 0 ? "Nobody is here." : string.Join(", ", all.Select(p => $"{p.Name} ({p.PingMs} ms)"))); Say(FormattableString.Invariant($"Slowest tick so far: {worst:0.0} ms")); break; }
                case "": break;
                case var remove when remove.StartsWith("remove ", StringComparison.Ordinal):
                    { string who = remove[7..].Trim(); var found = host.Guests.FirstOrDefault(g => g.Name.Equals(who, StringComparison.OrdinalIgnoreCase)); if (found is null || !host.Dismiss(found.Id)) Say($"Nobody called \"{who}\" is here."); break; }
                default: Say("Type \"players\", \"remove name\" or \"stop\"."); break;
            }
    }, () => false);
    host.Close("The server is shutting down."); Say("Closed."); return 0;
}

int Join(string address)
{
    float seconds = Number("--seconds", 30, 1, 86400); var (net, key) = UdpTransport.JoinBy(address); using var me = new NetClient(net, new(Option("--name") ?? "Rider", default, null, key)); FieldBot? bot = null; int ticks = 0, kills = 0;
    Run(() => me.Rate, () =>
    {
        if (me.World is { } w && me.Me is { } h) { bot ??= new(w, h, seed: (uint)Environment.ProcessId); ticks++; }
        me.Step(bot?.Next() ?? default); foreach (var e in me.World?.Context.Events ?? []) if (e is Saddlewild.Sim.Combat.ActorDefeated d && d.By == me.Me!.Id) kills++;
    }, () => me.State == SessionState.Ended || ticks > seconds * 60);
    if (me.State == SessionState.Ended) { Say(me.Ended!); return 1; }
    var s = me.Stats; var sizes = s.CorrectionSizes.Order().ToList(); float At(float p) => sizes.Count == 0 ? 0 : sizes[(int)(p * (sizes.Count - 1))];
    Say(FormattableString.Invariant($"JOINED OK ping {me.PingMs} ms, level {me.Me!.Level}, {kills} beaten; {s.HitsShown} hits shown, {s.HitsConfirmed} confirmed, {s.HitsWithdrawn} withdrawn, {s.HitsLate} late; corrections median {At(.5f):0.000} m, 99% {At(.99f):0.00} m, {s.Jumps} jumps"));
    return 0;
}

int BadLine(int port)
{
    using var line = new BadRelay((int)Number("--bad-line", 28002, 1, 65535), port) { PingMs = Number("--ping", 150, 0, 5000), JitterMs = Number("--jitter", 20, 0, 5000), Loss = Number("--loss", 2, 0, 100) / 100 };
    Say(FormattableString.Invariant($"Join 127.0.0.1:{line.Port} for {line.PingMs} ms ping, {line.JitterMs} ms jitter and {line.Loss:P0} loss."));
    while (!stop.IsCancellationRequested) { line.Pump(); Thread.Sleep(1); }
    return 0;
}

static void Say(string s) => Console.WriteLine($"{DateTime.Now:HH:mm:ss} {s}");
