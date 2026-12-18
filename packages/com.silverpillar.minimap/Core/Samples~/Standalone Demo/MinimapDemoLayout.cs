using UnityEngine;
using UnityEngine.Serialization;

namespace SilverPillar.Minimap.Samples
{
    // Attach to an empty GameObject in a test scene. Add MinimapFocus to the moving object (or assign Focus below).
    // Move the player's Transform in the Scene view in Play Mode to explore.
    public sealed class MinimapDemoLayout : MonoBehaviour, IMinimapLayoutProvider
    {
        public MinimapController Controller;
        [FormerlySerializedAs("Player")]
        public Transform Focus;
        [SerializeField]
        private bool m_BuildOnStart = true;
        private void Start()
        {
            if (m_BuildOnStart)
            {
                Generate();
            }
        }

        [ContextMenu("Generate sample minimap")]
        public void Generate()
        {
            var controller = Controller != null ? Controller : MinimapController.ActiveController;
            if (controller == null)
            {
                return;
            }
            if (Focus != null)
            {
                controller.SetFocus(Focus);
            }
            controller.SetLayout(BuildLayout());
        }

        public MinimapLayoutData BuildLayout()
        {
            var l = new MinimapLayoutData
            {
                LayoutKey = "StandaloneDemo",
                Seed = 123
            };
            l.Rooms.Add(Room(0, 0, 0, MinimapRoomType.Entrance, new Vector2(0, 0), new Vector2(6, 0), new Vector2(6, 6), new Vector2(0,
                6)));
            l.Rooms.Add(Room(1, 0, 0, MinimapRoomType.Corridor, new Vector2(6, 2), new Vector2(10, 2), new Vector2(10, 4), new Vector2(6,
                4)));
            l.Rooms.Add(Room(2, 0, 0, MinimapRoomType.Treasure, new Vector2(10, 0), new Vector2(16, 0), new Vector2(16, 3),
                new Vector2(14, 3), new Vector2(14, 6), new Vector2(10, 6)));
            l.Rooms.Add(Room(3, 1, 5, MinimapRoomType.Stairs, new Vector2(10, 0), new Vector2(14, 0), new Vector2(14, 6), new Vector2(10,
                6)));
            l.Doors.Add(Door(0, 0, 1, new Vector2(6, 2), new Vector2(6, 4)));
            l.Doors.Add(Door(1, 1, 2, new Vector2(10, 2), new Vector2(10, 4)));
            l.Doors.Add(Door(2, 2, 3, new Vector2(12, 5), new Vector2(13, 5)));
            return l;
        }

        private static MinimapRoomData Room(int id, int floor, float elevation, MinimapRoomType type, params Vector2[] points)
            => new MinimapRoomData
        {
            RoomID = id,
            FloorID = floor,
            Elevation = elevation,
            MinY = elevation - 0.5f,
            MaxY = elevation + 2.5f,
            RoomType = type,
            Footprint = points
        };
        private static MinimapDoorData Door(int id, int a, int b, Vector2 start, Vector2 end)
            => new MinimapDoorData
        {
            DoorID = id,
            RoomA = a,
            RoomB = b,
            AStart = start,
            AEnd = end,
            BStart = start,
            BEnd = end
        };
    }
}
