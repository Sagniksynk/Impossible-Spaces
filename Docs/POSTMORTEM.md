# Postmortem

Rendering, physics, and puzzle bugs encountered during development, along with their fixes and the tradeoffs behind them.

## Bugs worth telling

| Symptom | Cause | Fix |
| --- | --- | --- |
| Skybox flashed for a frame while crossing a doorway | The 5 cm near clip passed through the display quad before the physics transfer | Recess the quad 0.20 m past the crossing plane |
| Beam effects threw errors when the scene unloaded | Cleanup touched objects already being destroyed | Corrected effect cleanup order |
| The throw preview was "missing" | It was drawn, but ran straight down the view axis behind the held sphere | Hold the sphere low and to the side |
| Every PlayMode test failed at once | A new TextMeshPro label has `null` text; the HUD threw every frame | Null-safe check |
| Turning stuttered even at high frame rates | Mouse yaw was written to the Rigidbody, so it moved at the 50 Hz physics rate | Keep yaw on the camera |
| The Endless Hall ran at about 40 FPS | 21 portal passes per frame, most covering a few pixels | Screen-area budget and shallower side doors |
| "Screen position out of view frustum" in deep recursion | A screen corner of the oblique projection unprojecting to infinity | Reject only matrices where that happens |
| Doorways showed dark blocks at an angle | The first version of that guard rejected almost every angled view, so exits were not clipped | Measure the failing condition (3.36 million setups) instead of guessing it |
| A throw landed on the plate but the door stayed shut | The held sphere was already through the first doorway, so the route was never credited | Count that leg when throwing |
| Side doorways stole the recursion from the endless loop | The renderer nested whichever visible portal was nearest | Per-portal nesting priority |

## Decisions and rejected alternatives

- **Rigidbody controller, not `CharacterController`**: the latter cannot tilt, so rotated gravity was impossible.
- **Render textures, not stencil composition**: simpler in URP and enough for the budget. The cost is fixed-resolution targets and one recursing doorway per level.
- **Hand-written HLSL, not Shader Graph**, for the new shaders: reviewable text, and the panel shader needed world-space logic plus its own shadow, depth and meta passes. The original beam stays in Shader Graph.
- **Particle System, not VFX Graph**, for the new effects: a few hundred particles do not need GPU simulation. The two original VFX graphs remain.
- **World-space procedural panels, not textures**: every wall is a stretched cube, so UV texturing would smear.
- **Snapping prism, not free placement**: at 30 m of beam travel, one degree of hand-placed error misses the receiver.

## Next steps

- Recurse more than one doorway per level, with a screen-coverage budget.
- Scale portals (the GDD's optional subsystem): mass, speed, collider and camera rules first.
- Watch first-time players solve each chamber. None of the new puzzles has been playtested by a person.
