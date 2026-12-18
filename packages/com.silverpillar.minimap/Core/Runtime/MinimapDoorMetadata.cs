using UnityEngine;

namespace SilverPillar.Minimap
{
    // Optional on a spawned doorway/door-handler. Generator adapters may read it.
    [DisallowMultipleComponent]
    public sealed class MinimapDoorMetadata : MonoBehaviour
    {
        public MinimapDoorState InitialState = MinimapDoorState.Open;
    }
}
