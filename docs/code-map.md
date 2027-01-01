# Where everything is

[architecture.md](architecture.md) says how the program is meant to be built and why. This page says where things are
now: which folder holds what, which class is the way in to each part, where it is made, and where to look for a given
kind of change. Read the architecture first if you have not; this page uses its words.

Sizes are of 2026-12-29: about 108,000 lines of rules in 28 parts, 143,000 lines of tests, 10,839 tests without Unity.

## Words used here and in the code

The code is named in plain words, and some of them mean one exact thing.

| Word | What it is | Where |
|---|---|---|
| Part | One piece of the game's rules, an assembly of its own that knows only `Basics` and `Contracts` | `Assets/Rules/<Part>` |
| Contract | What a part promises others: interfaces, and the records all share | `Assets/Contracts/<Part>` |
| Record | The one place a fact is held. `Level` with its `Entity` list, and `Story` | `Contracts/Levels`, `Contracts/Stories` |
| Run | A part's object for one level, made by `Enter(level)` and dropped with the level (`IMoversRun`, `IWalksRun`...) | each contract |
| Turn | A class in `Play` that gives some parts their share of a tick and a frame (`LevelTurn`, `DialogTurn`...) | `Assets/Play` |
| Kept | The cache of decoded files, read ahead on other threads (`IKept<T>`) | `Contracts/Files`, `Rules/Files/Kept.cs` |
| Holds | The table of who has the keys, the pointer, the leader, the view and the time | `Contracts/Holding` |
| Driver | Who moves an entity now: a mover, a walk, the keys, a talk, a battle, a scene | `Contracts/Levels/Driver.cs` |
| Shown | What a frame shows besides the level: the eye, patches, cutouts, the veil | `Contracts/Showing` |
| Cutout | A four-cornered piece of a picture on the game's screen of 640 by 480: all windows and menus are made of them | `Contracts/Showing/Cutout.cs` |
| Patch | A flat piece that floats in the level: smoke, a spark, a part of a beam | `Contracts/Showing/Patch.cs` |
| Heard | What is heard in a frame, with how loud. Unity's side plays it and decides nothing | `Contracts/Showing/Heard.cs` |
| Views | Where each one who can have the view looks from. `Play` shows the slot of the holder | `Contracts/Showing/Views.cs` |
| Machine | What is asked of the computer once: a sound, a photograph, moving the pointer, quitting (`IMachine`) | `Contracts/Showing`, `Play/Machine.cs` |
| Requests | What a part asks of parts it does not know: go to a map, run a dialog entry, fight (`IRequests`) | `Contracts/Asking`, `Play/Requests.cs` |
| Commands | The tables of names that the game's data calls: one for dialogs, one for the console (`ICommands`) | `Contracts/Asking`, `Play/Commands.cs` |
| Line | A line of the game's console. A bound key becomes one | `Rules/Settings` |
| Entry | A named entry of the dialogs, which a trigger, a map or a scene runs | `Rules/Dialogs` |
| Errand | Where a dialog, a talk or a battle has sent somebody; `Walks` carries it out | `Contracts/Levels/Errand.cs` |
| Plume | Smoke or sparks that stream out of an entity as a script describes | `Contracts/Levels/Plume.cs` |
| Gone | What does not come back when its map is entered again | `Contracts/Stories/Gone.cs` |
| Made-up | Test data written for the tests. Nothing of the game is in the repository | `Assets/Tests/MadeUp` |
| Ours | What the program adds to the game or mends in it, such as skipping scenes. Off until the player turns it on (`Choices`) | `Contracts/Settings/Choices.cs` |

## The top of the repository

| Path | What | In git |
|---|---|---|
| `Assets/` | All of the program | yes |
| `check/` | Builds and tests everything that needs no Unity | yes, without `bin/` and `obj/` |
| `docs/` | The architecture, this page, the list of fixes for players, and the picture in the README | yes |
| `release/` | What players read, and the script that packs a build for them | yes |
| `.github/` | What GitHub does when a tag is pushed: test, build, and draft a release | yes |
| `Packages/`, `ProjectSettings/` | Unity's. Unity 6000.6.10f1, URP 17.6, Input System 1.20, Test Framework 1.8 | yes |
| `*.csproj`, `Overdue.slnx` at the top | Written by Unity for the editor | no |
| `Library/`, `Temp/`, `Logs/`, `UserSettings/` | Unity's own | no |

What the parts were written from is not here: the specs, the questions and their answers, and the code as it was
handed over. See [How a part comes to be](#how-a-part-comes-to-be).

`Library/` holds thousands of files of Unity's packages, and whoever prepares the parts may keep working folders with
old copies of the code beside `Assets/`, which git ignores. **Search in `Assets/` only,** or with `git ls-files`; a
search from the top finds much that is not the program.

## The assemblies

```
Assets/
  Basics/            Overdue.Basics             7 files: bytes, unpacking, the game's numbers and text, rays, writing files whole
  Contracts/<Name>/  Overdue.Contracts          34 folders, one namespace each (Overdue.<Name>)
  Rules/<Part>/      Overdue.<Part>             28 parts
  Play/              Overdue.Play               35 files: makes the parts, runs the frame
  ---------------------------------------------- above this line: plain .NET, built and tested by check/
  Unity/Levels/      Overdue.Unity.Levels       draws the level
  Unity/Interface/   Overdue.Unity.Interface    draws cutouts and the veil
  Unity/Sounds/      Overdue.Unity.Sounds       plays what is heard
  Unity/Space/       Overdue.Unity.Space        one file: map space to Unity's
  App/               Overdue.App                the component that runs the game; keyboard and mouse; what is made ready as it begins
  Tools/             Overdue.Tools              start menu, debug menu, flying, NPC viewer, map inspector
  Tests/             Overdue.Tests              a folder for each part, plain .NET
  Tests/Unity/       Overdue.Unity.Tests        and three more assemblies below it, for Unity/<Part>
  Scenes/            Main.unity, NpcViewer.unity, MapInspector.unity
  Shaders/           Levels/, Interface/, and those of the tools
  Settings/          the render pipeline's assets
```

The `.asmdef` files are the only list of who may refer to whom. `check/` builds each plain assembly with exactly the
references that its `.asmdef` names, and `Assets/Tests/Rules/AssemblyTests.cs` holds them to the design.

Six contract folders have no part behind them. They are the shared mechanisms and records: `Asking` (kept by `Play`),
`Chance`, `Holding`, `Timing`, `Stories`, and `Showing` (kept by `Play` and by Unity's side).

## Play: where the parts are made and the frame is ordered

Start here for anything about order, lifetimes, or who is given what.

| File | What it does |
|---|---|
| `Parts.cs` | Makes the parts that live as long as an installed copy is played from: files, pictures, maps, models, sounds, kinds, levels, party, MysTech, settings, keys, console, and the two tables of commands |
| `Game.cs` | Holds the story and the level. `Frame` is one frame; `Begin`, `Continue`, `EnterMap`, `Enter`, `Leave` change what is played. Makes `Saves` and `Flow` |
| `LevelTurn.cs` | Makes everybody who has a share in a level, and says in which order they `Enter`, `Tick`, `Frame`, `Look`, `Paint` and leave |
| `PeopleTurn.cs` | Movers, Walks, Talks, Orders, and the shooting games of the dialogs |
| `LeaderTurn.cs` | The leader's walk and view, and what the mouse points at |
| `DialogTurn.cs`, `TalkTurn.cs` | Dialogs with their windows and controls; makes the `Painter` that all use |
| `StoryTurn.cs` | Quests and shops, what dialogs change of the story, and the signs that tell of it |
| `SkillTurn.cs` | Pickups, chests, harvesting |
| `SoundTurn.cs` | Sounds, music, voices and faces |
| `BattleTurn.cs`, `BattlesAhead.cs` | All pieces of the battles |
| `ScreenTurn.cs` | The menus with their pages, and the shop's screen. One at most is open |
| `PauseTurn.cs`, `KeyDesk.cs` | The pause; who gets the keys of a frame |
| `PictureTurn.cs`, `Brightness.cs` | What is shown: asks `ILevelView` and `IInterfaceView` |
| `Entering.cs`, `ComingLevel.cs` | A level's record is made on another thread while frames go on |
| `UsualThings.cs`, `ModelsAhead.cs`, `ScenesAhead.cs`, `ReadingOn.cs` | What is read before it is needed: windows, fonts and menus once for the program, the rest level by level |
| `Requests.cs`, `Commands.cs`, `Machine.cs` | `Play`'s side of `IRequests`, `ICommands` and `IMachine` |
| `TimeLines.cs`, `WeatherLines.cs`, `SceneSkip.cs`, `LostStart.cs` | Console lines of `Play`'s own, skipping a scene, and our mend of a way that ends at the wrong start |

**One frame as it is now.** The sketch in the architecture is where it started. `App.Program.Update` calls
`Game.Frame(FrameInput)`, which does this:

1. `Clock.Advance`; the pointer is taken from the input.
2. While a level is on its way: `Load`, and the picture of the wait is painted. Nothing else runs.
3. Else `GoOn`: `KeyDesk.Pass` (keys), `SceneSkip`, `Console.Run` (lines that are due), `ScreenTurn.Frame`, then
   `Travel` (go where `Flow` says).
4. With a level and no pause, `PlayOn`: on a tick `LevelTurn.Tick` (people, skills, battles, scenes); then
   `LevelTurn.Frame` (people, dialogs, talks, skills, camera, leader, scenes, battles, and without a battle the limits
   of health and NRG), `Flow.Frame`, `LevelTurn.Look` (whose view counts, animations, faces, patches, weather), `Tell`
   and `Paint`.
5. `PictureTurn.Show` (Unity's side), then `LevelTurn.Hear` (sounds, heard from where the picture is seen from).

**Entering a level** is `Game.Enter` to `Game.Load` to `LevelTurn.Enter`, in this order: dialogs, the console's lines
left over, movers and walks, leader, talks, animations, sounds, particles, scenes, the party, skills, the photo camera,
battles, and then what is read ahead. The level's first dialog entry runs last.

## The parts

Each part has its contract in `Assets/Contracts/<Part>`, its code in `Assets/Rules/<Part>`, and its tests in
`Assets/Tests/<Part>`, under the same name. The ways in are a part's few public classes, which `Play` makes; nearly
everything else in a part is `internal`. In a part with one flat folder, start from the way in and follow the names.

### Reading the game's files

| Part | Does | Way in | Made in | Layout |
|---|---|---|---|---|
| Files | Finds the installed copy; reads files from disk, patches and archives; the texts and tables that lie in the game's programs; keeps what is decoded | `GameFiles`, `GameTexts`, `GameInstall`, `Kept<T>` | `App/Program.cs`, `App/GameFolder.cs`, `Parts.cs` | flat, 21 files |
| Pictures | The game's picture files, and pictures that move | `PictureFiles` | `Parts.cs` | `Still/`, `Jpg/`, `Moving/` |
| Maps | A map's faces, light, fog, sky, weather, solids, what is in sight from where, and what a shut passage divides from it | `MapFiles`, `Weathers` | `Parts.cs` | `File/`, `Shapes/`, `Bodies/`, `Space/`, `Looks/`, `Light/`, `Fog/`, `Sky/`, `Sight/`, `Weathers/` |
| Models | Model files: shapes frame by frame, bones, faces, looks, light | `ModelFiles`, `ModelLights` | `Parts.cs` | `Shapes/`, `Bones/`, `Faces/`, `Looks/`, `Light/` |
| Sounds | Which sound, from where and how loud; steps, speakers, music, voices and lips | `SoundSystem`, `SoundFiles`, `VoiceSystem`, `FaceSystem`, `SoundCommands` | `SoundTurn.cs`, `Parts.cs` | flat, 34 files |
| Cutscenes | Reads scripts of scenes and says, tick by tick, where everybody is and where the camera looks. Its contract is finished | `CutsceneSystem` | `LevelTurn.cs` | `Reading/`, `Script/`, `Playing/`, `Commands/`, `Views/`, `Beams/` |
| Saves | The game's save files, both halves, byte for byte | `SaveFiles` | `Game.cs` | flat, 125 files |

### The level and who moves in it

| Part | Does | Way in | Made in | Layout |
|---|---|---|---|---|
| Levels | The game's table of classes; what is in a level as it is entered; conditions | `KindTable`, `LevelMaker`, `Conditions` | `Parts.cs` | `Kinds/`, `Arriving/`, `Bodies/`, `Things/` |
| Collision | What a line or a moving box meets, in the map and among entities | `Spaces` | `Parts.cs` | `Shapes/`, `Moves/` |
| Movers | Doors, lifts, trains, buttons, triggers, exits | `MoverSystem` | `PeopleTurn.cs` | flat, 44 files |
| Leading | The leader's walk by the player's keys, the walking view, choosing what is ahead | `LeaderWalk`, `LeaderView`, `LeaderAhead` | `LevelTurn.cs` | flat, 30 files |
| Walks | People on their paths, finding a way, giving way, errands | `Walkers` | `PeopleTurn.cs` | flat, 44 files |
| Animations | Which frame of its model each one shows | `SequencePlayer` | `LevelTurn.cs` | flat, 15 files |
| Particles | Smoke, sparks, rain | `ParticleMaker` | `LevelTurn.cs` | flat, 43 files |
| Scenes | Plays scripts in the level: actors, camera, commands, beams, and what somebody holds in a hand | `ScenePlayer` | `LevelTurn.cs` | flat, 70 files |

### The story

| Part | Does | Way in | Made in | Layout |
|---|---|---|---|---|
| Settings | The game's settings, bound keys, the console and its lines | `SettingsSystem` | `Parts.cs` | `Player/`, `Keys/`, `Lines/`, `Variables/` |
| Parties | The game's records; members and their figures; things carried, worn and used | `PartySystem` | `Parts.cs` | `Records/`, `Members/`, `Things/` |
| Shops | Quests, what experience is worth, buying and selling | `ShopSystem` | `StoryTurn.cs` | `Quests/`, `Shops/` |
| Dialogs | Dialog files, variables, windows and their text, controls over them | `DialogSystem`, `DialogWindows`, `DialogControls` | `DialogTurn.cs` | root, and `Mends/`: what we put right in the files as they are read |
| Orders | What dialogs and console lines tell characters and things; the party behind its leader; what dialogs change of the story | `OrderSystem`, `StoryOrders`, `AimOrders` | `PeopleTurn.cs`, `StoryTurn.cs` | flat, 69 files |
| Talks | Who faces whom, and where a talk is seen from | `TalkSystem`, `TalkView` | `PeopleTurn.cs`, `TalkTurn.cs` | flat, 22 files |
| Skills | Pickups, chests, harvesting, the photo camera | `SkillSystem`, `DropTable`, `PhotoCamera` | `SkillTurn.cs`, `Parts.cs`, `LevelTurn.cs` | root and `Photos/` |
| Mystech | Devices, bugs, and what devices do in a battle | `MystechSystem`, `Spells` | `Parts.cs` | flat, 27 files |
| Flow | Which level is played with which story: the start, new and saved games, ways between maps, the pause, the wait | `FlowSystem`, `SavedGames`, `Pause`, `WaitPicture` | `Game.cs` | flat, 33 files |

### What lies over the level

| Part | Does | Way in | Made in | Layout |
|---|---|---|---|---|
| Painting | Fonts, pictures, frames; buttons, lists, sliders, a field to type in. Gives cutouts | `Painter`, `ControlBoard`, `Panels` | `DialogTurn.cs`, `ScreenTurn.cs`, `BattleTurn.cs`; the traced letters in `Parts.cs` | 51 files at the root, and `Tracing/`: finer letters for "Improved graphics" |
| Menus | The frame of both menus; the pages of the main menu | `MenuFrame`, `GamesPage`, `OptionsPage`, `ModsPage`, `CreditsPage`, `UsersPanel` | `ScreenTurn.cs` | `Frame/`, `Games/`, `Options/`, `Mods/` |
| Screens | The pages of the party's menu, the shop's screen, and the signs of a new goal or level | `GoalsPage`, `PartyPage`, `BenchPage`, `CollectablesPage`, `ShopScreen`, `MemberSheets`, `Signs` | `ScreenTurn.cs`, `StoryTurn.cs` | `Goals/`, `Party/`, `Members/`, `Bench/`, and the shop at the root |

### Battles

The largest part: 221 files in 14 folders, all made in `Play/BattleTurn.cs`. Every piece goes by one record,
`Contracts/Battles/Battle.cs`.

| Folder | Does | Way in |
|---|---|---|
| `Run/` | How a battle begins and ends, who comes into it and leaves | `BattleSystem` |
| `Course/` | Whose turn it is, who has fallen, when it is decided | `BattleTurns` |
| `Deeds/` | What fighters do in their turns, how they come and fall | `BattleDeeds` |
| `Fighters/` | Makes fighters of members and monsters; whether a blow lands and what it does | `Fighters`, `Blows` |
| `Effects/` | What is on the fighters, and how their gauges fill | `FighterEffects` |
| `Spells/` | Spells in a battle, and what is seen of effects | `BattleSpells` |
| `Choice/` | Chooses for those whom the player does not command | `Tactician` |
| `Field/` | The ground: spots, reach, ways between | `BattleField` |
| `Stage/` | The fighters' bodies in the level | `BattleStage` |
| `View/` | From where a battle is seen | `BattleView` |
| `Marks/` | Marks in the level, rising numbers, the pages after a battle | `BattleMarks`, `BattleResults` |
| `Screen/` | Plaques, the line of help, and how the player chooses | `BattleScreen`, `PlayersChoice` |
| `Commands/` | The commands of dialogs and the console about a battle | `BattleCommands` |
| `Files/` | Finds a battle's files | `BattleFiles` |

## Unity's side

It reads the records and `Shown` after every frame and draws them. It decides nothing about the game.

| Folder | Keeps | Way in | Notes |
|---|---|---|---|
| `Unity/Levels` | `ILevelView` | `LevelView` | 66 files. `Things/` (the models of who and what stands in the level), `Faces/`, `Pictures/`, `Patches/`, `Weather/`, `Bodies/`. Shaders in `Assets/Shaders/Levels` |
| `Unity/Interface` | `IInterfaceView` | `InterfaceView` | Draws cutouts and the veil over the level's camera. Shaders in `Assets/Shaders/Interface` |
| `Unity/Sounds` | `ISoundOutput` | `SoundOutput` | Plays `Heard` with Unity's sources and clips |
| `Unity/Space` | | | The only place that turns map space (Z up, inches) into Unity's |
| `App` | | `Program` | The one `MonoBehaviour` that runs the game. `Controls.cs` gathers keys and mouse into a `FrameInput`; `GameFolder.cs` finds the copy; `WindowFill.cs` fills the screen or not, as the game's setting says; `TextPlaces.txt` lists where texts and tables lie in the game's programs (names and positions, for Steam 1.02 build 46) |

Settings, saves, their pictures and photographs and the list of seen scenes are written into the game's own `SAVE`
folder, as the game does: a save into a slot takes the place of what the game had there. Nothing else of the installed
copy is written. What is ours alone lies in Unity's `Application.persistentDataPath`: `choices.txt`, `game-folder.txt`
and the `addons.txt` of the page of small games. `Parts` is given both folders; the parts that write settings and saves
also read the installed ones through `IGameFiles`, which in the program finds the same files.

Flow writes saves, their pictures and photographs behind the game, one after the other (`WorkBehind`), so that no frame waits
for the disk. What asks Flow for one of them waits for it there. Whoever ends the program asks `IFlow.AwaitFiles` first,
as `Program.Close` does.

## Our own tools

`Assets/Tools`, one assembly. A tool is a `MonoBehaviour` that stands in a scene beside `Program` and refers to it.

| Folder | Way in | In scene | What |
|---|---|---|---|
| `StartMenu/` | `StartMenuOpener` | Main | The game's folder, start, and a switch for each of the `Choices`: our additions on the first page, all mends on the second (`FixesPage`). `StartSwitches.cs` has their names and what is said about them |
| `Flying/` | `MapFlight` | MapInspector | A list of maps; walking or flying through one |
| `DebugMenu/` | `DebugMenuOpener` | Main | Party, characters, inventory, MysTech; the key left of 1. `Characters/`, `Changes/`, `Mystech/` |
| `Npcs/` | `NpcViewer` | NpcViewer | Everybody and everything with a model, in an empty room |
| `Inspection/` | `MapInspector` | MapInspector | What is where in a map. `Panels/`, `Items/`, `Drawing/` |
| `Interface/` | | | What the tools' own screens share: lists, rows, layout, style |
| `FrameRateDisplay.cs` | | Main | The frame rate; Shift and the key left of 1 |
| `Release/` | `BuildNumber` | | Gives a build its version, the project's two numbers and then the count of commits. In the Editor only |

## Tests

| Where | What |
|---|---|
| `Assets/Tests/<Part>` | A part's tests: made-up bytes or records in, values or records out |
| `Assets/Tests/Play` | The whole game without Unity. `GameTests.cs` and the other `Game*Tests.cs` enter made-up levels, walk, talk, fight, save and load. `MadeUpParts.Of(...)` makes `Parts` over made-up files |
| `Assets/Tests/MadeUp` | Shared made-up data: `MadeUpFiles`, `EmptyMap`, `MadeUpSolids`, `MapOfBodies`, `PictureShelf`, `Painted` |
| `Assets/Tests/Contracts` | The clock, the dice, the holds, the level's record |
| `Assets/Tests/Rules` | The design, checked: who refers to whom (`AssemblyTests`), no `partial` and no file above 400 lines (`SourceTests`), no static that can change (`StaticFieldTests`) |
| `Assets/Tests/Unity` | What only Unity can show: `App`, `Tools`, the scenes, the project's settings. `Levels/`, `Sounds/` and `Interface/` are assemblies of their own for `Unity/<Part>` |

`check/` has three files. `Projects.cs` writes a .NET project for each `.asmdef` with `noEngineReferences` and builds
them with warnings as errors, C# 9, .NET Standard 2.1. `Runner.cs` runs the tests by reflection, and knows only
`[Test]`, `[TestCase]` (with `ExpectedResult`), `[SetUp]`, `[TearDown]`, `[OneTimeSetUp]`, `[OneTimeTearDown]` and
`Assert.Ignore`. A test with any other NUnit attribute is reported as a failure, so that it is not passed over.

`check/` never sees `App`, `Tools`, `Unity/` or `Tests/Unity`. Only the Editor compiles and tests those.

## Where to look

| To change | Look in |
|---|---|
| The order of things in a frame or a tick | `Play/Game.cs`, `Play/LevelTurn.cs` |
| What a part is given when it is made | The `Play` file in its "Made in" column above |
| What happens on entering or leaving a level | `Game.Enter`, `Game.Load`, `LevelTurn.Enter`, `LevelTurn.Close` |
| Something a save forgets | The record first (`Contracts/Levels`, `Contracts/Stories`), then `Rules/Saves` |
| A command that dialogs call, or a console line | The part that carries it out adds it to `ICommands` in its constructor. `Play/TimeLines.cs` is a small example |
| How a file of the game is read | The part of its kind: `Files` (archives), `Pictures`, `Maps`, `Models`, `Sounds`, `Cutscenes/Reading`, `Dialogs`, `Saves` |
| A text or a table that is in the game's programs | `IGameTexts`, and its list `App/TextPlaces.txt`. No part types one into its code |
| Something drawn wrong, though the record is right | `Unity/Levels` or `Unity/Interface`, and `Assets/Shaders` |
| Something drawn right from a wrong record | The part that writes that field. The contract's comment names it |
| Keys and the mouse | `App/Controls.cs` and `App/KeyPlaces.cs`, then `Play/KeyDesk.cs`, then `Rules/Settings/Keys` |
| A window, a button, a list | `Rules/Painting`; the screen that uses it is in `Dialogs`, `Menus`, `Screens` or `Battles/Screen` |
| How finer letters are made of the game's | `Rules/Painting/Tracing`. `LetterTracer` is the way in, `LetterColors` says which colour lies over which and which pixels belong together, `LetterOutline` which steps are a stair and become a slant: all else stays as the game has it. `LetterSheet` chooses between the game's letters and ours. They are drawn by `MeanOf` in `Shaders/Interface/Cutout.shader` |
| What the player can turn on | `Contracts/Settings/Choices.cs`, `App/ChoicesFile.cs`, `Tools/StartMenu/StartSwitches.cs` |
| A mistake in the game's own dialogs | `Rules/Dialogs/Mends`. `AllMends.cs` says which mend goes with which choice; each knows its files and entries, and changes nothing that is not just as it is known |
| Who counts as seen in a photograph | `Rules/Skills/Photos/PhotographedOnes.cs`: the game's nine points, and with "Quests" on the rows of points that find somebody in a gap |
| A floor or a wall that is missing from some places, as the map's own table of sight leaves it out from there | `Rules/Maps/Sight/OneSidedSight.cs`, for "Missing floors and walls" |
| What is heard, or not, of somebody behind a shut door or out of sight | `Rules/Sounds/ShutOff.cs`, which asks `Rules/Maps/Sight/MapAreas.cs`. Who is heard only in sight says `SightNeedOf` in `Rules/Sounds/SoundWords.cs` |
| Which sound of somebody takes the place of another, which is lost or kept while nobody can hear it, and what is too far to be played | `Begin` in `Rules/Sounds/ActiveSounds.cs` and `Ask` in `ActiveSound.cs`; for what something hums on its way `Rules/Sounds/Hums.cs`; for what waits on a channel in a scene `Rules/Scenes/SoundTurns.cs`. All of it is as the game has it, its faults too; only a hum that is still to come when its way is over is dropped with "Missing sounds" on |
| A name or a command that the game's data misspells | `Rules/Sounds/SoundNameMend.cs`, `Rules/Cutscenes/Commands/CommandMend.cs`; for the name of a map `NameOf` in `Play/Entering.cs` |
| What a window that is wider than 4 by 3 shows | `Cutout.Sides` and `Eye.IsInSpace` say what goes to its sides, for "Improved graphics"; `Unity/Interface/GameScreen.cs` and `Unity/Levels/LevelCamera.cs` do it. Which scenes are in space says `Rules/Scenes/SpaceScenes.cs`. Which pictures of dialogs are seen beyond the rim says `Rules/Dialogs/PlayedPictures.cs`. What is beside the photo camera is painted by `Rules/Skills/Photos/CameraSides.cs` |
| Who may refer to whom | The `.asmdef`, and the lists in `Tests/Rules/AssemblyTests.cs` |

To find who keeps an interface and who asks it, read the first comment of its file in `Contracts`: each one says
"Kept by ...; asked by ...".

## How a part comes to be

The program is written in pieces, and the pieces are not written in this repository.

1. Whoever prepares the parts makes a folder for a piece, outside of what is published: a spec, the contracts it may
   see, the basics, fixed tests with made-up data, and a file for questions. That folder is all its writer sees. The
   writer may use nothing remembered or found elsewhere about this game, about the engine it was made from, or about
   other rebuilds: the code comes from the spec alone.
2. The writer writes the code until the tests pass, and asks in the file for questions where the spec leaves something
   open.
3. The piece is put in: contract to `Assets/Contracts/<Part>`, code to `Assets/Rules/<Part>`, tests to
   `Assets/Tests/<Part>`, and the lines in `Play` that make it and give it its place. The README's "Where things go"
   has the steps.
4. It is then played and compared; what differs goes back as a new, small piece.

A large part came in several pieces, and what was mended later in pieces of their own. The commit log reads as the
list of what was put in, one sentence for each: `git log --oneline`.

The specs, the questions and their answers are not published, and nothing in `Assets/` or `docs/` repeats them. What
is left of them here is the code, its comments, and the tests, some of which name the section of the spec that they
hold the code to. So a fact about the game that the code does not give is not in the repository: ask whoever has the
specs, and do not fill it in from memory.
