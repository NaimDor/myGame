# Where the sounds come from

Nothing here needs credit in the game, and all of it may be used commercially.

| Source | Licence | Used for |
|---|---|---|
| [Kenney](https://kenney.nl): Impact Sounds, RPG Audio, Interface Sounds, UI Audio, Digital Audio | CC0 (public domain) | footsteps, hits, pots, coins, doors, cloth |
| Authors on [OpenGameArt](https://opengameart.org) and [Freesound](https://freesound.org) (FSD50K), collected in the npm package `game-sound-effects` | CC0 | snores, gasps, barks, squelches, crickets, owl, clock |
| Ben Burnes (bb packs), The Motion Monkey, SFX Kit by Wyzowl, collected in the npm package `media-cut-workbench-sounds-sfx` | CC0 | slide whistle, knocks, whooshes, coins |
| FluidR3 GM sound font by Frank Wen | MIT | every instrument in the music and the notes in the effects |
| Written for this game (`music.py`, `effects.py`) | ours | all melodies, the raccoons' voices, the squeaky toy, the dog's yelp |

The collections say they contain only CC0 sounds. We rely on their word for the individual authors on OpenGameArt and Freesound.

## Building
1. Put the unpacked npm packages in one folder: `p1/package` (`game-sound-effects` 0.2.6) and `p3/package` (`media-cut-workbench-sounds-sfx`). Unpack only; run nothing from them.
2. `apt install fluidsynth fluid-soundfont-gm ffmpeg`, `pip install numpy scipy mido pyloudnorm`.
3. `python music.py ../../Unity/Assets/Resources/Sound` and `python effects.py ../../Unity/Assets/Resources/Sound PACKS`.
