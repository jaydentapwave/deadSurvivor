#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public sealed class UI_TestCheatView : MonoBehaviour
{
    public Button Toggle { get; private set; }
    public Button Close { get; private set; }
    public Button ShowWeapons { get; private set; }
    public Button EffectsOnly { get; private set; }
    public Button ClearZone { get; private set; }
    public Button BattleGrant { get; private set; }
    public Button ShopGrant { get; private set; }
    private GameObject _pausePanel;
    private Text _balance;
    private Text _shopBalance;
    private RectTransform _wallet, _grantPanel;
    public RectTransform Panel { get; private set; }
    public readonly Dictionary<string, Button> Actions = new();
    private Font _font;
    private Text _result;
    private Text _stones;

    public static UI_TestCheatView Create(UI_LobbyView lobby)
    {
        var root = Box("TestCheat", lobby.transform, 8, 5, 94, 22);
        var view = root.gameObject.AddComponent<UI_TestCheatView>();
        view._font = lobby.ToMapButton.GetComponentInChildren<Text>(true).font;
        view.Toggle = view.MakeButton("Toggle", "테스트 도구", root, 0, 0, 94);
        view.Panel = Box("Panel", root, 0, 26, 136, 194);
        view.Panel.gameObject.AddComponent<Image>().color = new Color(.10f, .13f, .16f, .98f);
        view.AddAction("OpenStageMap", "지도 전부 열기");
        view.AddAction("MaxHeroLevels", "영웅 최고 레벨");
        view._stones = view.AddAction("AddSoulStones", "").GetComponentInChildren<Text>();
        view.AddAction("UnlockAll", "전부 해금");
        view.AddAction("ResetProgress", "진행 지우기");
        view.Close = view.MakeButton("Close", "닫기", view.Panel, 6, 148, 124);
        view._result = view.Label(Box("Result", view.Panel, 6, 172, 124, 20), "");
        return view;
    }

    public void CreateRunControls(UI_BattleHudView hud, UI_ShopView shop)
    {
        var panel = CaravanUi.Layer(hud.transform, "PauseCheats", CaravanUi.Slate);
        panel.transform.SetAsLastSibling();
        if (LabProfile.Free)
        {
            Place(panel.rectTransform, .285f, .034f, .715f, .243f);
            ForestLootUi.Skin(panel, "tray");
        }
        else Place(panel.rectTransform, .245f, .385f, .755f, .70f);
        _pausePanel = panel.gameObject;
        _balance = Caption(panel.transform, "", CaravanUi.Cream, 14);
        Place(_balance.rectTransform, .035f, .565f, .965f, .97f);
        ClearZone = Action(panel.transform, "CheatClearZone", "현재 구역 클리어", CaravanUi.Teal, CaravanUi.Cream);
        Place((RectTransform)ClearZone.transform, .036f, .115f, .485f, .54f);
        BattleGrant = Action(panel.transform, "CheatBattleGrant", $"영혼석 +{TestCheatMath.SoulStonePack:N0}",
            CaravanUi.Gold, CaravanUi.Ink);
        Place((RectTransform)BattleGrant.transform, .515f, .115f, .964f, .54f);

        if (LabProfile.Free)
        {
            ForestWindow.Action(ClearZone, "back", 11);
            ForestWindow.Action(BattleGrant, "back", 11);
            _balance.resizeTextMaxSize = _balance.fontSize = 10;
            _balance.color = CaravanUi.Muted;
        }

        // 원래 잔액 표시 영역 안에만 에디터용 버튼을 둔다.
        // Wallet은 다른 표기의 복제 원본이므로 자식과 활성 상태를 바꾸지 않는다.
        _wallet = (RectTransform)shop.transform.Find("Wallet");
        _grantPanel = CaravanUi.Layer(shop.transform, "CheatWallet", CaravanUi.Slate).rectTransform;
        _grantPanel.gameObject.SetActive(!LabProfile.Free);
        _grantPanel.SetSiblingIndex(_wallet.GetSiblingIndex());
        _shopBalance = Caption(_grantPanel, "", CaravanUi.Gold, 14);
        Place(_shopBalance.rectTransform, .01f, .02f, .59f, .98f);
        ShopGrant = Action(_grantPanel, "CheatShopGrant", $"+{TestCheatMath.SoulStonePack:N0}",
            CaravanUi.Teal, CaravanUi.Mint);
        Place((RectTransform)ShopGrant.transform, .6f, .145f, .98f, .855f);
    }

    internal void CreateForestComparison(UI_BattleHudView hud)
    {
        var top = hud.SpeedButton.transform.parent;
        ShowWeapons = ComparisonButton(top, "ForestA", "A  무기 표시", 6);
        EffectsOnly = ComparisonButton(top, "ForestB", "B  효과만", 83);
    }

    private static Button ComparisonButton(Transform top, string name, string label, float x)
    {
        var button = Action(top, name, label, CaravanUi.Slate, CaravanUi.Cream);
        var rect = (RectTransform)button.transform;
        rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.up;
        rect.sizeDelta = new Vector2(74, 32);
        rect.anchoredPosition = new Vector2(x, -5);
        rect.SetAsLastSibling();
        button.GetComponentInChildren<Text>(true).resizeTextMaxSize = 11;
        return button;
    }

    internal void ShowForestComparison(bool effectsOnly)
    {
        SetSelected(ShowWeapons, !effectsOnly);
        SetSelected(EffectsOnly, effectsOnly);
    }

    private static void SetSelected(Button button, bool selected)
    {
        button.image.color = selected ? CaravanUi.Gold : CaravanUi.Slate;
        button.GetComponentInChildren<Text>(true).color = selected ? CaravanUi.Ink : CaravanUi.Cream;
    }

    public void ShowPauseTools(bool paused, int balance)
    {
        _pausePanel.SetActive(paused);
        _balance.text = $"테스트 도구   ·   영혼석 {balance:N0}";
    }

    public void AlignShopGrant()
    {
        _grantPanel.anchorMin = _wallet.anchorMin;
        _grantPanel.anchorMax = _wallet.anchorMax;
        _grantPanel.offsetMin = _wallet.offsetMin;
        _grantPanel.offsetMax = _wallet.offsetMax;
    }

    public void ShowShopBalance(int balance)
    {
        _shopBalance.text = $"영혼석 {balance:N0}";
    }

    public void ShowShopGrant(int balance, string message)
    {
        _shopBalance.text = $"영혼석 {balance:N0}\n{message}";
    }

    public void ShowBattleGrant(int balance, string message)
    {
        _balance.text = $"{message}   ·   보유 {balance:N0}개";
    }

    private static void Place(RectTransform rect, float left, float bottom, float right, float top)
    {
        rect.anchorMin = new Vector2(left, bottom);
        rect.anchorMax = new Vector2(right, top);
        rect.offsetMin = rect.offsetMax = Vector2.zero;
    }

    private static Text Caption(Transform parent, string content, Color color, int size)
    {
        var text = new GameObject("Label", typeof(RectTransform), typeof(Text)).GetComponent<Text>();
        text.transform.SetParent(parent, false);
        text.font = UiTypography.Strong;
        text.color = color;
        text.text = content;
        text.alignment = TextAnchor.MiddleCenter;
        text.resizeTextForBestFit = true;
        text.resizeTextMinSize = 8;
        text.resizeTextMaxSize = text.fontSize = size;
        text.raycastTarget = false;
        return text;
    }

    private static Button Action(Transform parent, string name, string content, Color color, Color ink)
    {
        var image = CaravanUi.Layer(parent, name, color);
        image.raycastTarget = true;
        var button = image.gameObject.AddComponent<Button>();
        button.targetGraphic = image;
        var label = Caption(image.transform, content, ink, 13);
        Place(label.rectTransform, .04f, .02f, .96f, .98f);
        return button;
    }

    private static RectTransform Box(string name, Transform parent, float right, float top, float width, float height)
    {
        var rect = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
        rect.SetParent(parent, false);
        rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.one;
        rect.sizeDelta = new Vector2(width, height);
        rect.anchoredPosition = new Vector2(-right, -top);
        return rect;
    }

    private Button AddAction(string kind, string caption)
    {
        var button = MakeButton(kind, caption, Panel, 6, 6 + Actions.Count * 28, 124);
        Actions.Add(kind, button);
        return button;
    }

    private Button MakeButton(string name, string caption, RectTransform parent, float right, float top, float width)
    {
        var rect = Box(name, parent, right, top, width, 22);
        var background = rect.gameObject.AddComponent<Image>();
        background.color = new Color(.23f, .29f, .34f);
        var button = rect.gameObject.AddComponent<Button>();
        button.targetGraphic = background;
        Label(Box("Label", rect, 0, 0, width, 22), caption);
        return button;
    }

    private Text Label(RectTransform rect, string caption)
    {
        var label = rect.gameObject.AddComponent<Text>();
        label.font = _font;
        label.fontSize = 13;
        label.alignment = TextAnchor.MiddleCenter;
        label.raycastTarget = false;
        label.text = caption;
        return label;
    }

    public void UpdateUI(int grant, string resultText, bool isOpen)
    {
        Panel.gameObject.SetActive(isOpen);
        _stones.text = $"영혼석 +{grant:N0}";
        _result.text = resultText;
    }

    private void OnDisable() => Panel.gameObject.SetActive(false);
}
#endif
