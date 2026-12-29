# SilverPillar Dungeon Room Activation

Unity 2021.3+ • Standalone core; optional Edgar Grid3D and SilverPillar.Minimap integrations.

## Installation

1. Extract the ZIP and use Package Manager → Add package from disk to select this package's package.json (or put the unpacked package inside your Unity project's Packages directory).
2. In Package Manager, select SilverPillar Dungeon Room Activation and import the **Edgar Grid3D Integration** sample if you use Edgar. It includes a separate asmdef referencing Edgar.Unity and the independent core.
3. Optionally import **Minimap Bridge** if using the focus-based SilverPillar.Minimap package. The sample references SilverPillar.Minimap, not Edgar. Don't import samples for packages you don't have installed.

Alternatively, move the needed sample scripts and their asmdefs into your own integrations package or Assets directory. Samples~ is deliberately not compiled until imported. No dependency on SilverPillar.Core, Odin or Edgar is introduced by the core package.

## Room prefab setup

Add DungeonRoomActivationGroup to each child container you want the controller to manage. For example:

```
Room Template
├── Geometry and Colliders         (unmarked, remains active)
├── Doors and Connectors           (unmarked, remains active)
├── Enemies                        (DungeonRoomActivationGroup: CurrentRoomOnly)
├── Lights                         (DungeonRoomActivationGroup: FollowController)
├── Decorations                    (DungeonRoomActivationGroup: FollowController)
├── VFX                            (DungeonRoomActivationGroup: FollowController)
└── Persistent Gameplay           (unmarked, remains active)
```

- Do NOT put DungeonRoomActivationGroup on the room root or nest marked groups. The controller rejects those configurations. Rooms and their detection volumes must remain enabled.
- Do NOT parent the player, other focus objects, the controller, permanent navigation geometry, room-detection colliders, or global managers under a controlled container. A focus safety check prevents a managed ancestor from deactivating the tracked transform, but it does not replace correct hierarchy design.
- Group activation uses GameObject.SetActive, so OnEnable/OnDisable and normal Unity lifetime effects apply. Children created under these groups inherit their active state. A group is explicitly owned by the activation controller, so it may be enabled even if it originally had activeSelf=false. Original group activeSelf values are restored when the controller is disabled or a dungeon is unregistered. Keep stateful objects that must run continuously outside controlled groups.
- Configure all group containers before registering the dungeon. Spawn new contents as children of a registered container; no additional registration is needed. If you add new group containers, re-register the graph (this starts a new visited history). Changing a group's policy at runtime requires calling controller.RefreshNow().
- Use group policies as desired. FollowController respects the global room selection; CurrentRoomOnly, OnceVisited and AlwaysActive deliberately override that selection, including in AllRooms mode. Group policy is independent of whether the room is logically active. IsRoomActive reports the global selection, not every group's activeSelf.

## Edgar Grid3D setup

1. On the DungeonGeneratorGrid3D GameObject, add DungeonRoomActivationController.
2. On the same object, add EdgarGrid3DRoomActivationPostProcess (from the imported sample). If the controller is located elsewhere, assign its reference.
3. Configure the desired mode. Leave Initial Rooms empty; the post-process registers everything at runtime, including corridor instances.
4. Put the post-process after the minimap adapter (if used), geometry modifications, connector/blocker processing, and NavMesh baking. Edgar executes post-process components in registration order and yields between callbacks. If the bake or spawning step is asynchronous or you use a custom pipeline, disable Register Automatically and call RegisterLatestLevel() only after all required tasks have completed.
5. The adapter adds DungeonRoom to generated room roots if missing. It reads Edgar's generated polygon and room elevation, applies configurable vertical detection limits, and creates a graph from actual used doors (ConnectedRoomInstance), including corridors. It does not toggle the original DoorHandler/connector/blocker objects.
6. The room-local height range defaults to -0.5 to +3 units relative to the room origin. Set Above/Below Room to match the player pivot and your actual room elevations. For special rooms, add DungeonRoom to the template, enable Override Generated Volume and configure its local detection box. The adapter assumes the standard Grid3D prefab orientation and quarter-turn solver rotations; if you independently reorient the generated room before registration, use the authored override.

For regeneration, call controller.ClearRooms() when unloading if desired, then register the new generated level. SetRooms replaces the entire previous graph, restores the old managed groups if still alive, clears visited history, and applies the newest graph on LateUpdate. Never move a controller underneath a group that it manages. The generator should destroy/unload its preceding dungeon as usual.

## Focus (choose one method)

### A. Standalone automatic focus registration

Add DungeonRoomFocus to the player's prefab and enable Focus This On Enable. It registers when spawned, even if the player exists before the controller. A new enabled focus takes precedence. Disabling an older focus does not clear a newer one. Destroying/disabling the current focus clears it. No singleton scene lookup or player assignment is required. All controllers using registered focus observe the same registration.

Manual focus transfer:
```csharp
otherCharacter.GetComponent<DungeonRoomFocus>().FocusThis();
```

### B. Manual focus

```csharp
controller.SetFocus(spawnedPlayer.transform);
// Later, switch back to automatic prefab registration:
controller.UseRegisteredFocus();
```

### C. Reuse SilverPillar.Minimap

Import the Minimap Bridge sample and add MinimapDungeonRoomActivationBridge to the controller object. Enable Add Room Relays on your existing EdgarGrid3DMinimapAdapter. The two integrations must reference the same runtime level. The bridge maps room IDs through each generated room's MinimapRoomRelay, rather than assuming enumeration order or copying the minimap's IDs. Ensure those relays are initialized by the minimap adapter. Use MinimapFocus on the player prefab as usual; there is no need to add DungeonRoomFocus as well.

The bridge subscribes to LayoutChanged, FocusChanged and FocusRoomChanged, waits until the minimap adapter has populated its relays, and updates the controller with the external room. This disables the controller's own position tracking. If the bridge is disabled, the controller returns to registered DungeonRoomFocus tracking.

The bridge targets the previously delivered focus-based minimap API (ActiveController, ActiveControllerChanged, Focus, FocusRoomID, NoRoom, HasLayout, UnityEvents, MinimapRoomRelay.RoomID). It will require adaptation for older or independently modified versions.

### D. External tracking from your own system

```csharp
controller.SetExternalRoom(currentRoom, playerTransform);
```

External tracking persists until SetFocus or UseRegisteredFocus is called. No automatic position queries are performed in this mode. Notify the controller whenever the room or focus changes. Pass null for unknown room; its configured Unknown Room Policy applies.

## Modes

| Global mode | Active rooms |
| --- | --- |
| Current Room Only | Current room |
| Current Room And Neighbours | Current room plus directly connected rooms |
| Graph Distance | Breadth-first expansion up to Graph Distance connections, including the current room |
| Previously Visited Rooms | All rooms visited since registration or last reset |
| All Rooms | All registered enabled room roots |

A corridor is a graph node, just like a room. In Room → Corridor → Room, distance 1 reaches the corridor and distance 2 reaches the second actual room. Enable Keep Corridors Active to exclude corridor FollowController groups from normal distance culling.

Default mode: Current Room And Neighbours. Default tracking interval: 0.1 seconds unscaled. Zero checks every frame. The tracker checks the cached current room first, its neighbours second, then other registered rooms only when necessary (initial spawn, teleport, etc.). Shared room boundaries prefer the current room to avoid oscillation. The containment query supports concave room polygons, root transforms and authored boxes. It does not require colliders or physics callbacks.

Unknown Room Policy:
- Keep Last Or Activate All (default): keeps last valid room during a doorway gap or lost focus; all FollowController groups are active if no room has ever been selected.
- Activate All: clears current room and activates all FollowController groups when unknown.
- Deactivate All: clears current room and deactivates FollowController groups when unknown, unless global mode is All Rooms.

For a game where expensive content must not activate until the player spawns, choose Deactivate All. Remember that groups with AlwaysActive or OnceVisited policies have their own rules. A caller can use ClearCurrentRoom() to invalidate the retained room on the next refresh; continuous auto-tracking can reacquire it afterward.

## Manually authored dungeons

Add DungeonRoom to each room root. Configure the local box (or set a polygon from code), configure Neighbours, and assign those rooms to the controller's Initial Rooms list. Connections are treated as undirected for activation. The core never references a generator.

## Public API and events

```csharp
controller.SetRooms(generatedRooms); // deferred to LateUpdate
controller.SetActivationMode(DungeonRoomActivationMode.GraphDistance);
controller.SetGraphDistance(2);
controller.SetKeepCorridorsActive(true);
controller.SetUnknownRoomPolicy(DungeonRoomUnknownRoomPolicy.DeactivateAll);
controller.RefreshNow(); // optional immediate apply; after baking only

controller.CurrentRoomChanged.AddListener(room =>
{
    // Null means unknown.
});
controller.RoomActivationChanged.AddListener((room, active) =>
{
    // Selection status, not individual group status.
});
controller.RoomsChanged.AddListener(() =>
{
    // A replacement graph has been installed, before activation is applied.
});
```

- CurrentRoom, Rooms, ActiveRoomCount, IsRoomActive(room), HasVisited(room)
- ResetVisitedRooms() clears history; the currently occupied room is immediately re-added on refresh.
- The controller batches input changes into a LateUpdate refresh. Current room is detected at the configured interval in unscaled time. Graph expansion and group changes are applied only for new room/graph/configuration/focus state or explicitly forced refresh. Buffers are reused after initial capacity growth. GameObjects are only toggled when their activeSelf differs from the target state. New groups are activated before obsolete groups are deactivated. Room events are emitted after group application.
- RoomsChanged signifies a full graph replacement (RoomActivationChanged emits initial selection for the new rooms); the controller does not emit per-room removal events for a discarded graph.
- Each room and its groups should belong to only one activation controller. Register/unregister on dungeon generation boundaries. For dynamically removed room roots or topology changes, supply the updated graph with SetRooms.

## NavMesh and gameplay

Keep structural floors, walls, doorway colliders and NavMeshSurface objects unmarked. Bake the complete NavMesh before applying room culling. Do not mark the NavMesh root as a group. With your TopDown Engine setup, placing enemy GameObjects under controlled containers prevents off-room enemy scripts and agents from updating. Re-activation may trigger enemy initialization or reset behaviour; test that against the actual enemy scripts and keep persistent state outside groups if needed. Avoid deactivating a room group while a moving enemy must cross that boundary; keep neighbouring rooms active or move persistent moving entities outside those containers.

The activation controller does not implement door locking, combat state, save/load, pooling, or NavMesh rebakes. Doors may subscribe to the room events independently, but are left active by default.

## Tests

Includes Edit Mode tests for room geometry, graph distance, policies, replacement, focus safety and events, plus Play Mode tests for procedural focus registration and controller shutdown/re-enable. To expose UPM tests in Unity Test Runner, add "com.silverpillar.dungeonroomactivation" to the project's manifest.json testables array and ensure Unity Test Framework is installed. No tests were run in Unity for this delivery.
