using UnityEngine;

namespace SilverPillar.Minimap
{
    public sealed class MinimapDoorDefinition : MonoBehaviour
    {
        public int DoorID;
        public MinimapRoomDefinition RoomA, RoomB;
        [Min(0.01f)]
        public float Width = 1;
        public Transform OtherSide;
        public MinimapDoorState InitialState = MinimapDoorState.Open;
        public MinimapDoorData BuildDoor()
        {
            if (RoomA == null || RoomB == null)
            {
                throw new System.InvalidOperationException(name + ": assign both rooms.");
            }
            GetSide(transform, out var a, out var b);
            GetSide(OtherSide != null ? OtherSide : transform, out var c, out var d);
            return new MinimapDoorData
            {
                DoorID = DoorID,
                RoomA = RoomA.RoomID,
                RoomB = RoomB.RoomID,
                AStart = a,
                AEnd = b,
                BStart = c,
                BEnd = d,
                InitialState = InitialState
            };
        }

        private void GetSide(Transform side, out Vector2 a, out Vector2 b)
        {
            a = MinimapCoordinates.Project(side.TransformPoint(Vector3.left * Width * 0.5f));
            b = MinimapCoordinates.Project(side.TransformPoint(Vector3.right * Width * 0.5f));
        }
    }
}
