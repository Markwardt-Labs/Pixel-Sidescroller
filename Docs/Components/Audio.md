# Audio

`Sounds`, `SoundPlayer`, `SoundLibrary`, `Soundtrack`, `MusicPlayer`, `MusicLibrary`, `Loudness`, `Assets/Sounds/`,
`Assets/Music/`, `Scripts/MakeSounds.cs` and `Scripts/MakeMusic.cs`.

## Asking and playing

Anything that makes a noise only asks `ISounds` for a `Sound`. The `SoundPlayer` node in the game scene
plays what is asked on a few shared voices, so nothing else owns an audio node and tests only need to listen.
The same effect asked for again within a few physics steps is dropped, so one swing through three enemies is
not three times as loud.

## The effects

Every effect is synthesized by `Scripts/MakeSounds.cs` from tones and noise with a fixed seed, so the files
need no license of their own, can be rebuilt exactly and are changed by editing the recipe rather than the
file.

## Music

The game only says which `MusicTrack` it wants, through `ISoundtrack`: one for each sort of place, and the
boss's for as long as a boss is fighting. The `MusicPlayer` node looks each frame and crosses from one to the
next over about a second on two players, so nothing has to announce a change.

## Loops

Each piece is written out as notes in `Scripts/MakeMusic.cs` and synthesized like the effects. A note that
rings past the end is wrapped round to the start, and each file marks itself as a loop, so there is no seam
and no import setting to keep.

## Volume

Effects and music each have a volume, stepped from the pause menu through full, 70%, 40% and off, starting at
70% and saved together in one file. The music plays somewhat below its setting to leave the effects room.
