using StarterKit.Features.Inventory.Placement;
using System.Reflection;
using StarterKit.Features.Inventory.UI;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;

namespace StarterKit.Features.Inventory.Tests
{
    public sealed class WidgetTests
    {
        Scene temporary;
        [SetUp] public void SetUp()
        {
            temporary = EditorSceneManager.NewPreviewScene();
        }
        [TearDown] public void TearDown()
        {
            if (temporary.IsValid()) EditorSceneManager.ClosePreviewScene(temporary);
        }
        InventoryWidget Widget(GridInventory model, float cellSize = 40)
        {
            var root = new GameObject("Widget", typeof(RectTransform));
            SceneManager.MoveGameObjectToScene(root, temporary);
            var widget = root.AddComponent<InventoryWidget>();
            widget.style.cellSize = cellSize;
            widget.Bind(model, model);
            return widget;
        }
        Transform Layer(InventoryWidget widget, string layer) => widget.transform.Find("Widget Generated/Viewport/" + layer);

        [Test] public void OneWidgetTypeBuildsFiveByFiveAndEightByFourFromData()
        {
            var five = Widget(new GridInventory("five", 5, 5));
            var eight = Widget(new GridInventory("eight", 8, 4));
            Assert.That(five.CellCount, Is.EqualTo(25)); Assert.That(eight.CellCount, Is.EqualTo(32));
            foreach (var cell in five.GetComponentsInChildren<InventoryCell>())
                Assert.That(((RectTransform)cell.transform).rect.size, Is.EqualTo(new Vector2(40, 40)));
        }
        [Test] public void SameSourceUpdatesTwoViewsAndOnePlacementIsOneForegroundObject()
        {
            var model = new GridInventory("shared", 5, 5); var a = Widget(model); var b = Widget(model, 32);
            model.AddAt("two-by-two", 2, 2, 0, 0);
            Assert.That(Layer(a, "Placement Layer").childCount, Is.EqualTo(1));
            Assert.That(Layer(b, "Placement Layer").childCount, Is.EqualTo(1));
            Assert.That(((RectTransform)Layer(a, "Placement Layer").GetChild(0)).rect.size, Is.EqualTo(new Vector2(84, 84)));
            model.Move("two-by-two", 2, 2);
            Assert.That(((RectTransform)Layer(b, "Placement Layer").GetChild(0)).anchoredPosition, Is.EqualTo(new Vector2(72, -72)));
        }
        [Test] public void ClosingViewKeepsSourceAndReopeningRefreshesMissedChanges()
        {
            var model = new GridInventory("shared", 5, 5); var widget = Widget(model);
            model.AddAuto("a", 1, 1);
            // EditMode does not dispatch runtime MonoBehaviour lifecycle messages automatically.
            typeof(InventoryWidget).GetMethod("OnDisable", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(widget, null);
            widget.gameObject.SetActive(false);
            model.AddAuto("b", 1, 1);
            Assert.That(model.Placements.Count, Is.EqualTo(2));
            Assert.That(Layer(widget, "Placement Layer").childCount, Is.EqualTo(1));
            widget.gameObject.SetActive(true);
            typeof(InventoryWidget).GetMethod("OnEnable", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(widget, null);
            Assert.That(Layer(widget, "Placement Layer").childCount, Is.EqualTo(2));
        }
        [Test] public void RebindUnsubscribesOldSource()
        {
            var old = new GridInventory("old", 5, 5); var current = new GridInventory("current", 8, 4);
            var widget = Widget(old); current.AddAuto("entry", 1, 1); widget.Bind(current, current);
            var before = Layer(widget, "Placement Layer").GetChild(0).GetEntityId();
            old.AddAuto("old-change", 1, 1);
            Assert.That(Layer(widget, "Placement Layer").GetChild(0).GetEntityId(), Is.EqualTo(before));
            Assert.That(widget.CellCount, Is.EqualTo(32));
        }
        [Test] public void PixelStyleChangesRebuildViewWithoutChangingCapacityOrPlacements()
        {
            var model = new GridInventory("source", 5, 5); model.AddAuto("a", 2, 2);
            var widget = Widget(model); long version = model.Version;
            widget.style.cellSize = 56; widget.style.gap = 6; widget.Refresh();
            Assert.That(widget.CellCount, Is.EqualTo(25));
            Assert.That(((RectTransform)Layer(widget, "Placement Layer").GetChild(0)).rect.size, Is.EqualTo(new Vector2(118, 118)));
            Assert.That(model.Version, Is.EqualTo(version)); Assert.That(model.OccupiedSlots, Is.EqualTo(4));
        }
        [Test] public void DragPreservesGrabbedCellOffsetAndCancellingChangesNothing()
        {
            var source = new GridInventory("source", 5, 5); var target = new GridInventory("target", 8, 4);
            source.AddAt("entry", 2, 2, 0, 0);
            var a = Widget(source); var b = Widget(target);
            var root = new GameObject("Interaction scope", typeof(RectTransform));
            SceneManager.MoveGameObjectToScene(root, temporary);
            var drag = root.AddComponent<InventoryDragSession>(); drag.dragRoot = (RectTransform)root.transform;
            a.dragSession = b.dragSession = drag;
            var pointer = new PointerEventData(null) { pointerId = -1, position = Vector2.zero };
            drag.Begin(a, 6, pointer); drag.Preview(b, 11);
            Assert.That(source.OccupiedSlots, Is.EqualTo(4)); Assert.That(target.OccupiedSlots, Is.Zero);
            drag.Cancel(); Assert.That(source.OccupiedSlots, Is.EqualTo(4));
            drag.Begin(a, 6, pointer); drag.RotateHeld(); drag.RotateHeld(); drag.Drop(b, 11, -1);
            Assert.That(source.OccupiedSlots, Is.Zero);
            Assert.That(target.TryGetAt(2, 0, out var p), Is.True); Assert.That(p.Key, Is.EqualTo("entry"));
            Assert.That(drag.Active, Is.False);
        }
    }
}
