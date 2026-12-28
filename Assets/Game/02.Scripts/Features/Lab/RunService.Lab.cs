using System;
using System.Collections.Generic;
using System.Linq;

public partial class RunService
{
    private enum LabNext { Depart, MapShop, Boss, Defeat }
    internal LabCatalog Lab => _progress.Lab;

    internal ISceneReloader LabReloader;
    private LabNext _labNext;
    private string _freeRunId;
    private bool _firstFreeChoiceTaken;
    private bool _savingDeparture, _savingRefund;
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
    internal ItemData CardWeapon(LabPassive skill)
    {
        var saved = _progress.SetLabSnapshot();
        var pending = saved.choice.pending;
        string offer = pending.offerIds[Array.IndexOf(pending.candidateIds, skill.id)];
        return _bagService.Items.Get(offer);
    }
    private readonly List<SavedItem> _fieldDrops = new();
    private Random _lootRandom;
    private ItemData[] _weapons, _ordinaryWeapons, _supports;
    private bool _rolledOrdinaryWeapon, _bossDropped;
    private int _ordinaryDropCount;
    private FreeReservation _weight;
    internal int FieldDropCount => _fieldDrops.Count;
    internal IReadOnlyList<SavedItem> FieldDrops => _fieldDrops;

    private void BeginFieldLoot()
    {
        _fieldDrops.Clear();
        _ordinaryDropCount = 0;
        _bossDropped = _rolledOrdinaryWeapon = false;
        _weight = _progress.SetLabSnapshot().choice.reservations.LastOrDefault(r => _bagService.Items.CanOffer(r.itemId) &&
            _bagService.Items.Get(r.itemId).Mode != ItemMode.Passive);
        _lootRandom = new Random(unchecked(_runModel.RunSeed.CurrentValue * 16777619 ^ Zone.order));
        _weapons = _bagService.Items.Offers.Where(i => i.Mode != ItemMode.Passive).ToArray();
        _ordinaryWeapons = _weight == null ? _weapons : _weapons.Append(_bagService.Items.Get(_weight.itemId)).ToArray();
        _supports = _bagService.Items.Offers.Where(i => i.Mode == ItemMode.Passive).ToArray();
    }

    private SavedItem DrawFieldItem(bool weapon, bool boss = false)
    {
        var pool = weapon ? (boss ? _weapons : _ordinaryWeapons) : _supports;
        return new SavedItem { itemId = pool[_lootRandom.Next(pool.Length)].Id, grade = boss ? 1 : 0 };
    }

    // The two guaranteed items enter the same provisional list as enemy drops.
    // FinishWave runs once per wave, including when the editor skips a zone.
    private void CollectWaveLoot(int wave)
    {
        if (wave == 1)
        {
            _fieldDrops.Add(DrawFieldItem(true));
        }
        if (wave == Zone.waves.Length / 2 + 1)
        {
            _fieldDrops.Add(DrawFieldItem(false));
        }
    }

    internal void CollectFieldLoot(int ordinary, int bosses)
    {
        if (bosses > 0 && !_bossDropped)
        {
            _fieldDrops.Add(DrawFieldItem(_lootRandom.Next(2) == 0, true));
            _bossDropped = true;
        }
        // Reserve two slots for wave rewards and one in boss zones for the boss.
        int limit = Zone.kind == "boss" ? 3 : 4;
        for (int i = 0; i < ordinary && _ordinaryDropCount < limit; i++)
        {
            if (_lootRandom.Next(100) >= 4)
            {
                continue;
            }
            bool weapon = _lootRandom.Next(2) == 0;
            _rolledOrdinaryWeapon |= weapon;
            _fieldDrops.Add(DrawFieldItem(weapon));
            _ordinaryDropCount++;
        }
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
        if (next.settlement.runId != _freeRunId) next.settlement = new FreeSettlement { runId = _freeRunId };
        if (cleared && next.settlement.clearedZoneIds.Contains(Zone.id)) return;
        if (!cleared && _runModel.IsAbandoned.CurrentValue && _firstFreeChoiceTaken)
            next.choice.abandonedAfterFirstChoice++;
        next.settlement.lastAppliedKey = key;
        if (cleared) next.settlement.clearedZoneIds.Add(Zone.id);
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
            var heroes = rules.heroOrder.Select(id => next.heroes.First(h => h.characterId == id));
            foreach (var hero in heroes)
            {
                int before = hero.level;
                var growth = rules.GrowthFor(hero.characterId);
                hero.exp += rules.zoneExp;
                if (!next.choice.personalExpApplied)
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
                for (long level = growth.NextSkillLevel(before); level <= hero.level; level += growth.skillInterval)
                {
                    next.choice.grants.Add(new FreeSkillGrant { heroId = hero.characterId, level = (int)level, key = key });
                }
            }
            next.choice.personalExpApplied = true;
            ClasslessChoices.Propose(next, Lab, _bagService.Items);
        }
        if (cleared)
        {
            next.choice.lootKey = key;
            next.choice.bossLoot = _labNext == LabNext.Boss;
            next.choice.loot = new List<SavedItem>(_fieldDrops);
            foreach (var item in next.choice.loot) item.uid = next.nextUid++;
        }
        // Early display of the guaranteed weapon must not spend a reservation on defeat.
        if ((cleared || _rolledOrdinaryWeapon) && _weight != null)
        {
            int used = next.choice.reservations.FindLastIndex(r => r.key == _weight.key && r.itemId == _weight.itemId);
            if (used >= 0) next.choice.reservations.RemoveAt(used);
        }
        _weight = null;
        _fieldDrops.Clear();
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
        if (entry == null)
        {
            if (hero.passives.Count < 3 && Lab.MeetsRequirements(id, hero.activeCards)) hero.activeCards.Add(id);
            hero.passives.Add(new PassiveRank { id = id, rank = 1 });
        }
        else ++entry.rank;
        _pendingLab = next;
        ClasslessChoices.Accept(next, id);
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
        if (_savingRefund)
        {
            _savingRefund = false;
            ContinueLab();
            return;
        }
        if (_savingDeparture)
        {
            _savingDeparture = false;
            StartLabBattle();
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
        if (_pendingCard && _labNext != LabNext.Depart && _clearedLabZones.Count == 1) _firstFreeChoiceTaken = true;
        _pendingCard = false;
        ContinueLab();
    }

    internal int RemainingLoot => _progress.SetLabSnapshot().choice.loot.Count;

    internal bool FinishLoot(bool forfeit)
    {
        if (!LabProfile.Free || _runModel.Phase.CurrentValue != RunPhase.Shop) return false;
        var next = _progress.SetLabSnapshot();
        if (string.IsNullOrEmpty(next.choice.lootKey) || (!forfeit && next.choice.loot.Count > 0)) return false;
        bool boss = next.choice.bossLoot;
        next.choice.loot.Clear();
        next.choice.lootKey = null;
        next.choice.bossLoot = false;
        var result = _progress.Commit(next);
        if (result == SaveResult.ReloadedExisting) LabProfile.Switch(LabMode.Main, null, LabReloader);
        if (result != SaveResult.Saved) return false;
        if (boss) _labNext = LabNext.Boss;
        ContinueLab();
        return true;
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
        ChoosingHero = saved.heroes.FirstOrDefault(h => !string.IsNullOrEmpty(pending?.key) && h.characterId == pending.heroId);
        LearningLevel = pending?.level ?? 0;
        ++LabScreenVersion;
        if (ChoosingHero != null)
        {
            Choices = pending.candidateIds.Select(id => Lab.PassivesByOrder.First(p => p.id == id)).ToArray();
            _runModel.SetPhase(RunPhase.SkillChoice);
            return;
        }
        if (!string.IsNullOrEmpty(saved.choice.lootKey))
        {
            if (_labNext == LabNext.Depart) _partyService.CreateParty();
            _bagService.ResetRun();
            if (saved.choice.bossLoot) _runModel.SetOutcome(RunOutcome.Win);
            _shop.OpenLoot(saved.choice);
            _runModel.SetPhase(RunPhase.Shop);
            return;
        }
        if (_labNext == LabNext.Depart)
        {
            var refund = saved.choice.grants.FirstOrDefault(g => g.key.StartsWith("reselect/", StringComparison.Ordinal));
            if (refund != null)
            {
                saved.choice.grants.Remove(refund);
                saved.choice.grants.Insert(0, refund);
                ClasslessChoices.Propose(saved, Lab, _bagService.Items);
                _savingRefund = true;
                _pendingLab = saved;
                _runModel.SetPhase(RunPhase.SkillChoice);
                RetryLab();
                return;
            }
            if (!_progress.HasFreeAttacker(saved))
            {
                LabFailureReason = Lab.Text("free.noAttack");
                LabProfile.Switch(LabMode.Main, null, LabReloader);
                return;
            }
            _freeRunId = Guid.NewGuid().ToString("N");
            saved.settlement = new FreeSettlement { runId = _freeRunId };
            _savingDeparture = true;
            _pendingLab = saved;
            _runModel.SetPhase(RunPhase.SkillChoice);
            RetryLab();
            return;
        }
        else if (_labNext == LabNext.MapShop)
        {
            _runModel.SetPhase(RunPhase.Map);
        }
        else
        {
            _runModel.SetOutcome(_labNext == LabNext.Boss ? RunOutcome.Win : RunOutcome.Lose);
            _runModel.SetPhase(RunPhase.Result);
        }
    }
}
