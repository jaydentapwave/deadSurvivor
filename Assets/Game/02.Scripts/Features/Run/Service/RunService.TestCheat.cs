#if UNITY_EDITOR
public partial class RunService
{
    // 전투 시간을 돌리지 않고 남은 적과 웨이브에 기존 처치·정산 경로를 적용한다.
    internal bool CheatClearZone()
    {
        if (_runModel.Phase.CurrentValue != RunPhase.Battle || !_runModel.IsPaused.CurrentValue ||
            LabWriteFailed || _partyService.AliveCount == 0)
        {
            return false;
        }

        if (_zones.IsTraveling)
        {
            _travel.Step(float.PositiveInfinity);
            BeginWave(1);
        }

        int last = Zone.waves.Length;
        int first = _runModel.Wave.CurrentValue + (_waveOpen ? 0 : 1);
        for (int wave = first; wave <= last; wave++)
        {
            if (!_waveOpen)
            {
                BeginWave(wave);
            }
            _monsterService.CheatDefeatWave();
            CollectKills();
            _runModel.SetEnemiesRemaining(0);
            FinishWave();
        }
        _gapSteps = 0;
        _runModel.SetPaused(false);
        return true;
    }
}
#endif
