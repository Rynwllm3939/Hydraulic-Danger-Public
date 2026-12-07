# Hydraulic Danger

[日本語](README.md)

Hydraulic Danger is a 2D arcade game about guiding a robot through gaps between falling hydraulic presses. Move into a safe position or squeeze to give yourself more room in a tight gap. Squeezing drains stamina. Each wave you survive earns one point.

**Engine** Unity 2022.3.62f3 / C#  
**Developer** Rynwllm3939 — game design, Unity implementation, original pixel art, and gameplay testing.

![Hydraulic Danger title screen](docs/screenshots/title-screen.png)

## Run the project

1. Install **Unity 2022.3.62f3** through Unity Hub.
2. Use Unity Hub’s **Add project from disk** option to open the `Hydraulic-Danger` folder containing `Assets`, `Packages`, and `ProjectSettings`. Let Unity resolve packages and finish the first import.
3. Open `Assets/Scenes/Main Menu.unity` and enter Play Mode. Select **Start Game**, then press **Enter** in the gameplay scene to start the countdown.
4. To create a Windows build, select Windows x86_64 under **File → Build Settings**. The enabled scene order is **Main Menu → GamePlay**.

The public source edition uses an original silent clip for music and sound effects. This preserves the game’s playback paths and scene references while respecting the redistribution terms of the original recordings.

## Controls

| Input | Action |
| --- | --- |
| A/D or Left/Right | Move horizontally |
| Hold Space | Squeeze using stamina. Release to recover |
| Enter | Start the countdown from the gameplay scene |
| Esc | Return to the title menu from gameplay |
| Restart | Retry from the game-over screen |

## Implementation highlights

### Movement-aware wave selection

The manager sorts the five presses by X position so each pattern entry maps to the same physical lane. It calculates gaps between adjacent press edges and insets both edges by half the standing player collider width. The resulting interval describes where the player’s center fits.

The manager estimates how far the player can move during descent using the approach distance in the shipped scene, fall speed, a reaction allowance, and player speed. The model is `reachable distance = move speed × max(0, distance to contact ÷ fall speed − reaction allowance)`. The player’s current X position and this distance determine whether a pattern can be survived by staying put or by moving. The check uses the standing collider width.

| Priority | Selection rule |
| --- | --- |
| 1 | A pattern other than the last one that requires reachable horizontal movement |
| 2 | A pattern other than the last one with a safe stationary position |
| 3 | Reuse the previous pattern if it still has a reachable opening |
| 4 | Return to base fall speed and check all patterns again |
| 5 | Stop the presses and show the game-over screen if the candidate list is empty |

The manager picks randomly among eligible patterns at the selected priority. Fall speed increases with score up to a configured cap. The reachability estimate assumes the shipped scene geometry and constant horizontal speed.

### Deterministic handling of same-step collisions

Ground contacts enqueue press landings. The manager processes those landings in the next `FixedUpdate`, after player collision callbacks from the impact step have had their effect. If a fatal collision has finished the run, queued landings cannot award a point. Each press accepts a landing only once while falling, and a point is awarded after all five presses complete the wave.

Explicit run states handle waiting, countdown, gameplay, and the end of a run. Separate press states handle stopping, rising, falling, and landing. Startup validation checks required components, the press count, and pattern lengths. Invalid wave configurations end the run with a diagnostic.

[`GameManager`](Assets/Scripts/Game%20Manager.cs) · [`PressController`](Assets/Scripts/Press%20Controller.cs) · [`GroundTrigger`](Assets/Scripts/Ground%20Trigger.cs)

## Credits

Rynwllm3939 created the game design, programming, and factory and robot sprites. See the [third-party notices](THIRD-PARTY-NOTICES.md) for Press Start 2P, Liberation Sans, and TextMesh Pro.
