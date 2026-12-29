using Saddlewild.Sim.Actors;
using Saddlewild.Sim.Core;
using Saddlewild.Sim.Mounts;
using Saddlewild.Sim.Quests;
namespace Saddlewild.Sim.Save;

/// <summary>Saves a character by itself: soon after anything that would hurt to lose, and at least every 20 seconds, so a crash costs little even on a long ride.</summary>
public sealed class Autosave(SaveStore store, CharacterSave character, WorldSave world)
{
    public const float Every = 20, Gap = 5;
    float _since; double _time = world.TimeOfDay; bool _due; double _played = character.PlayedSeconds; CharacterSave _last = character;
    public CharacterSave Last => _last;

    /// <summary>Call after each tick of the world.</summary>
    public void Step(SimWorld w, Hero h)
    {
        _time = w.Context.Now; _since += SimConst.Dt; _played += SimConst.Dt;
        if (!_due) for (int i = 0; i < w.Events.Count; i++) if (Matters(w.Events[i], h)) { _due = true; break; }
        if (_since >= Every || _due && _since >= Gap) Now(h);
    }
    internal static bool Matters(ISimEvent e, Hero h) => e switch
    {
        LevelledUp l => l.Hero == h.Id, QuestStarted q => q.Hero == h.Id, QuestAdvanced q => q.Hero == h.Id, QuestCompleted q => q.Hero == h.Id, PlaceFound p => p.Hero == h.Id,
        MountTamed t => t.Player == h.Id, HeroReturned r => r.Hero == h.Id,
        Items.LootGained g => g.Hero == h.Id && g.Rarity >= Items.Rarity.Rare, Items.TradeEnded { Made: true } t => t.Hero == h.Id, Items.WeaponChanged c => c.Hero == h.Id, Items.TreasureOpened o => o.Hero == h.Id, _ => false,
    };
    /// <summary>For pausing and leaving. Follow with SaveStore.Flush when leaving.</summary>
    public void Now(Hero h)
    {
        _since = 0; _due = false; _last = HeroSave.Capture(h, _last, world.Id, _played); store.Put(_last); store.Put(world with { TimeOfDay = _time, SavedAt = DateTime.UtcNow });
    }
}
