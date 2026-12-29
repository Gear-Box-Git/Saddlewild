using System.Net;
using Saddlewild.Net; using Saddlewild.Sim.Core; using Saddlewild.Sim.Net;
using Xunit;

public class InviteTests
{
    static readonly IPEndPoint Far = new(IPAddress.Parse("203.0.113.5"), 28001), Near = new(IPAddress.Parse("192.168.1.20"), 28001);

    [Fact] public void AnInviteSurvivesBeingRetyped()
    {
        foreach (var places in new[] { new[] { Far }, [Far, Near] })
        {
            var i = new Invite(places, 0xDEADBEEF); string s = i.ToString(); Assert.InRange(s.Length, 20, 40);
            foreach (string t in new[] { s, s.ToLowerInvariant(), $"  {s.Replace("-", " ")}\n", s.Replace('0', 'o').Replace('1', 'l') }) { Assert.True(Invite.TryRead(t, out var back)); Assert.Equal(places, back!.Places); Assert.Equal(i.Key, back.Key); }
        }
        uint key = Invite.NewKey(); Assert.Equal(key, Invite.ReadKey(Invite.KeyText(key))); Assert.Equal(0u, Invite.ReadKey("nonsense!"));
    }
    [Fact] public void ASpoiledInviteIsNotFollowed()
    {
        string s = new Invite([Far, Near], 77).ToString(); int read = 0; for (int i = 0; i < s.Length; i++) if (s[i] != '-' && Invite.TryRead(s[..i] + (s[i] == 'A' ? 'B' : 'A') + s[(i + 1)..], out _)) read++;
        Assert.InRange(read, 0, 1); Assert.False(Invite.TryRead(s[..^4], out _)); foreach (string t in new[] { "", "192.168.1.20", "localhost", new string('A', 500) }) Assert.False(Invite.TryRead(t, out _));
        Assert.Throws<IOException>(() => UdpTransport.JoinBy(s[..^6]));
    }
    [Fact] public void OnlyAddressesOthersCanReachArePublic()
    {
        foreach (string a in new[] { "10.0.0.1", "100.72.3.4", "172.20.0.1", "192.168.0.4", "169.254.1.1", "127.0.0.1", "0.0.0.0" }) Assert.False(HomeAddress.IsPublic(IPAddress.Parse(a)), a);
        foreach (string a in new[] { "203.0.113.5", "100.20.0.1", "172.40.0.1" }) Assert.True(HomeAddress.IsPublic(IPAddress.Parse(a)), a);
    }
    /// <summary>Over real sockets: one place in the invite is dead, the other is the host.</summary>
    [Fact] public void AnInviteFindsTheHostAndTheKeyLetsYouIn()
    {
        var (world, me, _) = FirstField.Create(packs: false); using var net = UdpTransport.Listen(0); using var host = new NetHost(world, me, net) { Key = Invite.NewKey() }; var here = new IPEndPoint(IPAddress.Loopback, net.Port); using var dead = new System.Net.Sockets.UdpClient(0); var nobody = new IPEndPoint(IPAddress.Loopback, ((IPEndPoint)dead.Client.LocalEndPoint!).Port);
        NetClient Try(string told) { var (t, key) = UdpTransport.JoinBy(told); return new(t, new("Bo", default, null, key)); }
        void Until(NetClient c, SessionState s) { for (int i = 0; i < 1500 && c.State != s; i++) { host.Step(default); c.Step(default); Thread.Sleep(4); } Assert.Equal(s, c.State); }
        using (var c = Try(new Invite([nobody, here], host.Key).ToString())) Until(c, SessionState.Playing);
        using (var c = Try($"127.0.0.1:{net.Port} {Invite.KeyText(host.Key)}")) Until(c, SessionState.Playing);
        using (var c = Try($"127.0.0.1:{net.Port}")) { Until(c, SessionState.Ended); Assert.Contains("needs an invite", c.Ended); }
        using (var c = Try(new Invite([here], host.Key ^ 1).ToString())) { Until(c, SessionState.Ended); Assert.Contains("another time", c.Ended); }
    }
}
