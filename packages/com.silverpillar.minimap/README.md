# SilverPillar Minimap
## Standalone 3D dungeon minimap + optional Edgar Grid3D integration

A data-driven, world-XZ, uGUI minimap framework. The minimap uses custom `MaskableGraphic` meshes, not a second camera or a RenderTexture of the scene.

**Target:** Unity 2021.3 LTS or later with Unity UI (uGUI), your existing SilverPillar.Core assembly (including `SingletonComponent<T>`), and Odin Inspector/Serialization. The core is independent of Edgar, URP, HDRP and NavMesh. Install compatible versions of SilverPillar.Core and Odin before importing the core package; no version of these dependencies was guessed in the package manifest. The separately installable Edgar adapter requires an existing installation of the full Edgar asset exposing assembly `Edgar.Unity`. It targets the Grid3D APIs in the supplied EdgarRuntime.zip. It does not import, modify or redistribute Edgar.

## 1. Install

Extract this archive first. It contains two separate local UPM packages:

- `Core/` — `com.silverpillar.minimap`
- `Edgar.Grid3D/` — `com.silverpillar.minimap.edgar.grid3d`

**Recommended:** in Unity open Window > Package Manager > + > Add package from disk, select `Core/package.json`. If you want Edgar support, install Edgar in your game project first, then add `Edgar.Grid3D/package.json`. Keep both extracted folders at stable locations. The optional package references the installed `Edgar.Unity` assembly, not a guessed UPM package name.

**Alternative:** copy Core/Runtime and Core/Editor into your game's Assets/SilverPillar/Minimap/Core. Copy Edgar.Grid3D/Runtime into a separate integration folder only when Edgar is installed. Do not copy the same assembly into Assets and also install its UPM package. Tests are optional. If copying from Assets rather than using UPM, retain the .asmdef files.

The assembly references are `SilverPillar.Minimap`, `SilverPillar.Minimap.Edgar.Grid3D` (optional), `SilverPillar.Core` and `Unity.ugui`. Odin uses the installed Sirenix assemblies; if they are configured to require explicit precompiled assembly references in your project, configure those references in the relevant asmdefs. A downstream assembly must reference the framework assembly it consumes.

## 2. First setup with Edgar Grid3D

1. Open a scene containing your existing `DungeonGeneratorGrid3D`.
2. GameObject > SilverPillar > Minimap > Create minimap. This creates a controller and UI Canvas/view if needed. The generated view is a rectangular, top-right minimap. For a circle, set the view's Clip Shape to Circle before entering play; use a square root and customize its background image independently. The mask is created at runtime.
3. Leave the controller free of scene focus references. Add `MinimapFocus` to the runtime-spawned player (or any other focusable prefab), enable Focus This On Enable, and configure its icon, tint and size. Alternatively, call `controller.SetFocus(focusTransform)` when spawning. Do not enable Build Provider On Start for the Edgar path.
4. Add `EdgarGrid3DMinimapAdapter` to **the same GameObject** as the Edgar generator. Leave the adapter controller reference empty to use the singleton automatically (or retain an explicit reference for an existing integration). Ensure Edgar's Disable Custom Post Processing is false. Place the adapter **last** among custom post-processing components that change room/door transforms. No RoomDefinition component or manually drawn footprint is required for Edgar's normal room/corridor prefabs.
5. Play or trigger your usual Generate / GenerateCoroutine pipeline. Edgar invokes the adapter automatically. Walk into a room to reveal it and discover connected rooms. Set the view orientation to Focus Up if preferred.
6. If desired, select the controller or an existing MinimapView and choose GameObject > SilverPillar > Minimap > Create fullscreen map. Both views share exploration, geometry data, fog textures and focus state, but have independent shown floor, pan, zoom and rotation. Fullscreen view defaults to fitting its floor and enables scroll/drag; add an EventSystem with the input module you actually use if your scene lacks one. Add your own open/close UI or call `SetVisible(bool)`.

If generating manually, clear the controller before starting asynchronous regeneration when you do not want the previous map displayed. Edgar clears its old level before generating the new one; its current API exposes no generator-failed/completed event. The automatic integration publishes when its post-processing Run callback executes.

For total control of generation order (e.g. custom tasks that move rooms after the adapter), disable the adapter component's automatic Run then publish after generation returns:

```csharp
using Edgar.Unity;
using SilverPillar.Minimap.Edgar;

// In your own generation coordinator:
controller.ClearLayout();
var payload = (DungeonGeneratorPayloadGrid3D)generator.Generate();
adapter.Publish(payload.GeneratedLevel);
```

For `GenerateCoroutine()`, Edgar yields the payload as the final item; consume it in your own coroutine/coordinator after all pipeline callbacks. Do not publish twice: it resets layout exploration. Save exploration before regenerating if needed.

### Optional room metadata

Add `MinimapRoomDefinition` to a room template prefab root. Set Room Type (Entrance, Exit, Combat, Boss, Treasure, Secret, Stairs, etc.), Initial Visibility, and optional override flags. The default generated room ID and corridor classification come from Edgar. To force a corridor to Normal, turn on Override Generated Room Type.

- Override Generated Footprint: uses editable Local Footprint in local XZ **world units**, transformed by the instantiated room. Use this for custom visual footprints or special floor geometry.
- Override Generated Height: uses Local Elevation, Local Min Y and Local Max Y. Useful for platforms, stairs and tall/irregular prefabs.
- Override Generated Floor: uses explicit Floor ID instead of the adapter's default policy.
- RoomID and Connections are used by the standalone authored provider, not by Edgar, which assigns actual runtime IDs and graph connections.

### Doors

Edgar supplies actual used doors, not all available door sockets. The adapter converts each used tile line into world boundary points and merges the reciprocal pair into a single door record. Cross-floor doors have separate geometry sides.

Add `MinimapDoorMetadata` to a DoorHandlerGrid3D GameObject to set an initial state. If both sides have metadata the most restrictive state wins (Hidden > Locked > Closed > Open). The adapter optionally adds initialized `MinimapDoorRelay` components to unambiguous handlers, letting your own gameplay events call Open, Close, Lock or Hide. Repeated handlers may represent multiple openings, so they intentionally receive no automatic relay if ambiguous. Use the actual DoorInstanceGrid3D in such cases:

```csharp
adapter.SetDoorState(doorInstance, MinimapDoorState.Locked);
if (adapter.TryGetDoorID(doorInstance, out int doorID))
    controller.SetDoorState(doorID, MinimapDoorState.Open);
```

Edgar's connector/blocker generation does not represent live lock/unlock behaviour; this framework never changes the gameplay doors itself.

### Floors and stairs

The adapter supports GridElevation (default; room.Position.y), SingleFloor and WorldHeightBands (rounded height relative to configurable band origin). GridElevation is not necessarily a semantic floor number: a stair template may change elevation a few grid units. Override the prefab Floor ID or use bands when you want several elevations on one map floor. A room has one footprint/floor by default; model a multi-storey room as separate regions through a custom provider when you need separate maps of its internal levels.

## 3. What was found in the provided Edgar code

No assumptions about Grid2D integration were used. Read the actual Grid3D sources:

| File/class | Relevant behaviour |
|---|---|
| DungeonGeneratorGrid3D.cs | Collects custom post-processing components on the same GameObject; honors DisableCustomPostProcessing. |
| DungeonGeneratorPayloadGrid3D.cs | Carries GeneratedLevel, Seed and generator reference. |
| DungeonGeneratorTaskGrid3D.cs | Builds its solver layout in 2D; instantiates Unity objects on the main pipeline; destroys previous generated children on regeneration. |
| GeneratorUtilsGrid3D.TransformLayout | Applies rotations 0/90/180/270 around Y, converts grid positions by cell size, stores outlines already rotated and position-translated in solver grid units. Each corridor is also a RoomInstanceGrid3D. |
| GeneratorUtilsGrid3D.ComputeDoorLines / ToTiles | Matches actually used door lines to handlers, converts solver point lines to original local inclusive tile endpoints, populates reciprocal ConnectedRoomInstance links. |
| GeneratorUtilsGrid3D.FixElevation | Traverses connected rooms and aligns elevation using door heights; assumes a single connection door per room pair. Room.Position.y is updated but the polygon remains a 2D outline. |
| PostProcessingTaskGrid3D.cs / PriorityCallbacks.cs | CenterLevel and connector/blocker callbacks run before ordinary custom Run callbacks. Run callbacks are registered in task/component order, so adapter ordering matters. |
| PostProcessingUtilsGrid3D.CenterLevel | Translates the generated root's children; does not update room.Position or OutlinePolygon. |
| RoomInstanceGrid3D.cs | Supplies actual instance Transform, original prefab, outline, IsCorridor and Doors. |
| Polygon2D.GetCornerPoints | Returns polygon corners (not every cell) and returns a copy. |
| DoorHandlerGrid3D / DoorLineGrid3D | DirectionVector gives clockwise edge direction. DoorLine endpoints are local inclusive tiles, not corners. |
| GeneratorSettingsGrid3D | CellToLocal scales each component by CellSize, including elevation. |
| LevelGeneratorBase.Generate / GenerateCoroutine | Returns/yields a payload after pipeline; no generated-level event in this version. |

The adapter recovers the original room-local grid footprint by subtracting the solver position and reversing the room template's generated quarter-turn, then scales by the generator's cell size and uses the actual instantiated Transform. Thus centering, rotated templates, common parent shifts, and floor heights are accounted for without double-transforming the outline. Door tiles use the inverse of Edgar's four direction-dependent ToTiles offsets and extend the endpoint by one cell; this is important for single-tile doors (From == To).

Edgar's own solver is fundamentally a 2D layout, followed by height alignment. The adapter is not a true 3D connectivity solver. Preserve generated room rotations relative to their common parent until publishing, or use custom footprints if individual room orientations are subsequently changed. Non-square X/Z grid cells with rotated room prefabs can expose placement limitations in Edgar itself; the minimap projects the actual instance transform rather than fixing the game layout.

## 4. Core-only usage, without any dungeon package

The controller accepts simple ordered XZ polygons and doorway endpoints expressed in world units. It knows nothing about Edgar. Supply a data provider implementing `IMinimapLayoutProvider`, or build and publish a layout yourself.

```csharp
using SilverPillar.Minimap;
using UnityEngine;

var layout = new MinimapLayoutData
{
    LayoutKey = "Dungeon_01",
    Seed = currentSeed
};
layout.Rooms.Add(new MinimapRoomData
{
    RoomID = 10,
    FloorID = 0,
    RoomType = MinimapRoomType.Entrance,
    Footprint = new [] {
        new Vector2(0,0), new Vector2(8,0),
        new Vector2(8,6), new Vector2(0,6)
    },
    Elevation = 0,
    MinY = -0.5f,
    MaxY = 3f
});
controller.SetLayout(layout);
controller.SetFocus(focusTransform);
```

Use a unique **non-negative** integer RoomID across all floors (negative IDs are reserved for NoRoom), unique DoorID, a stable layout key and seed. Supply the actual Y interval for each room. For door data set RoomA/RoomB, AStart/AEnd/BStart/BEnd. Door records automatically create bidirectional exploration adjacency; ConnectedRoomIDs additionally support logical links without doors. Directed traversal rules belong to the dungeon engine. Polygons may be clockwise or counterclockwise, convex or concave; no holes or self intersections. Inner holes/complex levels can be represented as multiple simple polygons with separate IDs and connections. Top-down map projection assumes world Y is up.

Authored or modular independent generator: add `MinimapRoomDefinition` to each room, assign unique IDs, polygon points, Y bounds, connections and floor IDs; optional `MinimapDoorDefinition` provides doors. Add `MinimapSceneLayoutProvider` to a parent, assign the room root (the controller is optional; the ready singleton is used by default), then call Publish after your procedural rooms are instantiated. For static scenes assign the Odin-serialized IMinimapLayoutProvider on the controller and enable Build Provider On Start. You can also call SetLayoutProvider(provider) in code. The provider should already be available when Start runs. Do not give many prefab instances the same manually authored RoomID; your generator should assign stable unique IDs first.

The included UPM sample "Standalone runtime layout demo" can be imported from Package Manager > SilverPillar Minimap > Samples. Create an empty GameObject and add MinimapDemoLayout, assign the optional Focus transform or put MinimapFocus on the test entity (no controller assignment necessary). Play and move the focus through world X/Z points (2,2), (7,3), (11,2); set world Y to 5 at X/Z (11,2) to try the other floor. Add marker components to arbitrary objects in these rooms. No Edgar needed. When copying packages into Assets, manually copy the Samples~/Standalone Demo script to an ordinary Assets folder if desired.

## 5. Runtime API and integration examples

### Runtime focus

Attach `MinimapFocus` to your spawned prefab. The default `Focus This On Enable` registers it automatically. Disable that option to make the object focusable only when you call `FocusThis()` yourself (e.g. a spectating or character-switching feature).

```csharp
focusComponent.FocusThis();
// Or choose a target explicitly:
controller.SetFocus(spawnedObject.transform);
controller.SetFocus(null); // clears the current focus
focusComponent.SetAppearance(icon, color, new Vector2(24, 24));
```

The singleton's `ActiveController` is a lifecycle-ready reference to the same controller, not a second singleton. Views and focus objects work when instantiated before or after it, without a repeated scene search. The latest pending request wins if several objects request focus before initialization. Disabling an old focus cannot clear a different current focus. Disabling the current focus clears it. Views use the current component's icon, tint and size; a Transform without a MinimapFocus component uses the default arrow and style color. An ordinary marker targeting the same Transform is suppressed while it is the active focus, so the view does not draw two icons. When no focus has been created, the map layout can still be displayed and explored manually.

`FocusRoomID` is an int. `MinimapController.NoRoom` is -1; all negative room IDs normalize to that sentinel. Negative FloorIDs remain valid. If no room is found the last selected focus floor is retained until a different valid room/floor is selected.

### Event-driven room tracking (preferred if your game already tracks rooms)

```csharp
controller.SetAutomaticTracking(false);
controller.SetFocusRoom(generatedRoomID);
// Or adapter.SetFocusRoom(edgarRoomInstance);
// Or room relay's Enter() method (initialized by adapter).
```

The optional automatic lookup is the fallback: spatial buckets restrict candidate footprint tests, then elevation resolves overlaps. It polls at the configured interval using unscaled time, not physics scans. It keeps the previous room on equal-height boundary ties. When crossing stairs or a tall room, explicit room transition events plus correct height metadata are more reliable than an arbitrary Y threshold.

### Exploration

```csharp
controller.DiscoverRoom(roomID);
controller.RevealRoom(roomID);
controller.SetRoomVisibility(roomID, MinimapRoomVisibility.Hidden);
controller.RevealAll();
controller.ResetExploration();
controller.SetDoorState(doorID, MinimapDoorState.Closed);
```

Hidden doors prevent automatic discovery through that link when Respect Hidden Doors is enabled. Discovering a room can show the outline without showing its permitted markers; exploring it reveals it in its room-type color. Toggle Draw Hidden Rooms in MinimapStyle if you want an undiscovered silhouette. The UI shows door state using colored lines over the wall; these are symbols, not physical wall cuts. Room and door updates invalidate just the affected mesh chunk(s). RevealAll does not force hidden doors open.

### Area fog (optional)

In MinimapController enable Use Fine Fog before building the layout, choose world units per pixel, max texture dimension, and reveal radius. Each floor has its own persistent alpha texture. The focus reveals pixels around its position; manual API:

```csharp
controller.RevealArea(floorID, worldPosition, radius);
```

This overlays an explored room's polygon fill with the fog color; room visibility still gates which geometry/markers appear. Radius exploration is not line-of-sight occlusion and can reveal pixels through thin walls, although hidden rooms still aren't drawn by default. Texture upload occurs only if pixels changed. Resolution caps prevent enormous textures but reduce precision on large floors. Use room-level discovery alone for huge maps or when granular fog is unnecessary. Fine fog tracks area, not per-marker line of sight.

### Markers

Add MinimapMarker to enemies, objectives, loot, exits, or another player object. Assign icon Sprite, size, color, priority, visibility mode, floor mode and update rate. Null icon produces a simple colored square. Markers use the ready singleton automatically; the existing SetController method remains available for explicitly routed integrations. Normal automatic floor determination requires the marker to be inside valid room bounds. To see a marker outside, use Explicit floor or AllFloors.

- Always / ManuallyControlled: honor SetVisible regardless of room exploration.
- WhenRoomDiscovered / WhenRoomExplored: gate icon by state.
- WhenWithinRange: 3D distance to the tracked focus, still subject to the marker's floor policy.
- Static markers cache world transform and room; call NotifyChanged after moving them or changing inspector-style properties by code.
- Dynamic markers sample at Updates Per Second (0 means every view tick). Position snapshots are reprojected each frame as the map itself pans.
- Icons stay a constant UI size through zoom. Follow Rotation rotates by target yaw plus map orientation. Clamp To Edge projects onto the view boundary while preserving direction.
- SetVisible, SetIcon, SetTarget, SetController, SetRoom, SetFloor, SetPriority and NotifyChanged update active views.
- Runtime markers register on OnEnable and unregister on OnDisable, and the marker UI uses a pool. No Update per marker.

### Views and common UnityEvent bindings

```csharp
view.SetVisible(false);             // retains mesh cache and pool
view.SetVisible(true);
view.SetOrientation(MinimapOrientation.FocusUp);
view.SetFollowFocus(true);
view.SetFollowFocusFloor(true);
view.SetDisplayedFloor(2);
view.NextFloor();
view.PreviousFloor();
view.FitFloor();
view.SetCenter(new Vector2(30, 70));
view.SetZoom(1.5f);
view.ZoomBy(1.2f);
```

SetDisplayedFloor disables automatic floor following for that view only. SetCenter and FitFloor disable focus following; SetFollowFocus(true) resumes it. Automatic follow will center only on the focus's floor. FitFloor uses configured zoom bounds, so increase those bounds if a large/small map cannot fit. A floor change builds its meshes lazily the first time, then reuses them until the layout/style changes. Closing via SetVisible hides the viewport and stops marker projection; disabling the whole GameObject releases view resources. The view auto-creates its internal hierarchy/mask when entering play. If providing an existing viewport, use a centered child RectTransform and appropriate clip shape, not the HUD root; circular viewport is intended to be square. You can provide a custom north label RectTransform, with center anchors, or use the generated N label.

### Saving and restoring

```csharp
string json = controller.CaptureExplorationJson();
// Save json and controller.Seed using your own persistence system.
// Regenerate the same layout first, then restore:
bool restored = controller.RestoreExplorationJson(json);
```

The state includes visibility, door state and fine-fog revealed texels. A deterministic signature includes seed, layout key, sorted IDs, floor, footprint world positions/elevation and connections. It rejects a different seed or geometry rather than applying discovery to the wrong rooms. Regeneration must be deterministic and placed at the same world location. If fine-fog resolution changes, incompatible masks are skipped. The framework intentionally does not write save files itself; your game owns persistence. It also does not save UI pan/zoom or gameplay entities.

### Events

MinimapController events are serialized UnityEvents: LayoutChanged, RoomChanged(int), DoorChanged(int), FocusChanged(Transform), FocusAppearanceChanged, FocusRoomChanged(int), FocusFloorChanged(int), ExplorationReset. Use AddListener/RemoveListener for runtime consumers or wire persistent listeners in the Inspector. MinimapView's DisplayedFloorChanged(int) and the static ActiveControllerChanged(MinimapController) availability notification remain C# events. Old player-named method aliases are retained for existing game code and persistent method bindings; new code should use Focus names. Code listening to the old controller C# events must migrate to UnityEvent.AddListener/RemoveListener.

```csharp
controller.FocusRoomChanged.AddListener(OnFocusRoomChanged);
// On teardown:
controller.FocusRoomChanged.RemoveListener(OnFocusRoomChanged);
```

## 6. Implementation / performance

- `MinimapLayoutData` and `IMinimapLayoutProvider`: generator-agnostic contract.
- `MinimapRuntimeLayout`: validates simple polygons, removes duplicate/collinear vertices, triangulates concave footprints once, indexes rooms and graph adjacency, builds stable signature and spatial lookup.
- `MinimapController` / `MinimapExplorationData`: authoritative room, door, floor and persisted exploration state.
- `MinimapRenderer` / `MinimapMeshGraphic`: spatially ordered chunks per floor and four rendering layers (fill, optional fog, wall, door). Floor chunks stay cached while the view is bound. Layer order prevents a wall in a neighboring chunk covering a door. UI graphics use CanvasRenderer and shared default UI material. No per-room GameObjects and no secondary scene camera.
- `MinimapView`: independent map transform, rectangular or circular stencil mask, focus icon/arrow, compass, full-map controls, optional nested geometry Canvas. Enable Isolate Geometry Canvas only after profiling; extra canvases may trade rebuild cost for batches.
- `MinimapMarkerSystem`: centralized updates, pooling, priority sorting and projection. Each open view keeps its own projection and world-position sample cache.
- `MinimapFogFloor`: optional low-resolution alpha mask per floor, independent of geometry tessellation.
- `MinimapStyle`: create via Assets > Create > SilverPillar > Minimap > Style; colors, wall/door widths, visibility rules.

No geometry triangulation occurs per frame; movement and zoom change the shared transform. Dirty geometry is rebuilt only on relevant visibility/door, style or layout changes, or an initial floor build. Automatic room tracking runs at configured interval using a spatial index. Normal frame updates have no explicit per-frame list creation or LINQ. uGUI itself can allocate/rebatch; verify results with the Unity Profiler rather than assuming a measured frame-time improvement. Very large single polygons may be rejected above 15,000 corners/doors to keep each uGUI mesh safely below its vertex limit. The custom mesh is designed for ordinary dungeon footprints (tens to hundreds of corners), not high-detail terrain meshes.

## 7. Validation and limitations

Included Edit Mode NUnit regression tests and Play Mode lifecycle tests:
- Core: concave/CW/CCW triangulation, cleanup, invalid polygon, overlapping floors, hidden-door discovery, save fingerprint and round-trip, preservation of old valid layout when new layout is invalid, orientation math.
- Focus regression tests: late/early registration, swapping, integer room events, negative floor IDs, focus appearance, view binding and singleton replacement, auto-focus flag, despawn ownership.
- Edgar adapter: rotated/translated outline and exact single-tile doorway conversion for all four directions.

For packages, list the desired package name(s) in your project's manifest.json testables array and install Unity Test Framework; open Window > General > Test Runner > EditMode and PlayMode. For Assets installation, copy the corresponding Tests/Editor and Tests/PlayMode folders along with their test asmdefs. Run both test assemblies in your actual Unity project.

**Verification status:** the revised package was compared against the original framework and the supplied Edgar Grid3D source. This environment does not contain Unity, the full Edgar solver DLL, SilverPillar.Core/Odin assemblies, or a C# compiler. Unity compilation, serialization behaviour of the external singleton base, rendering, Edit/Play Mode tests and profiler measurements have not been executed. The revision assumes your singleton base calls the supplied OnAwake/OnShutdown hooks and supports Odin serialization as in your modified controller. Included tests are intended for execution in your project. Manual smoke test: generate at least two seeds, test centering and rotated/non-rectangular templates, one-cell and multi-cell door spans, corridors, stairs, room reveal, marker spawn/despawn, pan/zoom/rotation, circular and rectangular masks, fullscreen and minimap sharing state, hiding/reopening views, regeneration, and save/restore. Rebuild and compare with actual room geometry for any non-standard custom post-processing that changes transforms.

Existing script GUIDs and package names were preserved. Reassign an old Unity-serialized layout provider in Odin if it did not migrate automatically; view follow settings have FormerlySerializedAs attributes. Move any old per-view player sprite/size settings to the appropriate MinimapFocus prefab. This is a runtime framework, not a complete pre-authored scene or game HUD. Style and marker sprites are configurable; dedicated art is not bundled.
