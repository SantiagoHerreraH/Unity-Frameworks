using System;
using UnityEngine;

namespace SilverPillar.Core
{
    [Serializable]
    public class ActionTimelineChoosingOption : ChoosingOption<ActionTimeline>
    {
        public override bool Initialize(GameObject gameObj)
        {
            return Value.SetGameObject(gameObj);
        }

        public override ChoosingOption<ActionTimeline> Clone()
        {
            return new ActionTimelineChoosingOption { Value = this.Value.Clone() as ActionTimeline };
        }
    }
}
