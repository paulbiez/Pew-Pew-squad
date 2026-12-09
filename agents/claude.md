# Agent rules

## Testing

Pew Pew Squad is a Unity game (`unity/`), built like Breakitthru. Before committing,
run its tests from `unity/` in PowerShell, with the Unity Editor closed:
`.\build.ps1 test`. Add a test when fixing a bug. The rules in
`Scripts/Simulation` have no Unity dependency, so they can also be compiled and
tested with plain .NET and NUnit. See `unity/README.md`.

## File naming

Use kebab-case for every new or renamed file and folder (`sync-assets.mjs`,
`chick-hero.png`). Exceptions: dotfiles, names tools require (`README.md`,
`CLAUDE.md`), and Unity's own names in `unity/`: folders (`Assets`, `Scripts`…),
C# files named after their class (`GameView.cs`), `.asmdef` and `.unity` files.

## Art

The art lives in `art-source/image`; `node unity/Tools/sync-assets.mjs` copies it
into Unity (`Resources/Sprites`, git-ignored). Edit the art there, never the copies.
