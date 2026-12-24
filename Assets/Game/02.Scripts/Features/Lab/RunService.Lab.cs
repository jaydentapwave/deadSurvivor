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
    private readonly HashSet<string> _clearedLabZones = new();
    private int _settledStones, _departSeed;
    private float _departScale;
    private SaveData _pendingLab;
    private bool _labStarting;
    private string _pendingSkillId;
    private readonly Dictionary<string, int> _chosenSkillNames = new();
    internal string ChosenSkillNames => _chosenSkillNames.Count == 0 ? Lab.Text("noneChosen") : string.Join(" · ", _chosenSkillNames.Select(skill => Lab.Text("recordRank", Lab.Text(skill.Key + ".name"), skill.Value)));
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
        int unbanked = _runModel.RunSoulStones.CurrentValue - _settledStones;
        int stones = cleared ? unbanked + Zone.reward.soulStones : unbanked / 2;
        _labNext = !cleared ? LabNext.Defeat : Zone.kind == "boss" ? LabNext.Boss : LabNext.MapShop;
        next.soulStones += stones;
        var rules = _progress.Lab.Rules;
        _runModel.LastSoulGain += stones;
        _runModel.LastExpGain += cleared ? rules.zoneExp : 0;
        _runModel.LeveledHeroes.Clear();
        if (cleared)
            foreach (var hero in next.heroes)
            {
                hero.exp += rules.zoneExp;
                if (hero.exp >= rules.expPerLevel) _runModel.LeveledHeroes.Add(hero.characterId);
                hero.level += hero.exp / rules.expPerLevel;
                hero.exp %= rules.expPerLevel;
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
            _chosenSkillNames[_pendingSkillId] = _progress.SetLabHero(ChoosingHero.characterId).passives.First(p => p.id == _pendingSkillId).rank;
        _pendingCard = false;
        ContinueLab();
    }

    private void ContinueLab()
    {
        var saved = _progress.SetLabSnapshot();
        ChoosingHero = saved.heroes.FirstOrDefault(hero => _progress.Lab.Pending(hero) > 0);
        ++LabScreenVersion;
        if (ChoosingHero != null)
        {
            Choices = _progress.Lab.Roll(saved.passiveSeed, ChoosingHero);
            _runModel.SetPhase(RunPhase.SkillChoice);
            return;
        }
        if (_labNext == LabNext.Depart)
        {
            _labStarting = true;
            StartRun(_departSeed, _departScale);
            _labStarting = false;
        }
        else if (_labNext == LabNext.MapShop)
        {
            _shop.OpenLab(Zone);
            _runModel.SetPhase(RunPhase.Shop);
        }
        else
        {
            _runModel.SetOutcome(_labNext == LabNext.Boss ? RunOutcome.Win : RunOutcome.Lose);
            _runModel.SetPhase(RunPhase.Result);
        }
    }
}
