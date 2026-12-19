using Sirenix.OdinInspector;
using Sirenix.Serialization;
using System;
using UnityEngine;

namespace SilverPillar.Core
{
    [Serializable]
    public abstract class ChoosingOption<T>
    {
        [OdinSerialize, ShowInInspector]
        public T Value;

        public abstract bool Initialize(GameObject gameObj);

        public abstract ChoosingOption<T> Clone();
    }
}
