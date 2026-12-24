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
            WeaponGradeStep = texts.Rules.weaponGradeStep;
            Get("hat").SetLabAttackBonus(.15f);
            Get("spellbook").SetLabAttackBonus(.15f);
            var table = resourceService.LoadJson<WeaponTable>("Data/Lab/weapon_basics");
            _basicRows = table.rows.ToDictionary(row => row.itemId);
            for (int i = 0; i < table.rows.Length; i++)
            {
                table.rows[i].order = i;
            }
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
        public int order;
        public string itemId, effect;
        public float power, interval, range;
    }

    private readonly Dictionary<string, WeaponRow> _basicRows;

    public bool UsesAutoWeapons => _basicRows != null;
    private float WeaponGradeStep { get; }
    public float WeaponMultiplier(int grade) => UnityEngine.Mathf.Pow(1f + WeaponGradeStep, grade);
    public int WeaponOrder(ItemData item) => _basicRows[item.Id].order;

    public BasicAttackData BasicAttack(CharacterData character, ItemData weapon)
    {
        if (_basicRows == null || weapon == null || character.BasicAttack == null) return character.BasicAttack;
        var row = _basicRows[weapon.Id];
        var basic = character.BasicAttack;
        var source = _itemDict[row.effect];
        // 연쇄 그림에는 날아가는 탄이 없고 근접 강타 그림에는 치유가 없다.
        bool compatible = basic.Mode switch
        {
            "projectile" => source.Mode == ItemMode.Projectile || source.Mode == ItemMode.Explosion,
            "heal" => source.IsHealMode,
            _ => source.Mode == ItemMode.Melee || source.Mode == ItemMode.Sweep
        };
        return basic.WithWeapon(row.power, row.interval, row.range, compatible ? row.effect : basic.Effect);
    }

    public string SkillEffect(ItemData item) => _basicRows == null ? item.Id : _basicRows[item.Id].effect;

    public ItemData Get(string id)
    {
        if (!_itemDict.TryGetValue(id, out var data))
        {
            GameLogger.LogError($"[ItemRepository] No item {id}");
        }

        return data;
    }
}
