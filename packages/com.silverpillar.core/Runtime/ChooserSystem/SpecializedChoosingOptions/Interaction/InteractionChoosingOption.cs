using System;
using UnityEngine;

namespace SilverPillar.Core
{
    [Serializable]
    public class InteractionChoosingOption : ChoosingOption<IInteraction>
    {
        public override ChoosingOption<IInteraction> Clone()
        {
            return new InteractionChoosingOption { Value = Value.Clone() };
        }

        public override bool Initialize(GameObject gameObj)
        {
            return Value.SetSelf(gameObj);
        }
    }
}
