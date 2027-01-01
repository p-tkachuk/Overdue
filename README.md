# Overdue

<img src="docs/overdue.jpg" width="400" alt="A man and a woman in dark clothes before a city at night, and the words Anachronox Overdue">

Overdue plays the game Anachronox from your own installed copy, in Unity. It brings none of the game's files with it.

The program finds the game's folder and shows a start menu of its own. From there the game begins as it always did: with
its logos and its main menu, from which a new game is begun or a saved one is loaded.

## Open it

Unity 6000.6.10f1, on Windows. Open the folder as a project, open `Assets/Scenes/Main.unity` and press Play.

The program looks for the Steam version of the game, which it was made for. If that is not found, or you want to use
another copy, choose its folder in the start menu, or start the program with `-anoxdata "D:\Games\Anachronox"`. The
start menu tells you when a copy is of another version.

The start menu also has switches for what we add to the game, such as skipping its cinematics, and for repairs of the
game's own faults. All of these are off until you turn them on.

Your settings and saves are written into the game's own `SAVE` folder, as the game does it: a save into a slot takes the
place of what the game had there. Nothing else of the installed copy is changed.

While you play, the key left of 1 opens our debug menu: who is in the party, what they can do and carry, and their
MysTech. All stands still under it. With Shift the same key shows the frame rate in a corner, or hides it. A build of
the program has both too.

Two more scenes are tools of our own and not in a build. `Assets/Scenes/NpcViewer.unity` shows everybody and everything
of the game in an empty room, and `Assets/Scenes/MapInspector.unity` what is where in a map. They take the game from the
folder that was chosen in Main.

## Check it

**Without Unity**, in about two minutes for all of it. It needs the .NET SDK 10 and nothing else:

```
dotnet run --project check
dotnet run --project check -- Clock
```

This builds every assembly that needs no Unity, each with only the references in its `.asmdef`, and runs the tests in
`Assets/Tests`. The second line runs only the tests with "Clock" in their class or name.

**In Unity**, all tests: Window > General > Test Runner > EditMode > Run All. Or with the Editor closed:

```
Unity.exe -batchmode -projectPath . -runTests -testPlatform EditMode -testResults results.xml -logFile unity.log
```

## Build it

File > Build Profiles > Windows > Build. Or with the Editor closed:

```
Unity.exe -batchmode -quit -projectPath . -activeBuildProfile "Assets/Settings/Build Profiles/Windows.asset" -build builds/Overdue/Overdue.exe -logFile build.log
```

Each build gets its version by itself: the project's 1.0, and then the number of commits, such as 1.0.120. The start
menu shows it, and it stands in the log. Commit before you build, as what is not committed does not count.

## Release it

Push a tag that names the version of the commit:

```
git tag v1.0.121
git push origin v1.0.121
```

The last number is what `git rev-list --count HEAD` says, and a tag with another one is refused. GitHub then runs the
tests that need no Unity, builds the program and puts the zip for players into the draft of a release. Try the zip, then
publish the draft under Releases.

`.github/workflows/release.yml` does this. It needs the secrets `UNITY_EMAIL` and `UNITY_PASSWORD` of a Unity account.
`release/` has what players read and the script that packs the zip, which works for a build of your own too:

```
./release/pack.ps1 -Build builds/Overdue -Version 1.0.121
```

## Where things go

[docs/architecture.md](docs/architecture.md) says how the program is built and why. Read it before you change anything.
[docs/code-map.md](docs/code-map.md) says where everything is now: each part's way in, where it is made, the frame as
it runs, and where to look for a kind of change.

| What | Where | Assembly |
|---|---|---|
| A part's contract | `Assets/Contracts/<Part>` | `Overdue.Contracts` |
| Its code | `Assets/Rules/<Part>` | `Overdue.<Part>` |
| Its tests | `Assets/Tests/<Part>` | `Overdue.Tests` |
| The lines that make it, and those that give it its place in the frame | `Assets/Play/Parts.cs`, `Assets/Play/Game.cs` | `Overdue.Play` |
| What draws, plays sound or reads input | `Assets/Unity/<Part>` | `Overdue.Unity.<Part>` |
| Tests that need Unity | `Assets/Tests/Unity` | `Overdue.Unity.Tests` |

The parts are written outside this repository, each from a spec of its own; the code map tells
[how a part comes to be](docs/code-map.md#how-a-part-comes-to-be). To put one in:

1. Copy its contract, code and tests to these folders.
2. Give the code an `.asmdef` like that of `Assets/Rules/Files`: it refers to `Overdue.Basics` and
   `Overdue.Contracts` and to nothing else.
3. Add the assembly to the references of `Overdue.Play` and `Overdue.Tests`.
4. Add the contract's namespace to the list in `Assets/Tests/Rules/AssemblyTests.cs`.
5. Make the part in `Parts.cs`, and give it its place in the frame in `Game.cs`.

The tests in `Assets/Tests/Rules` hold the code to the design: who may refer to whom, no static that can change, no
`partial`, and no file above 400 lines, but for the contracts.

## License

[MIT](LICENSE). It covers this program and nothing of the game. `check/lib` holds [NUnit](https://nunit.org),
with its own license beside it.

The picture at the top was made with AI. It shows characters and the name of the game, which belong to their owners, and
is not under this license.
