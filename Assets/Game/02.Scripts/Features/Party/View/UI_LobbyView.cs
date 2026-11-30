using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// 야영지(V1)의 대원 카드와 지도 버튼
public class UI_LobbyView : MonoBehaviour
{
    [SerializeField] private UI_CharacterCardView[] cardViews;
    [SerializeField] private Button departButton;

    public Button ToMapButton => departButton;
    public string CardName(int i) => cardViews[i].NameText;
    public int CardSlotCount => cardViews.Length;
    public bool IsDepartInteractable => departButton.interactable && departButton.gameObject.activeInHierarchy;

    // 초상이 그림인 보이는 카드 수
    public int PortraitCount
    {
        get
        {
            var count = 0;
            foreach (var cardView in cardViews)
            {
                if (cardView.gameObject.activeSelf && cardView.HasPortrait)
                {
                    count++;
                }
            }

            return count;
        }
    }

    // 카드 칸보다 데이터가 적으면 남는 칸을 숨긴다
    public void UpdateUI(IReadOnlyList<CharacterData> characterDataList, IReadOnlyList<string> startItemNameList,
        IReadOnlyList<Color> colorList, IReadOnlyList<Sprite> portraitSpriteList, ProgressModel progress, HeroLevelData levels)
    {
        for (var i = 0; i < cardViews.Length; i++)
        {
            var hasCharacter = i < characterDataList.Count;
            cardViews[i].SetVisible(hasCharacter);
            if (!hasCharacter)
            {
                continue;
            }

            var data = characterDataList[i];
            var hero = progress.Hero(data.Id);
            var level = hero.level;
            string experience = level >= levels.maxLevel ? "경험치 MAX" : $"경험치 {hero.exp}/{levels.expToNext[level - 1]}";
            var stats = HeroStatMath.Resolve(data, level);
            cardViews[i].UpdateUI($"{data.Name} Lv {level}", data.Role, stats.hp, stats.atk, stats.def, startItemNameList[i], colorList[i],
                portraitSpriteList[i], experience);
        }
    }
}
