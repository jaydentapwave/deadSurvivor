using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;
using UnityEngine.Events;

namespace WindStudy
{
    // Scoped to the presentation canvas of the standalone HD-2D study.
    internal sealed class CloverClosetView
    {
        private static readonly Color Pine = new Color32(20, 39, 38, 248);
        private static readonly Color Panel = new Color32(39, 62, 57, 255);
        private static readonly Color Gold = new Color32(247, 202, 131, 255);
        private static readonly Color Cream = new Color32(255, 244, 218, 255);
        private readonly CloverWardrobe _model = new(PlayerPrefs.GetString(CloverWardrobe.Preference));
        private readonly CloverParts _parts = new();
        private readonly Texture2D[] _people;
        private readonly Text[] _labels = new Text[4];
        private readonly Text[] _tabs = new Text[4];
        private readonly RawImage _portrait;
        private readonly RectTransform _panel;
        private readonly GameObject _open;
        private readonly RectTransform _safe;
        private Rect _lastArea;
        private Vector2Int _lastSize;
        private bool _ownsPress;
        private int _hero;
        private int _tick = -1;

        public void Animate(float seconds, int party)
        {
            int tick = Mathf.FloorToInt(seconds * CloverIdle.TickRate);
            if (_tick == tick && _lastParty == party)
            {
                return;
            }
            _tick = tick;
            _lastParty = party;
            for (int i = 0; i < 4; i++)
            {
                if (party == 4 || (party == 2 && (i == 1 || i == 3)))
                {
                    _parts.Render(_model, i, _people[i], tick, false);
                }
            }
        }

        private int _lastParty;
        public bool IsOpen => _panel.gameObject.activeSelf;

        public CloverClosetView(Canvas canvas, Texture2D[] people)
        {
            _people = people;
            var scaler = canvas.gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            canvas.gameObject.AddComponent<GraphicRaycaster>();
            if (EventSystem.current == null)
            {
                var input = new GameObject("CloverInput");
                input.transform.SetParent(canvas.transform, false);
                input.AddComponent<EventSystem>();
                input.AddComponent<InputSystemUIInputModule>();
            }
            _safe = Box(canvas.transform, "ClosetSafeArea", 0, 0, 0, 0);
            _safe.pivot = new Vector2(.5f, .5f);
            UpdateInsets();
            _open = Action(_safe, "OpenCloset", "옷장  C", 0, 0, 204, 76, Toggle, true).transform.parent.gameObject;
            var handle = (RectTransform)_open.transform;
            handle.anchorMin = handle.anchorMax = handle.pivot = Vector2.one;
            handle.anchoredPosition = new Vector2(-38, -34);

            _panel = Box(_safe, "CloverCloset", 0, 0, 886, 828);
            _panel.anchorMin = _panel.anchorMax = _panel.pivot = new Vector2(1, .5f);
            _panel.anchoredPosition = new Vector2(-42, 0);
            _panel.gameObject.AddComponent<Image>().color = Pine;
            Label(_panel, "Title", "여행자의 옷장", 34, 28, 430, 60, 42, Gold, TextAnchor.MiddleLeft);
            Action(_panel, "ResetHero", "이 대원 초기화", 601, 30, 248, 62, ResetHero);
            for (int i = 0; i < 4; i++)
            {
                int id = i;
                _tabs[i] = Action(_panel, "HeroTab" + i, "대원 0" + (i + 1), 36 + i * 206, 117, 195, 76,
                    () => Select(id));
                _parts.Render(_model, i, people[i]);
            }
            Box(_panel, "Backdrop", 36, 221, 300, 461).gameObject.AddComponent<Image>().color = Panel;
            _portrait = Box(_panel, "Preview", 65, 229, 242, 442).gameObject.AddComponent<RawImage>();
            _portrait.raycastTarget = false;
            string[] names = { "머리", "상의", "하의", "신발" };
            for (int i = 0; i < 4; i++)
            {
                int slot = i;
                int y = 211 + i * 120;
                Label(_panel, "Part" + i, names[i], 370, y, 420, 45, 25, Gold, TextAnchor.MiddleLeft);
                Action(_panel, "PrevPart" + i, "<", 367, y + 44, 74, 67, () => Cycle(slot, -1));
                _labels[i] = Label(_panel, "Choice" + i, "", 441, y + 44, 333, 67, 29, Cream);
                Action(_panel, "NextPart" + i, ">", 774, y + 44, 74, 67, () => Cycle(slot, 1));
            }
            Action(_panel, "Cancel", "취소", 36, 718, 300, 78, Toggle);
            Action(_panel, "Apply", "적용하고 닫기", 367, 718, 481, 78, Apply, true);
            Select(0);
            _panel.gameObject.SetActive(false);
        }

        public void UpdateInsets()
        {
            var size = new Vector2Int(UnityEngine.Device.Screen.width, UnityEngine.Device.Screen.height);
            var safe = UI_SafeAreaPanel.CurrentSafeArea;
            if (size.x <= 0 || size.y <= 0 || (_lastSize == size && _lastArea == safe))
            {
                return;
            }
            _lastArea = safe;
            _lastSize = size;
            (_safe.anchorMin, _safe.anchorMax) = SafeAreaLayout.Calculate(size, safe);
            _safe.anchoredPosition = Vector2.zero;
            _safe.sizeDelta = Vector2.zero;
        }

        public bool ConsumesPointer(Vector2 position, bool pressed, bool held)
        {
            if (pressed)
            {
                _ownsPress = IsOpen || RectTransformUtility.RectangleContainsScreenPoint((RectTransform)_open.transform, position);
            }
            else if (!held)
            {
                _ownsPress = false;
            }
            return _ownsPress || IsOpen;
        }

        private void Select(int hero)
        {
            _hero = hero;
            _portrait.texture = _people[hero];
            for (int i = 0; i < 4; i++)
            {
                _labels[i].text = _parts.Label(i, _model.Get(hero, i));
                _tabs[i].color = i == hero ? Pine : Cream;
                _tabs[i].transform.parent.GetComponent<Image>().color = i == hero ? Gold : Panel;
            }
        }

        private void Cycle(int slot, int direction)
        {
            _model.Cycle(_hero, slot, direction);
            _parts.Render(_model, _hero, _people[_hero], _tick);
            Select(_hero);
        }

        private void ResetHero()
        {
            _model.ResetHero(_hero);
            _parts.Render(_model, _hero, _people[_hero], _tick);
            Select(_hero);
        }

        public void Toggle()
        {
            bool open = !IsOpen;
            if (!open && _model.Draft != _model.Saved)
            {
                _model.Cancel();
                for (int i = 0; i < 4; i++)
                {
                    _parts.Render(_model, i, _people[i], _tick);
                }
            }
            Select(_hero);
            _panel.gameObject.SetActive(open);
            _open.SetActive(!open);
        }

        private void Apply()
        {
            PlayerPrefs.SetString(CloverWardrobe.Preference, _model.Draft);
            PlayerPrefs.Save();
            _model.Apply();
            Toggle();
        }

        private static RectTransform Box(Transform parent, string name, int x, int y, int width, int height)
        {
            var rect = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
            rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.up;
            rect.anchoredPosition = new Vector2(x, -y);
            rect.sizeDelta = new Vector2(width, height);
            return rect;
        }

        private static Text Label(Transform parent, string name, string value, int x, int y, int width, int height,
            int size, Color color, TextAnchor align = TextAnchor.MiddleCenter)
        {
            var text = Box(parent, name, x, y, width, height).gameObject.AddComponent<Text>();
            text.font = UiTypography.Strong;
            text.fontSize = size;
            text.color = color;
            text.alignment = align;
            text.text = value;
            text.raycastTarget = false;
            return text;
        }

        private static Text Action(Transform parent, string name, string caption, int x, int y, int w, int h,
            UnityAction click, bool primary = false)
        {
            var node = Box(parent, name, x, y, w, h);
            var bg = node.gameObject.AddComponent<Image>();
            bg.color = primary ? Gold : Panel;
            var button = node.gameObject.AddComponent<Button>();
            button.targetGraphic = bg;
            button.onClick.AddListener(click);
            return Label(node, "Caption", caption, 0, 0, w, h, 29, primary ? Pine : Cream);
        }
    }
}
