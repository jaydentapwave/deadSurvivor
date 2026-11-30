#if UNITY_EDITOR
using System;
using System.Linq;

public static partial class PlayableProbe
{
    public static void UseMeasureProgress(string stageId)
    {
        if (!IsTempSave)
        {
            GameLogger.LogWarning("[PlayableProbe] 측정에는 판정용 임시 저장 폴더가 필요합니다");
            return;
        }

        if (Resolve<ProgressService>().ApplyMeasureProgress(stageId) != SaveResult.Saved)
            throw new InvalidOperationException("측정 진행 저장 실패");
        Resolve<StageMapService>().Refresh();
    }

    public static float PartyHpSum => Resolve<PartyModel>().MemberList.Where(m => m.IsAlive).Sum(m => m.Hp);
    public static float PartyMaxHpSum => Resolve<PartyModel>().MemberList.Sum(m => m.MaxHp);
}
#endif
