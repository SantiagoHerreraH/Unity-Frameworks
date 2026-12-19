using System;
using UnityEngine;

namespace SilverPillar.Core
{
    [Serializable]
    public class CachedConditionChoosingOption : ChoosingOption<ICachedCondition>
    {
        public override bool Initialize(GameObject gameObj)
        {
            return Value.SetGameObject(gameObj);
        }

        public override ChoosingOption<ICachedCondition> Clone()
        {
            return new CachedConditionChoosingOption { Value = this.Value.Clone() };
        }
    }
}
