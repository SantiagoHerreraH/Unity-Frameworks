using MoreMountains.TopDownEngine;
using UnityEngine;

namespace SilverPillar.Integrations.MMTopDown
{
    public class EnhancedCheckpoint : CheckPoint
    {

        [SerializeField]
        private bool m_DrawGizmos;
        public void SpawnPlayer(int playerIndex)
        {
            SpawnPlayer(LevelManager.Instance.Players[playerIndex]);
        }

        /// <summary>
		/// On DrawGizmos, we draw lines to show the path the object will follow
		/// </summary>
		protected override void OnDrawGizmos()
        {
            if (!m_DrawGizmos)
            {
                return;
            }

#if UNITY_EDITOR

            if (!LevelManager.HasInstance)
            {
                return;
            }

            if (LevelManager.Instance.Checkpoints == null)
            {
                return;
            }

            if (LevelManager.Instance.Checkpoints.Count == 0)
            {
                return;
            }

            for (int i = 0; i < LevelManager.Instance.Checkpoints.Count; i++)
            {
                // we draw a line towards the next point in the path
                if ((i + 1) < LevelManager.Instance.Checkpoints.Count)
                {
                    Gizmos.color = Color.green;
                    Gizmos.DrawLine(LevelManager.Instance.Checkpoints[i].transform.position, LevelManager.Instance.Checkpoints[i + 1].transform.position);
                }
            }
#endif
        }
    }
}
