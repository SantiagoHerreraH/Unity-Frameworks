using Unity.Cinemachine;
using UnityEngine;

namespace SilverPillar.Integrations.Cinemachine
{
    /// <summary>
    /// Confines the projected viewport to the local XZ rectangle of a BoxCollider.
    /// Designed for an upright, optionally Y-rotated room boundary.
    /// </summary>
    [ExecuteAlways]
    [DisallowMultipleComponent]
    [AddComponentMenu("SilverPillar/Cinemachine/Cinemachine Ground Plane Confiner")]
    public class CinemachineGroundPlaneConfiner : CinemachineExtension
    {
        public enum ConfinementStatus
        {
            NoBounds,
            InvalidBounds,
            UnsupportedProjection,
            InvalidFootprint,
            FootprintTooLarge,
            Confined
        }

        [Header("Bounds")]
        [SerializeField]
        [Tooltip("Defines the room's rectangular XZ bounds. The collider need not contain the camera.")]
        private BoxCollider m_BoundingVolume;

        [SerializeField]
        [Tooltip("Height of the ground plane above the bottom of the box, in its local units.")]
        private float m_GroundHeightOffset;

        [SerializeField, Min(0f)]
        [Tooltip("Inset from each room edge, in the collider's local units.")]
        private float m_EdgePadding;

        [Header("Small Rooms")]
        [SerializeField]
        [Tooltip("Reduce orthographic size or vertical field of view if the viewport cannot fit. Otherwise center the viewport along any axis that is too small.")]
        private bool m_AutoZoomToFit = true;

        [SerializeField, Min(0.001f)]
        private float m_MinOrthographicSize = 0.1f;

        [SerializeField, Range(1f, 179f)]
        private float m_MinFieldOfView = 5f;

        private const float Epsilon = 0.00001f;
        private const int ZoomIterations = 20;

        public BoxCollider BoundingVolume
        {
            get => m_BoundingVolume;
            set => SetBounds(value);
        }

        public ConfinementStatus Status { get; private set; }
        public Vector3 LastCorrection { get; private set; }
        public bool IsFullyConfined => Status == ConfinementStatus.Confined;

        public void SetBounds(BoxCollider bounds)
        {
            m_BoundingVolume = bounds;
            Status = bounds == null
                ? ConfinementStatus.NoBounds
                : ConfinementStatus.InvalidFootprint;
            LastCorrection = Vector3.zero;
        }

        public void SetBounds(BoxCollider bounds, float groundHeightOffset)
        {
            m_GroundHeightOffset = groundHeightOffset;
            SetBounds(bounds);
        }

        public void ClearBounds()
        {
            SetBounds(null);
        }

        protected override void PostPipelineStageCallback(
            CinemachineVirtualCameraBase vcam,
            CinemachineCore.Stage stage,
            ref CameraState state,
            float deltaTime)
        {
            // Evaluate after body, aim, noise and the other procedural stages.
            if (stage != CinemachineCore.Stage.Finalize)
                return;

            LastCorrection = Vector3.zero;

            if (m_BoundingVolume == null)
            {
                Status = ConfinementStatus.NoBounds;
                return;
            }

            Transform boundsTransform = m_BoundingVolume.transform;
            Vector3 center = m_BoundingVolume.center;
            Vector3 halfSize = m_BoundingVolume.size * 0.5f;
            float padding = Mathf.Max(0f, m_EdgePadding);
            float groundY = center.y - halfSize.y + m_GroundHeightOffset;
            Vector2 boundsMin = new Vector2(
                center.x - halfSize.x + padding,
                center.z - halfSize.z + padding);
            Vector2 boundsMax = new Vector2(
                center.x + halfSize.x - padding,
                center.z + halfSize.z - padding);

            if (!HasValidTransform(boundsTransform) ||
                boundsMax.x <= boundsMin.x || boundsMax.y <= boundsMin.y ||
                !IsFinite(groundY))
            {
                Status = ConfinementStatus.InvalidBounds;
                return;
            }

            LensSettings lens = state.Lens;

            // Physical cameras can have sensor gate fitting and lens shift.
            // Their projection is not represented by this symmetric frustum.
            if (lens.IsPhysicalCamera)
            {
                Status = ConfinementStatus.UnsupportedProjection;
                return;
            }

            if (!IsFinite(lens.Aspect) || lens.Aspect <= Epsilon)
            {
                Status = ConfinementStatus.InvalidFootprint;
                return;
            }

            Vector3 position = state.GetFinalPosition();
            Quaternion rotation = state.GetFinalOrientation();

            bool valid = TryGetFootprint(
                boundsTransform, groundY, position, rotation, lens,
                out Vector2 footprintMin, out Vector2 footprintMax);

            if (m_AutoZoomToFit &&
                (!valid || !Fits(footprintMin, footprintMax, boundsMin, boundsMax)))
            {
                LensSettings zoomedLens = lens;

                if (TryZoomToFit(
                    boundsTransform, groundY, position, rotation,
                    boundsMin, boundsMax, ref zoomedLens,
                    out Vector2 zoomedMin, out Vector2 zoomedMax))
                {
                    lens = zoomedLens;
                    footprintMin = zoomedMin;
                    footprintMax = zoomedMax;
                    valid = true;
                    state.Lens = lens;
                }
            }

            if (!valid)
            {
                Status = ConfinementStatus.InvalidFootprint;
                return;
            }

            // Each axis is independent. A horizontal camera translation shifts
            // every ground intersection by exactly the same local XZ amount.
            float x = GetAxisCorrection(
                footprintMin.x, footprintMax.x, boundsMin.x, boundsMax.x);
            float z = GetAxisCorrection(
                footprintMin.y, footprintMax.y, boundsMin.y, boundsMax.y);

            LastCorrection = boundsTransform.TransformVector(new Vector3(x, 0f, z));
            state.PositionCorrection += LastCorrection;

            Status = Fits(footprintMin, footprintMax, boundsMin, boundsMax)
                ? ConfinementStatus.Confined
                : ConfinementStatus.FootprintTooLarge;
        }

        private bool TryZoomToFit(
            Transform boundsTransform,
            float groundY,
            Vector3 position,
            Quaternion rotation,
            Vector2 boundsMin,
            Vector2 boundsMax,
            ref LensSettings lens,
            out Vector2 footprintMin,
            out Vector2 footprintMax)
        {
            footprintMin = footprintMax = Vector2.zero;
            bool orthographic = lens.Orthographic;
            float original = orthographic ? lens.OrthographicSize : lens.FieldOfView;

            if (!IsFinite(original) || original <= 0f)
                return false;

            float minimum = orthographic
                ? Mathf.Max(0.001f, m_MinOrthographicSize)
                : Mathf.Clamp(m_MinFieldOfView, 1f, 179f);

            minimum = Mathf.Min(original, minimum);

            LensSettings candidate = lens;
            SetZoom(ref candidate, minimum);

            if (!TryGetFootprint(
                boundsTransform, groundY, position, rotation, candidate,
                out footprintMin, out footprintMax))
                return false;

            // If even the smallest allowed lens cannot fit, use it for the
            // best available confinement and let the caller report overflow.
            lens = candidate;

            if (!Fits(footprintMin, footprintMax, boundsMin, boundsMax))
                return true;

            // Find the widest view that still fits, without exceeding the
            // lens size originally requested by Cinemachine.
            float low = minimum;
            float high = original;

            for (int i = 0; i < ZoomIterations; i++)
            {
                float middle = (low + high) * 0.5f;
                SetZoom(ref candidate, middle);

                if (TryGetFootprint(
                        boundsTransform, groundY, position, rotation, candidate,
                        out Vector2 min, out Vector2 max) &&
                    Fits(min, max, boundsMin, boundsMax))
                {
                    low = middle;
                    lens = candidate;
                    footprintMin = min;
                    footprintMax = max;
                }
                else
                {
                    high = middle;
                }
            }

            return true;
        }

        private static void SetZoom(ref LensSettings lens, float value)
        {
            if (lens.Orthographic)
                lens.OrthographicSize = value;
            else
                lens.FieldOfView = value;
        }

        private static bool TryGetFootprint(
            Transform boundsTransform,
            float groundY,
            Vector3 position,
            Quaternion rotation,
            LensSettings lens,
            out Vector2 footprintMin,
            out Vector2 footprintMax)
        {
            footprintMin = new Vector2(float.PositiveInfinity, float.PositiveInfinity);
            footprintMax = new Vector2(float.NegativeInfinity, float.NegativeInfinity);

            float size = lens.Orthographic ? lens.OrthographicSize : lens.FieldOfView;
            if (!IsFinite(size) || size <= 0f ||
                (!lens.Orthographic && size >= 180f))
                return false;

            float halfHeight = lens.Orthographic
                ? size
                : Mathf.Tan(size * 0.5f * Mathf.Deg2Rad);
            float halfWidth = halfHeight * lens.Aspect;

            if (!IsFinite(halfHeight) || !IsFinite(halfWidth))
                return false;

            Vector3 localPosition = boundsTransform.InverseTransformPoint(position);
            Vector3 right = boundsTransform.InverseTransformVector(rotation * Vector3.right);
            Vector3 up = boundsTransform.InverseTransformVector(rotation * Vector3.up);
            Vector3 forward = boundsTransform.InverseTransformVector(rotation * Vector3.forward);

            if (localPosition.y <= groundY)
                return false;

            // Cast all four viewport corner rays. Intersections with a plane
            // form a convex quadrilateral if every ray points at the plane.
            for (int i = 0; i < 4; i++)
            {
                float x = (i & 1) == 0 ? -halfWidth : halfWidth;
                float y = (i & 2) == 0 ? -halfHeight : halfHeight;

                Vector3 origin = localPosition;
                Vector3 direction = forward;
                Vector3 offset = right * x + up * y;

                if (lens.Orthographic)
                    origin += offset;
                else
                    direction += offset;

                // Require a downward ray with a forward intersection.
                // The relative test avoids dependence on the collider scale.
                if (direction.y >= 0f ||
                    Mathf.Abs(direction.y) <= Epsilon * direction.magnitude)
                    return false;

                float t = (groundY - origin.y) / direction.y;
                if (!IsFinite(t) || t < 0f)
                    return false;

                Vector3 hit = origin + direction * t;
                if (!IsFinite(hit.x) || !IsFinite(hit.z))
                    return false;

                Vector2 point = new Vector2(hit.x, hit.z);
                footprintMin = Vector2.Min(footprintMin, point);
                footprintMax = Vector2.Max(footprintMax, point);
            }

            return true;
        }

        private static bool Fits(
            Vector2 footprintMin, Vector2 footprintMax,
            Vector2 boundsMin, Vector2 boundsMax)
        {
            Vector2 footprintSize = footprintMax - footprintMin;
            Vector2 boundsSize = boundsMax - boundsMin;
            return footprintSize.x <= boundsSize.x &&
                   footprintSize.y <= boundsSize.y;
        }

        private static float GetAxisCorrection(
            float footprintMin, float footprintMax,
            float boundsMin, float boundsMax)
        {
            float minCorrection = boundsMin - footprintMin;
            float maxCorrection = boundsMax - footprintMax;

            if (minCorrection <= maxCorrection)
                return Mathf.Clamp(0f, minCorrection, maxCorrection);

            // No possible translation fits: distribute overflow equally.
            return (minCorrection + maxCorrection) * 0.5f;
        }

        private static bool HasValidTransform(Transform t)
        {
            Vector3 x = t.TransformVector(Vector3.right);
            Vector3 y = t.TransformVector(Vector3.up);
            Vector3 z = t.TransformVector(Vector3.forward);

            if (x.sqrMagnitude <= Epsilon * Epsilon ||
                y.sqrMagnitude <= Epsilon * Epsilon ||
                z.sqrMagnitude <= Epsilon * Epsilon)
                return false;

            x.Normalize();
            y.Normalize();
            z.Normalize();

            // Upright, orthogonal box, optionally rotated around world Y.
            // Reject tilted, inverted or sheared bounds.
            return Mathf.Abs(x.y) <= Epsilon &&
                   Mathf.Abs(z.y) <= Epsilon &&
                   y.y >= 1f - Epsilon &&
                   Mathf.Abs(Vector3.Dot(x, z)) <= Epsilon;
        }

        private static bool IsFinite(float value)
        {
            return !float.IsNaN(value) && !float.IsInfinity(value);
        }
    }
}
