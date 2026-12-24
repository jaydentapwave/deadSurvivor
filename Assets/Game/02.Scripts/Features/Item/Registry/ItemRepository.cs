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
            var texts = _catalog = new LabCatalog(resourceService);
            _passives = texts.PassivesByOrder.ToDictionary(p => p.id);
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
            if (texts.Free)
            {
                var tags = new HashSet<string> { "melee", "physical", "projectile", "ranged", "magic", "heal" };
                foreach (var weapon in ItemDataList.Where(w => w.Mode != ItemMode.Passive))
                    if (!_basicRows.TryGetValue(weapon.Id, out var row) || row.tags == null || row.tags.Length == 0 ||
                        row.tags.Any(tag => !tags.Contains(tag)))
                        throw new System.InvalidOperationException($"무기 태그 확인 필요 · {weapon.Id}");
                foreach (var passive in texts.PassivesByOrder)
                    if (passive.tags == null || passive.tags.Any(tag => !tags.Contains(tag)) ||
                        passive.values.Length != texts.Rules.maxRank)
                        throw new System.InvalidOperationException($"패시브 데이터 확인 필요 · {passive.id}");
            }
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
        public string[] tags;
        public float power, interval, range;
    }

    private readonly Dictionary<string, WeaponRow> _basicRows;
    private readonly LabCatalog _catalog;
    private readonly Dictionary<string, LabPassive> _passives;
    internal LabPassive Passive(string id) => _passives[id];
    internal float PassiveValue(HeroSaveData hero, string id)
    {
        var rank = hero.passives.Find(p => p.id == id);
        return rank == null ? 0 : _passives[id].values[rank.rank - 1];
    }

    internal float FreePower(HeroSaveData hero, BasicAttackData basic, string itemId, float gradeMultiplier,
        float attackBonus, float attackScale, IEnumerable<string> equipped, float blessing = 0)
    {
        float bonus = 0;
        foreach (var rank in hero.passives)
        {
            var skill = _passives[rank.id];
            if (!ClasslessChoices.Matches(this, skill, itemId)) continue;
            float amount = skill.values[rank.rank - 1] * .01f;
            switch (rank.id)
            {
                case "freeStrike": case "freePrecision": case "freeMagic": case "freeHealing":
                    bonus += amount;
                    break;
                case "freeMastery":
                    bonus += amount * System.Math.Min(4, equipped.Where(id => Get(id).Mode != ItemMode.Passive).Distinct().Count());
                    break;
            }
        }
        float power = basic.Power * gradeMultiplier;
        return basic.Mode == "heal" ? power * (1 + bonus) : power * attackScale * (1 + attackBonus + bonus + blessing);
    }

    public bool Tagged(string id, string tag) => _basicRows != null && _basicRows.TryGetValue(id, out var row) && System.Array.IndexOf(row.tags, tag) >= 0;
    public bool Attacks(string id) => Tagged(id, "melee") || Tagged(id, "ranged");
    public float RangeMeters(string id) => _basicRows[id].range;
    internal (int slot, int cell) Anchor(IReadOnlyList<BagItem> bag)
    {
        int slot = -1, first = int.MaxValue;
        var cells = new List<UnityEngine.Vector2Int>();
        for (int i = 0; i < bag.Count; i++)
        {
            if (Get(bag[i].ItemId).Mode == ItemMode.Passive) continue;
            BagRules.GetItemCells(bag[i], this, cells);
            int cell = cells.Min(p => 4 * p.y + p.x);
            if (cell >= first) continue;
            first = cell;
            slot = i;
        }
        return (slot, first);
    }
    internal string AnchorText(IReadOnlyList<BagItem> bag)
    {
        int index = Anchor(bag).slot;
        return index < 0 ? _catalog.Text("free.unarmed") : AnchorText(bag[index].ItemId);
    }

    internal string AnchorText(string id) => _catalog.Text("free.anchor", RangeMeters(id));

    public bool UsesAutoWeapons => _basicRows != null;
    private float WeaponGradeStep { get; }
    public float WeaponMultiplier(int grade) => UnityEngine.Mathf.Pow(1f + WeaponGradeStep, grade);
    public int WeaponOrder(ItemData item) => _basicRows[item.Id].order;

    public BasicAttackData BasicAttack(CharacterData character, ItemData weapon)
    {
        if (_basicRows == null || weapon == null || character.BasicAttack == null) return character.BasicAttack;
        var row = _basicRows[weapon.Id];
        var basic = character.BasicAttack;
        if (LabProfile.Free)
            return basic.WithWeapon(row.power, row.interval, row.range, row.effect,
                Tagged(weapon.Id, "heal") ? "heal" : Tagged(weapon.Id, "melee") ? "melee" : "projectile", Tagged(weapon.Id, "melee"));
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
