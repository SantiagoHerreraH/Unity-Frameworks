using SilverPillar.Core;
using Sirenix.OdinInspector;
using Sirenix.Serialization;
using System;
using UnityEngine;

namespace SilverPillar.Projectile
{
    [CreateAssetMenu(fileName = "ScaleType", menuName = "SilverPillar/Projectile/Projectile/Core/ScaleType")]
    public class ScaleType : SaveableScriptableObject
    {
        [OdinSerialize, ShowInInspector]
        private ScaleData m_ScaleData;

        public ScaleData CreateData()
        {
            return m_ScaleData.Clone();
        }
    }

    [Serializable]
    public struct ScaleData
    {
        [OdinSerialize, ShowInInspector, Tooltip("If null, will keep scale throughout")]
        private ICachedScore m_ScaleMultiplier;

        public ScaleData Clone()
        {
            return new ScaleData
            {
                m_ScaleMultiplier = this.m_ScaleMultiplier.Clone()
            };
        }
    }
}
