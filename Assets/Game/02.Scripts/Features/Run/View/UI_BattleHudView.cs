using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// 전투 화면 상단의 웨이브·처치·남은 적·재생 조작과 하단 대원 카드.
public class UI_BattleHudView : MonoBehaviour
{
    [SerializeField] private RectTransform bottomPanel;
    [SerializeField] private Image pauseIcon;
    [SerializeField] private Sprite pauseSprite;
    [SerializeField] private Sprite resumeSprite;
    [SerializeField] private Text waveText;
    [SerializeField] private Text killsText;
    [SerializeField] private Text remainingText;
    [SerializeField] private Button speedButton;
    [SerializeField] private Text speedText;
    [SerializeField] private Button pauseButton;
    [SerializeField] private Text pauseText;
    [SerializeField] private UI_MemberStatusView[] memberStatusViews;

    public Font EncounterCueFont => waveText.font;
    public Button SpeedButton => speedButton;
    public Button PauseButton => pauseButton;
    public IReadOnlyList<UI_MemberStatusView> MemberStatusViews => memberStatusViews;

    private void LateUpdate()
    {
        var maxItems = 0;
        foreach (var member in memberStatusViews)
        {
            var count = 0;
            foreach (var item in member.BattleItemViews)
            {
                if (item.gameObject.activeSelf)
                {
                    count++;
                }
            }
            maxItems = Mathf.Max(maxItems, count);
        }
        var rows = Mathf.Max(1, Mathf.CeilToInt(maxItems / 4f));
        var height = Mathf.Max(64, 37 + rows * 19 - 1 + 4);
        bottomPanel.sizeDelta = new Vector2(0, height);
    }

    [SerializeField] private Button abandonButton;
    public Button AbandonButton => abandonButton;
    public string EnemiesText => remainingText.text;

    public void UpdateUI(int wave, int waveCount, int kills, int remaining, float speed, bool isPaused)
    {
        waveText.text = $"웨이브 {wave}/{waveCount}";
        killsText.text = $"처치 {kills}";
        remainingText.text = $"남은 적 {remaining}";
        pauseIcon.sprite = isPaused ? resumeSprite : pauseSprite;
        abandonButton.gameObject.SetActive(isPaused);
        speedText.text = $"×{speed:0.#}";
        pauseText.text = "";
    }
}
