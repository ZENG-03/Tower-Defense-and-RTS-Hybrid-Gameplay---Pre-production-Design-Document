Unity expedition UI & prefab wiring (quick start)

This short snippet explains how to wire the provided HUD/Projectile prefabs and test the Expedition UI in the Unity Editor.

1) Create HUD + Projectile prefab (editor helper)
- In Unity Editor menu, open: Tools -> Create HUD and Projectile Prefab
- This creates a `ProjectilePrefab` under `Assets/Resources/ProjectilePrefab.prefab`, a `HUDCanvas` with `StatusText`, `CountdownText`, an `ExpeditionUI` and `HUDManager`, and an `ExpeditionClient` configured to `http://localhost:5001`.

2) Assign Projectile prefab to units
- Create or open a unit prefab/scene GameObject that uses `Game.Combat.Unit`.
- In the inspector, set `projectilePrefab` to `Resources/ProjectilePrefab` (or drag the prefab from Assets).
- Optionally add a `NavMeshAgent` component to the Unit and set `useNavMesh = true`. Bake NavMesh (Tools -> Bake NavMesh) before testing movement.

3) Configure visuals
- For better visuals, create a `TrailRenderer` prefab and an impact VFX prefab, then assign them on the projectile or projectile prefab via the `Projectile` component fields (`trailPrefab`, `impactVFXPrefab`).
- If you want a localized impact message, set the `impactMessageKey` string on the Projectile and update `HUDManager.local` map.

4) Expedition UI test flow
- Ensure the backend is running at `http://localhost:5001` (see backend/expeditions_service.py). For a quick local test: run `python backend\expeditions_service.py` from project root.
- In Play Mode, click the `Start Expedition` button created by the editor helper to send a create request. The HUD will start the countdown and poll the backend. When complete, the UI will call the complete endpoint and display the richer reward.
- Manual operations: `ExpeditionUI` exposes `ManualComplete()` and `ManualCancel()` methods (hook them to your UI buttons to test manual flows).

5) NavMesh notes
- Add static geometry and mark walkable layers as required. Use Tools -> Bake NavMesh to build the navmesh for the current scene.
- If Units have `NavMeshAgent` and `useNavMesh` is enabled, movement will use the agent. Otherwise it falls back to simple kinematic movement.

Troubleshooting
- If the HUD doesn't show messages, open the `HUDManager` in the scene and assign `impactText` (a UI Text) to see projectile impact messages.
- Ensure CORS/networking isn't blocking requests when running a remote backend; for localhost testing it should be fine.

That's it — this is a minimal wiring guide. If you'd like, I can extend this into a fuller Unity README or create an Editor utility to auto-assign Projectile prefabs to all Unit prefabs in a folder.
