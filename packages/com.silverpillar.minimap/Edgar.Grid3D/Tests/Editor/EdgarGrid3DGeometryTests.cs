using System.Collections.Generic;
using NUnit.Framework;
using global::Edgar.Unity;
using UnityEngine;
using SilverPillar.Minimap.Edgar;

namespace SilverPillar.Minimap.EdgarTests
{
    public sealed class EdgarGrid3DGeometryTests
    {
        private GameObject m_Prefab, m_Instance;
        private GeneratorSettingsGrid3D m_Settings;
        [SetUp]
        public void Setup()
        {
            m_Prefab = new GameObject("Template");
            m_Instance = new GameObject("Instance");
            m_Settings = ScriptableObject.CreateInstance<GeneratorSettingsGrid3D>();
            m_Settings.CellSize = new Vector3(2, 3, 2);
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(m_Instance);
            Object.DestroyImmediate(m_Prefab);
            Object.DestroyImmediate(m_Settings);
        }

        [Test]
        public void CenteredRotatedOutlineDoesNotDoubleApplyPositionOrRotation()
        {
            m_Instance.transform.position = new Vector3(20, 6, -10);
            m_Instance.transform.rotation = Quaternion.Euler(0, 90, 0);
            // Original room [0,2] x [0,1]; yaw +90 maps (x,z) -> (z,-x).
            var p = new Polygon2D(new List<Vector2Int>
            {
                new Vector2Int(7, 8), new Vector2Int(7, 6), new Vector2Int(8, 6), new Vector2Int(8, 8)
            });
            var room = new RoomInstanceGrid3D(null, false, null, m_Prefab, m_Instance, new Vector3Int(7, 2, 8), p);
            var points = EdgarGrid3DMinimapAdapter.GetWorldOutline(room, m_Settings);
            var bounds = MinimapPolygon.Bounds(points);
            Assert.AreEqual(20, bounds.xMin, 0.001f);
            Assert.AreEqual(22, bounds.xMax, 0.001f);
            Assert.AreEqual(-14, bounds.yMin, 0.001f);
            Assert.AreEqual(-10, bounds.yMax, 0.001f);
        }

        [TestCase(1, 0, 0, 1, 1, 1)]
        [TestCase(-1, 0, 1, 0, 0, 0)]
        [TestCase(0, 1, 0, 0, 0, 1)]
        [TestCase(0, -1, 1, 1, 1, 0)]
        public void ConvertsSingleUsedDoorTileToBoundaryPoints(int dx, int dz, int ax, int az, int bx, int bz)
        {
            var handler = m_Instance.AddComponent<DoorHandlerGrid3D>();
            handler.DirectionVector = new Vector3Int(dx, 0, dz);
            var room = new RoomInstanceGrid3D(null, false, null, m_Prefab, m_Instance, Vector3Int.zero, null);
            var door = new DoorInstanceGrid3D(null, null, null, DoorDirection.Undirected, handler, new OrthogonalLine(Vector3Int.zero,
                Vector3Int.zero));
            EdgarGrid3DMinimapAdapter.GetWorldDoor(room, door, m_Settings, out var a, out var b);
            Assert.AreEqual(new Vector2(ax * 2, az * 2), a);
            Assert.AreEqual(new Vector2(bx * 2, bz * 2), b);
        }
    }
}
