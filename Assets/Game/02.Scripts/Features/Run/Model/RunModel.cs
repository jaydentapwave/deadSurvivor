using System;
using R3;

// 한 판의 진행 상태. 쓰는 쪽은 RunService뿐이다.
public class RunModel : IDisposable
{
    private readonly ReactiveProperty<RunPhase> _phase = new(RunPhase.Lobby);
    private readonly ReactiveProperty<int> _wave = new(0);
    private readonly ReactiveProperty<int> _kills = new(0);
    private readonly ReactiveProperty<float> _totalBattleSeconds = new(0f);
    private readonly ReactiveProperty<RunOutcome> _outcome = new(RunOutcome.None);
    private readonly ReactiveProperty<bool> _isPaused = new(false);
    private readonly ReactiveProperty<int> _speedIndex = new(0);
    private readonly ReactiveProperty<int> _runCount = new(0);

    public ReadOnlyReactiveProperty<RunPhase> Phase => _phase;
    public ReadOnlyReactiveProperty<int> Wave => _wave;
    public ReadOnlyReactiveProperty<int> Kills => _kills;
    public ReadOnlyReactiveProperty<float> TotalBattleSeconds => _totalBattleSeconds;
    public ReadOnlyReactiveProperty<RunOutcome> Outcome => _outcome;
    public ReadOnlyReactiveProperty<bool> IsPaused => _isPaused;
    public ReadOnlyReactiveProperty<int> SpeedIndex => _speedIndex;
    public ReadOnlyReactiveProperty<int> RunCount => _runCount;


    // 시험판의 표시 선택은 구역을 넘어 유지하고 새 장면에서 초기화한다.
    public bool FloatingWeapons { get; internal set; } = true;

    public SkillCutIn SkillCutIn { get; } = new();

    public void SetPhase(RunPhase phase)
    {
        if (phase != RunPhase.Battle)
        {
            SkillCutIn.Cancel(phase == RunPhase.Result || phase == RunPhase.Lobby);
        }
        _phase.Value = phase;
    }

    public void SetWave(int wave) => _wave.Value = wave;





    public void SetKills(int kills) => _kills.Value = kills;

    public void SetTotalBattleSeconds(float seconds) => _totalBattleSeconds.Value = seconds;

    public void SetOutcome(RunOutcome outcome) => _outcome.Value = outcome;


    public void SetPaused(bool isPaused) => _isPaused.Value = isPaused;

    public void SetSpeedIndex(int index) => _speedIndex.Value = index;

    public void SetRunCount(int count) => _runCount.Value = count;

    private readonly ReactiveProperty<int> _waveCount = new(0);
    public ReadOnlyReactiveProperty<int> WaveCount => _waveCount;
    public void SetWaveCount(int value) => _waveCount.Value = value;

    private readonly ReactiveProperty<int> _enemiesRemaining = new(0);
    public ReadOnlyReactiveProperty<int> EnemiesRemaining => _enemiesRemaining;
    public void SetEnemiesRemaining(int value) => _enemiesRemaining.Value = value;

    private readonly ReactiveProperty<int> _clearedZoneCount = new(0);
    public ReadOnlyReactiveProperty<int> ClearedZoneCount => _clearedZoneCount;
    public void SetClearedZoneCount(int value) => _clearedZoneCount.Value = value;

    private readonly ReactiveProperty<bool> _isAbandoned = new(false);
    public ReadOnlyReactiveProperty<bool> IsAbandoned => _isAbandoned;
    public void SetIsAbandoned(bool value) => _isAbandoned.Value = value;

    private readonly ReactiveProperty<bool> _isWaveGap = new(false);
    public ReadOnlyReactiveProperty<bool> IsWaveGap => _isWaveGap;
    public void SetIsWaveGap(bool value) => _isWaveGap.Value = value;

    private readonly ReactiveProperty<int> _runSeed = new(0);
    public ReadOnlyReactiveProperty<int> RunSeed => _runSeed;
    public void SetRunSeed(int seed) => _runSeed.Value = seed;

    private readonly ReactiveProperty<int> _runStones = new(0);
    private readonly ReactiveProperty<int> _bonusSlots = new(0);
    public ReadOnlyReactiveProperty<int> RunSoulStones => _runStones;
    public ReadOnlyReactiveProperty<int> ShopBonusSlots => _bonusSlots;
    public void AddReward(int stones, int slots)
    {
        _runStones.Value += stones;
        _bonusSlots.Value += slots;
    }

    public bool IsReplay { get; internal set; }
    public int LastSoulGain { get; internal set; }
    public int LastExpGain { get; internal set; }
    public bool IsSettlementComputed { get; internal set; }
    public SaveResult SettlementResult { get; internal set; }
    internal SaveData PendingSettlement { get; set; }
    public System.Collections.Generic.List<string> LeveledHeroes { get; } = new();

    internal void ResetRewards()
    {
        _runStones.Value = _bonusSlots.Value = 0;
        LastSoulGain = LastExpGain = 0;
        PendingSettlement = null;
        IsSettlementComputed = false;
        SettlementResult = SaveResult.Saved;
        LeveledHeroes.Clear();
    }

    public void Dispose()
    {
        _runStones.Dispose();
        _bonusSlots.Dispose();
        _waveCount.Dispose();
        _enemiesRemaining.Dispose();
        _clearedZoneCount.Dispose();
        _isAbandoned.Dispose();
        _isWaveGap.Dispose();
        _runSeed.Dispose();
        _phase.Dispose();
        _wave.Dispose();
        _kills.Dispose();
        _totalBattleSeconds.Dispose();
        _outcome.Dispose();
        _isPaused.Dispose();
        _speedIndex.Dispose();
        _runCount.Dispose();
    }
}
