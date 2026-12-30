# Raccoon Rush (working title)

Four raccoons break into a house at night. Grab the most loot, bank it at your trash can, and don't wake the human. Two-minute matches for iOS, then Android.

- **Gadgets:** pillow, tomato, squeaky toy, stinky sock, banana peel, glue, pots on a string, fake loot
- **Twists:** power cut, slippery floors, guard dog, or none
- **Outfits:** 19 items for head, face, neck, back and tail, earned by playing, with cloth and rope physics
- **Daily house:** the same match setup for everyone each day (UTC)

| Folder | What it holds |
|---|---|
| `Unity/Packages/com.raccoonrush.core` | All match rules and bots, in plain C# with no Unity dependency |
| `Unity/Assets/Game` | The Unity client: controls, view, interface, build script |
| `tests/Core.Tests` | Rules tests: `dotnet test tests/Core.Tests` |
| `tools/BalanceSim` | Thousands of bot matches in seconds: `dotnet run -c Release --project tools/BalanceSim` |
| `tools/Sound` | Composes the music and builds the sound effects; sources and licences in its `CREDITS.md` |
| `tools/OutfitDemo`, `tools/ArtStudies` | Export the outfit physics and render it in Blender |
| `tools/ClientCheck` | Compiles the client without the Unity Editor |

- [Production plan](docs/PLAN.md)
- [One-time setup for TestFlight](docs/SETUP.md)

To play on a computer, open the `Unity` folder in Unity 6000.3.28f1 and press Play. Arrow keys move, Space dashes, E uses a gadget.
