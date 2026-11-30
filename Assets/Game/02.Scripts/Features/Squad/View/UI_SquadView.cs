using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

public sealed class UI_SquadView : MonoBehaviour
{
    [SerializeField] private Text stage, enemies, recommended, status;
    [SerializeField] private Button depart, back, cancel;
    [SerializeField] private UI_SquadMemberCardView[] cards;
    [SerializeField] private UI_BagView[] bags;
    [SerializeField] private Text[] bagLabels;
    [SerializeField] private UI_ItemInfoView info;
    public Button Depart => depart;
    public Button Back => back;
    public Button Cancel => cancel;
    public UI_ItemInfoView Info => info;
    public IReadOnlyList<UI_BagView> Bags => bags;
    public IReadOnlyList<UI_SquadMemberCardView> Cards => cards;
    public string StageLabel => stage.text;
    public string EnemiesText => enemies.text;
    public string StatusText => status.text;
    public bool IsBenched(int i) => bagLabels[i].text.StartsWith("대기") && bags[i].GetComponent<CanvasGroup>().alpha < 1;
    public IEnumerable<RectTransform> Elements => cards.Select(c => c.transform).Concat(bags.Select(b => b.transform))
        .Concat(bagLabels.Select(t => t.transform)).Concat(new[] { stage.transform, enemies.transform, recommended.transform,
            status.transform, depart.transform, back.transform, cancel.transform, info.transform }).Cast<RectTransform>();

    public void UpdateUI(StageData data, string enemyNames, IReadOnlyList<CharacterData> heroes,
        IReadOnlyList<int> levels, IReadOnlyList<string> selected, string message, bool canDepart)
    {
        stage.text = data.label;
        enemies.text = "적 " + enemyNames;
        recommended.text = data.recommendedLevel > 0 ? $"권장 Lv {data.recommendedLevel}" : "";
        status.text = string.IsNullOrEmpty(message) ? $"편성 {selected.Count}/{heroes.Count}" : message;
        depart.interactable = canDepart;
        for (int i = 0; i < heroes.Count; i++)
        {
            bool chosen = selected.Contains(heroes[i].Id);
            cards[i].UpdateUI(heroes[i], levels[i], chosen);
            bagLabels[i].text = (chosen ? "" : "대기 · ") + heroes[i].Name;
            bags[i].GetComponent<CanvasGroup>().alpha = chosen ? 1 : .52f;
        }
    }
}
