using System.Collections.Generic;
using System.Linq;
using VContainer;

public class ItemRepository
{
    private const string Folder = "Data/Item";

    private readonly Dictionary<string, ItemData> _itemDict;

    public IEnumerable<ItemData> ItemDataList => _itemDict.Values;

    [Inject]
    public ItemRepository(ResourceService resourceService) : this(resourceService, LabProfile.Active != LabMode.Main) { }

    internal ItemRepository(ResourceService resourceService, bool lab) : this(resourceService.LoadAllJson<ItemData>(Folder))
    {
        if (lab)
        {
            var texts = new LabCatalog(resourceService);
            foreach (var weapon in resourceService.LoadAllJson<ItemData>("Data/Lab/Item"))
            {
                weapon.Localize(texts.Text(weapon.Id + ".name"), texts.Text(weapon.Id + ".skill"));
                _itemDict.Add(weapon.Id, weapon);
            }
            var table = resourceService.LoadJson<WeaponTable>("Data/Lab/weapon_basics");
            _basicRows = table.rows.ToDictionary(row => row.itemId);
        }
        foreach (var item in ItemDataList)
            if (string.IsNullOrEmpty(item.Role)) GameLogger.LogError($"[ItemRepository] {item.Id}: role missing");
    }

    // 시험이 만든 아이템 목록으로 만든다
    public ItemRepository(IEnumerable<ItemData> itemDataList)
    {
        _itemDict = itemDataList.ToDictionary(data => data.Id);
    }

    [System.Serializable]
    private class WeaponTable { public WeaponRow[] rows; }

    [System.Serializable]
    private class WeaponRow
    {
        public string itemId, effect;
        public float power, interval, range;
    }

    private readonly Dictionary<string, WeaponRow> _basicRows;

    public BasicAttackData BasicAttack(CharacterData character, ItemData weapon)
    {
        if (_basicRows == null || weapon == null) return character.BasicAttack;
        var row = _basicRows[weapon.Id];
        return character.BasicAttack.WithWeapon(row.power, row.interval, row.range, row.effect);
    }

    public ItemData Get(string id)
    {
        if (!_itemDict.TryGetValue(id, out var data))
        {
            GameLogger.LogError($"[ItemRepository] No item {id}");
        }

        return data;
    }
}
