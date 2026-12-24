using System;
using System.Collections.Generic;
using System.Linq;

public partial class RunService
{
    private enum LabNext { Depart, MapShop, Boss, Defeat }
    internal LabCatalog Lab => _progress.Lab;

    internal void ToggleWeaponDisplay()
    {
        if (LabProfile.Active != LabMode.Main && _runModel.Phase.CurrentValue == RunPhase.Battle)
        {
            _runModel.FloatingWeapons = !_runModel.FloatingWeapons;
        }
    }

    internal ISceneReloader LabReloader;
    private LabNext _labNext;
    private string _freeRunId;
    private bool _firstFreeChoiceTaken;
    private bool _savingDisplay, _savingDeparture;
    internal string LabFailureReason { get; private set; }
    internal bool CanFreeDepart => !LabProfile.Free || _bagService.HasAttack(_bags);
    internal string MapPreview(Func<string,string> name)
    {
        if (!LabProfile.Free) return "";
        if (!CanFreeDepart) return Lab.Text("free.noAttack");
        var save = _progress.SetLabSnapshot();
        var queued = save.choice.grants.FirstOrDefault();
        if (queued != null) return Lab.Text("free.next", name(queued.heroId), queued.level);
        var upcoming = from id in Lab.Rules.heroOrder
                       let hero = save.heroes.First(h => h.characterId == id)
                       where Lab.HasLearnablePassive(hero)
                       let growth = Lab.Rules.GrowthFor(id)
                       let level = growth.NextSkillLevel(hero.level)
                       let remaining = (level - hero.level) * Lab.Rules.expPerLevel - hero.exp
                           - (save.choice.personalExpApplied ? 0 : growth.exp)
                       orderby Math.Max(1L, (remaining + Lab.Rules.zoneExp - 1) / Lab.Rules.zoneExp)
                       select Lab.Text("free.next", name(id), level);
        return upcoming.FirstOrDefault() ?? "";
    }
    internal int LearningLevel { get; private set; }
    internal string CardContext(LabPassive skill)
    {
        var saved = _progress.SetLabSnapshot();
        var pending = saved.choice.pending;
        string offer = pending.offerIds[Array.IndexOf(pending.candidateIds, skill.id)];
        int equipped = ClasslessChoices.Count(_bagService.Items, skill, ChoosingHero);
        string count = skill.slot == "self" ? Lab.Text("free.self") : Lab.Text("free.applies", equipped);
        if (skill.slot != "self" && equipped == 0) count += " · " + Lab.Text("free.need");
        return string.IsNullOrEmpty(offer) ? count : count + " · " + Lab.Text("free.offer", _bagService.Items.Get(offer).Name, _rules.buyPrices[0], saved.soulStones);
    }
    private readonly HashSet<string> _clearedLabZones = new();
    private int _settledStones, _departSeed;
    private float _departScale;
    private SaveData _pendingLab;
    private bool _labStarting;
    private string _pendingSkillId;
    private readonly Dictionary<(string hero, string id), int> _chosenSkillNames = new();
    internal string ChosenSkillNames => _chosenSkillNames.Count == 0 ? Lab.Text("noneChosen") : string.Join(" · ", _chosenSkillNames.Select(skill => Lab.Text("recordRank", Lab.Text(skill.Key.id + ".name"), skill.Value)));
    internal int DownedMembers => _party.MemberList.Count(member => !member.IsAlive);
    private bool _pendingCard, _returnAfterRecovery;
    public bool LabWriteFailed => _pendingLab != null;
    public int LabScreenVersion { get; private set; }
    public HeroSaveData ChoosingHero { get; private set; }
    public LabPassive[] Choices { get; private set; } = Array.Empty<LabPassive>();

    public void DepartWithChoices(int seed, float scale)
    {
        if (_progress.Lab == null)
        {
            StartRun(seed, scale);
            return;
        }
        _labNext = LabNext.Depart;
        _departSeed = seed;
        _departScale = scale;
        ContinueLab();
    }

    private void SettleLab(bool cleared)
    {
        if (_pendingLab != null || (cleared && _clearedLabZones.Contains(Zone.id))) return;
        var next = _progress.SetBags(_bags, _party.MemberList);
        string key = _freeRunId + "/" + Zone.id;
        if (Lab.Free)
        {
            if (next.settlement.runId != _freeRunId) next.settlement = new FreeSettlement { runId = _freeRunId };
            if (cleared && next.settlement.clearedZoneIds.Contains(Zone.id)) return;
            if (!cleared && _runModel.IsAbandoned.CurrentValue && _firstFreeChoiceTaken)
                next.choice.abandonedAfterFirstChoice++;
            next.settlement.lastAppliedKey = key;
            if (cleared) next.settlement.clearedZoneIds.Add(Zone.id);
        }
        int unbanked = _runModel.RunSoulStones.CurrentValue - _settledStones;
        int stones = cleared ? unbanked + Zone.reward.soulStones : unbanked / 2;
        _labNext = !cleared ? LabNext.Defeat : Zone.kind == "boss" ? LabNext.Boss : LabNext.MapShop;
        next.soulStones += stones;
        var rules = _progress.Lab.Rules;
        _runModel.LastSoulGain += stones;
        _runModel.LastExpGain += cleared ? rules.zoneExp : 0;
        _runModel.LeveledHeroes.Clear();
        if (cleared)
        {
            var heroes = Lab.Free ? rules.heroOrder.Select(id => next.heroes.First(h => h.characterId == id)) : next.heroes;
            foreach (var hero in heroes)
            {
                int before = hero.level;
                var growth = Lab.Free ? rules.GrowthFor(hero.characterId) : null;
                hero.exp += rules.zoneExp;
                if (Lab.Free && !next.choice.personalExpApplied)
                {
                    hero.exp += growth.exp;
                }
                hero.level += hero.exp / rules.expPerLevel;
                hero.exp %= rules.expPerLevel;
                if (hero.level == before)
                {
                    continue;
                }
                _runModel.LeveledHeroes.Add(hero.characterId);
                if (Lab.Free)
                {
                    for (long level = growth.NextSkillLevel(before); level <= hero.level; level += growth.skillInterval)
                    {
                        next.choice.grants.Add(new FreeSkillGrant { heroId = hero.characterId, level = (int)level, key = key });
                    }
                }
            }
            if (Lab.Free)
            {
                next.choice.personalExpApplied = true;
                ClasslessChoices.Propose(next, Lab, _bagService.Items);
            }
        }
        _pendingLab = next;
        _runModel.SetPhase(RunPhase.SkillChoice);
        RetryLab();
    }

    public void ChooseLab(string character, string id, int version)
    {
        if (_pendingLab != null || version != LabScreenVersion || ChoosingHero?.characterId != character ||
            !Choices.Any(p => p.id == id)) return;
        var next = _progress.SetLabSnapshot();
        var hero = next.heroes.First(h => h.characterId == character);
        var entry = hero.passives.FirstOrDefault(p => p.id == id);
        if (entry == null) hero.passives.Add(new PassiveRank { id = id, rank = 1 });
        else ++entry.rank;
        _pendingLab = next;
        if (Lab.Free) ClasslessChoices.Accept(next, id);
        _pendingSkillId = id;
        _pendingCard = true;
        RetryLab();
    }

    public void RetryLab()
    {
        if (_pendingLab == null) return;
        if (_returnAfterRecovery)
        {
            LabProfile.Switch(LabMode.Main, null, LabReloader);
            return;
        }
        var result = _progress.Commit(_pendingLab);
        _runModel.SettlementResult = result;
        ++LabScreenVersion;
        if (result == SaveResult.SaveFailed) return;
        if (result == SaveResult.ReloadedExisting)
        {
            _returnAfterRecovery = true;
            LabProfile.Switch(LabMode.Main, null, LabReloader);
            return;
        }
        _pendingLab = null;
        if (_savingDeparture)
        {
            _savingDeparture = false;
            StartLabBattle();
            return;
        }
        if (_savingDisplay)
        {
            _savingDisplay = false;
            _runModel.SetPhase(RunPhase.Shop);
            return;
        }
        if (!_pendingCard)
        {
            ClearBattle();
            _runModel.SetPaused(false);
            if (_labNext != LabNext.Defeat)
            {
                _clearedLabZones.Add(Zone.id);
                _map.MarkCleared(Zone);
                _runModel.AddReward(Zone.reward.soulStones, 0);
                _settledStones = _runModel.RunSoulStones.CurrentValue;
                _runModel.SetClearedZoneCount(_clearedLabZones.Count);
                for (int i = 0; i < _party.MemberList.Count; ++i)
                    _combatService.ApplyLabLevel(i, _progress.SetLabHero(_party.MemberList[i].CharacterId).level);
            }
        }
        else if (_labNext != LabNext.Depart)
            _chosenSkillNames[(ChoosingHero.characterId, _pendingSkillId)] = _progress.SetLabHero(ChoosingHero.characterId).passives.First(p => p.id == _pendingSkillId).rank;
        if (_pendingCard && Lab.Free && _labNext != LabNext.Depart && _clearedLabZones.Count == 1) _firstFreeChoiceTaken = true;
        if (_pendingCard && Lab.Free && _labNext != LabNext.Depart && _pendingSkillId == "freeHealth")
        {
            int i = _party.MemberList.ToList().FindIndex(m => m.CharacterId == ChoosingHero.characterId);
            _combatService.ApplyLabLevel(i, ChoosingHero.level);
        }
        _pendingCard = false;
        ContinueLab();
    }

    private void StartLabBattle()
    {
        _labStarting = true;
        StartRun(_departSeed, _departScale);
        _labStarting = false;
    }

    private void ContinueLab()
    {
        var saved = _progress.SetLabSnapshot();
        var pending = saved.choice?.pending;
        ChoosingHero = Lab.Free ? saved.heroes.FirstOrDefault(h => !string.IsNullOrEmpty(pending?.key) && h.characterId == pending.heroId)
            : saved.heroes.FirstOrDefault(hero => _progress.Lab.Pending(hero) > 0);
        LearningLevel = pending?.level ?? 0;
        ++LabScreenVersion;
        if (ChoosingHero != null)
        {
            Choices = Lab.Free ? pending.candidateIds.Select(id => Lab.PassivesByOrder.First(p => p.id == id)).ToArray() : _progress.Lab.Roll(saved.passiveSeed, ChoosingHero);
            _runModel.SetPhase(RunPhase.SkillChoice);
            return;
        }
        if (_labNext == LabNext.Depart)
        {
            if (Lab.Free && !_progress.HasFreeAttacker(saved))
            {
                LabFailureReason = Lab.Text("free.noAttack");
                LabProfile.Switch(LabMode.Main, null, LabReloader);
                return;
            }
            if (Lab.Free)
            {
                _freeRunId = Guid.NewGuid().ToString("N");
                saved.settlement = new FreeSettlement { runId = _freeRunId };
                _savingDeparture = true;
                _pendingLab = saved;
                _runModel.SetPhase(RunPhase.SkillChoice);
                RetryLab();
                return;
            }
            StartLabBattle();
        }
        else if (_labNext == LabNext.MapShop)
        {
            _shop.OpenLab(Zone);
            if (Lab.Free)
            {
                saved.choice.displayKey = saved.settlement.lastAppliedKey;
                saved.choice.displayedWeapons = _shop.DisplayedWeapons();
                saved.choice.reservations.Clear();
                _savingDisplay = true;
                _pendingLab = saved;
                _runModel.SetPhase(RunPhase.SkillChoice);
                RetryLab();
                return;
            }
            _runModel.SetPhase(RunPhase.Shop);
        }
        else
        {
            _runModel.SetOutcome(_labNext == LabNext.Boss ? RunOutcome.Win : RunOutcome.Lose);
            _runModel.SetPhase(RunPhase.Result);
        }
    }
}
