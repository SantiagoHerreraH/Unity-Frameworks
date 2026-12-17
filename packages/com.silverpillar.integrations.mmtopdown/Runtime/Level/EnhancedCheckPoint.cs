using MoreMountains.TopDownEngine;
using UnityEngine;

namespace SilverPillar.Integrations.MMTopDown
{
    public class EnhancedCheckpoint : CheckPoint
    {

        public void SpawnPlayer(int playerIndex)
        {
            SpawnPlayer(LevelManager.Instance.Players[playerIndex]);
        }
    }
}
