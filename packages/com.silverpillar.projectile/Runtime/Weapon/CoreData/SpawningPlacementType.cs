using SilverPillar.Core;
using Sirenix.OdinInspector;
using Sirenix.Serialization;
using System;
using UnityEngine;

namespace SilverPillar.Projectile
{
    [CreateAssetMenu(fileName = "SpawningPlacementType", menuName = "SilverPillar/Projectile/Weapon/Core/SpawningPlacementType")]
    public class SpawningPlacementType : SaveableScriptableObject
    {
        [OdinSerialize, ShowInInspector]
        private ShapePlacement m_ShapePlacement;

        public ShapePlacement Clone()
        {
            return m_ShapePlacement.Clone() as ShapePlacement;
        }
    }

    [Serializable]
    public class ShapePlacement : ICachedGameAction
    {
        [Title("Settings")]

        [OdinSerialize, ShowInInspector]
        private IntCachedScore m_NumberOfGameObjectsToFormAShape;

        [Title("Orientation")]
        [SerializeField]
        private Space m_SpaceOfPlacement;
        [SerializeField, ShowIf(nameof(m_SpaceOfPlacement), Space.Self)]
        private Transform LocalSpaceReference;
        [SerializeField]
        private Vector3 m_ForwardVectorOfPlacement;


        [Title("Shape")]

        [OdinSerialize, ShowInInspector]
        private IShape Shape;

        [Title("Shape Number")]

        [OdinSerialize]
        public ICachedScore m_ShapeNumber;

        [OdinSerialize, Tooltip("If there is more than one shape, the second shape will be larger and will surround the previous shape and so on.")]
        public ICachedScore m_SpaceBetweenShapes;


        private GameObject m_Self;
        public ICachedGameAction Clone()
        {
            throw new System.NotImplementedException();
        }

        public void Execute()
        {
            throw new System.NotImplementedException();
        }

        public GameObject GetGameObject()
        {
            throw new System.NotImplementedException();
        }

        public bool SetGameObject(GameObject gameObj)
        {
            throw new System.NotImplementedException();
        }
    }

    public interface IShape
    {
        public void SetInPlace(Transform transformToMove, Vector3 forwardVectorOfPlacement); // you will need to change this to take into account shape number, number of gameobjects and so on
    }

    public enum WhatIsFacingForward
    {
        Side,
        Edges
    }

    public enum PlacementDirection
    {
        LeftToRight,
        RighToLeft
    }

    [Serializable]
    public class CirclePlacement : IShape
    {
        public enum PlacementOrder //make one of these per shape
        {
            PrioritizeClosestInAngleToForward,
            SpreadAcrossEqualAngles,
            Random
        }

        [SerializeField]
        private PlacementOrder m_PlacementOrder;
        [SerializeField, ShowIf(nameof(m_PlacementOrder), PlacementOrder.SpreadAcrossEqualAngles)]
        private WhatIsFacingForward m_WhatIsFacingForward;
        [OdinSerialize, ShowInInspector]
        private ICachedScore m_RatioToFurthestPoint;
        [OdinSerialize, ShowInInspector]
        private ICachedScore m_NumberOfSides;

        public void SetInPlace(Transform transformToMove, Vector3 forwardVectorOfPlacement)
        {
            throw new NotImplementedException();
        }
    }

    [Serializable]
    public class PolygonPlacement : IShape
    {
        public enum PlacementOrder //make one of these per shape
        {
            PrioritizeClosestInAngleToForward,
            EdgesFirst,
            CenterOfSidesFirst,
            Random
        }

        [SerializeField]
        private PlacementOrder m_PlacementOrder;
        [SerializeField]
        private WhatIsFacingForward m_WhatIsFacingForward;
        private bool m_ShowPlacementDirection =>
            m_PlacementOrder == PlacementOrder.EdgesFirst ||
            m_PlacementOrder == PlacementOrder.CenterOfSidesFirst;
        [SerializeField, Tooltip("How to procede after done placing edges or centers of sides"), ShowIf(nameof(m_ShowPlacementDirection))]
        private PlacementDirection m_PlacementDirection;
        [OdinSerialize, ShowInInspector]
        private ICachedScore m_RatioToFurthestPoint;
        [OdinSerialize, ShowInInspector]
        private ICachedScore m_NumberOfSides;

        public void SetInPlace(Transform transformToMove, Vector3 forwardVectorOfPlacement)
        {
            throw new NotImplementedException();
        }
    }

    [Serializable]
    public class StarPlacement : IShape
    {
        public enum WhatIsFacingForward
        {
            Valleys,
            Peaks
        }
        public enum PlacementOrder //make one of these per shape
        {
            PrioritizeClosestInAngleToForward,
            ValleysFirst,
            PeaksFirst,
            Random
        }

        [SerializeField]
        private PlacementOrder m_PlacementOrder;
        [SerializeField]
        private WhatIsFacingForward m_WhatIsFacingForward;
        private bool m_ShowPlacementDirection =>
            m_PlacementOrder == PlacementOrder.ValleysFirst ||
            m_PlacementOrder == PlacementOrder.PeaksFirst;
        [SerializeField, Tooltip("How to procede after done placing valleys or peaks"), ShowIf(nameof(m_ShowPlacementDirection))]
        private PlacementDirection m_PlacementDirection;
        public ICachedScore RatioToClosestPoint;
        public ICachedScore RatioToFurthestPoint;
        public ICachedScore NumberOfSides;

        public void SetInPlace(Transform transformToMove, Vector3 forwardVectorOfPlacement)
        {
            throw new NotImplementedException();
        }
    }
}
