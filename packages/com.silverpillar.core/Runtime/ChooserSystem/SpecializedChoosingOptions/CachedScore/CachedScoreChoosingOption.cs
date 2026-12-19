using System;
using UnityEngine;

namespace SilverPillar.Core
{
    [Serializable]
    public class CachedScoreChoosingOption : ChoosingOption<ICachedScore>
    {
        public override bool Initialize(GameObject gameObj)
        {
            return Value.SetGameObject(gameObj);
        }

        public override ChoosingOption<ICachedScore> Clone()
        {
            return new CachedScoreChoosingOption { Value = this.Value.Clone() };
        }
    }
}
