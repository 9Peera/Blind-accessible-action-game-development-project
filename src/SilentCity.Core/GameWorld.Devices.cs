namespace SilentCity.Core;

/// <summary>
/// Things players put down. The lure speaker beeps for a while and draws enemies to it.
/// The sound bomb ticks for four seconds, then goes off: it hurts and stuns everything close by
/// (stand clear: it hurts players too, a little) and every enemy around hears it.
/// </summary>
public sealed partial class GameWorld
{
    public const float LureSeconds = 12f;
    public const float BombFuse = 4f;
    public const float BombRadius = 4f;
    public const float BombDamage = 140f;

    public List<Device> Devices { get; } = new();

    private bool PlaceDevice(Player p, string itemId)
    {
        var kind = itemId == "lure" ? "lure" : "bomb";
        // A step ahead if there is room, otherwise at your feet.
        var ahead = p.Pos + Vec2.FromHeading(p.Heading) * 1.2f;
        var pos = Map.CircleFree(ahead, 0.2f) && Map.HasLineOfSight(p.Pos, ahead) ? ahead : p.Pos;
        p.Bag.Remove(itemId, 1);
        var d = new Device
        {
            Id = _nextId++,
            Kind = kind,
            Pos = pos,
            Owner = p.Id,
            Timer = kind == "lure" ? LureSeconds : BombFuse,
        };
        Devices.Add(d);
        Emit(Ev.DevicePlaced, pos, text: kind, from: p);
        Say(p, kind == "lure" ? "lure.placed" : "bomb.placed", true, (int)d.Timer);
        return true;
    }

    private void UpdateDevices(float dt)
    {
        for (var i = Devices.Count - 1; i >= 0; i--)
        {
            var d = Devices[i];
            d.Timer -= dt;
            d.NextBeep -= dt;
            if (UpdateChapter3Device(d, dt) || UpdateChapter4Device(d, dt) || UpdateChapter5Device(d, dt))
            {
                if (d.Timer <= 0) Devices.RemoveAt(i);
                if (Phase is WorldPhase.Victory or WorldPhase.Dead) return;
                continue;
            }
            if (d.Kind == "lure")
            {
                if (d.NextBeep <= 0)
                {
                    d.NextBeep = 0.8f;
                    Emit(Ev.DeviceBeep, d.Pos);
                    // Loud enough to be worth investigating, like a player making noise.
                    MakeNoise(d.Pos, 16, fromPlayer: true);
                }
                if (d.Timer <= 0) Devices.RemoveAt(i);
                continue;
            }

            // The bomb ticks once a second, faster at the end.
            if (d.NextBeep <= 0)
            {
                d.NextBeep = d.Timer > 1.5f ? 1f : 0.3f;
                Emit(Ev.DeviceTick, d.Pos, MathF.Ceiling(d.Timer));
            }
            if (d.Timer > 0) continue;
            Devices.RemoveAt(i);
            Explode(d);
            if (Phase is WorldPhase.Victory or WorldPhase.Dead) return;
        }
    }

    private void Explode(Device d)
    {
        Emit(Ev.Explosion, d.Pos);
        var owner = PlayerById(d.Owner) ?? Players.FirstOrDefault();
        foreach (var e in Enemies.Where(e => !e.Hidden).ToList())
        {
            var dist = Vec2.Distance(e.Pos, d.Pos);
            if (dist > BombRadius || !Map.HasLineOfSight(e.Pos, d.Pos)) continue;
            var damage = BombDamage * (1f - 0.6f * dist / BombRadius);
            if (owner != null) DamageEnemy(e, damage, false, owner);
            if (Enemies.Contains(e) && !e.IsBoss)
            {
                e.StunTimer = 2f;
                e.Windup = 0;
            }
        }
        // Anyone standing on it gets hurt too (outside the arena too: it is a bomb).
        foreach (var p in Players.Where(p => p.Active && Vec2.Distance(p.Pos, d.Pos) <= 2.5f && Map.HasLineOfSight(p.Pos, d.Pos)).ToList())
        {
            HurtPlayer(p, 20, null);
            if (Phase is WorldPhase.Victory or WorldPhase.Dead) return;
        }
        MakeNoise(d.Pos, 25, fromPlayer: true);
    }
}
