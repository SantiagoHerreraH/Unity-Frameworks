using UnityEngine;
using Edgar.Unity;
using SilverPillar.Notifier;

#if SILVERPILLAR_NOTIFIER

namespace SilverPillar.Integrations.Edgar
{
    [CreateAssetMenu(menuName = "SilverPillar/Integrations/Edgar/3D/NotifyChannelPostProcess3D", fileName = "NotifyChannelPostProcess3D")]
    public class NotifyChannelPostProcess3D : DungeonGeneratorPostProcessingGrid3D
    {
        [SerializeField]
        private Channel m_ChannelToNotify;

        public override void Run(DungeonGeneratorLevelGrid3D level)
        {
            ChannelNotifier.NotifyChannel(m_ChannelToNotify);
        }
    }
}
#endif