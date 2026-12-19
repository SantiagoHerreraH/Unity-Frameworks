using System;
using UnityEngine;

namespace SilverPillar.Core
{
    [Serializable]
    public class CachedGameActionChoosingOption : ChoosingOption<ICachedGameAction>
    {
        public override bool Initialize(GameObject gameObj)
        {
            return Value.SetGameObject(gameObj);
        }

        public override ChoosingOption<ICachedGameAction> Clone()
        {
            return new CachedGameActionChoosingOption { Value = this.Value.Clone() };
        }
    }
}
