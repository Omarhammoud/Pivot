# PIVOT

A calm number-logic puzzle for phones, made in Unity 6000.7.1f1. Fill the board so that every number has exactly the links it needs.

**Play it in a browser:** https://omarhammoud.github.io/Pivot/

## The rule

Two orthogonal neighbours (up, down, left, right) are linked when their numbers are one apart.

| Number | 1 | 2 | 3 | 4 | 5 |
|---|---|---|---|---|---|
| Links it needs, exactly | 1 | 2 | 3 | 2 | 1 |

Every puzzle has one solution and can be solved by deduction, without guessing. Boards are 4×4, 5×5 and 6×6. The modes are Daily, Levels and Endless.

A new player starts with a short tutorial on a fixed 4×4 board (`Core/Tutorial.cs`). It can be replayed from Home, Settings or the Rules. The ? button opens the rules over a puzzle and stops the clock.

The setting "Grey out finished numbers" (off at first) greys a number key when no empty cell on the board can take it. It never looks at the solution or the chosen cell.

## Folders

- `Assets/Pivot/Core`: rules, solver, generator, difficulty and hints, independent of the Unity scene and interface
- `Assets/Pivot/Game`: game managers, saving and sound, with the interface in `UI`
- `Assets/Pivot/Editor`: creates the settings, config assets and scene, and makes the builds
- `Assets/Pivot/Tests`: engine tests (`EditMode`) and scene tests (`PlayMode`)
- `Tools`: the build script and the project for engine tests outside Unity

`Captures`, `Builds` and `Logs` are generated and ignored by git.

## Commands

Run these from Git Bash with the Unity editor closed, one at a time:

    bash Tools/build.sh setup     # create settings, config assets and the scene
    bash Tools/build.sh edit      # engine tests inside Unity
    bash Tools/build.sh play      # play the real scene, pictures go to Captures
    bash Tools/build.sh windows   # build Builds/Windows/PIVOT.exe
    bash Tools/build.sh web       # build Builds/Web for phone browsers

To play the web build on a phone on the same network, use this PC's own address:

    node Tools/serve-web.js 192.168.x.x 8090

The public version is the `gh-pages` branch, served by GitHub Pages. This makes its files from the web build, in an empty folder:

    bash Tools/pages.sh <folder>

Engine tests without Unity:

    dotnet test Tools/CoreTests -c Release

## Before you change or publish

- **Generator:** changing it changes every daily puzzle. Raise `PuzzleGenerator.Version` only on purpose, together with such a change.
- **App ID:** `com.pivot.game` is a placeholder. Choose your own in `Assets/Pivot/Editor/ProjectBuilder.cs` before publishing.
- **Font:** Outfit is used under the SIL Open Font License. See `Assets/Pivot/Fonts/OFL.txt`.
