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

Each portal frame has a doorway origin, unit scale, and a forward axis pointing into the space in front of it. To map from A to B, subtract A's origin, express the offset in A's local frame, turn it 180° about local Y, and express it in B's frame. The half-turn makes a direction pointing into A emerge pointing out of B. The code represents the rotations with unit quaternions. [PortalTransformUtility](../Assets/Scripts/Portals/PortalTransformUtility.cs) · [Lynch and Park, *Homogeneous Transformation Matrices*](https://modernrobotics.northwestern.edu/nu-gm-book-resource/3-3-1-homogeneous-transformation-matrices/)

```text
R        = B.rotation × HalfTurnY × inverse(A.rotation)
position = B.position + R × (position − A.position)
rotation = R × rotation
velocity = R × velocity
```

`R` preserves length. The same rotation applies to angular velocity and ray directions, so the mapped vectors keep their magnitudes. Going from A to B and immediately applying B to A recovers the original pose, up to floating-point precision. The tests check that round trip, velocity mapping, and the effect of composing two turns. [PortalMathTests](../Assets/Tests/EditMode/PortalMathTests.cs)

### Why the Endless Hall loops

The two end portals are at `z = −12 m` and `z = +12 m` in the Hall frame. Their forward axes face opposite ways, so the built-in half-turn cancels the relative doorway rotation. A crossing toward positive Z shifts the body back 24 m and keeps its heading. For example, a physics step that ends at `z = 12.2 m` through the opening maps to `z = −11.8 m`. Along the idealized loop, the longitudinal coordinate repeats modulo 24 m, like joining the ends of a strip to form a cylinder. Looking through the doorway applies the same translation to the virtual camera. Repeating the map gives the nested views of the same corridor. [Endless Hall scene](../Assets/Scenes/TheEndlessHall.unity) · [Hitchman, *Quotient Spaces*](https://mphitchman.com/geometry/section7-7.html)

## Traversal

A trigger registers nearby portals. In `FixedUpdate`, `PortalTraveller` passes the previous and current centres of mass to `PortalTraversal`. In local coordinates the doorway plane is `z = 0`. For a front-to-back crossing, `from.z / (from.z - to.z)` gives the fraction along the step where the centre reaches the plane. The local X and Y bounds then tell whether the hit is inside the opening. This catches a body that moves across the plane between physics samples. The traveller maps the end of the step, preserving the distance travelled past the plane, and resets its crossing history at the exit. [PortalTraversal](../Assets/Scripts/Portals/PortalTraversal.cs) · [PortalTraveller](../Assets/Scripts/Portals/PortalTraveller.cs)

The beam uses a related ray-plane test. Solving `origin.z + t × direction.z = 0` gives the forward distance to the doorway. The ray can go through if that hit lies inside the opening and comes before the first solid hit. A mirror hit inside the prism uses `d − 2(d · n)n` for incoming direction `d` and unit normal `n`. This flips the normal component and keeps the component along the mirror. The throw preview uses the same doorway tests to split a stepped gravity trajectory into legs and rotates the velocity at each crossing. [BeamEmitter](../Assets/Scripts/Puzzles/BeamEmitter.cs) · [BeamReflector](../Assets/Scripts/Puzzles/BeamReflector.cs) · [TrajectoryPredictor](../Assets/Scripts/Puzzles/TrajectoryPredictor.cs)

## Rendering

`PortalRenderCoordinator` builds a chain per visible portal: from each virtual camera, which doorway in the destination room is visible (highest `nestPriority`, then nearest)? It renders the chain deepest first with `RenderPipeline.SubmitRenderRequest`.

- Level N writes `scratch[N-1]` and samples `scratch[N]`, so there is never a read/write of one texture, even when the same portal repeats.
- Levels 3 and up use half resolution. The chain ends in a fog-coloured texel.
- Each portal camera copies the player's projection and uses the exit plane as its near plane when oblique clipping is valid. Putting the near plane at the exit clips geometry on the approach side and keeps the view of the room beyond. [PortalView](../Assets/Scripts/Portals/PortalView.cs) · [Eric Lengyel, *Oblique View Frustum Depth Projection and Clipping*](https://terathon.com/lengyel/Lengyel-Oblique.pdf)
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
