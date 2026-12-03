# Audio

`Sounds`, `SoundPlayer`, `SoundLibrary`, `Loudness`, `Assets/Sounds/` and `Scripts/MakeSounds.cs`.

## Asking and playing

Anything that makes a noise only asks `ISounds` for a `Sound`. The `SoundPlayer` node in the game scene
plays what is asked on a few shared voices, so nothing else owns an audio node and tests only need to listen.
The same effect asked for again within a few physics steps is dropped, so one swing through three enemies is
not three times as loud.

## The effects

Every effect is synthesized by `Scripts/MakeSounds.cs` from tones and noise with a fixed seed, so the files
need no license of their own, can be rebuilt exactly and are changed by editing the recipe rather than the
file.

## Volume

One volume covers every effect, stepped from the pause menu through full, 70%, 40% and off, and saved in its
own file. It starts at 70%.
