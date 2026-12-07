#if UNITY_EDITOR
using System;
using System.Linq;
using UnityEngine.UI;

public static partial class PlayableProbe
{
    private static UI_StageMapView StageMapView => Resolve<UI_StageMapView>();
    private static UI_StageMapSlotView SlotView(string id) => StageMapView.Slots.Single(s => s.isActiveAndEnabled && s.StageId == id);
    private static StageMapSlot Slot(string id) => Resolve<StageMapModel>().Slots.Single(s => s.Id == id);
    public static string LoadedMapStage => Resolve<StageData>().MapStageId;
    public static string LobbyMainButtonText => Resolve<UI_LobbyView>().ToMapButton.GetComponentInChildren<Text>(true).text;
    public static bool LobbyExperienceVisible => Resolve<UI_LobbyView>()
        .GetComponentsInChildren<UI_CharacterCardView>().All(card => card.HasExperienceGlyphs);
    public static void PressLobbyToMap() => Click(Resolve<UI_LobbyView>().ToMapButton);
    public static string StageMapShownRegionName => StageMapView.RegionName.text;
    public static int StageMapVisibleSlotCount => StageMapView.Slots.Count(s => s.isActiveAndEnabled);
    public static bool IsStageMapSlotVisible(string id) => StageMapView.Slots.Any(s => s.isActiveAndEnabled && s.StageId == id);
    public static bool IsStageMapPreviousRegionVisible => StageMapView.PreviousRegion.isActiveAndEnabled && StageMapView.PreviousRegion.IsInteractable();
    public static bool IsStageMapNextRegionVisible => StageMapView.NextRegion.isActiveAndEnabled && StageMapView.NextRegion.IsInteractable();
    public static void PressStageMapPreviousRegion() => Click(StageMapView.PreviousRegion);
    public static void PressStageMapNextRegion() => Click(StageMapView.NextRegion);

    public static void SetClearedStagesForCheck(params string[] ids)
    {
        if (!IsTempSave)
        {
            throw new InvalidOperationException("판정용 임시 저장 폴더가 필요합니다");
        }
        if (Resolve<ProgressService>().ReplaceClearedStages(ids) != SaveResult.Saved)
        {
            throw new InvalidOperationException("판정용 진행 저장 실패");
        }
    }
    public static string StageMapState(string id) => Slot(id).State.ToString();
    public static bool IsStageReady(string id) => Slot(id).IsReady;
    public static bool IsMapSlotChecked(string id) => SlotView(id).Checked;
    public static bool IsMapSlotLockVisible(string id) => SlotView(id).LockVisible;
    public static bool IsMapSlotReadyLabelVisible(string id) => SlotView(id).ReadyLabelVisible;
    public static string SelectedMapStage => Resolve<StageMapModel>().Selected.CurrentValue;
    public static void TapStageMapSlot(string id) => Click(SlotView(id).Button);
    public static bool CanPressStageMapDepart => StageMapView.Depart.isActiveAndEnabled && StageMapView.Depart.IsInteractable();
    public static bool IsStageMapDepartVisiblyDisabled
    {
        get
        {
            var button = StageMapView.Depart;
            var disabled = button.spriteState.disabledSprite;
            return button.isActiveAndEnabled && !button.IsInteractable() && disabled != null &&
                button.image.overrideSprite == disabled && button.image.sprite != disabled;
        }
    }
    public static string StageMapDepartText => StageMapView.DepartText;
    public static string StageMapInfoStateText => StageMapView.StateText;
    public static void PressStageMapDepart() => Click(StageMapView.Depart);
    public static void PressStageMapToLobby() => Click(StageMapView.Lobby);
    public static bool IsArenaButtonInteractable => StageMapView.Arena.IsInteractable();
    public static bool IsStageMapInsideSafeArea => InsideSafeArea(StageMapView.Elements);
    public static bool StageMapElementsOverlap
    {
        get
        {
            var rects = StageMapView.Elements.Select(ScreenRect).ToArray();
            return rects.SelectMany((r, i) => rects.Skip(i + 1).Select(r.Overlaps)).Any(hit => hit);
        }
    }
    public static bool IsStageClearedInProgress(string id) => Progress.ClearedStageIdList.Contains(id);
    public static bool IsReplay => Resolve<RunModel>().IsReplay;

    private static System.Collections.Generic.Dictionary<string, SavedItem[]> _armedBags;
    public static void ArmBagSnapshot()
    {
        var saved = Progress.Snapshot();
        _armedBags = saved.lastSquadIdList.ToDictionary(id => id, id => saved.heroes.Single(h => h.characterId == id).items.ToArray());
    }
    public static int ArmedBagItemCount => _armedBags.Values.Sum(b => b.Length);
    public static bool BagMatchesArmedSnapshot
    {
        get
        {
            var bags = Resolve<BagModel>();
            if (_armedBags.Count != bags.MemberCount) return BagDifference(-1, -1, "members", _armedBags.Count, bags.MemberCount);
            for (int member = 0; member < bags.MemberCount; member++)
            {
                var id = Resolve<PartyModel>().MemberList[member].CharacterId;
                if (!_armedBags.TryGetValue(id, out var expected)) return BagDifference(member, -1, "character", "저장된 대원", id);
                var actual = bags.GetBag(member);
                if (expected.Length != actual.Count) return BagDifference(member, -1, "count", expected.Length, actual.Count);
                for (int i = 0; i < expected.Length; i++)
                {
                    var a = expected[i];
                    var b = actual[i];
                    if (a.uid != b.Uid) return BagDifference(member, i, "uid", a.uid, b.Uid);
                    if (a.itemId != b.ItemId) return BagDifference(member, i, "itemId", a.itemId, b.ItemId);
                    if (a.grade != b.Grade) return BagDifference(member, i, "grade", a.grade, b.Grade);
                    if (a.exp != b.Exp) return BagDifference(member, i, "exp", a.exp, b.Exp);
                    if (a.rotation != b.Rotation) return BagDifference(member, i, "rotation", a.rotation, b.Rotation);
                    if (a.x != b.X) return BagDifference(member, i, "x", a.x, b.X);
                    if (a.y != b.Y) return BagDifference(member, i, "y", a.y, b.Y);
                }
            }
            return true;
        }
    }

    private static bool BagDifference(int member, int index, string field, object expected, object actual)
    {
        GameLogger.LogWarning($"[PlayableProbe] 대원 {member} 장비 {index} {field}: {expected} → {actual}");
        return false;
    }
}
#endif
