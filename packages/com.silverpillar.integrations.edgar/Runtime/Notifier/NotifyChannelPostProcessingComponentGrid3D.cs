using Edgar.Unity;
using UnityEngine;
using SilverPillar.Notifier;

namespace SilverPillar.Integrations.Edgar
{
    [RequireComponent(typeof(DungeonGeneratorGrid3D))]
    public sealed class NotifyChannelPostProcessingComponentGrid3D : DungeonGeneratorPostProcessingComponentGrid3D
    {
        [SerializeField]
        private Channel m_ChannelToNotify;

        public override void Run(DungeonGeneratorLevelGrid3D level)
        {
            ChannelNotifier.NotifyChannel(m_ChannelToNotify);
        }
    }
}
