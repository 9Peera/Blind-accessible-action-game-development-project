using System.Text.Json.Serialization;

namespace SilentCity.Core;

/// <summary>Item id → count. Counts never go below zero; empty entries are removed.</summary>
public sealed class Inventory
{
    [JsonInclude]
    public Dictionary<string, int> Items { get; private set; } = new();

    public int Count(string id) => Items.TryGetValue(id, out var n) ? n : 0;

    public void Add(string id, int amount)
    {
        if (amount <= 0) return;
        Items[id] = Count(id) + amount;
    }

    /// <summary>Removes up to amount; returns how many were actually removed.</summary>
    public int Remove(string id, int amount)
    {
        var have = Count(id);
        var take = Math.Min(have, Math.Max(0, amount));
        if (take == 0) return 0;
        if (have - take == 0) Items.Remove(id);
        else Items[id] = have - take;
        return take;
    }

    public bool Has(string id, int amount = 1) => Count(id) >= amount;

    public float Weight(GameData data) =>
        Items.Sum(kv => data.Items.TryGetValue(kv.Key, out var def) ? def.Weight * kv.Value : 0);

    public void AddAll(Inventory other)
    {
        foreach (var (id, n) in other.Items) Add(id, n);
    }

    public Inventory Clone()
    {
        var c = new Inventory();
        c.AddAll(this);
        return c;
    }

    public bool IsEmpty => Items.Count == 0;
}
