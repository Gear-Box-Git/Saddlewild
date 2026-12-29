using Saddlewild.Game.Play; using Saddlewild.Sim.Core;
using Xunit;
public class ControlMapTests
{
    static void Sound(ControlMap m)
    {
        foreach (bool pad in new[] { false, true })
            foreach (var c in ControlMap.All)
            {
                string code = m.Code(c.Id, pad); if ((pad ? c.Pad : c.Key) != "") Assert.NotEqual("", code);
                var same = ControlMap.All.Where(o => o.Id != c.Id && code != "" && m.Code(o.Id, pad) == code).Select(o => o.Id).ToArray();
                if (same.Length > 0) { Assert.True(pad); Assert.Contains(c.Id, new[] { "Interact", "Potion" }); Assert.Single(same); }
            }
    }
    [Fact] public void EveryButtonTheRulesKnowHasAKeyAndAPadButton()
    {
        foreach (var b in Enum.GetValues<Buttons>()) if (b is not (Buttons.None or Buttons.LockOn)) { var c = Assert.Single(ControlMap.All, c => c.Button == b); Assert.NotEqual("", c.Key); Assert.NotEqual("", c.Pad); }
        Sound(new());
    }
    [Fact] public void TakingAUsedKeySwapsThem()
    {
        var m = new ControlMap(); Assert.Null(m.Bind("Jump", "Q", false, out var with)); Assert.Equal("Second skill", with); Assert.Equal("Q", m.Code("Jump", false)); Assert.Equal("Space", m.Code("Skill2", false)); Sound(m);
    }
    [Fact] public void TheMenuButtonsCannotBeTaken()
    {
        var m = new ControlMap(); Assert.NotNull(m.Bind("Jump", "Escape", false, out _)); Assert.NotNull(m.Bind("Jump", "MENU", true, out _)); Sound(m);
    }
    [Fact] public void NothingNeededLosesItsButton()
    {
        var m = new ControlMap(); Assert.NotNull(m.Bind("Skills", "A", true, out _)); Assert.Equal("A", m.Code("Jump", true)); Assert.Null(m.Bind("Skills", "R3", true, out _)); Sound(m);
    }
    [Fact] public void AnyRunOfChangesStaysSoundAndSurvivesSaving()
    {
        var r = new SimRandom(3); string[] pads = ["A", "B", "X", "Y", "LB", "RB", "LT", "RT", "L3", "R3", "UP", "DOWN", "LEFT", "RIGHT", "VIEW", "MENU"], keys = ["A", "B", "Q", "Space", "Mouse1", "Mouse2", "Mouse6", "Escape", "Shift", "1", "G", "P"];
        var m = new ControlMap();
        for (int i = 0; i < 3000; i++)
        {
            bool pad = r.Range(0, 2) == 0; var from = pad ? pads : keys; m.Bind(ControlMap.All[r.Range(0, ControlMap.All.Length)].Id, from[r.Range(0, from.Length)], pad, out _); Sound(m);
            if (i % 50 != 0) continue; var again = new ControlMap(); Assert.True(again.Read(m.ToJson())); foreach (var c in ControlMap.All) { Assert.Equal(m.Code(c.Id, true), again.Code(c.Id, true)); Assert.Equal(m.Code(c.Id, false), again.Code(c.Id, false)); }
        }
    }
    [Fact] public void OldAndDamagedFilesAreSafe()
    {
        var m = new ControlMap(); Assert.True(m.Read("{\"Jump\":\"P\",\"Nonsense\":\"T\"}")); Assert.Equal("P", m.Code("Jump", false)); Sound(m);
        foreach (string bad in new[] { "", "{", "[]", "3", "{\"keys\":7}", "{\"keys\":{\"Jump\":\"Q\"}}", "{\"pad\":{\"Jump\":\"\"}}" }) { m.Read(bad); Sound(m); Assert.Equal("Space", m.Code("Jump", false)); }
    }
}
