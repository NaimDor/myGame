# Production plan

**Quality target:** the polish of the best stylised mobile games: one art style, expressive animation, and feedback on every action. Not photorealism, which would run badly on phones and date quickly.

## Milestones

Each one ends with a TestFlight build. Don't start the next until its question is answered.

| # | Milestone | Question it answers |
|---|---|---|
| 1 | Placeholder match against bots | Do friends ask for another round? |
| 2 | **Visual target:** one finished room, one raccoon, the human, final lighting, sound and effects | Does it look and feel premium at 60 fps on an older iPhone? |
| 3 | Online: private rooms, then matchmaking with bots filling empty places | Is it fair and smooth on mobile data? |
| 4 | Content: 3 house themes (each randomly laid out), all gadgets, match twists, 2v2 | Does it stay fresh after 50 matches? |
| 5 | Progression: den, more outfits, crews, weekly heist, rivals, replays | Do people come back the next day? |
| 6 | Soft launch in one or two countries, then iOS worldwide, then Android | Is it ready to scale? |

## Rules that shape the code
- The rules package never references Unity. The phone, the bots and the server run the same code.
- Clients send only stick and button input. The server decides everything else, so scores can't be faked.
- Houses are generated from a seed (`HouseGenerator.cs`). Only the seed is sent, and every player builds the same house. One quarter is random and mirrored, so no corner has an advantage.
- The daily house depends on `HouseGenerator`, `Rng` and the order of random calls in `Match`. Once the game is live, changing them changes that day's house for updated players only, so ship such changes with a version check.
- Balance numbers live in `Rules.cs`. Run BalanceSim after changing them.
- All models are made by the scripts in `tools/ArtStudies` (`kit.py` house, `props.py` loot, gadgets and outfits, `actors.py` human and dog, `model.py` raccoons, `icon.py` app icon) and loaded by `Art.cs`, `Figure.cs`, `HouseView.cs` and `RaccoonView.cs`.

## Outfits
- Everything is earned by playing. Each finished match pays shinies, which buy ordinary items. The best items can't be bought: they unlock through goals such as tripping the human 10 times.
- Items change looks only, never speed, noise or anything else in a match.
- Cloth, ropes, balloons and floppy hats move with real physics (`SoftItem.cs`). It runs on each phone separately and never affects the match.
- To add an item, add one entry to `Catalog.cs` and its solid parts to `Art.Solid`.
- The wardrobe is saved on the phone for now. It moves to the server with accounts, before online play, because a phone's file can be edited.

## Raccoons
- Six playable characters. Shapes and colours come from `tools/ArtStudies/sculpt.py`; `model.py` turns one into a phone model (about 13,000 triangles, one 1024 px texture) in `Unity/Assets/Resources/Raccoons`.
- All movement is code (`RaccoonRig.cs`): four legs with empty paws, two when carrying. It never affects the match.
- To see a move without Unity: `tools/RigPreview`, then `tools/ArtStudies/rigview.py`. To see the real game, open the pictures of the Screenshots job on GitHub, which runs after every push that touches `Unity/`.

## Getting the premium look
- **Style (chosen): Moonlit Toys.** Shiny collectible toys, chunky rounded shapes, big readable silhouettes, warm lamps against blue moonlight. Reference scene: `tools/ArtStudies/scene.py`.
- **Rendering:** move to Unity's URP at milestone 2, with baked lighting, soft fake shadows and a small set of shared shaders.
- **Animation:** the biggest difference between cheap and premium. The raccoon needs a hand-polished set: idle, sneak, waddle, run loaded, dash, slip, stunned, caught, win, lose.
- **Online:** `Online/` in the rules package. One phone hosts (`HostParty`) and runs the real match; guests (`GuestParty`) send stick and buttons and show the others a few ticks late, but move their own raccoon at once. `RelayLink.cs` carries the messages through Unity Relay with a 6-letter room code. Raise `Party.Version` when messages, rules or house building change. The Screenshots job lets two copies of the game play each other, on one computer and over the real Relay. A host can cheat this way; ranked play later needs our own server.
- **Party:** `Crowd.cs` has the emotes, names over heads, news, statistics and the welcome gift. Emotes travel as their own message (`Party.Cheer`) and never touch the match. The statistics (`Tally.cs`) are counted on each phone from the match's events, so nothing extra is sent.
- **Play data:** `Insight.cs` asks once, then sends sessions, screens, taps, matches, shopping, rooms and errors to our database under a random number (`Insight/Diary.cs` writes one page per match). Nothing is sent during a match. Settings turns it off and erases it. The database is described in `tools/Insight`: `schema.sql`, the summaries in `views.sql` and the dashboard made from them. Before the App Store release: a privacy policy, the App Privacy answers in App Store Connect, and an age check if the game is aimed at children.
- **Levels (only on the branch `claude/bot-difficulty`):** Easy, Medium and Hard under PLAY. Nobody gets extra speed. Easy bots stroll, get distracted and rarely attack; a clumsy beginner wins about two matches in three. Hard bots plan whole trips, and beating three of them is rare. The daily house and matches with friends are always Medium.
- **Languages:** English, Hebrew, Russian, Spanish and Arabic. The English sentence in the code is the key (`T("PLAY")`), the others stand in `Unity/Assets/Resources/Words.txt`, which anyone can edit. `LanguageTests` fails when a text is missing, left over or can't be drawn. `Script.cs` turns Hebrew and Arabic around and joins Arabic letters, because Unity's simple text drawing does neither. The font is made by `tools/Fonts/merge.py`.
- **Sound:** `tools/Sound` makes all of it: our own sneaky-jazz theme with a second layer that joins while the human is awake, and effects that carry news (snoring turns to snorts as the noise rises). `Sound.cs` plays it, `MatchSound.cs` decides what a match sounds and feels like. The Screenshots job also makes a video with the game's real sound.
- **Feedback:** each hit gets a sound, a particle effect, a short pause, a vibration and a facial reaction.
- **Interface:** custom icons, one typeface, animated transitions.

## Assets on the PC (RTX 5070 Ti)
1. Generate concept images until one style sheet is approved. Everything else follows it.
2. Generate 3D drafts of props locally, then clean them up in Blender: fewer polygons, clean UVs, shared textures.
3. The hero raccoon and the human are modelled and rigged properly, not used straight from a generator.
4. Record the tool and licence for every asset. Some generators' terms forbid commercial use.

Purchased assets usually can't be published, so the repository must be private before any are added.
