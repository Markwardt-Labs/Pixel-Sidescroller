# Pixel Sidescroller

[![Release](https://img.shields.io/github/v/release/Markwardt-Labs/Pixel-Sidescroller.svg?label=Release)](https://github.com/Markwardt-Labs/Pixel-Sidescroller/releases)
[![License: MIT](https://img.shields.io/github/license/Markwardt-Labs/Pixel-Sidescroller.svg)](LICENSE)
[![Build](https://github.com/Markwardt-Labs/Pixel-Sidescroller/actions/workflows/build.yml/badge.svg)](https://github.com/Markwardt-Labs/Pixel-Sidescroller/actions/workflows/build.yml)
[![Coverage](https://raw.githubusercontent.com/Markwardt-Labs/Pixel-Sidescroller/main/.github/badges/badge_linecoverage.svg)](https://github.com/Markwardt-Labs/Pixel-Sidescroller/actions/workflows/build.yml)

A pixel art side-scrolling game: guide an adventurer through a village, a forest and a river crossing,
past villagers and animals, into the cottage and the tavern, and through a cave that runs under the river.
Choose the adventurer's outfit, colors, skin, hair, hat and weapon at any time, and talk with the
people and animals you meet. Built with Godot 4.7 and C#; dependency licenses are in
[THIRD-PARTY-NOTICES.txt](THIRD-PARTY-NOTICES.txt). The art was made with an AI image generator and then
reduced to a true pixel grid.

## Controls

| Action | Keyboard / mouse | Gamepad |
|--------|------------------|---------|
| Move | A / D or Left / Right | Left stick or D-pad |
| Jump (hold for higher) | Space, W or Up | A |
| Weapon swing | J or left click | X |
| Talk, or go through a door or cave mouth | E | Y |
| Customize your character (while standing) | C | Start |

In a conversation, E, Enter or Space finish the line and then continue, W / S or Up / Down pick a reply, and
Esc or C walk away (gamepad: Y or A, D-pad or left stick, B). The mouse can click through lines and pick
replies. Who you have already met is remembered until you quit.

On the customization screen, W / S or Up / Down pick a line, A / D or Left / Right change it, Enter or Space
select, and C or Esc close (gamepad: D-pad or left stick, A, B). The arrows can also be clicked. Your choices
are saved when you close the screen. Weapons and clothes change looks only.

## Requirements

- Windows 10/11, 64-bit, or Linux x86-64 (glibc-based distro), with OpenGL 3.3.
- Running from source needs the .NET build of Godot 4.7.2 and the .NET 10 SDK.

## Installing

Download the `.zip` for your platform from the latest
[Release](https://github.com/Markwardt-Labs/Pixel-Sidescroller/releases), extract it and run the executable
inside. To run from source, run `dotnet run Scripts/Run.cs` and press F5 in the editor.

## Documentation

| File | Covers |
|------|--------|
| [Docs/Api.md](Docs/Api.md) | The design and flow of the game's code |
| [Docs/Usage.md](Docs/Usage.md) | How to extend the game: levels, characters, tuning |
| [Docs/Architecture.md](Docs/Architecture.md) | The high-level design decisions |
| [Docs/Components/](Docs/Components/) | Detail for individual components, one file each |
| [Docs/Project.md](Docs/Project.md) | This repository's tooling and workflow: `Scripts/`, publishing, CI |
