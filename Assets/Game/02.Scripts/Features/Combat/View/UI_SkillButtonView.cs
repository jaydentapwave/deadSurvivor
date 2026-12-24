using UnityEngine;
using UnityEngine.UI;

public sealed class UI_SkillButtonView : MonoBehaviour
{
    [SerializeField] private Button button;
    [SerializeField] private Image icon;
    [SerializeField] private Image cooldown;
    [SerializeField] private Text label;
    public Button Button => button;
    public float Fill { get; private set; }
    public bool IsCooling => _portrait && gameObject.activeSelf && cooldown.enabled;

    private bool _caravan;
    private bool _portrait;

    private Image _inputRim;
    private Image _refund;
    private bool _pending;
    private float _pressedAt = float.NegativeInfinity;
    private float _confirmedAt = float.NegativeInfinity;
    private float _noTargetUntil;

    public void OnSkillQueued()
    {
        if (_portrait)
        {
            _pressedAt = Time.unscaledTime;
            _pending = true;
            _noTargetUntil = 0;
        }
    }

    public void InitializeCaravan()
    {
        _caravan = true;
        CaravanUi.Panel(button.image, CaravanUi.Teal);
    }

    public void InitializePortrait(bool primary, RectTransform face)
    {
        var rect = (RectTransform)transform;
        rect.localScale = Vector3.one;
        if (!primary)
        {
            // 두 번째 무기 슬롯이 있는 경우에만 보조 버튼을 띄운다.
            InitializeCaravan();
            rect.anchorMin = rect.anchorMax = new Vector2(.5f, 1);
            rect.pivot = new Vector2(.5f, 0);
            rect.anchoredPosition = new Vector2(0, 14);
            return;
        }

        _portrait = true;
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
        button.transition = Selectable.Transition.None;
        button.image.sprite = null;
        button.image.color = Color.clear;
        button.image.raycastTarget = true;

        // 아이콘 자리에는 준비 테두리를 그린다. 빛이 퍼지는 부분까지 터치 영역을 키우지 않는다.
        icon.sprite = CaravanUi.ReadyRim();
        icon.type = Image.Type.Sliced;
        icon.pixelsPerUnitMultiplier = 1;
        icon.preserveAspect = false;
        icon.raycastTarget = false;
        icon.rectTransform.anchorMin = Vector2.zero;
        icon.rectTransform.anchorMax = Vector2.one;
        icon.rectTransform.offsetMin = Vector2.one * -4;
        icon.rectTransform.offsetMax = Vector2.one * 4;

        _inputRim = CaravanUi.Layer(transform, "InputRim", Color.white, -4);
        _inputRim.sprite = icon.sprite;
        _inputRim.enabled = false;

        label.raycastTarget = false;
        label.font = UiTypography.Display;
        label.resizeTextForBestFit = false;
        label.fontSize = 16;
        label.alignment = TextAnchor.MiddleCenter;
        label.color = Color.white;
        label.rectTransform.anchorMin = label.rectTransform.anchorMax = label.rectTransform.pivot = face.pivot;
        label.rectTransform.anchoredPosition = face.anchoredPosition;
        label.rectTransform.sizeDelta = face.sizeDelta;
        label.gameObject.AddComponent<Outline>().effectDistance = new Vector2(.8f, -.8f);

        cooldown.raycastTarget = false;
        cooldown.color = new Color32(170, 211, 246, 255);
        cooldown.type = Image.Type.Filled;
        cooldown.fillMethod = Image.FillMethod.Horizontal;
        cooldown.fillOrigin = (int)Image.OriginHorizontal.Left;
        cooldown.rectTransform.anchorMin = cooldown.rectTransform.anchorMax = new Vector2(.5f, 0);
        cooldown.rectTransform.anchoredPosition = new Vector2(0, 1);
        cooldown.rectTransform.sizeDelta = new Vector2(44, 1.3f);
        _refund = CaravanUi.Layer(cooldown.transform, "CooldownRefund", CaravanUi.Cream);
        _refund.sprite = null;
        _refund.enabled = false;
    }

    public void UpdateUI(Sprite sprite, string skillName, bool queued, bool alive, float remaining, float fill, bool visible, bool inputOpen,
        SkillRejectReason lastReject = SkillRejectReason.None, float refundFrom = 0f, float refundTo = 0f, string noTargetText = null)
    {
        gameObject.SetActive(visible);
        if (!visible)
        {
            _pending = false;
            return;
        }
        Fill = Mathf.Clamp01(fill);
        if (_portrait)
        {
            bool ready = inputOpen && alive && !queued && remaining <= 0;
            button.interactable = ready;
            icon.enabled = ready;
            if (ready)
            {
                float pulse = .5f + .5f * Mathf.Sin(Time.unscaledTime * (2 * Mathf.PI / 3.4f));
                icon.color = Color.Lerp(new Color(1, .81f, .57f, .8f), Color.white, pulse);
            }
            bool cooling = alive && remaining > 0;
            UpdateInputFeedback(queued, remaining, lastReject);
            bool noTarget = alive && inputOpen && Time.unscaledTime < _noTargetUntil;
            label.fontSize = noTarget ? 9 : 16;
            label.text = noTarget ? noTargetText : cooling ? Mathf.CeilToInt(remaining).ToString() : "";
            cooldown.enabled = cooling;
            cooldown.fillAmount = 1 - Fill;
            _refund.enabled = alive && refundTo > refundFrom;
            if (_refund.enabled)
            {
                _refund.rectTransform.anchorMin = new Vector2(Mathf.Clamp01(refundFrom), 0);
                _refund.rectTransform.anchorMax = new Vector2(Mathf.Clamp01(refundTo), 1);
            }
            return;
        }
        button.interactable = alive;
        if (_caravan)
        {
            button.targetGraphic.color = !alive ? CaravanUi.Ink : queued ? CaravanUi.Gold :
                remaining > 0 ? CaravanUi.Tile : CaravanUi.Teal;
            label.color = queued ? CaravanUi.Ink : CaravanUi.Cream;
        }
        else
        {
            button.targetGraphic.color = queued ? new Color32(255, 211, 105, 255) : alive ? Color.white : Color.gray;
        }
        icon.enabled = sprite != null;
        icon.sprite = sprite;
        cooldown.fillAmount = Fill;
        label.text = remaining > 0 ? Mathf.CeilToInt(remaining).ToString() : sprite == null ? skillName : "";
    }

    private void UpdateInputFeedback(bool queued, float remaining, SkillRejectReason lastReject)
    {
        float now = Time.unscaledTime;
        if (_pending && !queued)
        {
            _pending = false;
            if (lastReject == SkillRejectReason.NoTarget)
            {
                _noTargetUntil = now + .65f;
            }
            else if (lastReject == SkillRejectReason.None && remaining > 0)
            {
                _confirmedAt = now;
            }
        }

        float press = Mathf.Clamp01(1 - (now - _pressedAt) / .13f);
        float flash = Mathf.Clamp01(1 - (now - _confirmedAt) / .24f);
        _inputRim.enabled = press > 0 || flash > 0;
        _inputRim.rectTransform.localScale = Vector3.one * (1 - .075f * press);
        _inputRim.color = new Color(1, 1, 1, Mathf.Max(.7f * press, flash));
        icon.rectTransform.localScale = _inputRim.rectTransform.localScale;
    }
}
