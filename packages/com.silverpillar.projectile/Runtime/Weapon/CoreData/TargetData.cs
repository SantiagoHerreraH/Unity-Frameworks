using SilverPillar.Core;
using Sirenix.OdinInspector;
using Sirenix.Serialization;
using System;
using UnityEngine;

namespace SilverPillar.Projectile
{
    public enum TargetType
    {
        Weapon,
        WeaponOwner,
        Custom,
        GameObjectCalculator
    }
    public enum WhenToCalculateProjectileTarget
    {
        OnShoot,
        OnMove
    }
    [Serializable]
    public struct TargetData
    {
        private enum WhoIsSelfInCalculator
        {
            Weapon,
            WeaponOwner,
            Projectile,
            Custom
        }

        [SerializeField]
        private TargetType m_TargetType;

        [SerializeField, ShowIf(nameof(m_TargetType), TargetType.Custom)]
        private GameObject m_Custom;

        [OdinSerialize, ShowIf(nameof(m_TargetType), TargetType.GameObjectCalculator)]
        private IGameObjectCalculator m_GameObjectCalculator;
        private GameObject m_CalculatorCache;
        private bool m_CalculatedOnce;

        [SerializeField, ShowIf(nameof(m_TargetType), TargetType.GameObjectCalculator)]
        private WhoIsSelfInCalculator m_WhoIsSelfInCalculator;

        private bool m_ShowCustomCalculatorSelf => m_TargetType == TargetType.GameObjectCalculator && m_WhoIsSelfInCalculator == WhoIsSelfInCalculator.Custom;
        [SerializeField, ShowIf(nameof(m_ShowCustomCalculatorSelf))]
        private GameObject m_CustomCalculatorSelf;

        private GameObject m_Weapon;
        private GameObject m_WeaponOwner;
        private GameObject m_Projectile;

        public void Initialize(GameObject weapon, GameObject weaponOwner, GameObject projectile)
        {
            bool allright = true;
            if (weapon == null)
            {
                Debug.LogError("");
                allright = false;
            }
            if (weaponOwner == null)
            {
                Debug.LogError("");
                allright = false;
            }
            if (projectile == null)
            {
                Debug.LogError("");
                allright = false;
            }

            if (!allright)
            {
                return;
            }

            m_Weapon = weapon;
            m_WeaponOwner = weaponOwner;
            m_Projectile = projectile;

            if (m_TargetType == TargetType.GameObjectCalculator)
            {
                if (m_GameObjectCalculator == null)
                {
                    Debug.LogError("");
                    return;
                }

                switch (m_WhoIsSelfInCalculator)
                {
                    case WhoIsSelfInCalculator.Weapon:

                        m_GameObjectCalculator.SetGameObject(weapon);
                        break;
                    case WhoIsSelfInCalculator.WeaponOwner:
                        m_GameObjectCalculator.SetGameObject(weaponOwner);
                        break;
                    case WhoIsSelfInCalculator.Custom:
                        if (m_CustomCalculatorSelf == null)
                        {
                            Debug.LogError("");
                            return;
                        }
                        m_GameObjectCalculator.SetGameObject(m_CustomCalculatorSelf);
                        break;
                    default:
                        break;
                }
            }

        }

        public GameObject GetTarget()
        {
            switch (m_TargetType)
            {
                case TargetType.Weapon:
                    return m_Weapon;
                case TargetType.WeaponOwner:
                    return m_WeaponOwner;
                case TargetType.Custom:
                    return m_Custom;
                case TargetType.GameObjectCalculator:

                    if (m_GameObjectCalculator == null)
                    {
                        return null;
                    }
                    else if (!m_CalculatedOnce)
                    {
                        m_CalculatedOnce = true;
                        m_CalculatorCache = m_GameObjectCalculator.CalculateGameObject();
                    }

                    return m_CalculatorCache;

                default:
                    return null;
            }
        }
        public GameObject CalculateTarget()
        {
            switch (m_TargetType)
            {
                case TargetType.Weapon:
                    return m_Weapon;
                case TargetType.WeaponOwner:
                    return m_WeaponOwner;
                case TargetType.Custom:
                    return m_Custom;
                case TargetType.GameObjectCalculator:

                    if (m_GameObjectCalculator == null)
                    {
                        return null;
                    }

                    return m_GameObjectCalculator.CalculateGameObject();

                default:
                    return null;
            }
        }

    }
}
