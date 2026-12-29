using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace SilverPillar.DungeonRooms.Tests
{
    public sealed class DungeonRoomFocusLifecycleTests
    {
        private GameObject m_ControllerObject;
        private GameObject m_RoomObject;
        private GameObject m_FirstFocus;
        private GameObject m_SecondFocus;

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            DungeonRoomFocus.ClearFocus();
            Object.Destroy(m_FirstFocus);
            Object.Destroy(m_SecondFocus);
            Object.Destroy(m_ControllerObject);
            Object.Destroy(m_RoomObject);
            yield return null;
        }

        [UnityTest]
        public IEnumerator RegistrationBeforeController_AndReplacementFocus()
        {
            m_FirstFocus = new GameObject("First");
            m_FirstFocus.AddComponent<DungeonRoomFocus>();

            m_ControllerObject = new GameObject("Controller");
            DungeonRoomActivationController controller =
                m_ControllerObject.AddComponent<DungeonRoomActivationController>();
            Assert.That(controller.Focus, Is.EqualTo(m_FirstFocus.transform));

            m_SecondFocus = new GameObject("Second");
            m_SecondFocus.AddComponent<DungeonRoomFocus>();
            Assert.That(controller.Focus, Is.EqualTo(m_SecondFocus.transform));

            m_FirstFocus.SetActive(false);
            Assert.That(controller.Focus, Is.EqualTo(m_SecondFocus.transform));
            m_SecondFocus.SetActive(false);
            Assert.That(controller.Focus, Is.Null);
            yield return null;
        }

        [UnityTest]
        public IEnumerator DisabledController_RestoresOriginalGroupState()
        {
            m_ControllerObject = new GameObject("Controller");
            DungeonRoomActivationController controller =
                m_ControllerObject.AddComponent<DungeonRoomActivationController>();
            m_RoomObject = new GameObject("Room");
            DungeonRoom room = m_RoomObject.AddComponent<DungeonRoom>();
            var group = new GameObject("Group");
            group.transform.SetParent(room.transform);
            group.AddComponent<DungeonRoomActivationGroup>();

            controller.SetUnknownRoomPolicy(DungeonRoomUnknownRoomPolicy.DeactivateAll);
            controller.SetFocus(null);
            controller.SetRooms(new[] { room });
            controller.RefreshNow();
            Assert.That(group.activeSelf, Is.False);

            controller.enabled = false;
            Assert.That(group.activeSelf, Is.True);

            controller.enabled = true;
            controller.RefreshNow();
            Assert.That(group.activeSelf, Is.False);
            yield return null;
        }
    }
}
