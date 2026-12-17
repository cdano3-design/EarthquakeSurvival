# LINDOL: Earthquake Survival
**IT316 Final Project - Theme: Disaster Risk Reduction and Management (DRRM)**
3D simulation game in Unity (C#). Teaches the 3 phases of disaster response: **Before, During, After**.

## How to set up (5 minutes)
1. Install Unity 2022.3 LTS or Unity 6 (any 3D template: Built-in, URP, or HDRP all work).
2. Create a new **3D project**.
3. Close Unity, then copy this project's `Assets/Scripts` and `Assets/Editor` folders into your project's `Assets` folder.
4. Open Unity. Wait for it to compile. Click the menu **Tools > Earthquake Survival > Create Game Scene (and add to Build)**.
5. Press **Play**.

(The game also runs if you press Play in any scene, because it builds the level by code.)

## Build to .exe
File > Build Profiles (or Build Settings) > Windows > Build. Scene `Assets/Scenes/Main.unity` is added automatically by step 4.

## Controls
| Key | Action |
|---|---|
| W A S D | Move |
| Mouse | Look |
| Shift | Sprint |
| **C / Ctrl (hold)** | **Crouch = Drop, Cover, Hold On** |
| E | Pick up item / secure furniture |
| H | Use First Aid Kit (+40 HP, one time) |
| Esc / P | Pause |

## Gameplay
1. **PHASE 1 - Before (Prepare):** collect 6 Go-Bag items (Flashlight, Water, First Aid Kit, Whistle, Radio, Canned Food) and secure 3 heavy furniture (Bookshelf, TV Cabinet, Refrigerator). 2:00 timer; quake can start earlier once you finish.
2. **PHASE 2 - During (Earthquake, 18 s):** screen shakes, debris falls, windows shatter, unsecured furniture topples. Get under a sturdy table/desk and **hold C**.
   - Under table + crouching = **no damage**. Crouching in the open = **half damage**. Standing = full damage.
3. **PHASE 3 - After (Evacuate):** leave through the front door, survive the **aftershock** (hold C again), avoid **fire** and **downed power lines**, reach the **Assembly Area** (green beacon).

**Win:** reach the Assembly Area alive (score + 1-3 stars). **Lose:** health reaches 0 (the game tells you what went wrong + a safety tip).

## Requirements checklist (from the project instructions)
| Requirement | Where |
|---|---|
| 3D game environment | House, furniture, yard, trees, houses, hazards (`GameManager.World.cs`) |
| Functional gameplay + interactive elements | pickups, securing furniture, crouch/cover, first aid, hazards, aftershock |
| UI: Main Menu, Instructions, HUD, Pause Menu | `GameManager.UI.cs` (also Victory / Game Over screens) |
| Audio and sound effects | `AudioSynth.cs` generates rumble, wind, alerts, pickup, thud, win/lose sounds in code |
| Objectives / challenges / missions | 3 phases with checklist + objective text on HUD |
| Victory / game-over conditions | `EndGame()` in `GameManager.cs` |

## Code structure
- `GameManager.cs` - game states and flow (Prepare -> Quake -> Evacuate -> Victory/GameOver), scoring
- `GameManager.World.cs` - builds the 3D level and animates it
- `GameManager.UI.cs` - all menus and HUD (IMGUI)
- `PlayerController.cs` - first-person movement, crouch, camera shake, health
- `FallingDebris.cs` - falling ceiling debris
- `AudioSynth.cs` - procedural sound effects
- `GInput.cs` - input wrapper (works with old and new Input System)
- `Editor/SceneSetup.cs` - one-click scene creation

## Learning focus (for your defense)
Disaster preparedness (Go-Bag, securing furniture), emergency response (Drop-Cover-Hold On), evacuation procedures (exit, avoid hazards, aftershocks, assembly area), community safety (PHIVOLCS / NDRRMC, barangay drills).

## Ideas to improve for extra points
Replace primitives with free 3D assets (Unity Asset Store / Sketchfab), add real audio files, add a second level (school or mall), add a barangay-evacuation-center map.
