using System;
using UnityEngine;

namespace SilverPillar.Core
{
    [Serializable]
    public class ValueChoosingOption<T> : ChoosingOption<T> where T : struct
    {
        public override ChoosingOption<T> Clone()
        {
            return new ValueChoosingOption<T>{ Value = this.Value };
        }

        public override bool Initialize(GameObject gameObj)
        {
            return true;
        }
    }
}
