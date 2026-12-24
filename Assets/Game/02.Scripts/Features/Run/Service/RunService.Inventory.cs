public partial class RunService
{
    // 확인창을 연 뒤 구매나 이동이 있었다면 새 물건까지 지우지 않는다.
    internal bool ClearSharedInventory(RunPhase phase, int version)
    {
        if (LabProfile.Active == LabMode.Main || Lab == null || !_progress.CanSave ||
            phase is not (RunPhase.Shop or RunPhase.Prep) || phase != _runModel.Phase.CurrentValue ||
            version != _bags.Version.CurrentValue || _bags.Waiting.Count == 0)
            return false;

        var next = _progress.SetLabSnapshot();
        next.waitingWeapons.Clear();
        if (_progress.Commit(next) != SaveResult.Saved) return false;
        _bags.ClearWaiting();
        return true;
    }
}
