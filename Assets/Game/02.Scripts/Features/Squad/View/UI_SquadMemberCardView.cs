using UnityEngine;
using UnityEngine.UI;

public sealed class UI_SquadMemberCardView : MonoBehaviour
{
    [SerializeField] private Button button;
    [SerializeField] private Text label;
    [SerializeField] private Sprite selectedArt;
    [SerializeField] private Sprite normalArt;
    public Button Button => button;
    public void UpdateUI(CharacterData hero, int level, bool selected)
    {
        label.text = $"{(selected ? "✓ " : "")}{hero.Name}   Lv {level}\n{hero.SquadRole}";
        button.image.sprite = selected ? selectedArt : normalArt;
    }
}
