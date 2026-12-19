using System;
using UnityEngine;

namespace SilverPillar.Core
{
    [Serializable]
    public class InteractionConditionChoosingOption : ChoosingOption<IInteractionCondition>
    {
        public override ChoosingOption<IInteractionCondition> Clone()
        {
            return new InteractionConditionChoosingOption { Value = this.Value.Clone() };
        }

        public override bool Initialize(GameObject gameObj)
        {
            return Value.SetGameObject(gameObj);
        }
    }
}
