using SilverPillar.Core;
using Sirenix.OdinInspector;
using Sirenix.Serialization;
using System;
using UnityEngine;

namespace SilverPillar.Projectile
{
    [CreateAssetMenu(fileName = "RedirectionType", menuName = "SilverPillar/Projectile/Projectile/Core/RedirectionType")]
    public class RedirectionType : SaveableScriptableObject
    {
        [OdinSerialize, ShowInInspector]
        private IRedirect3D m_Redirect;
        public Vector3 Redirect(GameObject gameObjectRedirected, Vector3 currentWorldDirection, RaycastHit hit)
        {
            return m_Redirect.Redirect(gameObjectRedirected, currentWorldDirection, hit);
        }
    }

    public interface IRedirect3D
    {
        public Vector3 Redirect(GameObject gameObjectRedirected, Vector3 currentWorldDirection, RaycastHit hit);
    }

    [Serializable]
    public class ReflectRedirect : IRedirect3D
    {
        public Vector3 Redirect(GameObject gameObjectRedirected, Vector3 currentWorldDirection, RaycastHit hit)
        {
            return Vector3.Reflect(currentWorldDirection, hit.normal);
        }
    }

    [Serializable]
    public class ReturnRedirect : IRedirect3D
    {
        public Vector3 Redirect(GameObject gameObjectRedirected, Vector3 currentWorldDirection, RaycastHit hit)
        {
            return currentWorldDirection;
        }
    }

    [Serializable]
    public class NormalRedirect : IRedirect3D
    {
        public Vector3 Redirect(GameObject gameObjectRedirected, Vector3 currentWorldDirection, RaycastHit hit)
        {
            return hit.normal;
        }
    }

    [Serializable]
    public class RandomScatterRedirect : IRedirect3D
    {
        [OdinSerialize, ShowInInspector, Tooltip("If null or can't be set on redirected gameobject, its value will be 0")]
        private ICachedScore m_MaxSpreadAngle;
        public Vector3 Redirect(GameObject gameObjectRedirected, Vector3 currentWorldDirection, RaycastHit hit)
        {
            float maxSpreadAngle = 0;

            if (m_MaxSpreadAngle.SetGameObject(gameObjectRedirected))
            {
                maxSpreadAngle = m_MaxSpreadAngle.CalculateScore();
            }

            Vector3 reflection = Vector3.Reflect(currentWorldDirection, hit.normal);
            return Quaternion.Euler(
                UnityEngine.Random.Range(-maxSpreadAngle, maxSpreadAngle),
                UnityEngine.Random.Range(-maxSpreadAngle, maxSpreadAngle),
                UnityEngine.Random.Range(-maxSpreadAngle, maxSpreadAngle)
            ) * reflection;
        }
    }

    [Serializable]
    public class SurfaceSlideRedirect : IRedirect3D
    {
        public Vector3 Redirect(GameObject gameObjectRedirected, Vector3 currentWorldDirection, RaycastHit hit)
        {
            return Vector3.ProjectOnPlane(currentWorldDirection, hit.normal).normalized;
        }
    }

}
