# Architecture

```
Portal frames (transform pairs)
        |
PortalTransformUtility  ── pose, direction and rotation mapping
        |
  ┌─────┴──────────┬────────────────┬──────────────────┐
PortalView +     PortalTraveller   BeamEmitter     TrajectoryPredictor
RenderCoordinator (+ PortalGravity,  (+ BeamReflector)  (+ ThrowPreview)
                   PortalSlice)
```

## The frame convention

A portal frame has a floor-level pivot, unit scale, and a forward axis pointing into the space in front of it. Mapping from A to B applies a half turn about local up:

`delta = B.rotation * HalfTurn * inverse(A.rotation)`

Position is `B.position + delta * (p - A.position)`; velocities and directions use `delta`. Nothing else in the game knows how portals relate. Rolling a frame by 180° is therefore all it takes to put the player on the ceiling (`Portal_G`).

## Traversal

A trigger registers nearby portals. In `FixedUpdate`, after movement, `PortalTraveller` tests whether the centre of mass went from the front to the back of the plane inside the aperture. The crossing history is rebased at the exit, so a transfer can never count as a second crossing and no cooldown timer is needed.

## Rendering

`PortalRenderCoordinator` builds a chain per visible portal: from each virtual camera, which doorway in the destination room is visible (highest `nestPriority`, then nearest)? It renders the chain deepest first with `RenderPipeline.SubmitRenderRequest`.

- Level N writes `scratch[N-1]` and samples `scratch[N]`, so there is never a read/write of one texture, even when the same portal repeats.
- Levels 3 and up use half resolution. The chain ends in a fog-coloured texel.
- Each portal camera copies the player's projection and replaces the near plane with the exit plane (oblique clipping).
- Budget: a nested view is skipped once its doorway covers under 0.25% of the screen, and side doorways in the looping hall stop at three levels. This took the Endless Hall spawn from 21 passes to 8 (25.2 to 10.7 ms median in the Editor).
- An oblique near plane tilts the far plane, which is normal and kept. Rarely, deep in recursion, a screen corner unprojects to infinity and Unity logs a frustum error; `PortalView.IsSound` rejects only those matrices (166 of 3.36 million sampled setups) and clips by near-plane depth instead.
- Targets are half float and portal cameras skip post-processing; the main camera tonemaps and blooms everything once.
- Shaders compute fog from view depth because oblique projections distort clip-space z.

Limit: only one doorway per level recurses. Other doorways inside a view show the fallback colour with their glowing edge.

## Carrying across a split

While the player and the held object are on different sides, `ClosetCubeCarry` remembers the **bridge**: the portal on the player's side that separates them. The hold target is mapped through it. Transfer events set and clear the bridge, so it works inside a single room that has portals to itself (the Endless Hall), where "same room" checks would be meaningless.

## Mouse look

The rigidbody carries only the room's up axis and portal turns. Yaw and pitch live on the camera pivot and update every frame; `FirstPersonController.Heading` combines them for movement and carrying.

## Gravity

- Player: the controller falls opposite the rigidbody's up axis, which portal mapping rotates. If an upright exit declares a new up axis via `RoomGravity`, `GravityJolt` starts aligning the player 0.4 seconds after arrival.
- Cubes: `PortalGravity` takes the exit's `RoomGravity` up axis when present. Other exits rotate the cube's current up axis through the portal pair.
- Turning House sphere: takes the up axis of the room it is in.

## Content pipeline

`Assets/Editor` regenerates materials, the Volume profile, trim, lights, particles, probes and portal frames from the grey-box geometry. It deletes and rebuilds its own `Dressing` children, so it is safe to rerun after layout changes. Then `Impossible Spaces > Bake All Chambers`.

## UI and settings

HUD, menus and debug overlay are built in code, so scenes need no UI wiring. Options persist in `PlayerPrefs`. Audio clips are found by file-name prefix in `Resources/Audio`; missing clips are silent and captions still show.
