namespace GloomAndGlitter2.Items;

/// <summary>Owned item counts plus the six equipment slots.</summary>
public sealed class Inventory
{
    private readonly Dictionary<string, int> _counts = new();
    private readonly Dictionary<EquipSlot, string?> _equipped = new();

    public Inventory()
    {
        foreach (var s in Enum.GetValues<EquipSlot>()) _equipped[s] = null;
    }

    public IReadOnlyDictionary<string, int> Counts => _counts;
    public IReadOnlyDictionary<EquipSlot, string?> Equipped => _equipped;

    public int Count(string id) => _counts.GetValueOrDefault(id);

    public bool Has(string id) => Count(id) > 0;

    public void Add(string id, int n = 1)
    {
        if (!ItemDatabase.TryGet(id, out _)) throw new ArgumentException($"Unknown item '{id}'", nameof(id));
        _counts[id] = Count(id) + n;
    }

    /// <summary>Removes items; unequips if the last copy of an equipped item is removed.</summary>
    public bool Remove(string id, int n = 1)
    {
        if (Count(id) < n) return false;
        _counts[id] -= n;
        if (_counts[id] == 0)
        {
            _counts.Remove(id);
            foreach (var s in _equipped.Where(kv => kv.Value == id).Select(kv => kv.Key).ToList()) _equipped[s] = null;
        }
        return true;
    }

    public static EquipSlot[] SlotsFor(ItemCategory c) => c switch
    {
        ItemCategory.Weapon => [EquipSlot.Weapon],
        ItemCategory.Head => [EquipSlot.Head],
        ItemCategory.Body => [EquipSlot.Body],
        ItemCategory.Feet => [EquipSlot.Feet],
        ItemCategory.Accessory => [EquipSlot.Accessory1, EquipSlot.Accessory2],
        _ => [],
    };

    public bool IsEquipped(string id) => _equipped.Values.Contains(id);

    /// <summary>
    /// Equips an owned item into its slot. Accessories fill the first empty accessory slot,
    /// otherwise replace slot 1. The same accessory cannot occupy both slots unless two are owned.
    /// </summary>
    public bool Equip(string id)
    {
        if (!Has(id)) return false;
        var def = ItemDatabase.Get(id);
        var slots = SlotsFor(def.Category);
        if (slots.Length == 0) return false;
        if (slots.Length == 1) { _equipped[slots[0]] = id; return true; }
        int already = _equipped.Values.Count(v => v == id);
        if (already >= Count(id)) return false;
        var target = slots.FirstOrDefault(s => _equipped[s] == null, slots[0]);
        _equipped[target] = id;
        return true;
    }

    public void Unequip(EquipSlot slot) => _equipped[slot] = null;

    public void SetEquipped(EquipSlot slot, string? id) => _equipped[slot] = id;

    public ItemDef? GetEquipped(EquipSlot slot) =>
        _equipped[slot] is { } id && ItemDatabase.TryGet(id, out var d) ? d : null;

    /// <summary>Sum of the stats of all equipped items.</summary>
    public Stats EquipmentStats()
    {
        var total = new Stats();
        foreach (var id in _equipped.Values)
            if (id != null && ItemDatabase.TryGet(id, out var d)) total += d.Stats;
        return total;
    }

    /// <summary>Stats if <paramref name="id"/> were equipped instead of what is in its slot.</summary>
    public Stats PreviewStats(string id)
    {
        var def = ItemDatabase.Get(id);
        var slots = SlotsFor(def.Category);
        if (slots.Length == 0 || IsEquipped(id)) return EquipmentStats();
        var slot = slots.FirstOrDefault(s => _equipped[s] == null, slots[0]);
        var current = GetEquipped(slot)?.Stats ?? new Stats();
        return EquipmentStats() - current + def.Stats;
    }

    public IEnumerable<ItemDef> ItemsIn(ItemCategory c) =>
        _counts.Keys.Select(ItemDatabase.Get).Where(d => d.Category == c).OrderBy(d => d.Price).ThenBy(d => d.Name);
}
