using System;
using UnityEngine;

namespace SilverPillar.Core
{
    [Serializable]
    public class CachedInteractionScoreChoosingOption : ChoosingOption<ICachedInteractionScore>
    {
        public override bool Initialize(GameObject gameObj)
        {
            return Value.SetGameObject(gameObj);
        }

        public override ChoosingOption<ICachedInteractionScore> Clone()
        {
            return new CachedInteractionScoreChoosingOption { Value = this.Value.Clone() };
        }
    }
}
