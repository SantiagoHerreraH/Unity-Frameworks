using Edgar.Unity;
using Unity.AI.Navigation;
using UnityEngine;
using UnityEngine.AI;

namespace SilverPillar.Integrations.Edgar
{
    /// <summary>
    /// Builds a NavMesh from the final generated Grid3D level.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(DungeonGeneratorGrid3D))]
    public sealed class BakeNavMeshPostProcessingComponentGrid3D : DungeonGeneratorPostProcessingComponentGrid3D
    {
        [Header("NavMesh Settings")]
        [SerializeField]
        private int m_AgentTypeID;
        [SerializeField]
        private LayerMask m_LayerMask = ~0;
        [SerializeField]
        private NavMeshCollectGeometry m_UseGeometry = NavMeshCollectGeometry.PhysicsColliders;

        [Header("Debug")]
        [SerializeField]
        private bool m_PrintDebugLogs;

        // Only this post-process owns and manages these objects.
        [SerializeField, HideInInspector]
        private NavMeshSurface m_Surface;
        [SerializeField, HideInInspector]
        private NavMeshData m_GeneratedData;

        public NavMeshSurface Surface => m_Surface;
        public NavMeshData GeneratedData => m_GeneratedData;

        /// <summary>
        /// Bounds of the geometry used in the latest bake, in NavMesh data space.
        /// </summary>
        public Bounds BakedBounds => m_GeneratedData != null
            ? m_GeneratedData.sourceBounds
            : default;

        public override void Run(DungeonGeneratorLevelGrid3D level)
        {
            // Edgar invokes post-processing components even when disabled.
            ClearNavMesh();

            if (!isActiveAndEnabled)
            {
                return;
            }

            GameObject root = level?.RootGameObject;

            if (root == null || !root.activeInHierarchy)
            {
                Debug.LogWarning(
                    $"{nameof(BakeNavMeshPostProcessingComponentGrid3D)}: The generated level root is missing or inactive.",
                    this);
                return;
            }

            if (NavMesh.GetSettingsByID(m_AgentTypeID).agentTypeID == -1)
            {
                Debug.LogWarning(
                    $"{nameof(BakeNavMeshPostProcessingComponentGrid3D)}: Invalid agent type ID {m_AgentTypeID}.",
                    this);
                return;
            }

            // Edgar normally reuses the same generated root between generations.
            // If a different root is used, release the previous owned surface.
            if (m_Surface != null && m_Surface.gameObject != root)
            {
                ReleaseSurface();
            }

            if (m_Surface == null)
            {
                m_Surface = root.AddComponent<NavMeshSurface>();
            }

            // Children mode calculates the bake bounds from the collected
            // geometry and restricts collection to the generated level.
            m_Surface.collectObjects = CollectObjects.Children;
            m_Surface.agentTypeID = m_AgentTypeID;
            m_Surface.layerMask = m_LayerMask;
            m_Surface.useGeometry = m_UseGeometry;
            m_Surface.enabled = true;

            // Rooms and connectors may have been positioned in this same frame.
            if (m_UseGeometry == NavMeshCollectGeometry.PhysicsColliders)
            {
                Physics.SyncTransforms();
            }

            // Synchronous so the new mesh is available to subsequent
            // post-processing components before their Run methods execute.
            m_Surface.BuildNavMesh();
            m_GeneratedData = m_Surface.navMeshData;

            if (m_GeneratedData == null)
            {
                Debug.LogWarning(
                    $"{nameof(BakeNavMeshPostProcessingComponentGrid3D)}: NavMesh baking did not produce any data.",
                    this);
                return;
            }

            if (m_PrintDebugLogs)
            {
                Debug.Log(
                    $"{nameof(BakeNavMeshPostProcessingComponentGrid3D)}: Baked NavMesh. Source bounds: {BakedBounds}.",
                    this);
            }
        }

        /// <summary>
        /// Removes the currently generated NavMesh and releases its data.
        /// Can also be called before beginning a new level generation.
        /// </summary>
        public void ClearNavMesh()
        {
            if (m_Surface != null)
            {
                m_Surface.RemoveData();
                m_Surface.navMeshData = null;
            }

            if (m_GeneratedData != null)
            {
                DestroyGeneratedObject(m_GeneratedData);
                m_GeneratedData = null;
            }
        }

        private void ReleaseSurface()
        {
            ClearNavMesh();

            if (m_Surface != null)
            {
                m_Surface.enabled = false;
                DestroyGeneratedObject(m_Surface);
                m_Surface = null;
            }
        }

        private void OnDestroy()
        {
            ReleaseSurface();
        }

        private static void DestroyGeneratedObject(Object generatedObject)
        {
            if (Application.isPlaying)
            {
                Destroy(generatedObject);
            }
            else
            {
                DestroyImmediate(generatedObject);
            }
        }
    }
}
