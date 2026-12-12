using StarterKit.Features.Inventory.UI;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace StarterKit.Features.Overlays.Tests
{
    public sealed class OpenableOverlayTests
    {
        Scene preview;
        [SetUp] public void SetUp() { preview = EditorSceneManager.NewPreviewScene(); }
        [TearDown] public void TearDown() { if (preview.IsValid()) EditorSceneManager.ClosePreviewScene(preview); }
        GameObject Object(string name)
        {
            var go = new GameObject(name, typeof(RectTransform)); SceneManager.MoveGameObjectToScene(go, preview); return go;
        }
        OpenableOverlay Overlay()
        {
            var root = Object("Overlay"); var panel = root.AddComponent<OpenableOverlay>();
            var close = Object("X"); close.transform.SetParent(root.transform, false);
            close.AddComponent<Image>(); panel.closeButton = close.AddComponent<Button>(); root.SetActive(false); return panel;
        }
        [Test] public void ObjectLeftClickOpensOnlyItsTargetAndXDeactivatesThatOverlay()
        {
            var a = Overlay(); var b = Overlay(); var target = Object("Clickable bag").AddComponent<OpenableObject>(); target.overlay = a;
            target.OnPointerClick(new PointerEventData(null) { button = PointerEventData.InputButton.Left });
            Assert.That(a.IsOpen, Is.True); Assert.That(b.IsOpen, Is.False);
            a.closeButton.onClick.Invoke();
            Assert.That(a.gameObject.activeSelf, Is.False); Assert.That(target.gameObject.activeSelf, Is.True);
        }
        [Test] public void RightClickAndDraggingDoNotOpen()
        {
            var panel = Overlay(); var opener = Object("Opener").AddComponent<OpenableObject>(); opener.overlay = panel;
            opener.OnPointerClick(new PointerEventData(null) { button = PointerEventData.InputButton.Right });
            opener.OnPointerClick(new PointerEventData(null) { button = PointerEventData.InputButton.Left, dragging = true });
            Assert.That(panel.IsOpen, Is.False);
        }
        [Test] public void RepeatedOpenClosePreservesOtherButtonListenersAndContent()
        {
            var panel = Overlay(); int clicks = 0; panel.closeButton.onClick.AddListener(() => clicks++);
            var content = Object("Unrelated content"); content.transform.SetParent(panel.transform, false);
            for (int i = 0; i < 3; i++) { panel.Open(); panel.Open(); panel.closeButton.onClick.Invoke(); }
            Assert.That(clicks, Is.EqualTo(3)); Assert.That(content, Is.Not.Null); Assert.That(content.transform.parent, Is.EqualTo(panel.transform));
        }
        [Test] public void ReopeningUsesSameExternalInventoryWithChangesMadeWhileClosed()
        {
            var source = Object("Persistent source").AddComponent<InventorySource>();
            source.Model.AddAuto("first", 2, 2);
            var panel = Overlay(); var viewGo = Object("Inventory view"); viewGo.transform.SetParent(panel.transform, false);
            var widget = viewGo.AddComponent<InventoryWidget>(); widget.source = source; widget.Bind(source.View, source.Commands);
            var model = source.Model;
            panel.Open(); panel.closeButton.onClick.Invoke(); source.Model.AddAuto("second", 1, 1); panel.Open(); widget.Refresh();
            Assert.That(ReferenceEquals(model, source.Model), Is.True);
            Assert.That(widget.Data.Placements.Count, Is.EqualTo(2)); Assert.That(source.Model.OccupiedSlots, Is.EqualTo(5));
            Assert.That(widget.CellCount, Is.EqualTo(25));
        }
        [Test] public void DifferentOpenersCanUseIndependentOverlays()
        {
            var a = Overlay(); var b = Overlay();
            var first = Object("First").AddComponent<OpenableObject>(); first.overlay = a;
            var second = Object("Second").AddComponent<OpenableObject>(); second.overlay = b;
            first.Open(); second.Open(); a.Close();
            Assert.That(a.IsOpen, Is.False); Assert.That(b.IsOpen, Is.True);
        }
    }
}
