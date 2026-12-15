using SilverPillar.Core;
using Sirenix.OdinInspector;
using Sirenix.Serialization;
using System;
using UnityEngine;

namespace SilverPillar.Projectile
{
    [CreateAssetMenu(fileName = "Hitscan3DType", menuName = "SilverPillar/Projectile/Projectile/Core/Hitscan3DType")]
    public class Hitscan3DType : SaveableScriptableObject
    {
        [OdinSerialize, ShowInInspector]
        private Hitscan3DData m_Hitscan3DData;

        public Hitscan3DData CreateData()
        {
            return m_Hitscan3DData.Clone();
        }
    }

    [Serializable]
    public struct Hitscan3DData
    {
        [OdinSerialize, ShowInInspector]
        private ICachedScore m_Thickness;
        [OdinSerialize, ShowInInspector]
        private ICachedScore m_MaxDistance;

        public Hitscan3DData Clone()
        {
            return new Hitscan3DData {

                m_Thickness = this.m_Thickness.Clone(),
                m_MaxDistance = this.m_MaxDistance.Clone(),

            };
        }
    }
}
