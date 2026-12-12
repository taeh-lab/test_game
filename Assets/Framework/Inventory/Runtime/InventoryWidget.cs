using System;
using System.Collections.Generic;
using StarterKit.Features.Inventory.Placement;
using UnityEngine;
using UnityEngine.UI;

namespace StarterKit.Features.Inventory.UI
{
    [Serializable] public sealed class InventoryWidgetStyle
    {
        [Min(16)] public float cellSize = 48;
        [Min(0)] public float gap = 4;
        [Min(0)] public float minimumWidth = 240;
        public Color empty = new Color(.12f, .17f, .22f);
        public Color foreground = new Color(.2f, .5f, .55f);
        public Color selected = new Color(1f, .73f, .25f);
        public Color valid = new Color(.15f, .9f, .45f, .5f);
        public Color invalid = new Color(1f, .2f, .2f, .55f);
    }

    public sealed class InventoryWidget : MonoBehaviour
    {
        public InventorySource source;
        public MonoBehaviour visualResolver;
        public InventoryDragSession dragSession;
        public Font displayFont;
        public string title = "Inventory";
        public InventoryWidgetStyle style = new InventoryWidgetStyle();
        public bool showToolbar = true;
        [SerializeField] RectTransform generated, gridRoot, slotsRoot, placementsRoot, previewRoot;
        [SerializeField] Text header, status;
        [SerializeField] List<InventoryCell> cells = new List<InventoryCell>();
        [SerializeField] List<Button> toolbar = new List<Button>();
        [SerializeField] int builtColumns, builtRows;
        [SerializeField] float builtCellSize, builtGap, builtMinimumWidth;
        [SerializeField] bool builtToolbar;
        IReadOnlyGridInventory data;
        IInventoryCommands commands;
        IInventoryVisualResolver visuals;
        bool subscribed;
        string selected;
        string message = "Drag to move. Click to select. R rotates while dragging. Esc cancels.";
        public IReadOnlyGridInventory Data => data;
        public IInventoryCommands Commands => commands;
        public string Selected => selected;
        public float Pitch => style.cellSize + style.gap;
        public int CellCount => cells.Count;

        void Awake()
        {
            // Edit previews contain serialized graphics, but runtime button callbacks are rebuilt.
            if (Application.isPlaying && generated) { RemoveGenerated(generated.gameObject); generated = null; cells.Clear(); }
        }

        void OnEnable()
        {
            if (data == null && source) Bind(source.View, source.Commands);
            else { Subscribe(); Refresh(); }
        }
        void OnDisable() { Unsubscribe(); if (dragSession && dragSession.Origin == this) dragSession.Cancel(); }
        void OnDestroy() { Unsubscribe(); }

        public void Bind(IReadOnlyGridInventory view, IInventoryCommands requests, IInventoryVisualResolver resolver = null)
        {
            if (dragSession && dragSession.Origin == this) dragSession.Cancel();
            Unsubscribe(); data = view; commands = requests; visuals = resolver ?? visualResolver as IInventoryVisualResolver; selected = null;
            Subscribe(); Refresh();
        }
        void Subscribe() { if (!subscribed && data != null && isActiveAndEnabled) { data.Changed += Refresh; subscribed = true; } }
        void Unsubscribe() { if (subscribed && data != null) data.Changed -= Refresh; subscribed = false; }
        public InventoryVisual Visual(string key) => visuals == null ? new InventoryVisual(key, null, style.foreground) : visuals.Resolve(key);
        public Vector2 FootprintSize(int width, int height) => new Vector2(width * style.cellSize + (width - 1) * style.gap, height * style.cellSize + (height - 1) * style.gap);

        public void Refresh()
        {
            if (data == null) { if (generated) generated.gameObject.SetActive(false); return; }
            if (!generated || builtColumns != data.Layout.Columns || builtRows != data.Layout.Rows
                || !Mathf.Approximately(builtCellSize, style.cellSize) || !Mathf.Approximately(builtGap, style.gap)
                || !Mathf.Approximately(builtMinimumWidth, style.minimumWidth) || builtToolbar != showToolbar) Build();
            generated.gameObject.SetActive(true);
            if (selected != null && !data.TryGet(selected, out _)) selected = null;
            header.text = title + "  " + data.Layout.Columns + " x " + data.Layout.Rows;
            for (int i = placementsRoot.childCount - 1; i >= 0; i--) RemoveGenerated(placementsRoot.GetChild(i).gameObject);
            foreach (var cell in cells) if (cell) cell.GetComponent<Image>().color = style.empty;
            foreach (var button in toolbar) if (button) button.interactable = commands != null;
            if (toolbar.Count == 5)
            {
                bool hasSelection = selected != null && data.TryGet(selected, out _);
                toolbar[2].interactable = commands != null && data.CanUndoSort;
                toolbar[3].interactable = commands != null && hasSelection;
                toolbar[4].interactable = commands != null && hasSelection && data.TryGet(selected, out var active) && active.CanRotate && !active.Pinned;
                toolbar[3].GetComponentInChildren<Text>().text = hasSelection && data.TryGet(selected, out var pin) && pin.Pinned ? "Unpin" : "Pin";
            }
            foreach (var p in data.Placements)
            {
                var visual = Visual(p.Key);
                var rect = Box("Placement " + p.Key, placementsRoot, Vector2.zero, FootprintSize(p.Width, p.Height), p.Key == selected ? style.selected : visual.Color, false);
                TopLeft(rect); rect.anchoredPosition = new Vector2(p.X * Pitch, -p.Y * Pitch);
                if (visual.Icon)
                {
                    var image = Box("Icon", rect, Vector2.zero, rect.sizeDelta - Vector2.one * 6, Color.white, false).GetComponent<Image>();
                    image.sprite = visual.Icon; image.preserveAspect = true;
                    if (p.Rotated) { image.rectTransform.sizeDelta = new Vector2(rect.sizeDelta.y - 6, rect.sizeDelta.x - 6); image.rectTransform.localRotation = Quaternion.Euler(0, 0, -90); }
                }
                var itemText = Label("Label", rect, (p.Pinned ? "[PIN] " : "") + visual.Label, Vector2.zero, rect.sizeDelta - Vector2.one * 6, 14);
                if (displayFont) itemText.font = displayFont;
            }
            Report(message);
        }
        public void Report(string text)
        {
            message = text;
            if (status && data != null) status.text = data.OccupiedSlots + "/" + data.Layout.SlotIds.Count + " cells | " + data.Placements.Count + " entries\n" + text;
        }
        public void Select(string key) { selected = key; Refresh(); }
        public void Click(int slot)
        {
            if (data == null || commands == null || (dragSession && dragSession.Active)) return;
            int x = slot % data.Layout.Columns, y = slot / data.Layout.Columns;
            if (data.TryGetAt(x, y, out var p)) { selected = p.Key; Report("Selected: " + Visual(p.Key).Label); Refresh(); }
            else if (selected != null) { var result = commands.Move(selected, x, y); Report("Move: " + result); }
        }
        public void SortByArea() { if (commands != null) Report("Sort: " + commands.Sort()); }
        public void SortByLabel()
        {
            if (commands != null) Report("Sort: " + commands.Sort(Comparer<GridPlacement>.Create((a, b) => StringComparer.Ordinal.Compare(Visual(a.Key).Label, Visual(b.Key).Label))));
        }
        public void Undo() { if (commands != null) Report("Undo: " + commands.UndoSort()); }
        public void Pin() { if (selected != null && commands != null) Report("Pin: " + commands.TogglePin(selected)); }
        public void Rotate()
        {
            if (selected != null && data.TryGet(selected, out var p) && commands != null) Report("Rotate: " + commands.Move(selected, p.X, p.Y, true));
        }

        public void ShowPreview(int x, int y, int width, int height, bool valid)
        {
            ClearPreview();
            var rect = Box("Drop preview", previewRoot, Vector2.zero, FootprintSize(width, height), valid ? style.valid : style.invalid, false);
            TopLeft(rect); rect.anchoredPosition = new Vector2(x * Pitch, -y * Pitch);
        }
        public void ClearPreview() { if (previewRoot) for (int i = previewRoot.childCount - 1; i >= 0; i--) RemoveGenerated(previewRoot.GetChild(i).gameObject); }

        void Build()
        {
            if (style.cellSize < 16 || style.gap < 0) throw new InvalidOperationException("Invalid widget style.");
            if (generated) RemoveGenerated(generated.gameObject);
            cells.Clear(); toolbar.Clear(); builtColumns = data.Layout.Columns; builtRows = data.Layout.Rows;
            builtCellSize = style.cellSize; builtGap = style.gap; builtMinimumWidth = style.minimumWidth; builtToolbar = showToolbar;
            Vector2 size = FootprintSize(builtColumns, builtRows);
            float panelWidth = Mathf.Max(size.x, style.minimumWidth);
            var owner = (RectTransform)transform; owner.sizeDelta = new Vector2(panelWidth + 24, size.y + 150);
            generated = Rect("Widget Generated", transform, Vector2.zero, owner.sizeDelta);
            var background = generated.gameObject.AddComponent<Image>(); background.color = new Color(.045f, .065f, .095f, .98f);
            header = Label("Title", generated, title, new Vector2(0, owner.sizeDelta.y / 2 - 24), new Vector2(panelWidth, 38), 20);
            gridRoot = Rect("Viewport", generated, new Vector2((size.x - panelWidth) / 2, 0), size);
            slotsRoot = Rect("Slot Layer", gridRoot, Vector2.zero, size); TopLeft(slotsRoot); slotsRoot.anchoredPosition = Vector2.zero;
            placementsRoot = Rect("Placement Layer", gridRoot, Vector2.zero, size); TopLeft(placementsRoot); placementsRoot.anchoredPosition = Vector2.zero;
            previewRoot = Rect("Selection Preview Layer", gridRoot, Vector2.zero, size); TopLeft(previewRoot); previewRoot.anchoredPosition = Vector2.zero;
            for (int y = 0; y < builtRows; y++) for (int x = 0; x < builtColumns; x++)
            {
                var rect = Box("Slot " + (y * builtColumns + x), slotsRoot, Vector2.zero, Vector2.one * style.cellSize, style.empty, true);
                TopLeft(rect); rect.anchoredPosition = new Vector2(x * Pitch, -y * Pitch);
                var cell = rect.gameObject.AddComponent<InventoryCell>(); cell.widget = this; cell.index = y * builtColumns + x; cells.Add(cell);
            }
            if (displayFont) header.font = displayFont;
            status = Label("Status", generated, "", new Vector2(0, -owner.sizeDelta.y / 2 + 31), new Vector2(panelWidth, 54), 12);
            if (showToolbar)
            {
                string[] names = { "Size", "Name", "Undo", "Pin", "Turn" };
                Action[] actions = { SortByArea, SortByLabel, Undo, Pin, Rotate };
                float step = panelWidth / names.Length;
                for (int i = 0; i < names.Length; i++)
                {
                    var rect = Box(names[i], generated, new Vector2(-panelWidth / 2 + step * (i + .5f), owner.sizeDelta.y / 2 - 57), new Vector2(step - 3, 25), new Color(.18f, .25f, .32f), true);
                    var button = rect.gameObject.AddComponent<Button>(); button.targetGraphic = rect.GetComponent<Image>();
                    toolbar.Add(button);
                    int index = i; button.onClick.AddListener(() => actions[index]());
                    Label("Label", rect, names[i], Vector2.zero, rect.sizeDelta, 12);
                }
            }
        }

        static void TopLeft(RectTransform r) { r.anchorMin = r.anchorMax = r.pivot = new Vector2(0, 1); }
        [ContextMenu("Refresh widget preview")]
        void RefreshPreview() { if (source) Bind(source.View, source.Commands, visuals); else Refresh(); }
        internal static void RemoveGenerated(GameObject go)
        {
            go.SetActive(false);
            if (Application.isPlaying) Destroy(go); else DestroyImmediate(go);
        }
        public static RectTransform Rect(string name, Transform parent, Vector2 position, Vector2 size)
        {
            var r = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>(); r.SetParent(parent, false);
            r.anchorMin = r.anchorMax = r.pivot = new Vector2(.5f, .5f); r.anchoredPosition = position; r.sizeDelta = size; return r;
        }
        public static RectTransform Box(string name, Transform parent, Vector2 position, Vector2 size, Color color, bool raycast)
        {
            var r = Rect(name, parent, position, size); var image = r.gameObject.AddComponent<Image>(); image.color = color; image.raycastTarget = raycast; return r;
        }
        public static Text Label(string name, Transform parent, string text, Vector2 position, Vector2 size, int fontSize)
        {
            var label = Rect(name, parent, position, size).gameObject.AddComponent<Text>();
            label.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"); label.text = text; label.fontSize = fontSize;
            label.color = new Color(.95f, .97f, 1); label.alignment = TextAnchor.MiddleCenter; label.raycastTarget = false; return label;
        }
    }
}
