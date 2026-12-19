using System;
using UnityEngine;

namespace SilverPillar.Core
{
    [Serializable]
    public class ActionChoosingOption : ChoosingOption<IAction>
    {
        public override ChoosingOption<IAction> Clone()
        {
            return new ActionChoosingOption { Value = this.Value.Clone() };
        }

        public override bool Initialize(GameObject gameObj)
        {
            return Value.SetGameObject(gameObj);
        }
    }
}
