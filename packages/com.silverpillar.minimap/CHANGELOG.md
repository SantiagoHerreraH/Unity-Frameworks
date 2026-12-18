# Focus / singleton consistency revision

This revision starts with the submitted modified package, not the original generator-independent implementation.

## Preserved intentions
- SilverPillar.Core SingletonComponent<MinimapController> and Odin layout-provider/inspector fields.
- Runtime focus selection (not a serialized player Transform), focus component on spawned prefabs, and singleton-driven views/markers.
- UnityEvents, non-nullable integer focus room IDs, negative no-room sentinel, package/assembly names and author's package metadata.
- Original layout geometry, exploration, fog, marker pooling, floor caching, save format and optional Edgar Grid3D adapter.

## Corrections
- Exposed initialized serialized UnityEvents through read-only properties; view subscribes/unsubscribes with AddListener/RemoveListener. Consistent focus event names and -1 payload, plus FocusChanged/FocusAppearanceChanged.
- Moved focus sprite/color/size to MinimapFocus and removed per-view conflicting appearance settings. Unified the focus icon and default arrow rendering and avoided a second marker for the active focus target.
- Respected Focus This On Enable, manual FocusThis, replacement/despawn ownership checks and latest pending request when the controller has not initialized.
- Kept the singleton base lifecycle hooks; removed derived OnDestroy that potentially shadowed base cleanup. View rebinds through the ready-controller notification when the singleton is created or replaced.
- Kept marker registration independent of construction order; authored provider/relays and Edgar adapter resolve the active singleton when unassigned. Edgar can defer its latest completed generation until the controller becomes ready.
- Completed the -1 sentinel through spatial lookup, manual room tracking, events and validation; negative floor IDs are still valid.
- Repaired stale editor serialized field lookups, singleton discovery, fullscreen setup, and Unity 2021/2022+ object lookup compatibility.
- Retained legacy player-named forwarding methods to avoid breaking existing call sites and method bindings. New code should use Focus API names.
- Updated sample, tests, and setup instructions. Formatted every C# script with expanded blocks and consistent 4-space Allman indentation, and normalized package manifests/asmdefs while preserving dependencies and existing asset GUIDs.

## Verification
Static validation, token-level formatting checks, manifest checks, archive integrity and source-reference checks were performed. Included Edit Mode and Play Mode tests are not executed in this environment. A Unity project with the actual SilverPillar.Core singleton, Odin and optionally Edgar installed is required for compilation and runtime validation. No new dependency version was guessed.
