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

    public const float ActionHeight = 18f;
    private Image _action, _weapon, _notice;
    private Text _actionLabel, _skillName;
    private CanvasGroup _noticeGroup;
    private string _useText, _castText, _firedText, _coolingText;
    private bool _hasTarget, _awaitingRelease;
    private int _beforeRelease;
    private float _releaseAt = float.NegativeInfinity;
    public bool ShowingSkillName => _portrait && _notice.gameObject.activeInHierarchy;

    public void SetActionState(int hitCount, bool hasTarget, string use, string casting, string fired, string charging)
    {
        _hasTarget = hasTarget;
        _useText = use;
        _castText = casting;
        _firedText = fired;
        _coolingText = charging;
        if (_awaitingRelease && hitCount > _beforeRelease)
        {
            _releaseAt = Time.unscaledTime;
            _awaitingRelease = false;
        }
    }

    public void OnSkillQueued(int hitCount = 0)
    {
        if (_portrait)
        {
            _pressedAt = Time.unscaledTime;
            _pending = true;
            _beforeRelease = hitCount;
            _awaitingRelease = true;
            _releaseAt = float.NegativeInfinity;
            _noTargetUntil = 0;
        }
    }

    public void InitializeCaravan()
    {
        _caravan = true;
        CaravanUi.Panel(button.image, CaravanUi.Teal);
    }

    public void InitializePortrait(bool primary, RectTransform face, bool selectByCard = false)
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
        button.image.raycastTarget = !selectByCard;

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

        _action = CaravanUi.Layer(transform, "SkillAction", CaravanUi.Gold);
        Place(_action.rectTransform, 0f, 10f, 52f, 16f);
        _action.transform.SetAsLastSibling();
        if (selectByCard)
        {
            // 표시용 자식은 입력을 받지 않는다. 하단 버튼만 상위 스킬 Button으로 클릭을 전달한다.
            _action.raycastTarget = true;
            _action.raycastPadding = new Vector4(-2, -2, -2, 0);
        }
        _weapon = CaravanUi.Layer(_action.transform, "SkillWeapon", Color.white);
        _weapon.type = Image.Type.Simple;
        _weapon.preserveAspect = true;
        Place(_weapon.rectTransform, -17f, 8.3f, 13f, 13f);
        _actionLabel = MakeText(_action.transform, "ActionLabel", 9);
        Place(_actionLabel.rectTransform, 6.5f, 8.5f, 37f, 14f);
        cooldown.rectTransform.anchoredPosition = new Vector2(0, 3.4f);
        cooldown.transform.SetAsLastSibling();

        _notice = CaravanUi.Layer(transform, "SkillNotice", CaravanUi.Ink);
        _notice.transform.SetAsLastSibling();
        _noticeGroup = _notice.gameObject.AddComponent<CanvasGroup>();
        _noticeGroup.blocksRaycasts = false;
        _skillName = MakeText(_notice.transform, "SkillName", 10);
        _skillName.color = CaravanUi.Mint;
        Place(_skillName.rectTransform, 0, 8.5f, 54, 15);
        _notice.gameObject.SetActive(false);
    }

    private static Text MakeText(Transform parent, string name, int size)
    {
        var text = new GameObject(name, typeof(RectTransform), typeof(Text)).GetComponent<Text>();
        text.transform.SetParent(parent, false);
        text.font = UiTypography.Display;
        text.alignment = TextAnchor.MiddleCenter;
        text.horizontalOverflow = HorizontalWrapMode.Wrap;
        text.resizeTextForBestFit = true;
        text.resizeTextMinSize = 6;
        text.resizeTextMaxSize = text.fontSize = size;
        text.raycastTarget = false;
        return text;
    }

    private static void Place(RectTransform rect, float x, float y, float width, float height)
    {
        rect.anchorMin = rect.anchorMax = new Vector2(.5f, 0);
        rect.pivot = new Vector2(.5f, .5f);
        rect.sizeDelta = new Vector2(width, height);
        rect.anchoredPosition = new Vector2(x, y);
    }

    private void ResetFeedback()
    {
        _pending = _awaitingRelease = false;
        _noTargetUntil = 0;
        _pressedAt = _confirmedAt = _releaseAt = float.NegativeInfinity;
        if (_portrait)
        {
            _notice.gameObject.SetActive(false);
        }
    }

    public void UpdateUI(Sprite sprite, string skillName, bool queued, bool alive, float remaining, float fill, bool visible, bool inputOpen,
        SkillRejectReason lastReject = SkillRejectReason.None, float refundFrom = 0f, float refundTo = 0f, string noTargetText = null)
    {
        gameObject.SetActive(visible);
        if (!visible)
        {
            ResetFeedback();
            return;
        }
        Fill = Mathf.Clamp01(fill);
        if (_portrait)
        {
            if (!alive || (!inputOpen && !queued && remaining <= 0))
            {
                ResetFeedback();
            }
            bool ready = inputOpen && alive && !queued && remaining <= 0;
            button.interactable = ready;
            icon.enabled = ready;
            if (ready)
            {
                float pulse = .5f + .5f * Mathf.Sin(Time.unscaledTime * (2 * Mathf.PI / 3.4f));
                icon.color = _hasTarget
                    ? Color.Lerp(new Color(1, .81f, .57f, .8f), Color.white, pulse)
                    : Color.clear;
            }
            bool cooling = alive && remaining > 0;
            UpdateInputFeedback(queued, remaining, lastReject);
            bool noTarget = alive && inputOpen && Time.unscaledTime < _noTargetUntil;
            label.fontSize = noTarget ? 9 : 16;
            label.text = noTarget ? noTargetText : cooling ? Mathf.CeilToInt(remaining).ToString() : "";
            ShowAction(sprite, skillName, alive, inputOpen, cooling, queued, noTargetText);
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

    private void ShowAction(Sprite sprite, string skillName, bool alive, bool inputOpen,
        bool cooling, bool queued, string noTargetText)
    {
        float elapsed = Time.unscaledTime - _releaseAt;
        bool released = alive && cooling && elapsed < 1.05f;
        bool casting = alive && (queued || (_awaitingRelease && cooling));
        bool ready = !cooling && !casting && alive && inputOpen && _hasTarget;
        _action.color = released ? CaravanUi.Mint : ready ? CaravanUi.Gold :
            casting ? CaravanUi.Teal : CaravanUi.Tile;
        _actionLabel.color = ready || released ? CaravanUi.Ink : casting ? Color.white : CaravanUi.Muted;
        _actionLabel.text = !alive ? "" : released ? _firedText : casting ? _castText :
            cooling ? _coolingText : !inputOpen ? "" : ready ? _useText : noTargetText;
        _weapon.sprite = sprite;
        _weapon.enabled = sprite != null && alive && (inputOpen || cooling);
        _weapon.color = ready || released || casting ? Color.white : new Color(1f, 1f, 1f, .62f);
        float press = Mathf.Clamp01(1 - (Time.unscaledTime - _pressedAt) / .13f);
        _action.rectTransform.localScale = Vector3.one * (1 - .07f * press);
        _notice.gameObject.SetActive(released);
        if (released)
        {
            _skillName.text = skillName;
            float rise = Mathf.SmoothStep(0, 1, elapsed / .17f);
            Place(_notice.rectTransform, 0, 86 + 5 * rise, 59, 17);
            _noticeGroup.alpha = 1 - Mathf.InverseLerp(.78f, 1.05f, elapsed);
        }
    }

    private void UpdateInputFeedback(bool queued, float remaining, SkillRejectReason lastReject)
    {
        float now = Time.unscaledTime;
        if (_pending && !queued)
        {
            _pending = false;
            if (lastReject != SkillRejectReason.None || remaining <= 0)
            {
                _awaitingRelease = false;
            }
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
