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
    public ProgressService(ProgressModel model, SaveService save, CharacterRepository characters, ItemRepository items, BagRulesRepository bags, GradeRepository grades, HeroLevelData levels)
    {
        _model = model;
        _save = save;
        _characters = characters;
        _items = items;
        _bags = bags;
        _grades = grades;
        _levels = levels;
    }

    public void Load() => Restore(_save.Load());
    private void Restore(SaveData stored)
    {
        var warnings = new List<string>();
        _model.Adopt(SaveRepairUtils.Restore(stored, _characters, _items, _bags.Rules, _grades.LastGrade, _levels.maxLevel, warnings));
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

    public SaveData SetBags(BagModel bags, IReadOnlyList<PartyMember> members)
    {
        var next = _model.Snapshot();
        for (int i = 0; i < members.Count; i++)
        {
            var hero = next.heroes.First(h => h.characterId == members[i].CharacterId);
            hero.items = bags.GetBag(i).Select(SavedItem.From).ToList();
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
