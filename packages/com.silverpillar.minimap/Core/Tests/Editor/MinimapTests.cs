using System;
using NUnit.Framework;
using UnityEngine;

namespace SilverPillar.Minimap.Tests
{
    public sealed class MinimapTests
    {
        private GameObject m_Object;
        private MinimapController m_Controller;
        [SetUp] public void Setup(){m_Object=new GameObject("Test minimap");m_Controller=m_Object.AddComponent<MinimapController>();}
        [TearDown] public void Cleanup(){UnityEngine.Object.DestroyImmediate(m_Object);}
        private static Vector2[] Square(float x=0,float z=0)=>new[]{
            new Vector2(x,z),new Vector2(x+4,z),new Vector2(x+4,z+4),new Vector2(x,z+4)};
        private static MinimapRoomData Room(int id,int floor,float x,float elevation=0)=>new MinimapRoomData
        {
            RoomID=id,FloorID=floor,Footprint=Square(x,0),Elevation=elevation,MinY=elevation-.5f,MaxY=elevation+2
        };
        private static MinimapLayoutData Layout()
        {
            var l=new MinimapLayoutData{Seed=42,LayoutKey="Test"};
            l.Rooms.Add(Room(10,0,0));l.Rooms.Add(Room(20,0,4));l.Rooms.Add(Room(30,1,0,5));
            l.Doors.Add(new MinimapDoorData{DoorID=100,RoomA=10,RoomB=20,AStart=new Vector2(4,1),AEnd=new Vector2(4,2),
                BStart=new Vector2(4,1),BEnd=new Vector2(4,2)});
            l.Doors.Add(new MinimapDoorData{DoorID=101,RoomA=10,RoomB=30,InitialState=MinimapDoorState.Hidden});
            return l;
        }

        [Test] public void TriangulatesConcavePolygonInBothOrders()
        {
            var p=new[]{new Vector2(0,0),new Vector2(4,0),new Vector2(4,1),new Vector2(1,1),new Vector2(1,4),new Vector2(0,4)};
            Assert.AreEqual(7,TriangleArea(p,MinimapPolygon.Triangulate(p)),.0001f);
            Array.Reverse(p);Assert.AreEqual(7,TriangleArea(p,MinimapPolygon.Triangulate(p)),.0001f);
            Assert.IsFalse(MinimapPolygon.Contains(p,new Vector2(2,2)));
            Assert.IsTrue(MinimapPolygon.Contains(p,new Vector2(.5f,3)));
            Assert.IsTrue(MinimapPolygon.Contains(p,new Vector2(1,3)));
        }
        private static float TriangleArea(Vector2[] p,int[] triangles)
        {
            float total=0;
            for(int i=0;i<triangles.Length;i+=3)
            {
                Vector2 a=p[triangles[i+1]]-p[triangles[i]],b=p[triangles[i+2]]-p[triangles[i]];
                total+=Mathf.Abs(a.x*b.y-a.y*b.x)*.5f;
            }
            return total;
        }
        [Test] public void RemovesClosingDuplicateAndCollinearVertices()
        {
            var p=new[]{new Vector2(0,0),new Vector2(2,0),new Vector2(4,0),new Vector2(4,4),new Vector2(0,4),new Vector2(0,0)};
            Assert.AreEqual(4,MinimapPolygon.Clean(p).Length);
        }
        [Test] public void RejectsSelfIntersection()
        {
            var p=new[]{Vector2.zero,new Vector2(4,4),new Vector2(0,4),new Vector2(4,0)};
            Assert.Throws<ArgumentException>(()=>MinimapPolygon.Triangulate(p));
        }
        [Test] public void ResolvesOverlappingFloors()
        {
            m_Controller.SetLayout(Layout());
            Assert.IsTrue(m_Controller.TryFindRoom(new Vector3(2,0,2),out int id));Assert.AreEqual(10,id);
            Assert.IsTrue(m_Controller.TryFindRoom(new Vector3(2,5,2),out id));Assert.AreEqual(30,id);
            Assert.IsFalse(m_Controller.TryFindRoom(new Vector3(2,20,2),out _));
            m_Controller.SetPlayerRoom(30);Assert.AreEqual(1,m_Controller.PlayerFloorID);
        }
        [Test] public void DiscoveryRespectsSecretDoors()
        {
            m_Controller.SetLayout(Layout());m_Controller.SetPlayerRoom(10);
            Assert.AreEqual(MinimapRoomVisibility.Explored,m_Controller.GetRoomVisibility(10));
            Assert.AreEqual(MinimapRoomVisibility.Discovered,m_Controller.GetRoomVisibility(20));
            Assert.AreEqual(MinimapRoomVisibility.Hidden,m_Controller.GetRoomVisibility(30));
            m_Controller.SetDoorState(101,MinimapDoorState.Open);
            Assert.AreEqual(MinimapRoomVisibility.Discovered,m_Controller.GetRoomVisibility(30));
        }
        [Test] public void SaveRestoreAndRejectDifferentLayout()
        {
            m_Controller.SetLayout(Layout());m_Controller.SetPlayerRoom(10);m_Controller.SetDoorState(100,MinimapDoorState.Locked);
            string json=m_Controller.CaptureExplorationJson();
            var equivalent=Layout();equivalent.Rooms.Reverse();equivalent.Doors.Reverse();
            m_Controller.SetLayout(equivalent);
            Assert.IsTrue(m_Controller.RestoreExplorationJson(json));
            Assert.AreEqual(MinimapRoomVisibility.Explored,m_Controller.GetRoomVisibility(10));
            Assert.AreEqual(MinimapDoorState.Locked,m_Controller.GetDoorState(100));
            var changed=Layout();changed.Seed=43;m_Controller.SetLayout(changed);
            Assert.IsFalse(m_Controller.RestoreExplorationJson(json));
        }
        [Test] public void BadLayoutDoesNotDiscardCurrentLayout()
        {
            m_Controller.SetLayout(Layout());string prior=m_Controller.LayoutSignature;
            var bad=Layout();bad.Rooms.Add(bad.Rooms[0]);
            Assert.Throws<ArgumentException>(()=>m_Controller.SetLayout(bad));Assert.AreEqual(prior,m_Controller.LayoutSignature);
        }
        [Test] public void FineFogPersistsRevealedTexels()
        {
            var serialized=new UnityEditor.SerializedObject(m_Controller);
            serialized.FindProperty("m_UseFineFog").boolValue=true;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            m_Controller.SetLayout(Layout());
            m_Controller.RevealArea(0,new Vector3(2,0,2),1.5f);
            var captured=m_Controller.CaptureExploration();
            int original=captured.Fog.Find(f=>f.FloorID==0).Revealed.Count;
            Assert.Greater(original,0);
            m_Controller.SetLayout(Layout());
            Assert.IsTrue(m_Controller.RestoreExploration(captured));
            Assert.AreEqual(original,m_Controller.CaptureExploration().Fog.Find(f=>f.FloorID==0).Revealed.Count);
        }
        [Test] public void NorthUpAndPlayerUpCoordinateMath()
        {
            // A player facing east has yaw +90. World east must be screen up.
            var east=MinimapCoordinates.Rotate(Vector2.right,90);
            Assert.AreEqual(0,east.x,.0001f);Assert.AreEqual(1,east.y,.0001f);
            Vector2 point=new Vector2(10,-2);
            Assert.Less((MinimapCoordinates.Rotate(MinimapCoordinates.Rotate(point,37),-37)-point).magnitude,.0001f);
        }
    }
}
