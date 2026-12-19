using SilverPillar.Core;
using Sirenix.OdinInspector;
using Sirenix.Serialization;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

namespace SilverPillar.Patrol
{
    public class PatrolEntity : SerializedMonoBehaviour
    {
        [Title("Actions")]
        [OdinSerialize, ShowInInspector]
        private ICachedGameAction m_ActionOnEntityArrived;

        [Title("Events")]

        [SerializeField, Tooltip("Input is patrol point")]
        private UnityEvent<GameObject> m_OnEntityArrived;

        [SerializeField, Tooltip("Input is first patrol point")]
        private UnityEvent<GameObject> m_OnRebuildPatrolPath;

        [SerializeField, Tooltip("Input is next patrol point")]
        private UnityEvent<GameObject> m_OnNextPatrolPoint;

        public enum HowToGetPatrolPath
        {
            SetExplicitTransformReferences,
            SearchPatrolRootsThatMeetCriteria,
            Both
        }

        public enum TransformParamsToChange
        {
            Position,
            Rotation,
            Both
        }

        public enum WhereToStart
        {
            DontModifyTransform,
            SetTransformToAwakeTransformParams,
            SetTransformToClosestPatrolPoint,
            SetTransformToFirstPatrolPoint
        }

        public enum WhenToSetTransform
        {
            OnAwake,
            OnStart,
            OnEnable
        }

        public enum HowToChoosePatrolRoots
        {
            FulfillCondition,
            SortAndChooseFirstN
        }

        [Title("Where To Start")]
        [SerializeField]
        private WhereToStart m_WhereToStart;
        [SerializeField, HideIf(nameof(m_WhereToStart), WhereToStart.DontModifyTransform)]
        private WhenToSetTransform m_WhenToSetTransform;
        [SerializeField, HideIf(nameof(m_WhereToStart), WhereToStart.DontModifyTransform)]
        private TransformParamsToChange m_TransformParamsToChange;

        private Vector3 m_AwakePosition;
        private Quaternion m_AwakeRotation;
        private bool m_HasCachedAwakeTransformParams;

        [Title("Patrol Points")]

        [SerializeField, Tooltip("If this is false, it needs to be called manually")]
        private bool m_AutoTransitionToNextPatrolPoint = true;

        [SerializeField]
        private OnWhichPatrolPointToStartPatrol m_OnWhichPatrolPointToStartPatrol;

        [OdinSerialize, ShowInInspector]
        private ICachedInteractionScore m_ArrivalRadius;

        [SerializeField]
        private AxisFilter m_AxisesToTakeIntoAccountWhenCalculatingArrivalDistance;

        [SerializeField]
        private HowToGetPatrolPath m_HowToGetPatrolPath;

        private bool m_ShowPatrolPointsInOrder => m_HowToGetPatrolPath != HowToGetPatrolPath.SearchPatrolRootsThatMeetCriteria;

        [SerializeField, ShowIf(nameof(m_ShowPatrolPointsInOrder))]
        private List<Transform> m_PatrolPointsInOrder;

        [InfoBox("In a patrol point search, the order of the patrol points starting from the first root that meets the condition is depth first search from the top child to the bottom child.")]

        [SerializeField, ShowIf(nameof(m_UsesSearchedPatrolPaths))]
        private HowToChoosePatrolRoots m_HowToChoosePatrolRoots;

        private bool m_UsesSearchedPatrolPaths =>
            m_HowToGetPatrolPath != HowToGetPatrolPath.SetExplicitTransformReferences;

        private bool m_ShowCondition =>
            m_HowToChoosePatrolRoots == HowToChoosePatrolRoots.FulfillCondition &&
            m_UsesSearchedPatrolPaths;

        [OdinSerialize, ShowIf(nameof(m_ShowCondition)), Tooltip("If null, no condition")]
        private IInteractionCondition m_ConditionThatPatrolRootsHaveToFulfill;

        private bool m_ShowScore =>
            m_HowToChoosePatrolRoots == HowToChoosePatrolRoots.SortAndChooseFirstN &&
            m_UsesSearchedPatrolPaths;

        [SerializeField, ShowIf(nameof(m_ShowScore))]
        private HowToOrderScores m_HowToOrderScores;

        [OdinSerialize, ShowIf(nameof(m_ShowScore)), Tooltip("Score of each patrol root. If null, sorts by distance from this entity.")]
        private ICachedInteractionScore m_ScoreToSortPatrolPoints;

        [OdinSerialize, ShowInInspector, Tooltip("Maximum total number of paths, including an explicit path in Both mode. Null, zero or negative means unlimited."), ShowIf(nameof(m_UsesSearchedPatrolPaths))]
        private IntCachedScore m_MaxNumberOfPatrolPaths;

        public enum PatrolMovementType
        {
            TransformLerp,
            RigidbodyVelocity,
            DontAutoMove
        }

        public enum PatrolRotationType
        {
            DontAutoRotate,
            TransformRotationLerp,
            RigidbodyAngularVelocity
        }
        public enum PatrolMovementDirectionType
        {
            DirectToPatrolPoint,
            SmoothFollowRotation
        }

        public enum OnWhichPatrolPointToStartPatrol
        {
            Closest,
            First
        }

        private bool m_AutoMove => m_PatrolMovementType != PatrolMovementType.DontAutoMove;

        [Title("Patrol Movement")]
        [SerializeField, Tooltip("If you don't move it internally, this system will just check patrol point arrival and execute events.")]
        private PatrolMovementType m_PatrolMovementType;

        public enum MovementMultiplierType
        {
            DontMultiplyMovement,
            MultiplyMovementByAverageLocalScale,
            MultiplyMovementByAverageWorldScale
        }
        [SerializeField]
        [ShowIf(nameof(m_AutoMove)), Tooltip("Multiplies movement speed by the average absolute world scale of the entity.")]
        private MovementMultiplierType m_MovementMultiplierType;

        [OdinSerialize, ShowInInspector, ShowIf(nameof(m_AutoMove))]
        private ICachedScore m_MovementSpeed;

        [SerializeField, ShowIf(nameof(m_AutoMove))]
        private PatrolMovementDirectionType m_PatrolMovementDirectionType;

        private bool m_ShowSmoothFollowRotationSettings =>
            m_PatrolMovementDirectionType == PatrolMovementDirectionType.SmoothFollowRotation && m_AutoMove;

        [SerializeField, Range(0f, 1f), ShowIf(nameof(m_ShowSmoothFollowRotationSettings))]
        [Tooltip("0 means move directly to the patrol point. 1 means move fully using the entity forward direction.")]
        private float m_FollowRotationStrength = 0.65f;

        [SerializeField, Range(0.01f, 1f), ShowIf(nameof(m_ShowSmoothFollowRotationSettings))]
        [Tooltip("Guarantees that the movement direction always makes progress toward the patrol point. Higher values are safer but less curved.")]
        private float m_MinimumProgressTowardsTarget = 0.25f;

        [SerializeField, MinValue(0f), ShowIf(nameof(m_ShowSmoothFollowRotationSettings))]
        [Tooltip("When close to the patrol point, the entity switches to direct movement so it does not orbit around the point.")]
        private float m_DirectFinalApproachDistanceMultiplier = 2f;

        [Title("Patrol Rotation")]
        [SerializeField]
        private PatrolRotationType m_PatrolRotationType;

        [OdinSerialize, ShowInInspector, HideIf(nameof(m_PatrolRotationType), PatrolRotationType.DontAutoRotate)]
        private ICachedScore m_RotationSpeed;

        private readonly List<List<Transform>> m_PatrolPaths = new();
        private readonly List<(Transform Root, float SortScore, int RegistrationIndex)> m_ScoredPatrolRoots = new();


        private Rigidbody m_Rigidbody;

        private int m_CurrentPathIndex;
        private int m_CurrentPointIndex;

        private bool m_HasValidPatrolPath;

        private const float DEFAULT_ARRIVAL_RADIUS = 0.25f;

        private void Awake()
        {
            CacheAwakeTransformParams();

            if (m_PatrolMovementType == PatrolMovementType.RigidbodyVelocity ||
                m_PatrolRotationType == PatrolRotationType.RigidbodyAngularVelocity)
            {
                if (!TryGetComponent(out m_Rigidbody))
                {
                    Debug.LogError($"{nameof(PatrolEntity)} in {gameObject.name} requires Rigidbody because either rotation or movement need it");
                }
            }

            SetCachedObjects();

            TrySetStartingTransform(WhenToSetTransform.OnAwake);
        }

        private void OnEnable()
        {
            RebuildPatrolPaths();
            TrySetStartingTransform(WhenToSetTransform.OnEnable);
        }

        private void Start()
        {
            TrySetStartingTransform(WhenToSetTransform.OnStart);
        }

        private void Update()
        {
            if (!m_HasValidPatrolPath)
                return;

            if (m_PatrolMovementType == PatrolMovementType.TransformLerp)
            {
                MoveWithTransform(Time.deltaTime);
                CheckArrival();
            }
            else if (m_PatrolMovementType == PatrolMovementType.DontAutoMove)
            {
                CheckArrival();
            }

            if (m_PatrolRotationType == PatrolRotationType.TransformRotationLerp)
            {
                RotateWithTransform(Time.deltaTime);
            }
        }

        private void FixedUpdate()
        {
            if (!m_HasValidPatrolPath)
                return;

            if (m_PatrolMovementType == PatrolMovementType.RigidbodyVelocity)
            {
                MoveWithRigidbody();
                CheckArrival();
            }

            if (m_PatrolRotationType == PatrolRotationType.RigidbodyAngularVelocity)
            {
                RotateWithRigidbody();
            }
        }


        public void RebuildPatrolPaths()
        {
            m_PatrolPaths.Clear();

            switch (m_HowToGetPatrolPath)
            {
                case HowToGetPatrolPath.SetExplicitTransformReferences:
                    BuildExplicitPatrolPath();
                    break;

                case HowToGetPatrolPath.SearchPatrolRootsThatMeetCriteria:
                    BuildSearchedPatrolPaths();
                    break;
                case HowToGetPatrolPath.Both:
                    BuildExplicitPatrolPath();
                    BuildSearchedPatrolPaths();
                    break;
            }

            m_CurrentPathIndex = 0;
            m_CurrentPointIndex = 0;

            m_HasValidPatrolPath = HasAnyValidPatrolPath();

            if (!m_HasValidPatrolPath)
                return;

            SetStartingPatrolPoint();

            var firstPatrolPoint = GetCurrentPatrolPoint();

            if (firstPatrolPoint != null)
            {
                m_OnRebuildPatrolPath?.Invoke(firstPatrolPoint.gameObject);
            }
        }
        private void CacheAwakeTransformParams()
        {
            m_AwakePosition = transform.position;
            m_AwakeRotation = transform.rotation;
            m_HasCachedAwakeTransformParams = true;
        }

        private void TrySetStartingTransform(WhenToSetTransform whenToSetTransform)
        {
            if (m_WhereToStart == WhereToStart.DontModifyTransform)
                return;

            if (m_WhenToSetTransform != whenToSetTransform)
                return;

            SetStartingTransform();
        }

        private void SetStartingTransform()
        {
            switch (m_WhereToStart)
            {
                case WhereToStart.SetTransformToAwakeTransformParams:
                    SetTransformToAwakeTransformParams();
                    break;

                case WhereToStart.SetTransformToClosestPatrolPoint:
                    SetTransformToClosestPatrolPoint();
                    break;

                case WhereToStart.SetTransformToFirstPatrolPoint:
                    SetTransformToFirstPatrolPoint();
                    break;

                case WhereToStart.DontModifyTransform:
                default:
                    break;
            }
        }

        private void SetTransformToAwakeTransformParams()
        {
            if (!m_HasCachedAwakeTransformParams)
                CacheAwakeTransformParams();

            ApplyTransformParams(m_AwakePosition, m_AwakeRotation);
        }

        private void SetTransformToFirstPatrolPoint()
        {
            if (!TryGetFirstPatrolPoint(out Transform patrolPoint, out int pathIndex, out int pointIndex))
                return;

            m_CurrentPathIndex = pathIndex;
            m_CurrentPointIndex = pointIndex;

            ApplyTransformParams(patrolPoint.position, patrolPoint.rotation);
        }

        private void SetTransformToClosestPatrolPoint()
        {
            if (!TryGetClosestPatrolPoint(out Transform patrolPoint, out int pathIndex, out int pointIndex))
                return;

            m_CurrentPathIndex = pathIndex;
            m_CurrentPointIndex = pointIndex;

            ApplyTransformParams(patrolPoint.position, patrolPoint.rotation);
        }

        private bool TryGetFirstPatrolPoint(out Transform patrolPoint, out int pathIndex, out int pointIndex)
        {
            EnsurePatrolPathsAreAvailable();

            patrolPoint = null;
            pathIndex = -1;
            pointIndex = -1;

            for (int i = 0; i < m_PatrolPaths.Count; i++)
            {
                List<Transform> path = m_PatrolPaths[i];

                if (path == null || path.Count == 0)
                    continue;

                for (int j = 0; j < path.Count; j++)
                {
                    if (path[j] == null)
                        continue;

                    patrolPoint = path[j];
                    pathIndex = i;
                    pointIndex = j;
                    return true;
                }
            }

            return false;
        }

        private bool TryGetClosestPatrolPoint(out Transform patrolPoint, out int pathIndex, out int pointIndex)
        {
            EnsurePatrolPathsAreAvailable();

            patrolPoint = null;
            pathIndex = -1;
            pointIndex = -1;

            float closestSqrDistance = float.MaxValue;
            Vector3 currentPosition = transform.position;

            for (int i = 0; i < m_PatrolPaths.Count; i++)
            {
                List<Transform> path = m_PatrolPaths[i];

                if (path == null || path.Count == 0)
                    continue;

                for (int j = 0; j < path.Count; j++)
                {
                    Transform currentPatrolPoint = path[j];

                    if (currentPatrolPoint == null)
                        continue;

                    float sqrDistance = Vector3.SqrMagnitude(currentPatrolPoint.position - currentPosition);

                    if (sqrDistance >= closestSqrDistance)
                        continue;

                    closestSqrDistance = sqrDistance;
                    patrolPoint = currentPatrolPoint;
                    pathIndex = i;
                    pointIndex = j;
                }
            }

            return patrolPoint != null;
        }

        private void EnsurePatrolPathsAreAvailable()
        {
            if (HasAnyValidPatrolPath())
                return;

            RebuildPatrolPaths();
        }

        private void ApplyTransformParams(Vector3 targetPosition, Quaternion targetRotation)
        {
            bool changePosition =
                m_TransformParamsToChange == TransformParamsToChange.Position ||
                m_TransformParamsToChange == TransformParamsToChange.Both;

            bool changeRotation =
                m_TransformParamsToChange == TransformParamsToChange.Rotation ||
                m_TransformParamsToChange == TransformParamsToChange.Both;

            if (changePosition)
                transform.position = targetPosition;

            if (changeRotation)
                transform.rotation = targetRotation;

            if (m_Rigidbody == null)
                return;

            if (changePosition)
                m_Rigidbody.position = targetPosition;

            if (changeRotation)
                m_Rigidbody.rotation = targetRotation;

            StopRigidbodyMovementIfNeeded();
        }
        private void SetStartingPatrolPoint()
        {
            switch (m_OnWhichPatrolPointToStartPatrol)
            {
                case OnWhichPatrolPointToStartPatrol.First:
                    SetFirstValidPatrolPoint();
                    break;

                case OnWhichPatrolPointToStartPatrol.Closest:
                    SetClosestPatrolPoint();
                    break;

                default:
                    SetFirstValidPatrolPoint();
                    break;
            }
        }

        private void SetFirstValidPatrolPoint()
        {
            m_CurrentPathIndex = 0;
            m_CurrentPointIndex = 0;
        }

        private void SetClosestPatrolPoint()
        {
            float closestSqrDistance = float.MaxValue;

            int closestPathIndex = -1;
            int closestPointIndex = -1;

            Vector3 currentPosition = transform.position;

            for (int pathIndex = 0; pathIndex < m_PatrolPaths.Count; pathIndex++)
            {
                List<Transform> path = m_PatrolPaths[pathIndex];

                if (path == null || path.Count == 0)
                    continue;

                for (int pointIndex = 0; pointIndex < path.Count; pointIndex++)
                {
                    Transform patrolPoint = path[pointIndex];

                    if (patrolPoint == null)
                        continue;


                    float sqrDistance = Vector3.SqrMagnitude(patrolPoint.position - currentPosition);

                    if (sqrDistance >= closestSqrDistance)
                        continue;

                    closestSqrDistance = sqrDistance;
                    closestPathIndex = pathIndex;
                    closestPointIndex = pointIndex;
                }
            }

            if (closestPathIndex < 0 || closestPointIndex < 0)
            {
                SetFirstValidPatrolPoint();
                return;
            }

            m_CurrentPathIndex = closestPathIndex;
            m_CurrentPointIndex = closestPointIndex;
        }

        private void SetCachedObjects()
        {
            m_ActionOnEntityArrived?.SetGameObject(gameObject);
            m_ArrivalRadius?.SetGameObject(gameObject);
            m_MovementSpeed?.SetGameObject(gameObject);
            m_RotationSpeed?.SetGameObject(gameObject);
            m_ConditionThatPatrolRootsHaveToFulfill?.SetGameObject(gameObject);
            m_MaxNumberOfPatrolPaths?.SetGameObject(gameObject);
            m_ScoreToSortPatrolPoints?.SetGameObject(gameObject);
        }

        private void BuildExplicitPatrolPath()
        {
            if (m_PatrolPointsInOrder == null || m_PatrolPointsInOrder.Count == 0)
                return;

            List<Transform> path = new();

            for (int i = 0; i < m_PatrolPointsInOrder.Count; i++)
            {
                if (m_PatrolPointsInOrder[i] != null)
                    path.Add(m_PatrolPointsInOrder[i]);
            }

            if (path.Count > 0)
                m_PatrolPaths.Add(path);
        }

        private void BuildSearchedPatrolPaths()
        {
            if (PatrolPoint.PatrolPoints == null || PatrolPoint.PatrolPoints.Count == 0)
                return;

            int maxNumberOfPaths = GetMaxNumberOfPatrolPaths();

            if (maxNumberOfPaths > 0 && m_PatrolPaths.Count >= maxNumberOfPaths)
                return;

            switch (m_HowToChoosePatrolRoots)
            {
                case HowToChoosePatrolRoots.FulfillCondition:
                    BuildConditionBasedPatrolPaths(maxNumberOfPaths);
                    break;

                case HowToChoosePatrolRoots.SortAndChooseFirstN:
                    BuildScoreBasedPatrolPaths(maxNumberOfPaths);
                    break;
            }
        }

        private void BuildConditionBasedPatrolPaths(int maxNumberOfPaths)
        {
            for (int i = 0; i < PatrolPoint.PatrolPoints.Count; i++)
            {
                PatrolPoint patrolPoint = PatrolPoint.PatrolPoints[i];

                if (patrolPoint == null || !patrolPoint.IsRoot)
                    continue;

                if (m_ConditionThatPatrolRootsHaveToFulfill != null &&
                    !m_ConditionThatPatrolRootsHaveToFulfill.IsFulfilled(patrolPoint.gameObject))
                    continue;

                AddSearchedPatrolPath(patrolPoint.transform);

                if (maxNumberOfPaths > 0 && m_PatrolPaths.Count >= maxNumberOfPaths)
                    break;
            }
        }

        private void BuildScoreBasedPatrolPaths(int maxNumberOfPaths)
        {
            m_ScoredPatrolRoots.Clear();

            bool lowestToHighest = m_HowToOrderScores == HowToOrderScores.LowestToHighest;
            Vector3 currentPosition = transform.position;
            ICachedInteractionScore scoreCalculator = m_ScoreToSortPatrolPoints;

            try
            {
                // Calculate each root's score only once, before sorting.
                for (int i = 0; i < PatrolPoint.PatrolPoints.Count; i++)
                {
                    PatrolPoint patrolPoint = PatrolPoint.PatrolPoints[i];

                    if (patrolPoint == null || !patrolPoint.IsRoot)
                        continue;

                    Transform root = patrolPoint.transform;

                    float score = scoreCalculator != null
                        ? scoreCalculator.CalculateScore(patrolPoint.gameObject)
                        : (root.position - currentPosition).sqrMagnitude;

                    if (float.IsNaN(score))
                        continue;

                    // Normalize descending scores so a single ascending comparer can be used.
                    float sortScore = lowestToHighest ? score : -score;

                    m_ScoredPatrolRoots.Add((root, sortScore, i));
                }

                m_ScoredPatrolRoots.Sort(CompareScoredPatrolRoots);

                // Build only the selected paths, preserving depth-first order within each.
                for (int i = 0; i < m_ScoredPatrolRoots.Count; i++)
                {
                    if (maxNumberOfPaths > 0 && m_PatrolPaths.Count >= maxNumberOfPaths)
                        break;

                    AddSearchedPatrolPath(m_ScoredPatrolRoots[i].Root);
                }
            }
            finally
            {
                // Retain list capacity for subsequent rebuilds without retaining root references.
                m_ScoredPatrolRoots.Clear();
            }
        }

        private static int CompareScoredPatrolRoots(
            (Transform Root, float SortScore, int RegistrationIndex) left,
            (Transform Root, float SortScore, int RegistrationIndex) right)
        {
            int comparison = left.SortScore.CompareTo(right.SortScore);

            // Preserve registration order when two roots have the same score.
            return comparison != 0
                ? comparison
                : left.RegistrationIndex.CompareTo(right.RegistrationIndex);
        }

        private void AddSearchedPatrolPath(Transform root)
        {
            if (root == null)
                return;

            List<Transform> path = new();
            DepthFirstCollectPatrolPoints(root, path);

            if (path.Count > 0)
                m_PatrolPaths.Add(path);
        }

        private int GetMaxNumberOfPatrolPaths()
        {
            if (m_MaxNumberOfPatrolPaths == null)
                return 0;

            return m_MaxNumberOfPatrolPaths.CalculateScoreAsInt();
        }

        private void DepthFirstCollectPatrolPoints(Transform currentTransform, List<Transform> path)
        {
            if (currentTransform == null)
                return;

            path.Add(currentTransform);

            for (int i = 0; i < currentTransform.childCount; i++)
            {
                DepthFirstCollectPatrolPoints(currentTransform.GetChild(i), path);
            }
        }

        private bool HasAnyValidPatrolPath()
        {
            for (int i = 0; i < m_PatrolPaths.Count; i++)
            {
                if (m_PatrolPaths[i] != null && m_PatrolPaths[i].Count > 0)
                    return true;
            }

            return false;
        }

        private Transform GetCurrentPatrolPoint()
        {
            if (!m_HasValidPatrolPath)
                return null;

            if (m_CurrentPathIndex < 0 || m_CurrentPathIndex >= m_PatrolPaths.Count)
                return null;

            List<Transform> currentPath = m_PatrolPaths[m_CurrentPathIndex];

            if (currentPath == null || currentPath.Count == 0)
                return null;

            if (m_CurrentPointIndex < 0 || m_CurrentPointIndex >= currentPath.Count)
                return null;

            return currentPath[m_CurrentPointIndex];
        }

        private void MoveWithTransform(float deltaTime)
        {
            Transform patrolPoint = GetCurrentPatrolPoint();

            if (patrolPoint == null)
                return;

            float movementSpeed = GetMovementSpeed();

            if (movementSpeed <= 0f)
                return;

            float maxDistanceDelta = movementSpeed * deltaTime;

            if (ShouldUseDirectFinalApproach(patrolPoint, maxDistanceDelta))
            {
                transform.position = Vector3.MoveTowards(
                    transform.position,
                    patrolPoint.position,
                    maxDistanceDelta);

                return;
            }

            Vector3 movementDirection = GetMovementDirectionTowardsPatrolPoint(patrolPoint);

            if (movementDirection.sqrMagnitude <= Mathf.Epsilon)
                return;

            transform.position += movementDirection * maxDistanceDelta;
        }

        private void MoveWithRigidbody()
        {
            Transform patrolPoint = GetCurrentPatrolPoint();

            if (patrolPoint == null)
                return;

            if (m_Rigidbody == null)
            {
                MoveWithTransform(Time.fixedDeltaTime);
                return;
            }

            float movementSpeed = GetMovementSpeed();

            if (movementSpeed <= 0f)
            {
                SetRigidbodyVelocity(Vector3.zero);
                return;
            }

            float maxDistanceDelta = movementSpeed * Time.fixedDeltaTime;

            Vector3 movementDirection;

            if (ShouldUseDirectFinalApproach(patrolPoint, maxDistanceDelta))
            {
                movementDirection = patrolPoint.position - transform.position;
            }
            else
            {
                movementDirection = GetMovementDirectionTowardsPatrolPoint(patrolPoint);
            }

            if (movementDirection.sqrMagnitude <= Mathf.Epsilon)
            {
                SetRigidbodyVelocity(Vector3.zero);
                return;
            }

            SetRigidbodyVelocity(movementDirection.normalized * movementSpeed);
        }

        private Vector3 GetMovementDirectionTowardsPatrolPoint(Transform patrolPoint)
        {
            if (patrolPoint == null)
                return Vector3.zero;

            Vector3 directionToPatrolPoint = patrolPoint.position - transform.position;

            if (directionToPatrolPoint.sqrMagnitude <= Mathf.Epsilon)
                return Vector3.zero;

            Vector3 directDirection = directionToPatrolPoint.normalized;

            if (m_PatrolMovementDirectionType != PatrolMovementDirectionType.SmoothFollowRotation)
                return directDirection;

            Vector3 forwardDirection = transform.forward;

            if (forwardDirection.sqrMagnitude <= Mathf.Epsilon)
                return directDirection;

            forwardDirection.Normalize();

            Vector3 smoothedDirection = Vector3.Slerp(
                directDirection,
                forwardDirection,
                Mathf.Clamp01(m_FollowRotationStrength));

            return ForceMinimumProgressTowardsTarget(smoothedDirection, directDirection);
        }

        private Vector3 ForceMinimumProgressTowardsTarget(Vector3 movementDirection, Vector3 directDirectionToTarget)
        {
            if (movementDirection.sqrMagnitude <= Mathf.Epsilon)
                return directDirectionToTarget;

            if (directDirectionToTarget.sqrMagnitude <= Mathf.Epsilon)
                return movementDirection.normalized;

            movementDirection.Normalize();
            directDirectionToTarget.Normalize();

            float minimumProgress = Mathf.Clamp(m_MinimumProgressTowardsTarget, 0.01f, 1f);

            float currentProgress = Vector3.Dot(movementDirection, directDirectionToTarget);

            if (currentProgress >= minimumProgress)
                return movementDirection;

            float maxAngleFromTarget = Mathf.Acos(minimumProgress);

            return Vector3.RotateTowards(
                directDirectionToTarget,
                movementDirection,
                maxAngleFromTarget,
                0f).normalized;
        }

        private bool ShouldUseDirectFinalApproach(Transform patrolPoint, float maxDistanceDelta)
        {
            if (patrolPoint == null)
                return false;

            if (m_PatrolMovementDirectionType != PatrolMovementDirectionType.SmoothFollowRotation)
                return false;

            float arrivalRadius = GetArrivalRadius(patrolPoint.gameObject);

            float directFinalApproachDistance =
                arrivalRadius + maxDistanceDelta * Mathf.Max(0f, m_DirectFinalApproachDistanceMultiplier);


            float distanceToTarget = Vector3.Distance(transform.position, patrolPoint.position);

            return distanceToTarget <= directFinalApproachDistance;
        }

        private void RotateWithTransform(float deltaTime)
        {
            Transform patrolPoint = GetCurrentPatrolPoint();

            if (patrolPoint == null)
                return;

            Vector3 direction = patrolPoint.position - transform.position;

            if (direction.sqrMagnitude <= Mathf.Epsilon)
                return;

            float rotationSpeed = GetRotationSpeed();

            if (rotationSpeed <= 0f)
                return;

            Quaternion targetRotation = Quaternion.LookRotation(direction.normalized, Vector3.up);

            transform.rotation = Quaternion.RotateTowards(
                transform.rotation,
                targetRotation,
                rotationSpeed * deltaTime);
        }

        private void RotateWithRigidbody()
        {
            Transform patrolPoint = GetCurrentPatrolPoint();

            if (patrolPoint == null)
                return;

            if (m_Rigidbody == null)
            {
                RotateWithTransform(Time.fixedDeltaTime);
                return;
            }

            Vector3 direction = patrolPoint.position - transform.position;

            if (direction.sqrMagnitude <= Mathf.Epsilon)
            {
                m_Rigidbody.angularVelocity = Vector3.zero;
                return;
            }

            float rotationSpeed = GetRotationSpeed();

            if (rotationSpeed <= 0f)
            {
                m_Rigidbody.angularVelocity = Vector3.zero;
                return;
            }

            Quaternion targetRotation = Quaternion.LookRotation(direction.normalized, Vector3.up);
            Quaternion rotationDifference = targetRotation * Quaternion.Inverse(m_Rigidbody.rotation);

            rotationDifference.ToAngleAxis(out float angleInDegrees, out Vector3 axis);

            if (angleInDegrees > 180f)
                angleInDegrees -= 360f;

            if (axis.sqrMagnitude <= Mathf.Epsilon)
            {
                m_Rigidbody.angularVelocity = Vector3.zero;
                return;
            }

            float angleInRadians = angleInDegrees * Mathf.Deg2Rad;
            float maxAngularSpeed = rotationSpeed * Mathf.Deg2Rad;

            float desiredAngularSpeed = angleInRadians / Time.fixedDeltaTime;
            desiredAngularSpeed = Mathf.Clamp(desiredAngularSpeed, -maxAngularSpeed, maxAngularSpeed);

            m_Rigidbody.angularVelocity = axis.normalized * desiredAngularSpeed;
        }

        private void CheckArrival()
        {
            Transform patrolPoint = GetCurrentPatrolPoint();

            if (patrolPoint == null)
                return;

            float arrivalRadius = GetArrivalRadius(patrolPoint.gameObject);


            float sqrDistance = AxisFilterTools.CalculateSquareDistance(m_AxisesToTakeIntoAccountWhenCalculatingArrivalDistance, patrolPoint.position, transform.position);

            if (sqrDistance <= arrivalRadius * arrivalRadius)
            {
                OnArrivedAtCurrentPatrolPoint(patrolPoint);
            }
        }

        private void OnArrivedAtCurrentPatrolPoint(Transform patrolPoint)
        {
            StopRigidbodyMovementIfNeeded();

            ExecuteEntityArrivedAction();
            m_OnEntityArrived?.Invoke(patrolPoint.gameObject);

            if (patrolPoint.TryGetComponent(out PatrolPoint patrolPointComponent))
            {
                patrolPointComponent.OnEntityArrived(gameObject);
            }

            if (m_AutoTransitionToNextPatrolPoint)
            {
                GoToNextPatrolPoint();
            }
        }

        private void ExecuteEntityArrivedAction()
        {
            if (m_ActionOnEntityArrived == null)
                return;

            if (m_ActionOnEntityArrived.SetGameObject(gameObject))
            {
                m_ActionOnEntityArrived.Execute();
            }
        }

        public void GoToNextPatrolPoint()
        {
            if (!m_HasValidPatrolPath)
                return;

            List<Transform> currentPath = m_PatrolPaths[m_CurrentPathIndex];

            m_CurrentPointIndex++;

            Transform currentPatrolPoint;

            if (m_CurrentPointIndex < currentPath.Count)
            {
                currentPatrolPoint = GetCurrentPatrolPoint();

                if (currentPatrolPoint != null)
                {
                    m_OnNextPatrolPoint?.Invoke(currentPatrolPoint.gameObject);
                }

                return;
            }

            m_CurrentPointIndex = 0;
            m_CurrentPathIndex++;

            if (m_CurrentPathIndex >= m_PatrolPaths.Count)
            {
                m_CurrentPathIndex = 0;
            }

            currentPatrolPoint = GetCurrentPatrolPoint();

            if (currentPatrolPoint != null)
            {
                m_OnNextPatrolPoint?.Invoke(currentPatrolPoint.gameObject);
            }
        }

        private float GetArrivalRadius(GameObject target)
        {
            if (m_ArrivalRadius == null)
                return DEFAULT_ARRIVAL_RADIUS;

            return Mathf.Max(0f, m_ArrivalRadius.CalculateScore(target));
        }

        private float GetMovementSpeed()
        {
            if (m_MovementSpeed == null)
                return 0f;

            float movementSpeed = Mathf.Max(0f, m_MovementSpeed.CalculateScore());

            switch (m_MovementMultiplierType)
            {
                case MovementMultiplierType.DontMultiplyMovement:
                    break;
                case MovementMultiplierType.MultiplyMovementByAverageLocalScale:
                    movementSpeed *= GetAverageLocalScale();
                    break;
                case MovementMultiplierType.MultiplyMovementByAverageWorldScale:
                    movementSpeed *= GetAverageWorldScale();
                    break;
                default:
                    break;
            }

            return movementSpeed;
        }

        private float GetAverageWorldScale()
        {
            Vector3 worldScale = transform.lossyScale;

            float averageScale =
                (Mathf.Abs(worldScale.x) +
                 Mathf.Abs(worldScale.y) +
                 Mathf.Abs(worldScale.z)) / 3f;

            return averageScale;
        }

        private float GetAverageLocalScale()
        {
            Vector3 localScale = transform.localScale;

            float averageScale =
                (Mathf.Abs(localScale.x) +
                 Mathf.Abs(localScale.y) +
                 Mathf.Abs(localScale.z)) / 3f;

            return averageScale;
        }

        private float GetRotationSpeed()
        {
            if (m_RotationSpeed == null)
                return 0f;

            return Mathf.Max(0f, m_RotationSpeed.CalculateScore());
        }

        private void StopRigidbodyMovementIfNeeded()
        {
            if (m_Rigidbody == null)
                return;

            if (m_PatrolMovementType == PatrolMovementType.RigidbodyVelocity)
                SetRigidbodyVelocity(Vector3.zero);

            if (m_PatrolRotationType == PatrolRotationType.RigidbodyAngularVelocity)
                m_Rigidbody.angularVelocity = Vector3.zero;
        }

        private void SetRigidbodyVelocity(Vector3 velocity)
        {
#if UNITY_6000_0_OR_NEWER
            m_Rigidbody.linearVelocity = velocity;
#else
            m_Rigidbody.velocity = velocity;
#endif
        }
    }
}