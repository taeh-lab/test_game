#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using Merchant.Core;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Merchant.Features.ItemInteraction.Tests
{
    public sealed class ItemWorkbenchTests
    {
        const string ScenePath = "Assets/Merchant/Sandbox/ItemInteraction/P3_ItemInteraction.unity";
        ItemInteractionWorkbench bench;
        Mouse mouse, previousMouse;
        Keyboard keyboard, previousKeyboard;
        InputSettings settings;
        InputSettings.BackgroundBehavior originalBackground;
        InputSettings.EditorInputBehaviorInPlayMode originalEditorInput;
        [UnitySetUp] public IEnumerator Load()
        {
            EditorSceneManager.LoadSceneInPlayMode(ScenePath, new LoadSceneParameters(LoadSceneMode.Single));
            yield return null; yield return null;
            bench = Object.FindFirstObjectByType<ItemInteractionWorkbench>(); Assert.IsNotNull(bench); Assert.IsNotNull(bench.State);
            settings = InputSystem.settings;
            originalBackground = settings.backgroundBehavior; originalEditorInput = settings.editorInputBehaviorInPlayMode;
            settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            previousMouse = Mouse.current; previousKeyboard = Keyboard.current;
            mouse = InputSystem.AddDevice<Mouse>(); keyboard = InputSystem.AddDevice<Keyboard>();
            mouse.MakeCurrent(); keyboard.MakeCurrent();
        }
        [UnityTearDown] public IEnumerator Cleanup()
        {
            if (mouse != null) InputSystem.RemoveDevice(mouse);
            if (keyboard != null) InputSystem.RemoveDevice(keyboard);
            if (previousMouse != null && previousMouse.added) previousMouse.MakeCurrent();
            if (previousKeyboard != null && previousKeyboard.added) previousKeyboard.MakeCurrent();
            if (settings) { settings.backgroundBehavior = originalBackground; settings.editorInputBehaviorInPlayMode = originalEditorInput; }
            yield return null; LogAssert.NoUnexpectedReceived();
        }
        static Vector2 Center(RectTransform rect) => RectTransformUtility.WorldToScreenPoint(null, rect.position);
        ItemSnapshot Item(int index) { Assert.IsTrue(bench.State.TryGet(bench.items[index].instanceId,out var item)); return item; }
        void Drag(int index, Vector2 destination)
        {
            bench.PointerDown(Center(bench.items[index].Rect)); bench.PointerMove(destination); bench.PointerUp(destination);
        }
        IEnumerator MouseFrame(Vector2 position, bool down)
        {
            var value = new MouseState { position = position };
            if (down) value = value.WithButton(MouseButton.Left);
            InputSystem.QueueStateEvent(mouse, value); yield return null; yield return null;
        }
        [UnityTest] public IEnumerator NewInputSystemDrivesStorageAndRetrieval()
        {
            Assert.AreEqual(3, bench.items.Length); Assert.AreEqual(6, bench.State.Capacity);
            var id = bench.items[0].instanceId; var slot = Center(bench.slots[0]);
            yield return MouseFrame(Center(bench.items[0].Rect), true);
            yield return MouseFrame(slot, true); yield return MouseFrame(slot, false);
            Assert.AreEqual(id, bench.State.SlotItem(0)); Assert.AreEqual(ItemLocation.Slot, Item(0).Location);
            var counter = Center(bench.counterArea);
            yield return MouseFrame(slot, true); yield return MouseFrame(counter, true); yield return MouseFrame(counter, false);
            Assert.IsNull(bench.State.SlotItem(0)); Assert.AreEqual(ItemLocation.Counter, Item(0).Location);
        }
        [UnityTest] public IEnumerator OccupiedAndOutOfBoundsDropsRestorePosition()
        {
            var slot = Center(bench.slots[0]); Drag(0, slot);
            var before = bench.items[1].Rect.anchoredPosition; Drag(1, slot);
            Assert.AreEqual(ItemLocation.Counter, Item(1).Location); Assert.AreEqual(before, bench.items[1].Rect.anchoredPosition);
            Drag(0, new Vector2(-500, -500));
            Assert.AreEqual(0, Item(0).Slot); Assert.AreEqual(bench.slots[0].position, bench.items[0].Rect.position);
            yield return null;
        }
        [UnityTest] public IEnumerator EscapeAndDisableCancelWithoutLosingSlot()
        {
            Drag(0, Center(bench.slots[2]));
            bench.PointerDown(Center(bench.items[0].Rect)); bench.PointerMove(Center(bench.counterArea));
            Assert.AreEqual(ItemLocation.Dragging, Item(0).Location);
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.Escape)); yield return null; yield return null;
            Assert.AreEqual(2, Item(0).Slot);
            InputSystem.QueueStateEvent(keyboard, new KeyboardState()); yield return null;
            bench.PointerDown(Center(bench.items[0].Rect)); bench.PointerMove(Center(bench.counterArea)); bench.enabled = false;
            Assert.AreEqual(2, Item(0).Slot); Assert.IsNull(bench.State.DraggingId); bench.enabled = true;
        }
        [UnityTest] public IEnumerator InspectionAndSpriteReplacementPreserveOwnership()
        {
            foreach (var item in bench.items) {
                bench.PointerDown(Center(item.Rect)); bench.PointerUp(Center(item.Rect));
                Assert.IsTrue(bench.InspectionOpen); Assert.AreEqual(item.icon.sprite, bench.inspectionImage.sprite);
                Assert.AreEqual(item.displayName, bench.inspectionTitle.text); bench.CloseInspection();
            }
            bench.items[0].icon.sprite = bench.items[1].icon.sprite;
            bench.InspectItem(bench.items[0].instanceId);
            Assert.AreSame(bench.items[1].icon.sprite, bench.inspectionImage.sprite);
            Assert.AreEqual(ItemLocation.Counter, Item(0).Location); bench.CloseInspection(); yield return null;
        }
        [UnityTest] public IEnumerator CommitEventsAreIndependentOfEffects()
        {
            var messages = new List<DomainEvent>(); bench.Published += messages.Add;
            Drag(0, new Vector2(-500, -500)); Assert.IsEmpty(messages);
            Drag(0, Center(bench.slots[4])); Assert.AreEqual("interaction.stored", messages[0].Name);
            Drag(0, Center(bench.counterArea)); Assert.AreEqual("interaction.retrieved", messages[1].Name);
            Assert.AreEqual(2, messages.Count); Assert.AreEqual(ItemLocation.Counter, Item(0).Location); yield return null;
        }
        [UnityTest] public IEnumerator OverlappingItemsSelectTheTopmostView()
        {
            var point = Center(bench.items[1].Rect); Drag(0, point);
            bench.PointerDown(Center(bench.items[0].Rect)); Assert.AreEqual(bench.items[0].instanceId, bench.SelectedId);
            bench.CancelInteraction(); yield return null;
        }
    }
}
#endif
