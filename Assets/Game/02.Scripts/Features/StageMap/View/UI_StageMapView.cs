using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

public sealed class UI_StageMapView : MonoBehaviour
{
    [SerializeField] private Text title, detail, state, enemies, recommended;
    [SerializeField] private Text[] regions;
    [SerializeField] private UI_StageMapSlotView[] slots;
    [SerializeField] private Button depart, lobby, arena;
    [SerializeField] private Text departLabel;
    public IReadOnlyList<UI_StageMapSlotView> Slots => slots;
    public IReadOnlyList<Text> Regions => regions;
    public Button Depart => depart;
    public Button Lobby => lobby;
    public Button Arena => arena;
    public string StateText => state.text;
    public string DepartText => departLabel.text;
    public IEnumerable<RectTransform> Elements => slots.Select(s => (RectTransform)s.transform)
        .Concat(regions.Select(t => t.rectTransform))
        .Concat(new[] { title.rectTransform, detail.rectTransform, state.rectTransform, enemies.rectTransform,
            recommended.rectTransform, (RectTransform)depart.transform, (RectTransform)lobby.transform,
            (RectTransform)arena.transform }).Where(t => t.gameObject.activeInHierarchy);

    public void UpdateUI(IReadOnlyList<StageMapSlot> data, StageMapSlot selected, string stateText, string enemyNames)
    {
        int row = -1;
        RegionData previous = null;
        for (int i = 0; i < data.Count; i++)
        {
            var slot = data[i];
            if (slot.Region != previous)
            {
                previous = slot.Region;
                regions[++row].text = previous.name + (slot.State == StageMapSlotState.Locked ? " — 잠김" : "");
            }
            slots[i].UpdateUI(slot, slot == selected);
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
