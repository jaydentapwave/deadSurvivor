using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

public sealed class UI_StageMapView : MonoBehaviour
{
    [SerializeField] private Text title, detail, state, enemies, recommended;
    [SerializeField] private Text regionName;
    [SerializeField] private Button previousRegion, nextRegion;
    [SerializeField] private UI_StageMapSlotView[] slots;
    [SerializeField] private Button depart, lobby, arena;
    [SerializeField] private Text departLabel;
    public IReadOnlyList<UI_StageMapSlotView> Slots => slots;
    public Text RegionName => regionName;
    public Button PreviousRegion => previousRegion;
    public Button NextRegion => nextRegion;
    public Button Depart => depart;
    public Button Lobby => lobby;
    public Button Arena => arena;
    public string EnemiesText => enemies.text;
    public string StateText => state.text;
    public string DepartText => departLabel.text;
    public IEnumerable<RectTransform> Elements => slots.Select(s => (RectTransform)s.transform)
        .Concat(new[] { regionName.rectTransform, (RectTransform)previousRegion.transform, (RectTransform)nextRegion.transform })
        .Concat(new[] { title.rectTransform, detail.rectTransform, state.rectTransform, enemies.rectTransform,
            recommended.rectTransform, (RectTransform)depart.transform, (RectTransform)lobby.transform,
            (RectTransform)arena.transform }).Where(t => t.gameObject.activeInHierarchy);

    public void UpdateUI(IReadOnlyList<StageMapSlot> shownSlots, string nameText, bool canShowPrevious,
        bool canShowNext, StageMapSlot selected, string stateText, string enemyNames)
    {
        regionName.text = nameText;
        previousRegion.gameObject.SetActive(canShowPrevious);
        nextRegion.gameObject.SetActive(canShowNext);
        if (shownSlots.Count > slots.Length)
        {
            GameLogger.LogWarning("[UI_StageMapView] 지역의 칸 수가 장면의 칸 수보다 많습니다");
        }
        for (int i = 0; i < slots.Length; i++)
        {
            var slot = i < shownSlots.Count ? shownSlots[i] : null;
            slots[i].UpdateUI(slot, slot != null && slot == selected);
        }
        detail.text = selected == null ? "" : $"{selected.Label} · {selected.Region.name}";
        state.text = stateText;
        enemies.gameObject.SetActive(selected?.IsReady == true);
        recommended.gameObject.SetActive(selected?.IsReady == true);
        enemies.text = "적 " + enemyNames;
        recommended.text = selected?.Stage == null ? "" : $"추천 레벨 {selected.Stage.recommendedLevel}";
        depart.interactable = selected?.CanDepart == true;
        departLabel.text = selected?.State == StageMapSlotState.Cleared ? "다시 하기" : "출전";
    }
}
