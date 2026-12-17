using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(CleanupProgress))]
public sealed class CleanupChecklist : MonoBehaviour
{
    private static readonly Color32 TextColor = new(255, 236, 226, 255);
    private static readonly Color32 AccentColor = new(235, 143, 141, 255);

    private CleanupProgress _progress;
    private RectTransform _panel;
    private (Text Counter, Text Checkmark) _stainRow;
    private (Text Counter, Text Checkmark) _trashRow;

    private void Start()
    {
        _progress = GetComponent<CleanupProgress>();
        var camera = Camera.main;
        if (camera == null || (_progress.TotalCount == 0 && _progress.TrashTotal == 0))
            return;

        bool hasStains = _progress.TotalCount > 0;
        bool hasTrash = _progress.TrashTotal > 0;
        float height = hasStains && hasTrash ? 90 : 64;
        float topRowOffset = (height - 64) / 2;
        _panel = CreateRect("Cleanup Checklist", camera.transform, Vector2.zero, new Vector2(300, height));
        _panel.localPosition = new Vector3(0.21f, 0.22f, 0.65f);
        _panel.localScale = Vector3.one * 0.0008f;
        _panel.gameObject.AddComponent<Canvas>().renderMode = RenderMode.WorldSpace;

        AddFill(_panel, new Color32(47, 20, 27, 248));
        AddFill(CreateRect("Accent", _panel, new Vector2(-148, 0), new Vector2(4, height)), AccentColor);

        var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        AddLabel("Текущие задания", font, 13, AccentColor, TextAnchor.MiddleLeft,
            new Vector2(-4, 16 + topRowOffset), new Vector2(258, 18));
        if (hasStains)
            _stainRow = AddRow("Отмыть пятна крови", font, -12 + topRowOffset);
        if (hasTrash)
            _trashRow = AddRow("Собрать мусор", font, hasStains ? -38 + topRowOffset : -12);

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
        UpdateRow(_stainRow, _progress.CleanedCount, _progress.TotalCount);
        UpdateRow(_trashRow, _progress.TrashCollected, _progress.TrashTotal);
    }

    private static void UpdateRow((Text Counter, Text Checkmark) row, int completed, int total)
    {
        if (row.Counter == null)
            return;

        row.Counter.text = $"{completed}/{total}";
        row.Checkmark.enabled = completed >= total;
    }

    private (Text Counter, Text Checkmark) AddRow(string title, Font font, float y)
    {
        AddLabel(title, font, 19, TextColor, TextAnchor.MiddleLeft,
            new Vector2(0, y), new Vector2(210, 24));
        var counter = AddLabel("", font, 19, TextColor, TextAnchor.MiddleRight,
            new Vector2(101, y), new Vector2(68, 24));

        var boxPosition = new Vector2(-124, y);
        AddFill(CreateRect("Checkbox Border", _panel, boxPosition, new Vector2(18, 18)), AccentColor);
        AddFill(CreateRect("Checkbox", _panel, boxPosition, new Vector2(14, 14)), new Color32(47, 20, 27, 255));
        var checkmark = AddLabel("×", font, 17, TextColor, TextAnchor.MiddleCenter,
            boxPosition, new Vector2(18, 22));
        return (counter, checkmark);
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
