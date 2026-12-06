# Impossible Spaces

**A first-person puzzle game about rooms that refuse to fit together.** Walk into a wardrobe that opens onto a full-size hall, throw a sphere onto a wall that acts as a floor, and follow a beam through two doorways into a sealed room.

Unity **6000.6.5f1** · C# · Universal Render Pipeline **17.6.0** · Windows x64

![Purple portal frames repeating down the Endless Hall, with a glowing cube in the foreground](Docs/media/endless-hall-cover.webp)

[Gameplay](#gameplay) · [The math behind the portals](#the-math-behind-the-portals) · [Play from source](#play-from-source) · [Portal systems](#portal-systems) · [Tests](#tests) · [Benchmark](#benchmark)

## Gameplay

| Chamber | What you do |
| --- | --- |
| **I. The Closet** | Walk around a freestanding wardrobe, step into the hall it contains, and bring a cube back out to open the exit. |
| **II. The Turning House** | Use the dotted preview to throw a sphere through two portals. Watch it land on a pressure plate in a sideways room. |
| **III. The Infinite Chamber** | Place a prism in a fixed beam and send the light through the portal chain to a receiver. |
| **IV. The Endless Hall** | Navigate a corridor that loops into itself, reach the ceiling through a doorway, and operate two pressure plates. |

<table>
  <tr>
    <th scope="col">Gravity shift</th>
    <th scope="col">Recursive hallway</th>
  </tr>
  <tr>
    <td><a href="Docs/media/gravity-roll.gif"><img src="Docs/media/gravity-roll.gif" alt="The view rolls as the player enters the sideways room and lands beside a green plate" width="480"></a></td>
    <td><a href="Docs/media/recursive-hallway.gif"><img src="Docs/media/recursive-hallway.gif" alt="The player approaches repeating views of the same purple corridor" width="480"></a></td>
  </tr>
</table>

<details>
<summary>Watch the prism redirect a beam</summary>

![A blue prism redirects light as the player rotates it](Docs/media/prism-routing.gif)

</details>

<details>
<summary>Open the chamber screenshot gallery</summary>

<table>
  <tr>
    <th scope="col">The Closet</th>
    <th scope="col">The Turning House</th>
  </tr>
  <tr>
    <td><a href="Docs/media/the-closet.webp"><img src="Docs/media/the-closet.webp" alt="A blue-lit wardrobe doorway standing in a small room" width="480"></a></td>
    <td><a href="Docs/media/the-turning-house.webp"><img src="Docs/media/the-turning-house.webp" alt="The player view tilts over a lit green plate in the sideways room" width="480"></a></td>
  </tr>
  <tr>
    <th scope="col">The Infinite Chamber</th>
    <th scope="col">The Endless Hall</th>
  </tr>
  <tr>
    <td><a href="Docs/media/the-infinite-chamber.webp"><img src="Docs/media/the-infinite-chamber.webp" alt="A cyan beam crosses the relay hall and passes through a second doorway" width="480"></a></td>
    <td><a href="Docs/media/the-endless-hall.webp"><img src="Docs/media/the-endless-hall.webp" alt="Ceiling-level view down the Endless Hall with a lit doorway and an orange pressure plate" width="480"></a></td>
  </tr>
</table>

</details>

## The math behind the portals

Inside each room, the game uses **Euclidean geometry**. Distances and angles work as expected. A portal makes two separate doorway openings behave like a shared threshold. A useful model is a *quotient space*. Join opposite edges of a flat strip and a straight path along it can loop back to its start. That is the sense in which the layout feels non-Euclidean. [Michael Hitchman, *Quotient Spaces*](https://mphitchman.com/geometry/section7-7.html)

| Chamber | Mathematical idea | How it shows up in play |
| --- | --- | --- |
| **The Closet** | **Boundary identification** joins two separately modelled spaces. | The wardrobe opening leads into a full-size hall. The hall keeps its dimensions, and the same cube fits through the doorway in both directions. |
| **The Turning House** | **Rigid transforms** rotate the sphere's velocity at each doorway. Local gravity then determines how the sphere falls. | The dotted preview follows the two portal crossings and shows where the sphere will land in the sideways room. |
| **The Infinite Chamber** | **Reflection and ray mapping** build a path from straight segments. | A mirror inside the prism turns the beam. Each portal maps the hit point and direction to the next room. |
| **The Endless Hall** | **A periodic direction** makes the far end of a corridor adjacent to its near end. | The end portals sit 24 m apart. Crossing one brings you out at the other with your heading intact. A separate doorway flips your up axis onto the ceiling. |

The same `MapPose` function places the camera seen through a portal and transfers a body through it. Each map is a rotation and a translation, so it preserves distances and angles. A rigidbody's linear and angular velocities rotate without the translation. The result is that the doorway view, the walk through it, and the throw preview agree on where the exit is. [Transform code](Assets/Scripts/Portals/PortalTransformUtility.cs) · [Equations and walkthrough](Docs/ARCHITECTURE.md#the-frame-convention) · [Lynch and Park, *Modern Robotics*](https://modernrobotics.northwestern.edu/nu-gm-book-resource/3-3-1-homogeneous-transformation-matrices/)

## Play from source

1. Clone the repository.

   ```bash
   git clone https://github.com/Sagniksynk/Impossible-Spaces.git
   ```

2. Add the cloned folder in Unity Hub and open it with Unity **6000.6.5f1**. Let Unity finish importing assets and resolving packages.
3. Open [TitleScreen.unity](Assets/Scenes/TitleScreen.unity), enter Play Mode, and select **Play**.

For a local Windows x64 build, choose **Impossible Spaces → Build Windows Release** in the Unity menu. It creates `Builds/Windows/Impossible Spaces.exe`. Keep the executable with the other files in its output folder.

<details>
<summary>Keyboard, mouse, and comfort settings</summary>

| Input | Action |
| --- | --- |
| WASD / mouse | Move / look |
| E | Pick up or drop |
| Q / F | Rotate a held object |
| G | Throw the held sphere |
| R | Reset the chamber or restart after the finale |
| Esc | Pause and open settings |
| F3 / F4 / F5 | Toggle portal diagnostics / toggle clip-plane view / cycle the debug recursion cap |

Settings include field of view, look sensitivity, head bob, motion blur, VSync, captions, throw preview, portal depth, and **Gentle gravity roll**.

</details>

## Portal systems

- **Space and momentum.** The same [frame mapping](Assets/Scripts/Portals/PortalTransformUtility.cs) transforms camera poses, rigidbody motion, beam directions, and trajectories. [Traversal](Assets/Scripts/Portals/PortalTraveller.cs) checks the swept crossing against the doorway opening and rebases at the exit for a clean return trip.
- **Recursive views.** The [render coordinator](Assets/Scripts/Portals/PortalRenderCoordinator.cs) renders the deepest visible doorway first. Each pass samples a deeper target while writing to a different target. Oblique near planes clip the exit view, and split meshes show objects on both sides during a crossing.
- **Local gravity.** Upright frames in The Turning House let the player enter upright. A [delayed roll](Assets/Scripts/Player/GravityJolt.cs) then aligns the player with the destination floor. Props can take the destination gravity as soon as they arrive.
- **Physics-driven puzzles.** The [throw predictor](Assets/Scripts/Puzzles/TrajectoryPredictor.cs) steps through gravity and portal crossings. The [beam emitter](Assets/Scripts/Puzzles/BeamEmitter.cs) traces solids, prism reflections, and portal apertures under a fixed distance and hop budget.

| Directory | Contents |
| --- | --- |
| [Assets/Scenes](Assets/Scenes) | Title screen and four playable chambers |
| [Assets/Scripts](Assets/Scripts) | Portal rendering and physics, puzzles, player, settings, UI, and audio |
| [Assets/Art](Assets/Art) and [Assets/Portals](Assets/Portals) | Lab materials, shaders, effects, and portal targets |
| [Assets/Editor](Assets/Editor) | Dressing, lighting bake, and Windows build tools |
| [Assets/Tests](Assets/Tests) | EditMode and PlayMode suites |

[Architecture](Docs/ARCHITECTURE.md) · [Postmortem](Docs/POSTMORTEM.md) · [Known issues](Docs/KNOWN_ISSUES.md)

## Tests

Open **Window → General → Test Runner** in Unity and run **EditMode** and **PlayMode**. The suites cover pose and momentum mapping, gravity, oblique clipping, high-speed and off-aperture crossings, a predicted throw against real physics, all four chamber solves, and menu behavior.

## Benchmark

<details>
<summary>View portal-depth timings and reproduction steps</summary>

Windows x64 development player on Direct3D 12 at 1920 × 1080, PC quality, with VSync and the frame cap disabled. Hardware was an AMD Ryzen 7 7445HS and a GeForce RTX 4050 Laptop GPU. The camera was fixed in the solved Infinite Chamber. Each depth used a separate process, 120 warm-up frames, and 600 frames with valid CPU and GPU timings.

| Depth cap | CPU median / p95 (ms) | GPU median / p95 (ms) | Portal targets | Target memory (MiB) |
| --- | ---: | ---: | ---: | ---: |
| 0 | 3.56 / 5.18 | 1.90 / 2.13 | 0 | 0.00 |
| 1 | 4.64 / 6.40 | 2.42 / 2.76 | 1 | 14.06 |
| 2 | 5.65 / 7.71 | 2.85 / 3.20 | 3 | 42.19 |
| 3 | 5.73 / 7.66 | 2.85 / 3.29 | 3 | 42.19 |

This run predates the screen-area recursion budget and motion blur. The benchmark view contains a two-doorway chain, so raising the cap to three adds no passes. CPU figures include waits. The Endless Hall has a separate rendering budget.

Build a Windows **Development Build** with **Frame Timing Stats** enabled in Player Settings. Pick one depth from 0 to 3 and run the player. Each run writes a CSV and a target-allocation report to the specified directory.

```powershell
& ".\Impossible Spaces.exe" -portalBenchmark 2 ".\Benchmark" -force-d3d12 -screen-width 1920 -screen-height 1080 -screen-fullscreen 1
```

</details>
