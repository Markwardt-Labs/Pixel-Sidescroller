# Project

Documentation for this repository's own tooling and workflow.

## Scripts

`Scripts/` holds file-based C# apps (`dotnet run --file Scripts/<Name>.cs`, from the root) for automated
repository actions. Only what a developer runs by hand is in the folder.

- `Scripts/Publish.cs` - cuts a release (see Publishing below). A manual, human-only action.
- `Scripts/Run.cs` - builds, imports assets and opens the editor.
- `Scripts/Reimport.cs` - clears the imported-asset and shader caches and reimports everything.
- `Scripts/MakeSounds.cs` - rebuilds the sound effects in `Assets/Sounds/`.
- `Scripts/MakeMusic.cs` - rebuilds the music in `Assets/Music/`.
- `Scripts/MakeSprites.cs` - rebuilds the sprite frames that are derived or drawn by code.
- `Scripts/ImportMapArt.cs` - takes the world map's art in `Assets/Map/` from the City-Builder project, whose
  folder it is given.

## Publishing

Run `Scripts/Publish.cs` locally to cut a release:

1. It prompts for the version to publish (e.g. `1.2.3`).
2. It creates the GitHub Release (and its underlying tag) for that version locally via `gh release
   create` - done locally because a repo ruleset blocks the default `GITHUB_TOKEN` from creating tags.
3. It dispatches `build.yml`'s `workflow_dispatch` trigger with the version as input. The workflow
   verifies the dispatcher has Admin permission on the repo, refuses to run from anything but `main`,
   exports and zips Windows and Linux builds via Godot's own export system, and uploads them as release
   assets.
4. It waits for that run to finish, rolling the release/tag back if the workflow fails, so a failed
   publish never leaves one behind. If it can't confirm the run happened at all, it leaves the release
   in place instead, rather than risk deleting one that's still running.

## Workflows

- `.github/workflows/build.yml` - builds, verifies formatting (never applies fixes), and runs tests on
  every push/PR to `main`; its `publish` job (see Publishing above) only runs on `workflow_dispatch`,
  gated on the dispatcher having Admin permission on the repo and the run being on `main`.
- `.github/workflows/codeql.yml` - CodeQL security analysis on push/PR to `main` and a weekly schedule.
