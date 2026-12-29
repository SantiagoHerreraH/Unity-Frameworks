using Sirenix.OdinInspector;
using Sirenix.Serialization;
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

#nullable enable

namespace SilverPillar.Core
{
    public class SpawnPool : SerializedMonoBehaviour
    {
        public enum WhereToGetSpawnPointsFrom
        {
            GetFromSceneRegistered,
            GetFromSelfAndChildren,
            Both
        }

        public enum HowToChooseSpawnPoint
        {
            Sequence,
            Random,
            SortAndFilter
        }

        public enum WhatToDoIfReachedMaxSpawnCount
        {
            Nothing,
            InstantiateMore,
            ReuseExisting,
        }

        public enum ReusingProtocol
        {
            DeactivateAndActivate,
            OnlyActivate,
            OnlyChangePosition
        }

        private struct PoolInstance
        {
            public readonly SpawnObject SpawnObject;
            public bool HasSpawned;

            public PoolInstance(SpawnObject spawnObject)
            {
                SpawnObject = spawnObject;
                HasSpawned = false;
            }
        }

        private readonly struct ScoredSpawnPoint
        {
            public readonly SpawnPoint Point;
            public readonly float Score;
            public readonly int Index;

            public ScoredSpawnPoint(SpawnPoint point, float score, int index)
            {
                Point = point;
                Score = score;
                Index = index;
            }
        }

        [Title("Spawn Data")]
        [SerializeField]
        private SpawnObject? m_SpawnPrefab;
        [SerializeField, Min(1)]
        private int m_MaxSpawnCount = 10;

        [Title("Side Cases")]
        [SerializeField, Tooltip("Inactive instances are reused first. Instances waiting for their own delayed respawn are reserved until it completes or is canceled.")]
        private WhatToDoIfReachedMaxSpawnCount m_WhatToDoIfReachedMaxSpawnCount = WhatToDoIfReachedMaxSpawnCount.Nothing;
        [SerializeField, ShowIf(nameof(m_WhatToDoIfReachedMaxSpawnCount), WhatToDoIfReachedMaxSpawnCount.ReuseExisting)]
        private ReusingProtocol m_ReusingProtocol = ReusingProtocol.DeactivateAndActivate;

        [Title("Spawn Point Protocol")]
        [SerializeField]
        private WhereToGetSpawnPointsFrom m_WhereToGetSpawnPointsFrom;
        [SerializeField]
        private HowToChooseSpawnPoint m_HowToChooseSpawnPoint;
        [SerializeField, ShowIf(nameof(m_HowToChooseSpawnPoint), HowToChooseSpawnPoint.SortAndFilter)]
        private HowToOrderScores m_HowToOrderScores;
        [OdinSerialize, ShowIf(nameof(m_HowToChooseSpawnPoint), HowToChooseSpawnPoint.SortAndFilter),
         Tooltip("If null or it cannot bind to the pool, points are not sorted. Self is the pool, and target is the spawn point.")]
        private ICachedInteractionScore? m_ScoreToSortSpawnPoints;
        [OdinSerialize, ShowIf(nameof(m_HowToChooseSpawnPoint), HowToChooseSpawnPoint.SortAndFilter),
         Tooltip("If null, the first point in the resulting order is selected. Self is the pool, and target is the spawn point.")]
        private IInteractionCondition? m_ConditionToChooseSpawnPoint;
        [SerializeField]
        private bool m_ParentToSpawnPoints;

        [Title("Default Spawn Point")]
        [SerializeField, Tooltip("Used if no eligible spawn point can be selected. If null, the pool itself is used.")]
        private GameObject? m_DefaultSpawnPoint;

        [Title("Conditions To Spawn")]
        [OdinSerialize, ShowInInspector, Tooltip("Input is the object to spawn. If null, spawning is always allowed.")]
        private ICachedCondition? m_SpawnIf;

        private bool m_ConditionNotNull => m_SpawnIf != null;
        [SerializeField, ShowIf(nameof(m_ConditionNotNull))]
        private bool m_SpawnIfConditionDoesntApply;
        [SerializeField, ShowIf(nameof(m_ConditionNotNull))]
        private bool m_PrintWarningIfConditionDoesntApply;

        [Title("Events")]
        [SerializeField, ShowInInspector]
        private UnityEvent<GameObject> m_OnFirstTimeSpawned = new();
        [SerializeField, ShowInInspector]
        private UnityEvent<GameObject> m_OnRespawn = new();
        [SerializeField, ShowInInspector]
        private UnityEvent<GameObject> m_OnDespawn = new();

        private readonly List<PoolInstance> m_Instances = new();
        private readonly List<SpawnPoint> m_SpawnPoints = new();
        private readonly List<SpawnPoint> m_ChildSpawnPoints = new();
        private readonly HashSet<SpawnPoint> m_UniqueSpawnPoints = new();
        private readonly List<ScoredSpawnPoint> m_ScoredSpawnPoints = new();

        private static readonly Comparison<ScoredSpawnPoint> m_AscendingComparison = CompareAscending;
        private static readonly Comparison<ScoredSpawnPoint> m_DescendingComparison = CompareDescending;

        private Transform? m_InactiveParent;
        private int m_NextReuseIndex;
        private int m_NextSpawnPointIndex;
        private bool m_Initialized;
        private bool m_IsOperating;

        private Transform DefaultSpawnTransform =>
            m_DefaultSpawnPoint != null ? m_DefaultSpawnPoint.transform : transform;

        private int BatchSize => Mathf.Max(1, m_MaxSpawnCount);

        private void Awake()
        {
            m_IsOperating = true;
            try
            {
                Initialize();
            }
            finally
            {
                m_IsOperating = false;
            }
        }

        private void Initialize()
        {
            if (m_Initialized || m_SpawnPrefab == null)
                return;

            m_Initialized = true;
            CreateInstances(BatchSize);
        }

        private bool CanSpawn(GameObject objectToSpawn)
        {
            if (m_SpawnIf == null)
                return true;

            if (!m_SpawnIf.SetGameObject(objectToSpawn))
            {
                if (m_PrintWarningIfConditionDoesntApply)
                {
                    Debug.LogWarning(
                        $"Spawn condition could not be applied in {nameof(SpawnPool)} on {gameObject.name}.",
                        this);
                }

                return m_SpawnIfConditionDoesntApply;
            }

            return m_SpawnIf.IsFulfilled();
        }

        // Total number of existing instances in the spawn pool.
        public int SpawnPoolNumber()
        {
            int count = 0;

            for (int i = 0; i < m_Instances.Count; i++)
            {
                if (m_Instances[i].SpawnObject != null)
                    count++;
            }

            return count;
        }

        // Number of spawn objects that have never been spawned.
        public int NeverSpawnedNumber()
        {
            int count = 0;

            for (int i = 0; i < m_Instances.Count; i++)
            {
                PoolInstance instance = m_Instances[i];

                if (instance.SpawnObject != null && !instance.HasSpawned)
                    count++;
            }

            return count;
        }

        // Number of spawn objects currently spawned.
        public int CurrentlySpawnedNumber()
        {
            int count = 0;

            for (int i = 0; i < m_Instances.Count; i++)
            {
                PoolInstance instance = m_Instances[i];

                if (instance.SpawnObject != null &&
                    instance.HasSpawned &&
                    instance.SpawnObject.gameObject.activeSelf)
                {
                    count++;
                }
            }

            return count;
        }

        // Number of previously spawned objects that are currently despawned.
        public int DespawnedNumber()
        {
            int count = 0;

            for (int i = 0; i < m_Instances.Count; i++)
            {
                PoolInstance instance = m_Instances[i];

                if (instance.SpawnObject != null &&
                    instance.HasSpawned &&
                    !instance.SpawnObject.gameObject.activeSelf)
                {
                    count++;
                }
            }

            return count;
        }

        public void SpawnInSpawnPoint()
        {
            SpawnInternal(default, default, null, true);
        }

        public GameObject? Spawn(Vector3 position, Quaternion rotation)
        {
            return SpawnInternal(position, rotation, null, false);
        }

        public GameObject? Spawn(Transform where)
        {
            if (where == null)
                return null;

            return SpawnInternal(where.position, where.rotation, where, false);
        }

        public void SpawnInDefault()
        {
            Spawn(DefaultSpawnTransform);
        }

        private GameObject? SpawnInternal(
            Vector3 position,
            Quaternion rotation,
            Transform? spawnTransform,
            bool chooseSpawnPoint)
        {
            // Conditions and activation callbacks may execute user code. Do not
            // allow it to modify the pool while an instance is being selected.
            if (m_IsOperating)
                return null;

            GameObject? spawnedGameObject = null;
            bool firstTime = false;

            m_IsOperating = true;
            try
            {
                Initialize();
                RemoveDestroyedInstances();

                // Replace destroyed instances up to the configured minimum batch.
                if (m_Instances.Count < BatchSize)
                    CreateInstances(BatchSize - m_Instances.Count);

                int instanceIndex = GetAvailableInstanceIndex(out bool reusingActiveInstance);
                if (instanceIndex < 0)
                    return null;

                PoolInstance instance = m_Instances[instanceIndex];
                SpawnObject spawnObject = instance.SpawnObject;

                if (!CanSpawn(spawnObject.gameObject) ||
                    spawnObject == null || spawnObject.IsRespawnPending)
                {
                    return null;
                }

                int nextSpawnPointIndex = -1;
                if (chooseSpawnPoint)
                {
                    SpawnPoint? point = ChooseSpawnPoint(spawnObject, out nextSpawnPointIndex);
                    spawnTransform = point != null ? point.transform : DefaultSpawnTransform;
                    position = spawnTransform.position;
                    rotation = spawnTransform.rotation;
                }

                if (spawnObject == null || spawnObject.IsRespawnPending)
                    return null;

                GameObject obj = spawnObject.gameObject;

                if (reusingActiveInstance &&
                    m_ReusingProtocol == ReusingProtocol.DeactivateAndActivate)
                {
                    spawnObject.Despawn();

                    if (spawnObject == null || spawnObject.IsRespawnPending)
                        return null;
                }

                PositionInstance(spawnObject, position, rotation, spawnTransform);

                if (spawnObject == null || spawnObject.IsRespawnPending)
                    return null;

                // Commit our bookkeeping before SetActive invokes OnEnable.
                firstTime = !instance.HasSpawned;
                instance.HasSpawned = true;
                m_Instances[instanceIndex] = instance;

                if (nextSpawnPointIndex >= 0)
                    m_NextSpawnPointIndex = nextSpawnPointIndex;

                if (reusingActiveInstance)
                    m_NextReuseIndex = (instanceIndex + 1) % m_Instances.Count;

                if (!reusingActiveInstance ||
                    m_ReusingProtocol != ReusingProtocol.OnlyChangePosition)
                {
                    obj.SetActive(true);
                }

                if (obj != null)
                    spawnedGameObject = obj;
            }
            finally
            {
                m_IsOperating = false;
            }

            // Successful spawn callbacks can safely request another pool spawn.
            if (spawnedGameObject != null)
            {
                if (firstTime)
                    m_OnFirstTimeSpawned?.Invoke(spawnedGameObject);
                else
                    m_OnRespawn?.Invoke(spawnedGameObject);
            }

            return spawnedGameObject;
        }

        private int GetAvailableInstanceIndex(out bool reusingActiveInstance)
        {
            reusingActiveInstance = false;

            for (int i = 0; i < m_Instances.Count; i++)
            {
                SpawnObject obj = m_Instances[i].SpawnObject;
                if (obj != null && !obj.gameObject.activeSelf && !obj.IsRespawnPending)
                    return i;
            }

            switch (m_WhatToDoIfReachedMaxSpawnCount)
            {
                case WhatToDoIfReachedMaxSpawnCount.InstantiateMore:
                    int previousCount = m_Instances.Count;
                    CreateInstances(BatchSize);
                    return m_Instances.Count > previousCount ? previousCount : -1;

                case WhatToDoIfReachedMaxSpawnCount.ReuseExisting:
                    int count = m_Instances.Count;
                    for (int i = 0; i < count; i++)
                    {
                        int index = (m_NextReuseIndex + i) % count;
                        SpawnObject obj = m_Instances[index].SpawnObject;

                        if (obj == null || obj.IsRespawnPending || !obj.gameObject.activeSelf)
                            continue;

                        reusingActiveInstance = true;
                        return index;
                    }

                    return -1;

                default:
                    return -1;
            }
        }

        private void CollectSpawnPoints(SpawnObject objectToSpawn)
        {
            m_SpawnPoints.Clear();
            m_UniqueSpawnPoints.Clear();

            if (m_WhereToGetSpawnPointsFrom == WhereToGetSpawnPointsFrom.GetFromSceneRegistered ||
                m_WhereToGetSpawnPointsFrom == WhereToGetSpawnPointsFrom.Both)
            {
                var scenePoints = SpawnPoint.SpawnPoints;
                for (int i = 0; i < scenePoints.Count; i++)
                {
                    SpawnPoint point = scenePoints[i];
                    if (point != null && point.IsAvailableForRespawn)
                        AddSpawnPoint(point, objectToSpawn);
                }
            }

            if (m_WhereToGetSpawnPointsFrom == WhereToGetSpawnPointsFrom.GetFromSelfAndChildren ||
                m_WhereToGetSpawnPointsFrom == WhereToGetSpawnPointsFrom.Both)
            {
                m_ChildSpawnPoints.Clear();
                GetComponentsInChildren(false, m_ChildSpawnPoints);

                for (int i = 0; i < m_ChildSpawnPoints.Count; i++)
                    AddSpawnPoint(m_ChildSpawnPoints[i], objectToSpawn);
            }
        }

        private void AddSpawnPoint(SpawnPoint point, SpawnObject objectToSpawn)
        {
            if (!IsUsableSpawnPoint(point, objectToSpawn))
                return;

            if (m_UniqueSpawnPoints.Add(point))
                m_SpawnPoints.Add(point);
        }

        private static bool IsUsableSpawnPoint(SpawnPoint point, SpawnObject objectToSpawn)
        {
            if (point == null || !point.isActiveAndEnabled || objectToSpawn == null)
                return false;

            // Do not choose a point that moves together with the object being spawned.
            return !point.transform.IsChildOf(objectToSpawn.transform);
        }

        private SpawnPoint? ChooseSpawnPoint(SpawnObject objectToSpawn, out int nextSequenceIndex)
        {
            nextSequenceIndex = -1;
            CollectSpawnPoints(objectToSpawn);

            int count = m_SpawnPoints.Count;
            if (count == 0)
                return null;

            switch (m_HowToChooseSpawnPoint)
            {
                case HowToChooseSpawnPoint.Sequence:
                    int index = m_NextSpawnPointIndex % count;
                    nextSequenceIndex = (index + 1) % count;
                    return m_SpawnPoints[index];

                case HowToChooseSpawnPoint.Random:
                    return m_SpawnPoints[UnityEngine.Random.Range(0, count)];

                case HowToChooseSpawnPoint.SortAndFilter:
                    return ChooseSortedSpawnPoint(objectToSpawn);

                default:
                    return null;
            }
        }

        private SpawnPoint? ChooseSortedSpawnPoint(SpawnObject objectToSpawn)
        {
            m_ScoredSpawnPoints.Clear();

            bool shouldSort = m_ScoreToSortSpawnPoints != null &&
                              m_ScoreToSortSpawnPoints.SetGameObject(gameObject);

            if (m_ConditionToChooseSpawnPoint != null &&
                !m_ConditionToChooseSpawnPoint.SetGameObject(gameObject))
            {
                return null;
            }

            if (!shouldSort)
            {
                for (int i = 0; i < m_SpawnPoints.Count; i++)
                {
                    SpawnPoint point = m_SpawnPoints[i];
                    if (PassesSpawnPointFilter(point, objectToSpawn))
                        return point;
                }

                return null;
            }

            for (int i = 0; i < m_SpawnPoints.Count; i++)
            {
                SpawnPoint point = m_SpawnPoints[i];
                if (!IsUsableSpawnPoint(point, objectToSpawn))
                    continue;

                float score = m_ScoreToSortSpawnPoints!.CalculateScore(point.gameObject);
                m_ScoredSpawnPoints.Add(new ScoredSpawnPoint(point, score, i));
            }

            m_ScoredSpawnPoints.Sort(
                m_HowToOrderScores == HowToOrderScores.HighestToLowest
                    ? m_DescendingComparison
                    : m_AscendingComparison);

            for (int i = 0; i < m_ScoredSpawnPoints.Count; i++)
            {
                SpawnPoint point = m_ScoredSpawnPoints[i].Point;
                if (PassesSpawnPointFilter(point, objectToSpawn))
                    return point;
            }

            return null;
        }

        private bool PassesSpawnPointFilter(SpawnPoint point, SpawnObject objectToSpawn)
        {
            if (!IsUsableSpawnPoint(point, objectToSpawn))
                return false;

            return (m_ConditionToChooseSpawnPoint == null ||
                    m_ConditionToChooseSpawnPoint.IsFulfilled(point.gameObject)) &&
                   IsUsableSpawnPoint(point, objectToSpawn);
        }

        private static int CompareAscending(ScoredSpawnPoint a, ScoredSpawnPoint b)
        {
            return CompareScores(a, b, false);
        }

        private static int CompareDescending(ScoredSpawnPoint a, ScoredSpawnPoint b)
        {
            return CompareScores(a, b, true);
        }

        private static int CompareScores(ScoredSpawnPoint a, ScoredSpawnPoint b, bool descending)
        {
            // Invalid scores come last in either sorting direction.
            bool aIsNaN = float.IsNaN(a.Score);
            bool bIsNaN = float.IsNaN(b.Score);

            if (aIsNaN != bIsNaN)
                return aIsNaN ? 1 : -1;

            int comparison = descending
                ? b.Score.CompareTo(a.Score)
                : a.Score.CompareTo(b.Score);

            // Preserve collection order when two points have the same score.
            return comparison != 0 ? comparison : a.Index.CompareTo(b.Index);
        }

        public void DespawnAll()
        {
            if (m_IsOperating)
                return;

            m_IsOperating = true;
            try
            {
                for (int i = 0; i < m_Instances.Count; i++)
                {
                    SpawnObject obj = m_Instances[i].SpawnObject;
                    if (obj != null)
                        obj.Despawn(); // Also cancels any pending respawn.
                }

                RemoveDestroyedInstances();
            }
            finally
            {
                m_IsOperating = false;
            }
        }

        private void RemoveDestroyedInstances()
        {
            // Compact in one pass so destroyed objects never cause repeated
            // List.RemoveAt shifts. Retain the current round-robin position.
            int writeIndex = 0;
            int nextReuseIndex = 0;
            int count = m_Instances.Count;

            for (int i = 0; i < count; i++)
            {
                PoolInstance instance = m_Instances[i];
                if (instance.SpawnObject == null)
                    continue;

                if (i < m_NextReuseIndex)
                    nextReuseIndex++;

                if (writeIndex != i)
                    m_Instances[writeIndex] = instance;

                writeIndex++;
            }

            if (writeIndex < count)
                m_Instances.RemoveRange(writeIndex, count - writeIndex);

            m_NextReuseIndex = nextReuseIndex < writeIndex ? nextReuseIndex : 0;
        }

        private void CreateInstances(int count)
        {
            if (m_SpawnPrefab == null || count <= 0)
                return;

            // Instantiating active prefabs under an inactive parent prevents
            // Awake/OnEnable from running before their first actual spawn.
            if (m_InactiveParent == null)
            {
                GameObject stagingObject = new GameObject("Inactive Pool Staging");
                stagingObject.SetActive(false);
                stagingObject.transform.SetParent(transform, false);
                m_InactiveParent = stagingObject.transform;
            }

            for (int i = 0; i < count; i++)
            {
                if (m_SpawnPrefab == null)
                    break;

                SpawnObject instance = Instantiate(m_SpawnPrefab, m_InactiveParent);
                instance.gameObject.SetActive(false);
                instance.SetSpawnPool(this);

                Transform? parent = m_ParentToSpawnPoints ? DefaultSpawnTransform : null;
                instance.transform.SetParent(parent, true);

                m_Instances.Add(new PoolInstance(instance));
            }
        }

        private void PositionInstance(
            SpawnObject instance,
            Vector3 position,
            Quaternion rotation,
            Transform? spawnTransform)
        {
            if (m_ParentToSpawnPoints)
            {
                Transform parent = spawnTransform != null ? spawnTransform : DefaultSpawnTransform;

                // Avoid making an instance its own parent (directly or indirectly).
                if (parent.IsChildOf(instance.transform))
                    parent = transform;

                instance.transform.SetParent(
                    parent.IsChildOf(instance.transform) ? null : parent,
                    true);
            }

            instance.transform.SetPositionAndRotation(position, rotation);
        }

        // SpawnObject uses the same parenting policy for its independent respawns.
        internal void PositionRespawningInstance(SpawnObject instance, SpawnPoint point)
        {
            Transform pointTransform = point.transform;
            PositionInstance(instance, pointTransform.position, pointTransform.rotation, pointTransform);
        }

        internal void NotifyInstanceRespawned(SpawnObject instance)
        {
            if (instance != null)
                m_OnRespawn?.Invoke(instance.gameObject);
        }

        internal void NotifyInstanceDespawned(SpawnObject instance)
        {
            if (instance != null)
                m_OnDespawn?.Invoke(instance.gameObject);
        }
    }
}
