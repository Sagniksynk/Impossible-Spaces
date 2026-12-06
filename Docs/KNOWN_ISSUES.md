# Known issues and limits

- **Source distribution.** Build the Windows player locally using the [README instructions](../README.md#play-from-source).
- **Audio slots are empty.** The audio system and captions are in place. See the [audio setup](../Assets/Resources/Audio/README.md) for clip names.
- **The revised Turning House awaits a manual replay.** Automated tests cover the four chamber solves.
- **Standalone verification is limited**: a release build was launched briefly and its log checked, and the benchmark ran in a development build. A full hand-played run in a build has not been done.
- Only one doorway per view recurses; others inside a view show a flat colour with a glowing edge.
- A held object that would need two portals between it and the player is dropped.
- The beam does not draw split segments through the prism's volume; it turns at the mirror plane.
- Held objects stay visible only on their own side while crossing in the Infinite Chamber (the prism has no slice material).
- Gravity changes can rotate the view. The **Gentle gravity roll** setting slows the Turning House roll and removes its shake. Field of view, look speed, head bob, and motion blur are adjustable.
- The player log reports URP's stripped depth-of-field and panini shaders. Those effects are not used.
- No gamepad bindings for rotate and throw were checked, and the menus were only checked with mouse and keyboard in mind.
- `Assets/Scenes/PortalSandbox.unity` predates the upgrade and is not maintained or tested.
