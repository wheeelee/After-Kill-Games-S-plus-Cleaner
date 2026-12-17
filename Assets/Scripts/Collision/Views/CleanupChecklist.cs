using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(CleanupProgress))]
public sealed class CleanupChecklist : MonoBehaviour
{
    private static readonly Color32 TextColor = new(255, 236, 226, 255);
    private static readonly Color32 AccentColor = new(235, 143, 141, 255);

    private CleanupProgress _progress;
    private RectTransform _panel;
    private Text _counter;
    private Text _checkmark;

    private void Start()
    {
        _progress = GetComponent<CleanupProgress>();
        var camera = Camera.main;
        if (camera == null || _progress.TotalCount == 0)
            return;

        _panel = CreateRect("Cleanup Checklist", camera.transform, Vector2.zero, new Vector2(300, 64));
        _panel.localPosition = new Vector3(0.21f, 0.22f, 0.65f);
        _panel.localScale = Vector3.one * 0.0008f;
        _panel.gameObject.AddComponent<Canvas>().renderMode = RenderMode.WorldSpace;

        AddFill(_panel, new Color32(47, 20, 27, 248));
        AddFill(CreateRect("Accent", _panel, new Vector2(-148, 0), new Vector2(4, 64)), AccentColor);

        var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        AddLabel("Текущие задания", font, 13, AccentColor, TextAnchor.MiddleLeft,
            new Vector2(-4, 16), new Vector2(258, 18));
        AddLabel("Отмыть пятна крови", font, 19, TextColor, TextAnchor.MiddleLeft,
            new Vector2(0, -12), new Vector2(210, 24));
        _counter = AddLabel("", font, 19, TextColor, TextAnchor.MiddleRight,
            new Vector2(101, -12), new Vector2(68, 24));

        var boxPosition = new Vector2(-124, -12);
        AddFill(CreateRect("Checkbox Border", _panel, boxPosition, new Vector2(18, 18)), AccentColor);
        AddFill(CreateRect("Checkbox", _panel, boxPosition, new Vector2(14, 14)), new Color32(47, 20, 27, 255));
        _checkmark = AddLabel("×", font, 17, TextColor, TextAnchor.MiddleCenter,
            boxPosition, new Vector2(18, 22));

        _progress.Changed += Refresh;
        Refresh();
    }

    private void OnDestroy()
    {
        if (_progress != null)
            _progress.Changed -= Refresh;
        if (_panel != null)
            Destroy(_panel.gameObject);
    }

    private void Refresh()
    {
        _counter.text = $"{_progress.CleanedCount}/{_progress.TotalCount}";
        _checkmark.enabled = _progress.CleanedCount >= _progress.TotalCount;
    }

    private Text AddLabel(string value, Font font, int fontSize, Color color,
        TextAnchor alignment, Vector2 position, Vector2 size)
    {
        var label = CreateRect("Label", _panel, position, size).gameObject.AddComponent<Text>();
        label.font = font;
        label.fontSize = fontSize;
        label.alignment = alignment;
        label.color = color;
        label.raycastTarget = false;
        label.text = value;
        return label;
    }

    private static void AddFill(RectTransform rect, Color color)
    {
        var fill = rect.gameObject.AddComponent<Image>();
        fill.color = color;
        fill.raycastTarget = false;
    }

    private static RectTransform CreateRect(string name, Transform parent, Vector2 position, Vector2 size)
    {
        var rect = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
        rect.gameObject.layer = parent.gameObject.layer;
        rect.SetParent(parent, false);
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
        return rect;
    }
}
