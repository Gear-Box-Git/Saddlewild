using System.Numerics;
using Saddlewild.Sim.Content;
using Saddlewild.Sim.Core;
using Saddlewild.Sim.World;
namespace Saddlewild.Sim.Actors;

/// <summary>A hero has gone through a passage and now stands at its other end.</summary>
public sealed record PassageTaken(uint Tick, EntityId Hero, ContentId Spot) : ISimEvent;

/// <summary>Ways that are too long, dark or high to be walked cube by cube: a sewer pipe, a winch. The use button at one end leads to the other, with the mount.</summary>
public sealed class PassageSystem(IContentDb content) : ISimSystem
{
    public const float Reach = 2.6f;
    readonly IReadOnlyList<SpotDef> _ends = [.. content.All<SpotDef>().Where(s => s is { Kind: SpotKind.Passage, To: not null })];

    /// <summary>The passage this hero could take now, for the prompt and for the button.</summary>
    public SpotDef? Near(SimContext ctx, Hero h)
    {
        if (!h.Alive || h.Seat == 1 || h.Talk.Going || !(h.Riding?.Grounded ?? h.Grounded)) return null;
        foreach (var s in _ends) if (Vector2.Distance(s.Centre, new(h.Feet.X, h.Feet.Z)) < Reach && MathF.Abs(h.Feet.Y - StandOf(ctx, s).Y) < 3) return s;
        return null;
    }
    static Vector3 StandOf(SimContext ctx, SpotDef s) => new(s.Centre.X, ((ctx.World as VoxelWorld)?.GroundAt(s.Centre.X, s.Centre.Y) ?? 0) + 0.01f, s.Centre.Y);

    public void Step(SimContext ctx)
    {
        for (int i = 0; i < ctx.Actors.Count; i++)
        {
            if (ctx.Actors[i] is not Hero { Interact: true } h || Near(ctx, h) is not { } s) continue;
            h.Interact = false; var to = ctx.Content.Get<SpotDef>(s.To!.Value); var at = StandOf(ctx, to); float yaw = to.Yaw * MathF.PI / 180;
            h.Riding?.Place(at, yaw); h.Place(at, yaw); if (h.Riding?.Passenger is { } friend) { friend.Place(at, yaw); friend.LastSafe = at; } h.AimYaw = yaw; h.LastSafe = at; h.SafeLeft = MathF.Max(h.SafeLeft, 1.5f); if (h.Riding is { } ridden) ridden.Speed = 0;
            else if (h.Companion is { State: Mounts.MountState.Following or Mounts.MountState.Waiting } m) MountSystem.BringClose(ctx, m, h, 3);
            ctx.Events.Add(new PassageTaken(ctx.Tick, h.Id, s.Id));
        }
    }
}
