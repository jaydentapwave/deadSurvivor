using System;
using UnityEngine;

// 한 판 규칙(S4, 기획서 B·C절). RunModel을 쓰는 유일한 곳.
public partial class RunService
{
    // 걸음 단위로 모은 시간이 1에 이만큼 모자라도 한 걸음으로 친다(float 프레임 시간을 나눠 더한 오차, 0.0001걸음 ≈ 3.3µs)
    private const double StepTolerance = 1e-4;

    private readonly RunModel _runModel;
    private readonly ZoneTravelModel _zones;
    private readonly RunRulesData _runRules;
    private readonly PartyService _partyService;
    private readonly CombatService _combatService;
    private readonly MonsterService _monsterService;
    private readonly CommandService _command;
    private readonly ZoneTravelService _travel;
    private readonly BagService _bagService;
    private readonly ZoneMapService _map;
    private readonly PartyModel _party;
    private readonly BagModel _bags;
    private readonly ShopRulesData _rules;
    private readonly StageData _stage;
    private readonly ProgressService _progress;
    private readonly ShopService _shop;

    // 프레임 시간 × 배속을 걸음 단위(double)로 모은다. 프레임마다 반올림하면 같은 시간을 다르게 나눴을 때 걸음 수가 갈린다(AC11)
    private double _accumulatedSteps;
    private double _battleSeconds;
    private int _gapSteps;
    private bool _waveOpen;
    private float _enemyCountScale;

    private ZoneData Zone => _zones.CurrentZone.CurrentValue;

    public RunService(RunModel runModel, ZoneTravelModel zones, RunRulesData runRules, PartyService partyService,
        CombatService combatService, MonsterService monsterService, ZoneTravelService travel, CommandService command,
        BagService bagService, ZoneMapService map, PartyModel party, BagModel bags, StageData stage,
        ShopRulesData rules, ProgressService progress, ShopService shop)
    {
        _runModel = runModel;
        _zones = zones;
        _runRules = runRules;
        _partyService = partyService;
        _combatService = combatService;
        _monsterService = monsterService;
        _travel = travel;
        _command = command;
        _bagService = bagService;
        _map = map;
        _party = party;
        _bags = bags;
        _stage = stage;
        _rules = rules;
        _progress = progress;
        _shop = shop;
    }

    // seed 0 = 시작 시각에서 뽑는다(A11)
    public void StartRun(int seed, float enemyCountScale)
    {
        if (!_labStarting && _runModel.Phase.CurrentValue != RunPhase.Lobby && _runModel.Phase.CurrentValue != RunPhase.StageMap && _runModel.Phase.CurrentValue != RunPhase.Squad)
        {
            GameLogger.LogWarning($"[RunService] StartRun in {_runModel.Phase.CurrentValue}");
            return;
        }

        _combatService.EndPassiveZone();
        var runSeed = seed != 0 ? seed : Environment.TickCount;
        _runModel.ResetRewards();
        _runModel.IsReplay = _progress.IsCleared(_stage.MapStageId);
        _runModel.SetRunSeed(runSeed);
        _enemyCountScale = enemyCountScale;
        _battleSeconds = 0;
        _accumulatedSteps = 0;
        _gapSteps = 0;
        _settledStones = 0;
        if (!_labStarting) _freeRunId = Guid.NewGuid().ToString("N");
        LabFailureReason = null;
        _firstFreeChoiceTaken = false;
        _clearedLabZones.Clear();
        _chosenSkillNames.Clear();
        _partyService.CreateParty(_progress.Lab == null ? _progress.LastSquadIds : null);
        _travel.ResetForStage();
        _command.ResetForRun(_progress.Lab?.Rules);
        // 저장된 배낭에서 장착 목록을 복원한다. 전투 칸의 등급 배수가 가방을 읽으므로 CombatService.ResetRun보다 먼저
        _bagService.ResetRun();
        _map.ResetForStage();
        _combatService.ResetRun();
        _monsterService.BeginRun(runSeed);
        _runModel.SetRunCount(_runModel.RunCount.CurrentValue + 1);
        _runModel.SetKills(0);
        _runModel.SetTotalBattleSeconds(0f);
        _runModel.SetOutcome(RunOutcome.None);
        _runModel.SetClearedZoneCount(0);
        _runModel.SetIsAbandoned(false);
        _runModel.SetPaused(false);
        _runModel.SetSpeedIndex(0);
        GameLogger.Log($"[RunService] Run {_runModel.RunCount.CurrentValue} seed {runSeed} enemyCountScale {enemyCountScale}");
        BeginWave(1);
    }

    // 프레임 시간 × 배속을 모아 simStep씩 Step. 일시정지 중이거나 전투가 아니면 아무것도 하지 않는다
    public void AdvanceFrame(float frameSeconds)
    {
        if (_runModel.Phase.CurrentValue != RunPhase.Battle || _runModel.IsPaused.CurrentValue)
        {
            return;
        }

        var speed = _runRules.SpeedOptions[_runModel.SpeedIndex.CurrentValue];
        // simStep(float 0.0333333)으로 나누면 1초가 29.999998걸음이 되어 긴 웨이브에서 모자람이 쌓인다. 초당 걸음 수(정수 30)를 곱한다
        var stepsPerSecond = Math.Round(1d / _runRules.SimStep);
        _accumulatedSteps += (double)frameSeconds * speed * stepsPerSecond;
        while (_accumulatedSteps >= 1d - StepTolerance)
        {
            _accumulatedSteps -= 1d;
            Step(_runRules.SimStep);
            if (_runModel.Phase.CurrentValue != RunPhase.Battle)
            {
                // 웨이브·판이 끝나면 남은 시간을 버린다(정비 중에 걸음이 돌거나 다음 웨이브로 넘어가지 않게)
                _accumulatedSteps = 0d;
                return;
            }
        }
    }

    // 한 걸음(기획서 C절 ①~⑦)
    public void Step(float stepSeconds)
    {
        if (_runModel.Phase.CurrentValue != RunPhase.Battle)
        {
            return;
        }

        _battleSeconds += stepSeconds;
        _runModel.SetTotalBattleSeconds((float)_battleSeconds);
        bool traveling = _zones.IsTraveling;
        if (_waveOpen && !traveling)
        {
            _monsterService.TickSpawn(stepSeconds);
        }

        _command.Step(stepSeconds);
        _travel.Step(stepSeconds);
        StepCombat(stepSeconds);
        _command.ClearDowned();

        if (_partyService.AliveCount == 0)
        {
            EndRun(RunOutcome.Lose);
            return;
        }
        if (LabProfile.Free && !_bagService.HasAttack(_bags))
        {
            if (_waveOpen && _monsterService.WaveCleared && _runModel.Wave.CurrentValue == Zone.waves.Length)
                FinishWave();
            else
            {
                LabFailureReason = Lab.Text("free.noAttack");
                EndRun(RunOutcome.Lose);
            }
            return;
        }
        if (traveling && !_zones.IsTraveling)
        {
            BeginWave(1);
            return;
        }
        if (_waveOpen)
        {
            _runModel.SetEnemiesRemaining(_monsterService.EnemiesRemaining);
            if (_monsterService.WaveCleared)
            {
                FinishWave();
            }
        }
        else if (_gapSteps > 0 && --_gapSteps == 0)
        {
            BeginWave(_runModel.Wave.CurrentValue + 1);
        }
    }

    private void StepCombat(float stepSeconds)
    {
        _combatService.Step(stepSeconds);
        CollectKills();
        _monsterService.TickMove(stepSeconds);
    }

    private void CollectKills()
    {
        int killed = _monsterService.RemoveDead(out int bosses);
        if (LabProfile.Free && killed > 0) CollectFieldLoot(killed - bosses, bosses);
        _runModel.SetKills(_runModel.Kills.CurrentValue + killed);
        _runModel.AddReward((killed - bosses) * _rules.soulStonesPerKill + bosses * _rules.soulStonesPerBossKill, 0);
    }

    public void OpenPrep()
    {
        if (InPhase(RunPhase.Map))
        {
            _runModel.SetPhase(RunPhase.Prep);
        }
    }

    public void ReturnToMap()
    {
        if (!InPhase(RunPhase.Prep))
        {
            return;
        }

        _map.SelectDefault();
        _runModel.SetPhase(RunPhase.Map);
    }

    public void Depart(string zoneId)
    {
        if (!InPhase(RunPhase.Map))
        {
            return;
        }

        if (!CanFreeDepart || !_map.CanDepart(zoneId))
        {
            GameLogger.LogWarning($"[RunService] Zone unavailable: {zoneId}");
            return;
        }
        _fieldDrops.Clear();
        _usedWeight = false;
        _runModel.SetWave(0);
        _runModel.SetWaveCount(0);
        _runModel.SetPhase(RunPhase.Battle);
        _travel.TryBeginTravel(zoneId);
        if (!_zones.IsTraveling)
        {
            BeginWave(1);
        }
    }

    public void Abandon()
    {
        if (_runModel.Phase.CurrentValue != RunPhase.Map &&
            !(_runModel.Phase.CurrentValue == RunPhase.Battle && _runModel.IsPaused.CurrentValue))
        {
            GameLogger.LogWarning("[RunService] Abandon requires map or paused battle");
            return;
        }
        _runModel.SetIsAbandoned(true);
        EndRun(RunOutcome.Lose);
    }

    private bool InPhase(RunPhase phase)
    {
        if (_runModel.Phase.CurrentValue == phase)
        {
            return true;
        }

        GameLogger.LogWarning($"[RunService] Expected {phase}, currently {_runModel.Phase.CurrentValue}");
        return false;
    }

    public void OpenStageMap()
    {
        var phase = _runModel.Phase.CurrentValue;
        if (LabProfile.Free && phase == RunPhase.Shop) { FinishLoot(false); return; }
        if (_progress.Lab != null && (phase == RunPhase.Shop || phase == RunPhase.Result))
        {
            if (phase == RunPhase.Shop && _runModel.Outcome.CurrentValue == RunOutcome.None)
                _runModel.SetPhase(RunPhase.Map);
            else LabProfile.Switch(LabMode.Main, null, LabReloader);
            return;
        }
        if (phase == RunPhase.Lobby)
        {
            _runModel.SetPhase(RunPhase.StageMap);
            return;
        }
        if ((phase != RunPhase.Result && phase != RunPhase.Shop) || _runModel.PendingSettlement != null)
        {
            GameLogger.LogWarning($"[RunService] OpenStageMap in {phase}");
            return;
        }
        LeaveRun(RunPhase.StageMap);
    }

    public void ReturnToLobby()
    {
        if (LabProfile.Free && _runModel.Phase.CurrentValue == RunPhase.Shop) { FinishLoot(false); return; }
        if (_runModel.Phase.CurrentValue == RunPhase.StageMap)
        {
            _runModel.SetPhase(RunPhase.Lobby);
            return;
        }
        if ((_runModel.Phase.CurrentValue != RunPhase.Result && _runModel.Phase.CurrentValue != RunPhase.Shop)
            || _runModel.PendingSettlement != null)
        {
            GameLogger.LogWarning($"[RunService] ReturnToLobby in {_runModel.Phase.CurrentValue}");
            return;
        }

        LeaveRun(RunPhase.Lobby);
    }

    private void LeaveRun(RunPhase destination)
    {
        _combatService.EndPassiveZone();
        _accumulatedSteps = 0d;
        _monsterService.ClearMonsters();
        _combatService.ClearProjectiles();
        _command.ResetForRun();
        _partyService.ClearParty();
        _bagService.Clear();
        _runModel.SetWave(0);
        _runModel.SetIsAbandoned(false);
        _runModel.SetWaveCount(0);
        _runModel.SetEnemiesRemaining(0);
        _runModel.SetIsWaveGap(false);
        _runModel.SetKills(0);
        _runModel.SetTotalBattleSeconds(0f);
        _runModel.SetOutcome(RunOutcome.None);
        _runModel.SetClearedZoneCount(0);
        _runModel.SetPaused(false);
        _runModel.SetSpeedIndex(0);
        _runModel.SetPhase(destination);
    }

    public void TogglePause()
    {
        if (_runModel.Phase.CurrentValue != RunPhase.Battle)
        {
            return;
        }

        _runModel.SetPaused(!_runModel.IsPaused.CurrentValue);
    }

    public void ToggleSpeed()
    {
        var next = (_runModel.SpeedIndex.CurrentValue + 1) % _runRules.SpeedOptions.Count;
        _runModel.SetSpeedIndex(next);
    }

    private void BeginWave(int wave)
    {
        _waveOpen = true;
        _runModel.SetIsWaveGap(false);
        _runModel.SetWave(wave);
        _runModel.SetWaveCount(Zone.waves.Length);
        _combatService.PrepareWave(firstWave: wave == 1);
        if (wave == 1 && LabProfile.Free) BeginFieldLoot();
        if (wave == 1) _combatService.BeginPassiveZone(_progress);
        _monsterService.BeginWave(Zone.waves[wave - 1], _enemyCountScale, Zone.entryInterval);
        _runModel.SetEnemiesRemaining(_monsterService.EnemiesRemaining);
        _runModel.SetPhase(RunPhase.Battle);
    }

    private void FinishWave()
    {
        _waveOpen = false;
        if (_runModel.Wave.CurrentValue < Zone.waves.Length)
        {
            _gapSteps = _runRules.IntervalSteps(Zone.waveGapSeconds > 0 ? Zone.waveGapSeconds : _runRules.WaveGapSeconds);
            _runModel.SetIsWaveGap(true);
            return;
        }
        if (_progress.Lab != null)
        {
            SettleLab(true);
            return;
        }
        _map.MarkCleared(Zone);
        _runModel.AddReward(Zone.reward.soulStones, Zone.reward.shopBonusSlots);
        _runModel.SetClearedZoneCount(_runModel.ClearedZoneCount.CurrentValue + 1);
        if (Zone.kind == "boss")
        {
            EndRun(RunOutcome.Win);
        }
        else
        {
            ClearBattle();
            _runModel.SetPhase(RunPhase.Map);
        }
    }

    private void ClearBattle()
    {
        _combatService.EndPassiveZone();
        _waveOpen = false;
        _accumulatedSteps = 0;
        _monsterService.ClearMonsters();
        _combatService.ClearProjectiles();
        _command.ResetForRun(_progress.Lab?.Rules);
        _runModel.SetIsWaveGap(false);
    }

    private void EndRun(RunOutcome outcome)
    {
        if (_progress.Lab != null)
        {
            SettleLab(false);
            return;
        }
        ClearBattle();
        _runModel.SetPaused(false);
        _runModel.SetOutcome(outcome);
        if (!_runModel.IsSettlementComputed)
        {
            _runModel.PendingSettlement = _progress.SettleRun(_bags, _party.MemberList, outcome == RunOutcome.Win,
                _runModel.Kills.CurrentValue, _runModel.RunSoulStones.CurrentValue, _stage.exp, out int soul, out int exp,
                _runModel.LeveledHeroes, _stage.MapStageId, _runModel.IsReplay ? _runRules.ReplayExpPercent : 100);
            _runModel.LastSoulGain = soul;
            _runModel.LastExpGain = exp;
            _runModel.IsSettlementComputed = true;
        }
        RetrySettlement();
        _runModel.SetPhase(RunPhase.Result);
    }

    public void RetrySettlement()
    {
        if (_runModel.PendingSettlement == null) return;
        _runModel.SettlementResult = _progress.Commit(_runModel.PendingSettlement);
        if (_runModel.SettlementResult == SaveResult.SaveFailed) return;
        _runModel.PendingSettlement = null;
        if (_runModel.SettlementResult == SaveResult.ReloadedExisting)
        {
            _runModel.LastSoulGain = _runModel.LastExpGain = 0;
            _runModel.LeveledHeroes.Clear();
        }
    }

    public void OpenShop()
    {
        if (_runModel.Phase.CurrentValue != RunPhase.Result || _runModel.Outcome.CurrentValue != RunOutcome.Win ||
            _runModel.SettlementResult != SaveResult.Saved)
        {
            GameLogger.LogWarning("[RunService] 상점을 열 수 없습니다");
            return;
        }
        if (_progress.Lab != null)
        {
            OpenStageMap();
            return;
        }
        else _shop.Open();
        _runModel.SetPhase(RunPhase.Shop);
    }
}
