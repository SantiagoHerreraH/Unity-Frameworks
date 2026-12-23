using SilverPillar.Core;
using UnityEngine;

namespace SilverPillar.Animation
{
    [CreateAssetMenu(fileName = "ActionAnimationClipType", menuName = "SilverPillar/Animation/ActionAnimationClipType")]
    public class ActionAnimationClipType : SaveableScriptableObject
    {
        [SerializeField]
        private ActionAnimationClipData m_Data = new();

        public ActionAnimationClipData Clone()
        {
            return new ActionAnimationClipData(m_Data);
        }

        public void CopyTo(ref ActionAnimationClipData outData)
        {
            // Never mutate the asset's data, even if the destination aliases it.
            if (outData == null || ReferenceEquals(outData, m_Data))
            {
                outData = Clone();
                return;
            }

            // Reuse the destination and its list capacities whenever possible.
            outData.CopyFrom(m_Data);
        }
    }
}
