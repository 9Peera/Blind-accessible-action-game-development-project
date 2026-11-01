namespace SilentCity.Core;

public enum Tile : byte { Wall, Floor, Wood, Water, Glass, Metal, Door, LockedDoor }

/// <summary>
/// Tile map loaded from a text file. 1 character = 1 metre.
///  #  wall          .  tiled floor     =  wooden floor   ~  water
///  *  broken glass  +  metal grate     D  door           L  locked door (needs a keycard)
///  X  exit / extraction point (tiled floor)
///  P  player start  Z  enemy spawn
///  l  loot spot     O  mission objective   K  keycard      S  survivor
///  G  generator     B  boss                T  tape         U  blueprint
///  a  ammo box      h  medkit          b  battery     (fixed items, survival map)
/// Lines starting with ';' are comments. Spaces count as walls.
/// </summary>
public sealed class GameMap
{
    private readonly Tile[] _tiles;
    private readonly HashSet<int> _openDoors = new();

    public string Name { get; }
    public int Width { get; }
    public int Height { get; }
    public Vec2 PlayerStart { get; private set; }
    public List<Vec2> SpawnPoints { get; } = new();
    public List<Vec2> Exits { get; } = new();
    /// <summary>Marker letter → tile centres (l O K S G B T U a h b).</summary>
    public Dictionary<char, List<Vec2>> Markers { get; } = new();

    private const string MarkerLetters = "lOKSGBTUahbRCNWQMAVJYEF";

    private GameMap(int width, int height, string name)
    {
        Width = width;
        Height = height;
        Name = name;
        _tiles = new Tile[width * height];
    }

    public static GameMap Load(string path) =>
        Parse(File.ReadAllLines(path), Path.GetFileNameWithoutExtension(path));

    public static GameMap Parse(IReadOnlyList<string> rawLines, string name)
    {
        var lines = rawLines.Select(l => l.TrimEnd('\r'))
                            .Where(l => l.Length > 0 && !l.StartsWith(';'))
                            .ToList();
        if (lines.Count == 0) throw new InvalidDataException($"Map '{name}' is empty.");

        var map = new GameMap(lines.Max(l => l.Length), lines.Count, name);
        var hasStart = false;

        for (var y = 0; y < map.Height; y++)
        {
            var line = lines[y];
            for (var x = 0; x < map.Width; x++)
            {
                var c = x < line.Length ? line[x] : '#';
                var centre = new Vec2(x + 0.5f, y + 0.5f);
                map._tiles[y * map.Width + x] = c switch
                {
                    '#' or ' ' => Tile.Wall,
                    '=' => Tile.Wood,
                    '~' => Tile.Water,
                    '*' => Tile.Glass,
                    '+' => Tile.Metal,
                    'D' => Tile.Door,
                    'L' => Tile.LockedDoor,
                    _ => Tile.Floor,
                };
                switch (c)
                {
                    case 'P': map.PlayerStart = centre; hasStart = true; break;
                    case 'Z': map.SpawnPoints.Add(centre); break;
                    case 'X': map.Exits.Add(centre); break;
                }
                if (MarkerLetters.Contains(c))
                {
                    if (!map.Markers.TryGetValue(c, out var list)) map.Markers[c] = list = new List<Vec2>();
                    list.Add(centre);
                }
            }
        }

        if (!hasStart) throw new InvalidDataException($"Map '{name}' has no player start (P).");
        return map;
    }

    /// <summary>A copy with its own doors, so several levels can use the same map at once (server rooms).</summary>
    public GameMap Clone()
    {
        var copy = new GameMap(Width, Height, Name) { PlayerStart = PlayerStart };
        Array.Copy(_tiles, copy._tiles, _tiles.Length);
        copy.SpawnPoints.AddRange(SpawnPoints);
        copy.Exits.AddRange(Exits);
        foreach (var (k, v) in Markers) copy.Markers[k] = new List<Vec2>(v);
        return copy;
    }

    public List<Vec2> Marker(char c) => Markers.TryGetValue(c, out var list) ? list : new List<Vec2>();

    // ------------------------------------------------------------------ tiles and doors

    public Tile this[int x, int y] =>
        x < 0 || y < 0 || x >= Width || y >= Height ? Tile.Wall : _tiles[y * Width + x];

    public static bool IsDoorTile(Tile t) => t is Tile.Door or Tile.LockedDoor;

    public bool IsDoorOpen(int x, int y) => _openDoors.Contains(y * Width + x);

    public void OpenDoor(int x, int y) => _openDoors.Add(y * Width + x);

    public void ResetDoors() => _openDoors.Clear();

    /// <summary>Solid right now: walls and closed doors.</summary>
    public bool IsWall(int x, int y)
    {
        var t = this[x, y];
        return t == Tile.Wall || (IsDoorTile(t) && !IsDoorOpen(x, y));
    }

    public bool IsWallAt(Vec2 p) => IsWall((int)MathF.Floor(p.X), (int)MathF.Floor(p.Y));

    /// <summary>Material underfoot (open doors are wooden thresholds).</summary>
    public Tile TileAt(Vec2 p)
    {
        var t = this[(int)MathF.Floor(p.X), (int)MathF.Floor(p.Y)];
        return IsDoorTile(t) ? Tile.Wood : t;
    }

    public Tile RawTileAt(Vec2 p) => this[(int)MathF.Floor(p.X), (int)MathF.Floor(p.Y)];

    public int TileIndex(Vec2 p) => (int)MathF.Floor(p.Y) * Width + (int)MathF.Floor(p.X);

    /// <summary>True when a circle of radius r at p touches no wall (corner test).</summary>
    public bool CircleFree(Vec2 p, float r) =>
        !IsWallAt(new Vec2(p.X - r, p.Y - r)) && !IsWallAt(new Vec2(p.X + r, p.Y - r)) &&
        !IsWallAt(new Vec2(p.X - r, p.Y + r)) && !IsWallAt(new Vec2(p.X + r, p.Y + r));

    /// <summary>The closed door (if any) a circle at p would touch.</summary>
    public (int X, int Y)? ClosedDoorTouching(Vec2 p, float r)
    {
        foreach (var c in new[] { new Vec2(p.X - r, p.Y - r), new Vec2(p.X + r, p.Y - r), new Vec2(p.X - r, p.Y + r), new Vec2(p.X + r, p.Y + r) })
        {
            int x = (int)MathF.Floor(c.X), y = (int)MathF.Floor(c.Y);
            if (IsDoorTile(this[x, y]) && !IsDoorOpen(x, y)) return (x, y);
        }
        return null;
    }

    /// <summary>Moves with wall sliding (X then Y). blocked = some of the motion was stopped.</summary>
    public Vec2 MoveWithCollision(Vec2 from, Vec2 delta, float radius, out bool blocked)
    {
        blocked = false;
        var p = from;
        if (delta.X != 0)
        {
            var nx = new Vec2(p.X + delta.X, p.Y);
            if (CircleFree(nx, radius)) p = nx; else blocked = true;
        }
        if (delta.Y != 0)
        {
            var ny = new Vec2(p.X, p.Y + delta.Y);
            if (CircleFree(ny, radius)) p = ny; else blocked = true;
        }
        return p;
    }

    /// <summary>Grid DDA ray cast. Distance to the first solid tile (or max) and that tile.</summary>
    public float Raycast(Vec2 origin, float headingDegrees, float max) => Raycast(origin, headingDegrees, max, out _, out _);

    public float Raycast(Vec2 origin, float headingDegrees, float max, out int hitX, out int hitY)
    {
        var dir = Vec2.FromHeading(headingDegrees);
        var mx = (int)MathF.Floor(origin.X);
        var my = (int)MathF.Floor(origin.Y);
        hitX = mx;
        hitY = my;
        if (IsWall(mx, my)) return 0f;

        float deltaX = dir.X == 0 ? float.PositiveInfinity : MathF.Abs(1f / dir.X);
        float deltaY = dir.Y == 0 ? float.PositiveInfinity : MathF.Abs(1f / dir.Y);
        int stepX, stepY;
        float sideX, sideY;

        if (dir.X == 0) { stepX = 0; sideX = float.PositiveInfinity; }
        else if (dir.X < 0) { stepX = -1; sideX = (origin.X - mx) * deltaX; }
        else { stepX = 1; sideX = (mx + 1 - origin.X) * deltaX; }

        if (dir.Y == 0) { stepY = 0; sideY = float.PositiveInfinity; }
        else if (dir.Y < 0) { stepY = -1; sideY = (origin.Y - my) * deltaY; }
        else { stepY = 1; sideY = (my + 1 - origin.Y) * deltaY; }

        while (true)
        {
            float dist;
            if (sideX < sideY) { dist = sideX; sideX += deltaX; mx += stepX; }
            else { dist = sideY; sideY += deltaY; my += stepY; }
            if (dist > max) return max;
            if (IsWall(mx, my)) { hitX = mx; hitY = my; return dist; }
        }
    }

    public bool HasLineOfSight(Vec2 a, Vec2 b)
    {
        var d = Vec2.Distance(a, b);
        if (d < 1e-3f) return true;
        return Raycast(a, Angles.Bearing(a, b), d) >= d - 0.05f;
    }

    /// <summary>Line of sight wide enough for a body of the given radius to walk straight.</summary>
    public bool PathClear(Vec2 a, Vec2 b, float radius)
    {
        var dir = (b - a).Normalized();
        var side = new Vec2(-dir.Y, dir.X) * radius;
        return HasLineOfSight(a + side, b + side) && HasLineOfSight(a - side, b - side);
    }

    // ------------------------------------------------------------------ path finding

    private static readonly (int dx, int dy)[] Neighbours =
        { (1, 0), (-1, 0), (0, 1), (0, -1), (1, 1), (1, -1), (-1, 1), (-1, -1) };

    /// <summary>Walls and locked doors block a path; ordinary doors can be pushed open.</summary>
    private bool BlocksPath(int x, int y)
    {
        var t = this[x, y];
        return t == Tile.Wall || (t == Tile.LockedDoor && !IsDoorOpen(x, y));
    }

    private bool CanStep(int x, int y, int dx, int dy)
    {
        if (BlocksPath(x + dx, y + dy)) return false;
        if (dx != 0 && dy != 0)
        {
            // No diagonal corner cutting, and doors are only entered straight on.
            if (BlocksPath(x + dx, y) || BlocksPath(x, y + dy)) return false;
            if (IsDoorTile(this[x + dx, y + dy]) || IsDoorTile(this[x, y]) ||
                IsDoorTile(this[x + dx, y]) || IsDoorTile(this[x, y + dy])) return false;
        }
        return true;
    }

    /// <summary>Breadth-first step counts to the target tile (-1 = unreachable).</summary>
    public int[] DistanceField(int targetX, int targetY)
    {
        var field = new int[Width * Height];
        Array.Fill(field, -1);
        if (BlocksPath(targetX, targetY)) return field;

        var queue = new Queue<(int x, int y)>();
        field[targetY * Width + targetX] = 0;
        queue.Enqueue((targetX, targetY));
        while (queue.Count > 0)
        {
            var (x, y) = queue.Dequeue();
            var next = field[y * Width + x] + 1;
            foreach (var (dx, dy) in Neighbours)
            {
                if (!CanStep(x, y, dx, dy)) continue;
                var i = (y + dy) * Width + (x + dx);
                if (field[i] != -1) continue;
                field[i] = next;
                queue.Enqueue((x + dx, y + dy));
            }
        }
        return field;
    }

    /// <summary>Centre of the neighbouring tile that is one step closer along the field.</summary>
    public bool TryStepAlongField(int[] field, Vec2 from, out Vec2 next)
    {
        next = from;
        var x = (int)MathF.Floor(from.X);
        var y = (int)MathF.Floor(from.Y);
        if (x < 0 || y < 0 || x >= Width || y >= Height) return false;
        var best = field[y * Width + x];
        if (best <= 0) return false;

        var found = false;
        foreach (var (dx, dy) in Neighbours)
        {
            if (!CanStep(x, y, dx, dy)) continue;
            var v = field[(y + dy) * Width + (x + dx)];
            if (v < 0 || v >= best) continue;
            best = v;
            next = new Vec2(x + dx + 0.5f, y + dy + 0.5f);
            found = true;
        }
        return found;
    }

    /// <summary>Tiles reachable from p when the given door tiles count as open (for map checks).</summary>
    public bool[] Reachable(Vec2 from, bool lockedDoorsOpen)
    {
        var seen = new bool[Width * Height];
        var queue = new Queue<(int x, int y)>();
        int sx = (int)from.X, sy = (int)from.Y;
        seen[sy * Width + sx] = true;
        queue.Enqueue((sx, sy));
        while (queue.Count > 0)
        {
            var (x, y) = queue.Dequeue();
            foreach (var (dx, dy) in new[] { (1, 0), (-1, 0), (0, 1), (0, -1) })
            {
                int nx = x + dx, ny = y + dy;
                var t = this[nx, ny];
                if (t == Tile.Wall || (t == Tile.LockedDoor && !lockedDoorsOpen)) continue;
                var i = ny * Width + nx;
                if (seen[i]) continue;
                seen[i] = true;
                queue.Enqueue((nx, ny));
            }
        }
        return seen;
    }
}
