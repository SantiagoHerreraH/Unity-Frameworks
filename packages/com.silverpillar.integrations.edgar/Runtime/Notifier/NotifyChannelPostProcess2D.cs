using UnityEngine;
using Edgar.Unity;
using SilverPillar.Notifier;

#if SILVERPILLAR_NOTIFIER

namespace SilverPillar.Integrations.Edgar
{
    [CreateAssetMenu(menuName = "SilverPillar/Integrations/Edgar/2D/NotifyChannelPostProcess2D", fileName = "NotifyChannelPostProcess2D")]
    public class NotifyChannelPostProcess2D : DungeonGeneratorPostProcessingGrid2D
    {
        [SerializeField]
        private Channel m_ChannelToNotify;

        public override void Run(DungeonGeneratorLevelGrid2D level)
        {
            ChannelNotifier.NotifyChannel(m_ChannelToNotify);
        }
    }
}
#endif