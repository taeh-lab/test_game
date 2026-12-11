using System;
using System.Collections.Generic;
using Merchant.Core;
using NUnit.Framework;
using UnityEngine;

namespace Merchant.Features.ItemInteraction.Tests
{
    public sealed class InteractionStateTests
    {
        InteractionState state;
        List<DomainEvent> events;
        [SetUp] public void Setup()
        {
            state = new InteractionState(6); events = new List<DomainEvent>(); state.Published += events.Add;
            Assert.IsTrue(state.Register("a", "sword").Success);
            Assert.IsTrue(state.Register("b", "gem").Success);
            Assert.IsTrue(state.Register("c", "letter").Success);
        }
        ItemSnapshot Item(string id) { Assert.IsTrue(state.TryGet(id, out var item)); return item; }
        void Store(string id, int slot) { Assert.IsTrue(state.BeginDrag(id).Success); Assert.IsTrue(state.DropInSlot(slot).Success); }
        [Test] public void RegistrationRejectsMissingAndDuplicateIdentity()
        {
            Assert.AreEqual("invalid_item", state.Register("", "gem").Code);
            Assert.AreEqual("invalid_item", state.Register("d", null).Code);
            Assert.AreEqual("duplicate_item", state.Register("a", "different").Code);
            Assert.AreEqual("sword", Item("a").DefinitionId);
        }
        [Test] public void OnlyOneDragCanOwnThePointer()
        {
            state.BeginDrag("a"); Assert.AreEqual("busy", state.BeginDrag("b").Code);
            Assert.AreEqual(ItemLocation.Counter, Item("b").Location);
            Assert.AreEqual("busy", state.Inspect("b").Code); Assert.IsEmpty(events);
        }
        [Test] public void OccupiedDropRollsBackCounterWithoutACommitEvent()
        {
            Store("a", 0); events.Clear(); state.BeginDrag("b");
            Assert.AreEqual("slot_occupied", state.DropInSlot(0).Code);
            Assert.AreEqual("a", state.SlotItem(0)); Assert.AreEqual(ItemLocation.Counter, Item("b").Location);
            Assert.IsNull(state.DraggingId); Assert.IsEmpty(events);
        }
        [Test] public void OccupiedDropRestoresOriginalSlot()
        {
            Store("a", 0); Store("b", 1); events.Clear(); state.BeginDrag("a");
            Assert.AreEqual(0, state.ReservedSlot); Assert.IsNull(state.SlotItem(0));
            Assert.IsFalse(state.DropInSlot(1).Success);
            Assert.AreEqual("a", state.SlotItem(0)); Assert.AreEqual("b", state.SlotItem(1)); Assert.IsEmpty(events);
        }
        [TestCase(-1)] [TestCase(6)] public void InvalidSlotRollsBackAndEndsDrag(int index)
        {
            Store("a", 3); events.Clear(); state.BeginDrag("a");
            Assert.AreEqual("invalid_slot", state.DropInSlot(index).Code);
            Assert.AreEqual(3, Item("a").Slot); Assert.IsNull(state.DraggingId); Assert.IsEmpty(events);
        }
        [Test] public void CancelRestoresOwnershipWithoutPublishingSuccess()
        {
            Store("a", 2); events.Clear(); state.BeginDrag("a"); Assert.IsTrue(state.Cancel().Success);
            Assert.AreEqual("a", state.SlotItem(2)); Assert.IsEmpty(events);
            Assert.AreEqual("not_dragging", state.DropOnCounter().Code);
        }
        [Test] public void SlotTransferAndRetrievalHaveOneOwnerAndOneCommitEach()
        {
            Store("a", 0); state.BeginDrag("a"); state.DropInSlot(4);
            Assert.IsNull(state.SlotItem(0)); Assert.AreEqual("a", state.SlotItem(4));
            state.BeginDrag("a"); state.DropOnCounter(); Assert.IsNull(state.SlotItem(4));
            Assert.AreEqual(ItemLocation.Counter, Item("a").Location);
            CollectionAssert.AreEqual(new[]{"interaction.stored","interaction.stored","interaction.retrieved"}, events.ConvertAll(e=>e.Name));
            Assert.AreEqual(3, new HashSet<string>(events.ConvertAll(e=>e.EventId)).Count);
        }
        [Test] public void ReturningToSameSlotDoesNotPublishAnotherStore()
        {
            Store("a", 2); events.Clear(); state.BeginDrag("a"); state.DropInSlot(2);
            Assert.AreEqual("a", state.SlotItem(2)); Assert.IsEmpty(events);
        }
        [Serializable] sealed class Payload { public string instanceId, definitionId, from, to; }
        [Test] public void InspectPayloadPreservesIdentityAndDoesNotChangeLocation()
        {
            const string id = "quote\"slash\\line\n"; state.Register(id, "doc");
            Assert.IsTrue(state.Inspect(id).Success); var message = events[0];
            var payload = JsonUtility.FromJson<Payload>(message.PayloadJson);
            Assert.AreEqual(id, payload.instanceId); Assert.AreEqual("doc", payload.definitionId);
            Assert.AreEqual("counter", payload.from); Assert.AreEqual(payload.from, payload.to);
            Assert.AreEqual(1, message.SchemaVersion); Assert.AreEqual(ItemLocation.Counter, Item(id).Location);
        }
        [Test] public void RepeatedMixedOperationsNeverDuplicateOwnership()
        {
            var random = new System.Random(31); var ids = new[]{"a","b","c"};
            for (int n = 0; n < 400; n++) {
                switch(random.Next(5)) {
                    case 0: state.BeginDrag(ids[random.Next(3)]); break;
                    case 1: state.DropInSlot(random.Next(-1, 7)); break;
                    case 2: state.DropOnCounter(); break;
                    case 3: state.Cancel(); break;
                    default: state.Inspect(ids[random.Next(3)]); break;
                }
                int dragging = 0;
                foreach(var id in ids) {
                    var item = Item(id); int count = 0;
                    for(int i=0;i<6;i++) if(state.SlotItem(i)==id) { count++; Assert.AreEqual(i,item.Slot); }
                    Assert.AreEqual(item.Location==ItemLocation.Slot?1:0,count);
                    if(item.Location==ItemLocation.Dragging) { dragging++; Assert.AreEqual(id,state.DraggingId); }
                }
                Assert.AreEqual(state.DraggingId==null?0:1,dragging);
            }
        }
    }
}
