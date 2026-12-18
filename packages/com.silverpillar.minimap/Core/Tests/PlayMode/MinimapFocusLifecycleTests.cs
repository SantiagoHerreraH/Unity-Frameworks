using NUnit.Framework;
using System.Collections;
using System.Reflection;
using UnityEngine;
using UnityEngine.TestTools;

namespace SilverPillar.Minimap.Tests
{
    public sealed class MinimapFocusLifecycleTests
    {
        private GameObject m_ControllerObject;
        private GameObject m_FocusA;
        private GameObject m_FocusB;
        private GameObject m_ViewRoot;

        [UnityTearDown]
        public IEnumerator Cleanup()
        {
            if (m_ViewRoot != null)
            {
                Object.Destroy(m_ViewRoot);
            }

            if (m_FocusA != null)
            {
                Object.Destroy(m_FocusA);
            }

            if (m_FocusB != null)
            {
                Object.Destroy(m_FocusB);
            }

            if (m_ControllerObject != null)
            {
                Object.Destroy(m_ControllerObject);
            }

            yield return null;
        }

        [UnityTest]
        public IEnumerator FocusAndViewCanExistBeforeController()
        {
            Assert.IsNull(MinimapController.ActiveController, "Run this test in an isolated test scene.");

            m_FocusA = new GameObject("Early focus");
            m_FocusA.AddComponent<MinimapFocus>();

            m_ViewRoot = new GameObject("Test canvas", typeof(RectTransform), typeof(Canvas));
            var viewObject = new GameObject("Test minimap", typeof(RectTransform));
            viewObject.transform.SetParent(m_ViewRoot.transform, false);
            var view = viewObject.AddComponent<MinimapView>();

            Assert.IsNull(view.Controller);

            m_ControllerObject = new GameObject("Runtime minimap controller");
            var controller = m_ControllerObject.AddComponent<MinimapController>();

            yield return null;

            Assert.AreSame(controller, MinimapController.ActiveController);
            Assert.AreSame(controller, view.Controller);
            Assert.AreSame(m_FocusA.transform, controller.Focus);

            // Destroy the singleton before either dependent. The successor must bind both.
            Object.Destroy(m_ControllerObject);
            yield return null;

            Assert.IsNull(view.Controller);
            Assert.IsNull(MinimapController.ActiveController);

            m_ControllerObject = new GameObject("Replacement minimap controller");
            controller = m_ControllerObject.AddComponent<MinimapController>();

            yield return null;

            Assert.AreSame(controller, view.Controller);
            Assert.AreSame(m_FocusA.transform, controller.Focus);
        }

        [UnityTest]
        public IEnumerator AutoFocusFlagAndOwnershipAreRespected()
        {
            Assert.IsNull(MinimapController.ActiveController, "Run this test in an isolated test scene.");
            m_ControllerObject = new GameObject("Runtime minimap controller");
            var controller = m_ControllerObject.AddComponent<MinimapController>();

            m_FocusA = new GameObject("First focus");
            var a = m_FocusA.AddComponent<MinimapFocus>();

            m_FocusB = new GameObject("Second focus");
            m_FocusB.SetActive(false);
            var b = m_FocusB.AddComponent<MinimapFocus>();

            var flag = typeof(MinimapFocus).GetField("m_FocusThisOnEnable", BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(flag);
            flag.SetValue(b, false);
            m_FocusB.SetActive(true);

            yield return null;

            Assert.AreSame(a.transform, controller.Focus);
            b.FocusThis();
            Assert.AreSame(b.transform, controller.Focus);

            m_FocusA.SetActive(false);
            Assert.AreSame(b.transform, controller.Focus, "Disabling an old focus must not clear the new focus.");

            m_FocusB.SetActive(false);
            Assert.IsNull(controller.Focus);
            Assert.AreEqual(MinimapController.NoRoom, controller.FocusRoomID);
        }
    }
}
