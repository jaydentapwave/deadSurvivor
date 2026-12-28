using System;
using System.Collections.Generic;
using System.Linq;

public sealed partial class ProgressService
{
    private readonly ProgressModel _model;
    private readonly SaveService _save;
    private readonly CharacterRepository _characters;
    private readonly ItemRepository _items;
    private readonly BagRulesRepository _bags;
    private readonly GradeRepository _grades;
    private readonly HeroLevelData _levels;
    private readonly RunRulesData _rules;
    public IReadOnlyList<string> LastSquadIds => _model.LastSquadIds;

    public ProgressService(ProgressModel model, SaveService save, CharacterRepository characters, ItemRepository items, BagRulesRepository bags, GradeRepository grades, HeroLevelData levels, RunRulesData rules)
    {
        _model = model;
        _save = save;
        _characters = characters;
        _items = items;
        _bags = bags;
        _grades = grades;
        _levels = levels;
        _rules = rules;
    }

    internal SaveData SetLabSnapshot() => _model.Snapshot();
    internal HeroSaveData SetLabHero(string id) => _model.Hero(id);
    internal bool CanSave => _save.CanSave;
    public LabCatalog Lab { get; private set; }

    private LabCatalog _bagCatalog;
    public string BagText(string key) => (Lab ?? (_bagCatalog ??= new LabCatalog(new ResourceService()))).Text(key);

    private ItemRepository _previewItems;

    internal ItemRepository ExpeditionItems => _items.UsesAutoWeapons ? _items :
        (_previewItems ??= new ItemRepository(new ResourceService(), true));

    internal bool HasFreeAttacker(SaveData data)
    {
        var items = ExpeditionItems;
        return data.heroes.Any(h => h.items.Any(w => items.Attacks(w.itemId)));
    }

    public SaveData LabSnapshot(SaveData stored, LabCatalog catalog)
    {
        var warnings = new List<string>();
        var next = SaveRepairUtils.Restore(stored, _characters, ExpeditionItems, _bags.Rules, _grades.LastGrade,
            int.MaxValue, warnings, _rules, catalog);
        foreach (string warning in warnings) GameLogger.LogWarning(warning);
        if (stored == null)
        {
            next.choice.personalExpApplied = true;
            next.soulStones = catalog.Rules.startSoulStones;
            foreach (var hero in next.heroes)
                hero.exp = catalog.Rules.startExp.First(entry => entry.characterId == hero.characterId).exp;
        }
        return next;
    }

    public SaveResult WriteLabProfile(SaveService file, LabCatalog catalog, string action)
    {
        var stored = file.Load();
        if (!file.CanSave) return SaveResult.SaveFailed;
        var data = LabSnapshot(action == "reset" ? null : stored, catalog);
        if (action == "depart" && !data.choice.NeedsRecovery && !HasFreeAttacker(data)) return SaveResult.SaveFailed;
        if (data.passiveSeed == 0)
        {
            do data.passiveSeed = UnityEngine.Random.Range(1, int.MaxValue);
            while (data.passiveSeed == stored?.passiveSeed);
        }
        if (action == "clearBag")
        {
            var fresh = LabSnapshot(null, catalog);
            foreach (var hero in data.heroes)
            {
                hero.items = fresh.heroes.First(h => h.characterId == hero.characterId).items;
                hero.bagOverflow.Clear();
            }
            data.waitingWeapons.Clear();
            data.nextUid = Math.Max(data.nextUid, fresh.nextUid);
        }
        return file.TrySave(data, out _);
    }

    public void Load() => Restore(_save.Load());
    private void Restore(SaveData stored)
    {
        if (LabProfile.Active != LabMode.Main)
        {
            Lab ??= new LabCatalog(new ResourceService());
            _model.Adopt(LabSnapshot(stored, Lab));
            return;
        }
        var warnings = new List<string>();
        _model.Adopt(SaveRepairUtils.Restore(stored, _characters, _items, _bags.Rules, _grades.LastGrade, _levels.maxLevel, warnings, _rules));
        foreach (var warning in warnings)
        {
            GameLogger.LogWarning("[ProgressService] " + warning);
        }
    }

    public SaveResult Commit(SaveData next)
    {
        var result = _save.TrySave(next, out var recovered);
        if (result == SaveResult.Saved)
        {
            _model.Adopt(next);
        }
        else if (result == SaveResult.ReloadedExisting)
        {
            Restore(recovered);
        }

        return result;
    }

    public SaveData SetBags(BagModel bags, IReadOnlyList<PartyMember> members) =>
        SnapshotBags(bags, members.Select(member => member.CharacterId));

    public SaveData SetSquad(BagModel bags, IReadOnlyList<string> order, IReadOnlyList<string> selected)
    {
        var next = SnapshotBags(bags, order);
        next.lastSquadIdList = selected.ToList();
        return next;
    }

    private SaveData SnapshotBags(BagModel bags, IEnumerable<string> owners)
    {
        var next = _model.Snapshot();
        int index = 0;
        foreach (string id in owners)
        {
            var hero = next.heroes.First(h => h.characterId == id);
            hero.items = bags.GetBag(index++).Select(SavedItem.From).ToList();
        }
        next.nextUid = bags.NextUid;
        return next;
    }

    public SaveResult ReplaceClearedStages(IReadOnlyList<string> ids)
    {
        var next = _model.Snapshot();
        next.clearedStageIdList = ids.Where(id => !string.IsNullOrEmpty(id)).Distinct().ToList();
        return Commit(next);
    }

    public bool IsCleared(string id) => _model.ClearedStageIdList.Contains(id);

    public SaveData SettleRun(BagModel bags, IReadOnlyList<PartyMember> members, bool win, int kills, int runStones, int stageExp, out int soulGain, out int expGain, List<string> leveledHeroes,
        string mapStageId, int experiencePercent)
    {
        var next = SetBags(bags, members);
        soulGain = win ? runStones : runStones / 2;
        var runExp = (kills * _levels.expPerKill + (win ? stageExp : 0)) * experiencePercent / 100;
        expGain = win ? runExp : runExp / 2;
        if (win && !next.clearedStageIdList.Contains(mapStageId))
        {
            next.clearedStageIdList.Add(mapStageId);
        }
        next.soulStones += soulGain;
        foreach (var member in members)
        {
            var hero = next.heroes.First(h => h.characterId == member.CharacterId);
            int previous = hero.level;
            HeroLevelMath.AddExperience(hero, expGain, _levels);
            if (previous != hero.level)
            {
                leveledHeroes.Add(hero.characterId);
            }
        }

        return next;
    }
}
