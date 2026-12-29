using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace SilverPillar.DungeonRooms.Tests
{
    public sealed class DungeonRoomActivationTests
    {
        private readonly List<GameObject> m_Objects = new List<GameObject>();
        private DungeonRoomActivationController m_Controller;
        private DungeonRoom m_A;
        private DungeonRoom m_B;
        private DungeonRoom m_C;
        private DungeonRoomActivationGroup m_GroupA;
        private DungeonRoomActivationGroup m_GroupB;
        private DungeonRoomActivationGroup m_GroupC;
        private Transform m_Focus;

        [SetUp]
        public void SetUp()
        {
            m_Controller = MakeObject("Controller").AddComponent<DungeonRoomActivationController>();
            m_A = MakeRoom("Room A", 0);
            m_B = MakeRoom("Corridor B", 10);
            m_C = MakeRoom("Room C", 20);
            m_B.SetIsCorridor(true);
            // Directed input is symmetrized by the controller.
            m_A.SetNeighbours(new[] { m_B });
            m_B.SetNeighbours(new[] { m_C });
            m_GroupA = MakeGroup(m_A, "A group");
            m_GroupB = MakeGroup(m_B, "B group");
            m_GroupC = MakeGroup(m_C, "C group");
            m_Focus = MakeObject("Focus").transform;
            m_Controller.SetFocus(m_Focus);
            m_Controller.SetRooms(new[] { m_A, m_B, m_C });
        }

        [TearDown]
        public void TearDown()
        {
            for (int i = m_Objects.Count - 1; i >= 0; i--)
            {
                if (m_Objects[i] != null)
                {
                    Object.DestroyImmediate(m_Objects[i]);
                }
            }

            m_Objects.Clear();
        }

        [Test]
        public void CurrentOnly_ChangesRoomAndLeavesRootsActive()
        {
            m_Controller.SetActivationMode(DungeonRoomActivationMode.CurrentRoomOnly);
            m_Controller.RefreshNow();
            Assert.That(m_Controller.CurrentRoom, Is.EqualTo(m_A));
            AssertGroups(true, false, false);

            MoveFocus(20);
            Assert.That(m_Controller.CurrentRoom, Is.EqualTo(m_C));
            AssertGroups(false, false, true);
            Assert.That(m_A.gameObject.activeSelf && m_B.gameObject.activeSelf, Is.True);
        }

        [Test]
        public void Neighbours_UsesUndirectedConnections()
        {
            MoveFocus(20);
            AssertGroups(false, true, true);
            MoveFocus(10);
            AssertGroups(true, true, true);
        }

        [Test]
        public void GraphDistance_UsesCorridorsAsGraphNodes()
        {
            m_Controller.SetActivationMode(DungeonRoomActivationMode.GraphDistance);
            m_Controller.SetGraphDistance(2);
            m_Controller.RefreshNow();
            AssertGroups(true, true, true);

            m_Controller.SetGraphDistance(0);
            m_Controller.RefreshNow();
            AssertGroups(true, false, false);
        }

        [Test]
        public void VisitedMode_PreservesVisitedRoomsUntilReset()
        {
            m_Controller.SetActivationMode(DungeonRoomActivationMode.PreviouslyVisitedRooms);
            m_Controller.RefreshNow();
            MoveFocus(20);
            AssertGroups(true, false, true);

            m_Controller.ResetVisitedRooms();
            m_Controller.RefreshNow();
            AssertGroups(false, false, true);
            Assert.That(m_Controller.HasVisited(m_A), Is.False);
        }

        [Test]
        public void GroupPolicies_OverrideTheRoomSelection()
        {
            m_Controller.SetActivationMode(DungeonRoomActivationMode.AllRooms);
            m_GroupA.SetPolicy(DungeonRoomGroupPolicy.CurrentRoomOnly);
            m_GroupB.SetPolicy(DungeonRoomGroupPolicy.OnceVisited);
            m_GroupC.SetPolicy(DungeonRoomGroupPolicy.AlwaysActive);
            m_Controller.RefreshNow();
            AssertGroups(true, false, true);
            MoveFocus(10);
            AssertGroups(false, true, true);
            MoveFocus(20);
            AssertGroups(false, true, true);
        }

        [Test]
        public void NoRoom_DefaultKeepsLast_AndDeactivateAllClears()
        {
            m_Controller.SetActivationMode(DungeonRoomActivationMode.CurrentRoomOnly);
            m_Controller.RefreshNow();
            MoveFocus(100);
            Assert.That(m_Controller.CurrentRoom, Is.EqualTo(m_A));
            AssertGroups(true, false, false);

            m_Controller.SetUnknownRoomPolicy(DungeonRoomUnknownRoomPolicy.DeactivateAll);
            m_Controller.RefreshNow();
            Assert.That(m_Controller.CurrentRoom, Is.Null);
            AssertGroups(false, false, false);
        }

        [Test]
        public void NoInitialFocus_DefaultFailsOpen()
        {
            m_Controller.SetFocus(null);
            m_Controller.RefreshNow();
            Assert.That(m_Controller.CurrentRoom, Is.Null);
            AssertGroups(true, true, true);
        }

        [Test]
        public void KeepCorridorsActive_OverridesDistance()
        {
            m_Controller.SetActivationMode(DungeonRoomActivationMode.CurrentRoomOnly);
            m_Controller.SetKeepCorridorsActive(true);
            m_Controller.RefreshNow();
            AssertGroups(true, true, false);
        }

        [Test]
        public void ExternalRoomTracking_DoesNotUseFocusPosition()
        {
            m_Controller.SetActivationMode(DungeonRoomActivationMode.CurrentRoomOnly);
            m_Controller.SetExternalRoom(m_C, m_Focus);
            m_Controller.RefreshNow();
            Assert.That(m_Controller.CurrentRoom, Is.EqualTo(m_C));
            AssertGroups(false, false, true);
        }

        [Test]
        public void Replacement_ResetsVisitedAndRestoresOldGroups()
        {
            m_Controller.SetActivationMode(DungeonRoomActivationMode.CurrentRoomOnly);
            m_Controller.RefreshNow();
            AssertGroups(true, false, false);

            DungeonRoom newRoom = MakeRoom("New room", 0);
            DungeonRoomActivationGroup newGroup = MakeGroup(newRoom, "New group");
            m_Controller.SetRooms(new[] { newRoom });
            m_Controller.RefreshNow();

            Assert.That(m_Controller.CurrentRoom, Is.EqualTo(newRoom));
            Assert.That(m_Controller.HasVisited(m_A), Is.False);
            Assert.That(newGroup.gameObject.activeSelf, Is.True);
            AssertGroups(true, true, true);
        }

        [Test]
        public void SharedBoundary_PrefersCurrentRoom()
        {
            m_Controller.RefreshNow();
            MoveFocus(5);
            Assert.That(m_Controller.CurrentRoom, Is.EqualTo(m_A));
            MoveFocus(5.1f);
            Assert.That(m_Controller.CurrentRoom, Is.EqualTo(m_B));
        }

        [Test]
        public void ConcavePolygon_HandlesRotatedRoomAndElevation()
        {
            m_A.SetLocalPolygon(new[]
            {
                new Vector2(0, 0), new Vector2(4, 0), new Vector2(4, 1),
                new Vector2(1, 1), new Vector2(1, 4), new Vector2(0, 4)
            }, -0.5f, 2f);
            m_A.transform.SetPositionAndRotation(new Vector3(3, 5, 2), Quaternion.Euler(0, 90, 0));
            Assert.That(m_A.Contains(m_A.transform.TransformPoint(new Vector3(0.5f, 1, 3))), Is.True);
            Assert.That(m_A.Contains(m_A.transform.TransformPoint(new Vector3(2, 1, 2))), Is.False);
            Assert.That(m_A.Contains(m_A.transform.TransformPoint(new Vector3(0.5f, 3, 3))), Is.False);
        }

        [Test]
        public void FocusUnderManagedGroup_IsNotDeactivated()
        {
            m_Controller.SetActivationMode(DungeonRoomActivationMode.CurrentRoomOnly);
            m_Focus.SetParent(m_GroupC.transform, true);
            m_Controller.RefreshNow();
            AssertGroups(true, false, true);
        }

        [Test]
        public void RoomChangeEvent_OnlyFiresOnActualChange()
        {
            int calls = 0;
            m_Controller.CurrentRoomChanged.AddListener(_ => calls++);
            m_Controller.RefreshNow();
            m_Controller.RefreshNow();
            MoveFocus(10);
            m_Controller.RefreshNow();
            Assert.That(calls, Is.EqualTo(2));
        }

        private GameObject MakeObject(string name)
        {
            var obj = new GameObject(name);
            m_Objects.Add(obj);
            return obj;
        }

        private DungeonRoom MakeRoom(string name, float x)
        {
            GameObject obj = MakeObject(name);
            obj.transform.position = new Vector3(x, 0, 0);
            DungeonRoom room = obj.AddComponent<DungeonRoom>();
            room.SetLocalBox(Vector3.zero, new Vector3(10, 4, 10));
            return room;
        }

        private DungeonRoomActivationGroup MakeGroup(DungeonRoom room, string name)
        {
            GameObject obj = MakeObject(name);
            obj.transform.SetParent(room.transform, false);
            return obj.AddComponent<DungeonRoomActivationGroup>();
        }

        private void MoveFocus(float x)
        {
            m_Focus.position = new Vector3(x, 0, 0);
            m_Controller.RefreshNow();
        }

        private void AssertGroups(bool a, bool b, bool c)
        {
            Assert.That(m_GroupA.gameObject.activeSelf, Is.EqualTo(a), "Room A");
            Assert.That(m_GroupB.gameObject.activeSelf, Is.EqualTo(b), "Room B");
            Assert.That(m_GroupC.gameObject.activeSelf, Is.EqualTo(c), "Room C");
        }
    }
}
