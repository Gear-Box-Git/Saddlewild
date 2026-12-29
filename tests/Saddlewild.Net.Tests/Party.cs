using Saddlewild.Sim.Actors; using Saddlewild.Sim.Combat; using Saddlewild.Sim.Core; using Saddlewild.Sim.Net;

/// <summary>A host and some distant players in one process, each played by the scripted player, on a network as bad as asked.</summary>
sealed class Party : IDisposable
{
    public readonly BadNetwork Net; public readonly SimWorld World; public readonly NetHost Host; public readonly List<NetClient> Clients = []; readonly List<(float Due, FieldBot? Bot)> _play = [];
    public Func<NetClient, InputFrame>? Script { get; set; } public Action<NetClient>? After { get; set; } public Action? AfterHost { get; set; }
    public Party(int clients, float ping = 0, float jitter = 0, float loss = 0, ulong seed = 1, bool packs = true, Func<uint, SimWorld>? build = null, SimWorld? world = null, HeroClass[]? classes = null)
    {
        Net = new(seed) { PingMs = ping, JitterMs = jitter, Loss = loss, Duplicate = loss / 2 }; World = world ?? FirstField.Create(packs: packs).Item1; World.Context.Actors.RemoveAll(a => a is Hero or Mount);
        Host = new(World, null, Net.Host); for (int i = 0; i < clients; i++) Join("Rider " + i, build, kind: classes?[i] ?? default);
    }
    public NetClient Join(string name, Func<uint, SimWorld>? build = null, Saddlewild.Sim.Save.CharacterSave? character = null, HeroClass kind = default) { var c = new NetClient(Net.Connect(), new(name, character?.Class ?? kind, character), build); Clients.Add(c); _play.Add((0, null)); return c; }
    public void Run(float seconds)
    {
        for (int t = 0; t < seconds * 60; t++)
        {
            Net.Advance(1000.0 / 60); Host.Step(default); AfterHost?.Invoke();
            for (int i = 0; i < Clients.Count; i++)
            {
                var c = Clients[i]; var (due, bot) = _play[i]; due += c.Rate;
                while (due >= 1)
                {
                    due -= 1; if (bot is null && c.World is { } w && c.Me is { } me) bot = new(w, me, 0.8f, (uint)i + 5);
                    c.Step(Script?.Invoke(c) ?? bot?.Next() ?? default); After?.Invoke(c);
                }
                _play[i] = (due, bot);
            }
        }
    }
    public Hero OnHost(NetClient c) => (Hero)World.Context.Find(c.Me!.Id)!;
    public void Dispose() => Host.Dispose();
}
