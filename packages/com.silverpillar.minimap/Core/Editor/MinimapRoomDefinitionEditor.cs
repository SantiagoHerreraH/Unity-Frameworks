using UnityEditor;
using UnityEngine;

namespace SilverPillar.Minimap.Editor
{
    [CustomEditor(typeof(MinimapRoomDefinition))]
    public sealed class MinimapRoomDefinitionEditor : UnityEditor.Editor
    {
        public override void OnInspectorGUI()
        {
            DrawDefaultInspector();
            var room = (MinimapRoomDefinition) target;
            if (GUILayout.Button("Validate footprint"))
            {
                try
                {
                    var p = MinimapPolygon.Clean(room.GetWorldFootprint());
                    int count = MinimapPolygon.Triangulate(p).Length / 3;
                    EditorUtility.DisplayDialog("Minimap footprint", "Valid: " + count + " triangles.", "OK");
                }
                catch (System.Exception e)
                {
                    EditorUtility.DisplayDialog("Invalid footprint", e.Message, "OK");
                }
            }
        }

        private void OnSceneGUI()
        {
            var room = (MinimapRoomDefinition) target;
            var points = room.LocalFootprint;
            if (points == null)
            {
                return;
            }
            Handles.color = Color.cyan;
            for (int i = 0; i < points.Length; i++)
            {
                var point = points[i];
                Vector3 world = room.transform.TransformPoint(new Vector3(point.x, room.LocalElevation, point.y));
                Handles.Label(world, " " + i);
                EditorGUI.BeginChangeCheck();
                Vector3 moved = Handles.PositionHandle(world, room.transform.rotation);
                if (EditorGUI.EndChangeCheck())
                {
                    Undo.RecordObject(room, "Move minimap footprint point");
                    Vector3 local = room.transform.InverseTransformPoint(moved);
                    points[i] = new Vector2(local.x, local.z);
                    PrefabUtility.RecordPrefabInstancePropertyModifications(room);
                    EditorUtility.SetDirty(room);
                }
            }
        }
    }
}
