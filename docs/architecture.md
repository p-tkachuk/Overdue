# How the program is built

The program plays an old game from its installed files, in Unity. This page says what it is made of, what the parts
promise each other, and in which order they are made. Each part is written by a session that sees its own spec, its
contract and the contracts it builds on. This page is for all of them.

## The rules, and what each one prevents

| # | Rule | Without it | What checks it |
|---|---|---|---|
| 1 | **One record for each thing.** Where something stands, how it looks and what it is doing is written in one place, the level's record of it | Every part keeps a place of its own, and they drift apart | The setters; the save test (rule 7) |
| 2 | **Three lifetimes.** What a part knows belongs to the program, to a story or to a level, and is made and dropped with it | Parts have to notice that the level changed and clear themselves, and forget something | A test enters one level, another, and the first again |
| 3 | **The whole game runs without Unity.** Unity gives it time and input, draws and plays | Rules that only playing can test | The compiler; a test that plays a made-up level |
| 4 | **One method orders the frame, and one clock counts ticks** | Faults of one frame that depend on who was asked first | One method, read from top to bottom |
| 5 | **Parts know contracts, never each other** | Everything leans on everything, and nothing can be written alone | The compiler |
| 6 | **One table says who has the keys, the pointer, the leader, the view and the time** | Two parts move the camera, and each guesses who has it | Nobody else can write the view |
| 7 | **A save is the two records, written out.** A part keeps nothing to itself that a save needs | A save forgets what nobody thought of | Write, read, compare; every installed save, read and written, is the same byte for byte once unpacked |
| 8 | **Reading and decoding happen on other threads,** kept by one mechanism | Frames that stop, and a cache in every part | A log line for every decode on the main thread |
| 9 | **A class has one job,** and is not spread over files | Classes nobody can read whole | A test refuses `partial` and names every file above 400 lines, but contracts and the first part's tests |
| 10 | **No static that can change** | A second play in the Editor starts with the first one's leftovers | A test looks at every static field |

## The assemblies

```
Assets/
  Basics/          Overdue.Basics          small functions everybody needs
  Contracts/       Overdue.Contracts       what the parts promise each other: a folder for each contract
  Rules/<Part>/    Overdue.<Part>          the game, a folder and an assembly for each part
  Play/            Overdue.Play            makes the parts, holds the story and the level, runs the frame
  Unity/<Part>/    Overdue.Unity.<Part>    draws, plays sound, reads input
  Unity/Space/     Overdue.Unity.Space     turns map space into Unity's, for all of Unity/ and Tools
  App/             Overdue.App             the one component in the scene
  Tools/           Overdue.Tools           our own tools
  Tests/           Overdue.Tests           a folder for each part, without Unity
  Tests/Unity/     Overdue.Unity.Tests     what only Unity can show, and few of them
  Scenes/  Shaders/  Settings/
```

Who may refer to whom, and nothing else may:

```
Basics  <-  Contracts  <-  Rules/<Part>   <-  Play  <-  App  <-  Tools
                       <-  Unity/<Part>   <-------------  App
```

- **Everything up to and with `Play` is plain .NET** (C# 9, .NET Standard 2.1, `noEngineReferences`), so that it is
  built and tested without Unity. Its tests still run in Unity before a part is in, as Unity's Mono is not .NET: a
  method that takes two `Vector4` by value and hands one of them on hands on four wrong numbers there. Use `in` for it.
  And `IndexOf` of an array that is taken as an `IList` fails there when a place in it is empty.
- **An assembly for each part,** although a folder would do for the eye: to the compiler a folder is only a name. An
  assembly that refers to `Basics` and `Contracts` alone cannot lean on another part, and it is what a writer builds.
- **`Contracts` holds the shapes, not the game.** Its interfaces are for what one part does and others ask for. Its
  classes are the records and three small mechanisms everybody shares: the clock, the table of who has what, the source
  of random numbers. A part's contract may name the shared ones of this page and those of parts above it in [the table
  of parts](#the-parts); a test holds it to that.
- **An interface has two sides or is not there.** Each contract's first comment says who keeps it and who asks.
- **Names:** a part and its namespace are called by a plural or by what is done (`Overdue.Cutscenes`,
  `Overdue.Holding`), and no class bears the name of a part. Otherwise C# takes the class's name for the namespace,
  everywhere below `Overdue`.
- **`Basics`** has what every reader of the game's files needs: reading bytes with checked bounds, unpacking, numbers
  and words as the game's texts write them, directions and boxes in map space. It also writes files that are never seen
  half written. It knows nothing of the game.

What we leave out on purpose: no container that puts parts together (`Play` does it with `new`, in one place), no bus of
events (who calls whom has to be readable), no scripting objects or prefabs that hold rules.

**Places, angles and numbers:** map space everywhere, Z up, in map units, `System.Numerics`; angles are pitch, yaw and
roll in degrees, and a positive pitch looks down. Only `Unity/` turns them into Unity's. One map unit is one inch.

## Three lifetimes

| Lives | Made | Holds |
|---|---|---|
| **The program** | when it starts | the installed files, what is decoded, settings, the parts themselves |
| **A story** | by a new game or a loaded save | the party, items, quests, the dialogs' variables, what is gone for good |
| **A level** | on entering a map | the map, everything in it, and what each part keeps about it |

A part is one object for the program. What it keeps for a level is another object, which it makes when it is asked to
enter one. Leaving a level drops them all at once, so no part ever clears a field because the map changed:

```csharp
namespace Overdue.Movers
{
    /// <summary>Doors, lifts, trains and triggers. Kept by the part Movers; asked by Play.</summary>
    public interface IMovers
    {
        /// <summary>Takes up a level, one just made or one of a save.</summary>
        IMoversRun Enter(Level level);
    }

    /// <summary>The movers of one level. It is dropped with the level.</summary>
    public interface IMoversRun
    {
        /// <summary>One tick of an entity that movers drive.</summary>
        void Tick(Entity entity);

        /// <summary>Somebody uses a thing, by a key, a trigger or a script.</summary>
        void Use(Entity used, Entity user);

        /// <summary>Somebody's move has met a thing.</summary>
        void Touch(Entity met, Entity mover);
    }
}
```

Most parts have this shape. What a part needs of others it takes in its constructor, as contracts.

## The contracts everybody uses

Sketches: they show the shape, and a part's spec may add members. Names, comments and style are those of the first
contract, `Contracts/Cutscenes/Contract.cs`.

### The installed game's files

```csharp
namespace Overdue.Files
{
    /// <summary>The installed game's files, which are only read through this. May be asked from any thread.</summary>
    public interface IGameFiles
    {
        /// <summary>The folder they are in.</summary>
        string Folder { get; }

        /// <summary>
        /// Reads a file by its path as the game's data writes it, in any case. Nobody writes into what it gives.
        /// </summary>
        /// <returns>Whether there is such a file.</returns>
        bool TryRead(string path, out byte[] file);

        /// <summary>Where a file lies on the disk; false for one that is in an archive or not there.</summary>
        bool TryFind(string path, out string place);

        /// <summary>The paths of a folder's files that end like this, sorted.</summary>
        IReadOnlyList<string> List(string folder, string ending);

        /// <summary>The paths of the folders right in a folder, sorted.</summary>
        IReadOnlyList<string> Folders(string folder);
    }

    /// <summary>
    /// The texts and tables of the installed copy that are in none of its data files, each by a name of ours. Where
    /// they lie is a list in one file, which no part needs to know. A part's tests bring made-up texts, and no part
    /// types a sentence or a table of the game's into its code.
    /// </summary>
    public interface IGameTexts
    {
        /// <summary>The programs of the copy that are not of the version the list is for.</summary>
        IReadOnlyList<string> Differing { get; }

        /// <summary>
        /// A text with these values in its places; a mark with the name in it when the copy does not have it.
        /// </summary>
        string Text(string name, params object[] values);

        /// <summary>Whether the copy has a text, for those that one can do without.</summary>
        bool HasText(string name);

        /// <summary>A table as bytes; empty when the copy does not have it.</summary>
        byte[] Table(string name);
    }

    /// <summary>
    /// Things decoded from files, such as pictures, models and sounds, kept from level to level up to a number of
    /// bytes. The part that reads a kind of file gives the reading; the keeping is the same for all.
    /// </summary>
    public interface IKept<T> where T : class
    {
        /// <summary>
        /// Whether <see cref="Get"/> has nothing to wait for: the thing has been read, or is known not to be there.
        /// </summary>
        bool IsRead(string path);

        /// <summary>The thing; null when there is none or it cannot be read, which is logged once.</summary>
        T Get(string path);

        /// <summary>Has it read on another thread, for later.</summary>
        void Ahead(string path);

        /// <summary>Whether all that was asked for ahead has been read.</summary>
        bool IsReady { get; }
    }
}
```

### The level and what is in it

The heart of the program. It is a class and not an interface, as there is one way to hold a fact.

```csharp
namespace Overdue.Levels
{
    /// <summary>
    /// The level being played: the only place that says how anything in the map stands now. Who moves or changes
    /// something writes it here; traces, saves, sounds and the picture read it here.
    /// </summary>
    public sealed class Level
    {
        public string MapName { get; }

        /// <summary>The map's file as read. It never changes.</summary>
        public IMap Map { get; }

        /// <summary>How many ticks have run since the level was made.</summary>
        public long Ticks { get; set; }

        /// <summary>
        /// All that is in the level, in the order of the numbers. It may be gone through while things are made and
        /// removed: a new one then comes last, and a removed one no more.
        /// </summary>
        public IReadOnlyList<Entity> Entities { get; }

        /// <summary>The one the player walks.</summary>
        public Entity Leader { get; }

        /// <summary>The music that plays; null for none.</summary>
        public string Music { get; set; }

        /// <summary>The entity with a number; null for none.</summary>
        public Entity Find(int number);

        /// <summary>Takes in something made while the level runs, and numbers it.</summary>
        public Entity Add(EntityKind kind, IReadOnlyDictionary<string, string> words);

        public void Remove(Entity entity);
    }

    /// <summary>What can drive an entity. Of several that have taken it, the last one in this list does.</summary>
    public enum Driver
    {
        Nobody,
        Mover,
        Walk,
        Keys,
        Talk,
        Battle,
        Scene,
    }

    /// <summary>A character, a door, a trigger, a light, a thing: anything in the level.</summary>
    public sealed class Entity
    {
        /// <summary>Its number, by which saves and dialogs know it.</summary>
        public int Number { get; }

        /// <summary>What the game's table says of its class.</summary>
        public EntityKind Kind { get; }

        /// <summary>What the map writes about it.</summary>
        public IReadOnlyDictionary<string, string> Words { get; }

        public Vector3 Place { get; private set; }

        public Vector3 Angles { get; private set; }

        /// <summary>
        /// Where it was drawn as the last tick came; until the next one it is drawn on its way from there to PlaceNext.
        /// Both are worked out from the level's ticks: what was not moved lately is drawn where it stands.
        /// </summary>
        public Vector3 PlaceBefore { get; }

        public Vector3 AnglesBefore { get; }

        /// <summary>
        /// Where it is drawn as the next tick comes: where it stands, but for one whom a dialog has moved in this tick.
        /// </summary>
        public Vector3 PlaceNext { get; }

        public Vector3 AnglesNext { get; }

        /// <summary>The corners of its box around its place.</summary>
        public Vector3 Lowest { get; set; }

        public Vector3 Highest { get; set; }

        /// <summary>What it stops.</summary>
        public Stops Stops { get; set; }

        /// <summary>Who drives it now.</summary>
        public Driver Driver { get; }

        /// <summary>Its model, size, colour and whether it is seen, with a count of the changes made to them.</summary>
        public Look Look { get; }

        /// <summary>What it plays and what waits to be played.</summary>
        public Animation Animation { get; }

        /// <summary>The sound it makes all the time; null for none.</summary>
        public string Hum { get; set; }

        /// <summary>For a mover: what it is doing and what comes next. Null for anything else.</summary>
        public Motion Mover { get; set; }

        /// <summary>For a walker: its way, and how far it has come. Null for anything else.</summary>
        public WalkState Walk { get; set; }

        /// <summary>What a save had about it that no part understands, written back as it was. Null for none.</summary>
        public byte[] Unread { get; set; }

        /// <summary>Moves it. It is drawn going there until the next tick.</summary>
        public void MoveTo(Vector3 place, Vector3 angles);

        /// <summary>Moves it in a frame, as dialogs do. It is drawn going there from the next tick on.</summary>
        public void GlideTo(Vector3 place, Vector3 angles);

        /// <summary>Puts it somewhere at once.</summary>
        public void PutAt(Vector3 place, Vector3 angles);

        /// <summary>Moves one that goes by frames. What carries it meanwhile is still drawn on its way.</summary>
        public void StepTo(Vector3 place, Vector3 angles);

        /// <summary>Takes hold of it; who drove it before waits.</summary>
        public void Take(Driver driver);

        /// <summary>Lets go of it; who drove it before goes on.</summary>
        public void LetGo(Driver driver);
    }
}
```

- **Only who drives an entity moves it.** A scene that takes a walking character does not end the walk: the walk goes on
  when the scene lets go.
- **Traces read the record.** No part keeps boxes or places beside it. If a measurement ever asks for an index, it goes
  into `Collision` and is filled from the record.
- **What a part has to know from one tick to the next about an entity goes into the record,** as `Motion` and
  `WalkState` do. In its own objects a part keeps only what it can work out again.

### The story, and saves

```csharp
namespace Overdue.Stories
{
    /// <summary>All that lasts from level to level, from a new game or a loaded save on.</summary>
    public sealed class Story
    {
        /// <summary>How long it has been played, in milliseconds of the game's time.</summary>
        public long Played { get; set; }

        /// <summary>The numbers and texts of the dialogs.</summary>
        public Variables Variables { get; }

        /// <summary>Who is in the party and who has been, their figures, gear and MysTech, money and items.</summary>
        public Party Party { get; }

        public Quests Quests { get; }

        public ShopStock Shops { get; }

        /// <summary>The files and windows of the dialogs that are open.</summary>
        public OpenDialogs Open { get; }

        /// <summary>What does not come back when its map is entered again.</summary>
        public Gone Gone { get; }

        /// <summary>What it has photographed. Its files lie beside a save.</summary>
        public Photographs Photographs { get; }

        /// <summary>The blocks of a save that no part understands, written back as they were.</summary>
        public IList<byte[]> Unread { get; }
    }
}

namespace Overdue.Saves
{
    /// <summary>
    /// The game's save files, whose content is written byte for byte as the game does. Kept by the part Saves; asked by
    /// Play.
    /// </summary>
    public interface ISaves
    {
        /// <exception cref="System.IO.InvalidDataException">The file is no save, or a broken one.</exception>
        ISave Read(byte[] file);

        /// <summary>The save of a story as it stands, whether or not it began with one.</summary>
        byte[] Write(Story story, Level level, string comment, Picture picture);
    }

    /// <summary>A save as read. What it makes is new each time.</summary>
    public interface ISave
    {
        string MapName { get; }

        string Comment { get; }

        Story Story();

        /// <summary>The level as it was saved.</summary>
        Level Level(IMap map);
    }
}
```

Of the play, `Write` gets nothing but the two records. That is the test of rules 1 and 7: what a save lacks is missing
in a record, and is mended there. What a save holds of the program, such as the bound keys, the part takes from the
contracts it was made with.

### The clock

```csharp
namespace Overdue.Timing
{
    /// <summary>The time everything goes by. Play moves it on once a frame; everybody else reads it.</summary>
    public sealed class Clock
    {
        /// <summary>The seconds of one tick.</summary>
        public const float TICK = 0.1f;

        /// <summary>The seconds of the game's time in this frame: 0 while it stands still, at most a tick.</summary>
        public float Seconds { get; }

        /// <summary>The same for a battle, whose time can stand still by itself.</summary>
        public float BattleSeconds { get; }

        /// <summary>The seconds that really passed, for menus and fades.</summary>
        public float RealSeconds { get; }

        /// <summary>The game's time since the program began.</summary>
        public double Now { get; }

        /// <summary>Whether a tick is due in this frame. There is never more than one.</summary>
        public bool IsTick { get; }

        /// <summary>How far the time is from the last tick to the next, 0 to 1.</summary>
        public float Share { get; }

        /// <summary>How fast the game's time runs; 1 as usual.</summary>
        public float Rate { get; set; }

        /// <summary>One frame. Asked by Play alone, and by tests.</summary>
        public void Advance(float realSeconds, bool isStill, bool isBattleStill);
    }
}
```

A frame is never longer than a tick, so a slow computer runs the game slower instead of skipping. What Unity animates by
itself also goes by this clock; nothing but `App` asks Unity for the time.

### Chance

`Overdue.Chance.Dice` is the one source of random numbers. `Play` holds it and hands it to the parts that need it. A
test starts it with a number, and it then gives the same numbers every time.

### Who has what

```csharp
namespace Overdue.Holding
{
    /// <summary>Who can take hold of the player's things. Of several, the last one in this list has it.</summary>
    public enum Holder
    {
        Walking,
        Photographing,
        Talk,
        Battle,
        Scene,
        Menu,
        Tool,
    }

    [Flags]
    public enum Things
    {
        None = 0,
        Keys = 1,
        Pointer = 2,
        Leader = 4,
        View = 8,
        Time = 16,
    }

    /// <summary>The one table of who has the keys, the pointer, the leader and the view, and stops the time.</summary>
    public sealed class Holds
    {
        public void Take(Holder holder, Things things);

        public void LetGo(Holder holder, Things things);

        /// <summary>Who has one of the things now; <see cref="Holder.Walking"/> when nobody has taken it.</summary>
        public Holder Of(Things thing);
    }
}
```

A conversation takes the pointer and the leader; a menu takes the keys, the pointer and the time. Whoever has the keys
gets them all, and the bound keys do nothing. That is only a menu or a tool: a talk, a scene and a battle leave them
bound, as what they show binds keys of its own, and a line that would walk the leader or open something asks the table
whether it may. Whether the game can be saved, whether a key walks the leader and whose view is shown are all read from
this table. A part that has the view writes where it looks from into its own slot; `Play` shows the slot of the holder.

### What the rules ask of Unity

There are two kinds, and they go two ways.

- **What lasts is state.** Unity's side reads the level's record and `Shown` after every frame and draws them. The rules
  do not tell it that something moved, changed colour or was removed.
- **What happens once is asked for,** through `IMachine`.

```csharp
namespace Overdue.Showing
{
    /// <summary>What a frame shows besides the level itself. The rules fill it anew in every frame.</summary>
    public sealed class Shown
    {
        /// <summary>Where the picture is taken from, and its angle of view.</summary>
        public Eye Eye { get; set; }

        /// <summary>Particles and beams, in map space.</summary>
        public IReadOnlyList<Patch> Patches { get; set; }

        /// <summary>Windows, menus and the pointer: parts of pictures on a screen of 640 by 480.</summary>
        public IReadOnlyList<Cutout> Cutouts { get; set; }

        /// <summary>A colour over the view, with how strong it is.</summary>
        public Vector4 Veil { get; set; }
    }

    /// <summary>What only the computer can do. Kept by the Unity side, and in tests by a list that notes it.</summary>
    public interface IMachine
    {
        /// <summary>Plays a sound once.</summary>
        void Play(SoundCue cue);

        /// <summary>Ends what somebody or something is heard with.</summary>
        void Hush(Entity source);

        /// <summary>Takes a picture of the level, and hands it over in a later frame.</summary>
        void Photograph(Eye eye, int width, int height, Action<Picture> taken);

        void MovePointer(Vector2 place);

        void Quit();
    }

    /// <summary>
    /// The level as it is seen. Kept by Unity/Levels, and in tests by one that is always ready; asked by Play.
    /// </summary>
    public interface ILevelView
    {
        /// <summary>Makes what drawing the level takes, for about so long. Asked again until it is done.</summary>
        /// <returns>Whether all of it is there.</returns>
        bool Prepare(Level level, float milliseconds);

        /// <summary>Shows a frame.</summary>
        /// <param name="share">How far the time is from the last tick to the next.</param>
        void Show(Shown shown, float share);

        /// <summary>Lets go of the level.</summary>
        void Drop();
    }
}
```

**The rules never wait for an answer from Unity.** How long a sound lasts comes from its file, which spot of a model is
where comes from the model, what can be seen comes from the map: all of it is worked out in the rules. So a test and the
game do the same. The one answer there is, a photograph, comes when it comes.

### What a part asks of parts above it

A trigger can start a dialog, and a dialog can open a door. Only one of them may know the other. The lower part says
what it wants, and `Play` hands it on:

```csharp
namespace Overdue.Asking
{
    /// <summary>What a part asks of parts it does not know. Kept by Play, and in tests by a list.</summary>
    public interface IRequests
    {
        /// <summary>Runs a line on the console.</summary>
        void RunLine(string line);

        /// <summary>Runs an entry of the dialogs.</summary>
        void RunEntry(string entry);

        /// <summary>Goes to another map, or to another start in it.</summary>
        void Go(string mapName, string start);

        void Fight(string battle);

        /// <summary>The player has chosen somebody or something: runs that entry of the dialogs with it.</summary>
        void Talk(Entity with, string entry);

        /// <summary>The player has chosen something to pick up, or a chest to open.</summary>
        void PickUp(Entity thing);
    }

    /// <summary>
    /// The commands that the game's data calls by name. Kept by Play, which makes one table for the dialogs and one
    /// for the console; each part adds those it carries out. A name that nobody added is counted and logged once.
    /// </summary>
    public interface ICommands
    {
        void Add(string name, Action<ICall> command);

        /// <summary>Whether somebody has added the name, for who has another use for it if not.</summary>
        bool Has(string name);

        /// <returns>Whether somebody carries it out.</returns>
        bool Run(ICall call);
    }

    /// <summary>One command as the data gives it.</summary>
    public interface ICall
    {
        string Name { get; }

        int Count { get; }

        string Text(int index);

        double Number(int index);

        /// <summary>Answers into the variable that an argument names.</summary>
        void Answer(int index, double value);
    }
}
```

### Settings

```csharp
namespace Overdue.Settings
{
    /// <summary>The player's settings as the game keeps them. Kept by the part Settings; changed by menus.</summary>
    public interface ISettings
    {
        /// <summary>A setting by its name in the game's file.</summary>
        string Text(string name);

        float Number(string name);

        void Set(string name, string value);

        /// <summary>Goes up with every change, for who keeps something worked out from them.</summary>
        int Changes { get; }

        /// <summary>Takes the settings of a user of the game.</summary>
        void Load(string user);

        void Save();
    }

    /// <summary>
    /// What the player chooses in the start menu. What we add to the game or mend in it is off until it is turned on.
    /// </summary>
    public sealed class Choices
    {
        public bool CanSkipScenes { get; set; }

        public bool HasSmoothPictures { get; set; }

        /// <summary>V-sync, which is none of our additions and is on from the start.</summary>
        public bool WaitsForScreen { get; set; } = true;
    }
}
```

Both are handed to a part in its constructor and read when they are needed, never copied. `App` keeps the choices in a
file of ours, outside the game's folder.

## One frame

`App` has the only component whose `Update` runs the game. A tool may have one for its own screen: it stands in the
scene beside `App` and refers to it, as `App` does not know the tools.

`App` gathers the input and calls `Play`, which does this, in this order:

```csharp
public void Frame(FrameInput input)
{
    clock.Advance(input.Seconds, holds.Of(Things.Time) != Holder.Walking, battle.IsStill);
    if (loading != null)
    {
        ShowLoading();             // the picture of the wait; nothing else runs until the level is there
        return;
    }

    keys.Give(input);              // to a menu or a tool that has them; else a bound key becomes a line of the console
    console.Run();                 // the lines that are due

    if (clock.IsTick)
    {
        Tick();
    }

    dialog.Frame();                // clicks in windows, answers, entries
    talks.Frame();                 // where a talk is seen from; the leader goes on from there as it ends
    leader.Frame(input);           // the player's own move, unless somebody has the leader
    scenes.Frame();                // where a scene looks from
    battle.Frame();
    ChooseView();                  // from the slot of the one who has it, shaken if something shakes it
    animation.Frame();             // which frame everybody shows
    effects.Frame();               // particles and beams, for the view chosen
    Draw();                        // the cutouts of windows, menus and tools
    view.Show(shown, clock.Share); // Unity's side
}

private void Tick()
{
    level.Ticks++;
    foreach (Entity entity in level.Entities)
    {
        DriverOf(entity).Tick(entity);   // movers, walks, the talk or the battle, by entity.Driver
    }

    scenes.Tick();                 // where scripts put those they drive, and their commands
}
```

- **Everything in the level moves in one loop,** in the order of the numbers, so a lift, its rider and a walker in their
  way see each other in the same tick.
- **A change made in a tick is seen by who comes after it in the same tick.** Nothing is put off to the next one.
- **Everything that moves by ticks is drawn between the last two,** by the clock's share: things, and the view of a
  scene.
- **What a dialog moves stands there at once, and is drawn a tick later** (`GlideTo`). A dialog can move something in
  every frame, and what is drawn may change its goal only on a tick, or it would creep and lunge. So who draws, sounds or
  looks at something goes from `PlaceBefore` to `PlaceNext`, and only who asks where it stands reads `Place`.
- **The leader walks by frames,** so that the keys are answered at once. He steps to where he is (`StepTo`) and is drawn
  there. What carries him, such as a lift, moves by ticks, and he is drawn going with it.
- The order above is where we start. The spec of `Play` fixes it, with tests for the cases a player can see.

## Entering a level

1. The map is read on another thread. If it cannot be read, the load ends here and the old level goes on.
2. `Play` closes the old level: every part's object for it is dropped, Unity's side lets go, the holds are cleared.
3. On another thread, the level's record is made, from the story or from a save, and `IKept` is asked ahead for the
   pictures, models and sounds that the record names. Nothing else runs meanwhile, so the story can be read safely.
4. Every frame until all is read: the loading screen is drawn, and `ILevelView.Prepare` makes Unity's objects for a few
   milliseconds.
5. The parts enter the level, in the order of the table below, and the level's own dialog entry runs last.

Any other file that is broken or missing is logged once and left out: the thing is not drawn, and the level still loads.

**Threads:** the rules run on one thread. Others only read and decode, in `Files` (`IKept`) and in steps 1 and 3, and
`Play` has one that reads the windows, fonts and menus once, and traces finer letters for who has chosen them. No other
part starts a thread or takes a lock. `App` has two beside the game: one has Windows read the game's files into memory,
the other has Mono compile our methods.

**No frame waits:** what a frame needs has been read and compiled before. A thing that had to be waited for leaves a line
in the log, which says who has to ask for it earlier. Music, which is largest, begins when it has been read instead.

## The cutscene contract

`Contract.cs` of the cutscene scripts is finished and does not change.

- **It goes to** `Contracts/Cutscenes/Contract.cs` with its namespace `Overdue.Cutscenes`, the code to
  `Rules/Cutscenes`, its tests to `Tests/Cutscenes`. The code's project then refers to `Contracts` instead of taking in
  the file.
- **Who asks:** the part `Scenes`, alone. It finds a script's file, links actors to entities and carries the commands
  out.

| The contract | How it plugs in |
|---|---|
| `Read`, `Between` | A script is read by `IKept`. The two bodies are filled from two entities: place, box and yaw have the same meaning in the record |
| `IPlayback.Step` | Once a tick, by `CutsceneLimits.TICK`. That is `Clock.TICK`; a test holds the two together |
| `PlaceOf`, `AnglesOf`, `ScaleOf` | `Scenes` takes an entity as `Driver.Scene`, and writes them with `MoveTo` and `ScaleTo` |
| `Camera`, `FieldOfView` | Written once a tick into the slot of `Holder.Scene`, which has the view meanwhile |
| `IGlide` | Stepped once a frame, and written into the same slot |
| `IQuake` | Stepped once a frame, after the quake too until the water is calm. `Turn` and `Shift` are added when the view is chosen, never to the camera's own place |
| `TakeCommands`, `TryGetAnimation` | Animations into the entity's record, sounds to `IMachine`, the rest to `IRequests` or the part's own |
| `IBeam.Squares` | Into `Shown.Patches`, for the view chosen |
| `Func<float>`, `Func<int, int>` | From the one source of random numbers, which tests start with a number |

The dialogs' beams go through the same contract. `Scenes` adds that command to the dialogs' table.

## The parts

A large part is handed over in pieces, each with a spec and tests of its own.

| Step | Part | What it does | Builds on | When it is done, you can |
|---|---|---|---|---|
| 0 | Basics, Contracts, Play, App | The frame, the lifetimes, input | | start an empty program |
| 0 | Cutscenes | Scripts of scenes, tick by tick | | (in, with its tests) |
| 1 | Files | Finds the installed game and reads its files, texts and tables; keeps what is decoded | Basics | see that your copy is found and is the right one |
| 2 | Pictures | The game's picture files, and pictures that move | Files | |
| 2 | Maps | A map's faces, light, fog, sky, and what is seen from where | Files, Pictures | |
| 2 | Unity/Levels: the map | Draws the map | Maps, Pictures | choose any map and fly through it |
| 3 | Settings | The game's settings, bound keys, the console and its lines | Files | |
| 3 | Collision | What a line or a moving box meets, in the map and among entities | Maps | |
| 3 | Levels | The table of classes; what is in a level as it is entered, where and with which number | Files, Maps, Settings, Collision | |
| 3 | Saves 1: the level | The level's half of a save file, both ways | Files, Levels | stand where one of your saves stands, doors as you left them |
| 3 | Movers | Doors, lifts, trains, buttons, triggers, exits | Levels, Collision | |
| 3 | Leader | The player's walk, the walking view, choosing what is ahead | Settings, Levels, Collision | walk through the maps, ride lifts, go from map to map |
| 4 | Models | Model files, their shapes, faces and light | Files, Pictures, Maps, Collision | |
| 4 | Animations | Which frame everybody shows | Models, Levels | |
| 4 | Unity/Levels: models | Draws what stands in the map | Models, Levels | see everybody, and walk behind the leader |
| 5 | Sounds, Unity/Sounds | Which sound, from where and how loud; steps, speakers, music, lips | Files, Levels, Collision, Settings, Animations | hear the maps, doors and steps |
| 6 | Walks | Characters on their paths, finding a way, giving way | Levels, Collision, Movers, Animations | meet people who walk about |
| 7 | Particles | Smoke, sparks, rain | Pictures, Models, Levels | |
| 7 | Scenes | Plays scripts in the level: actors, camera, commands, beams | Cutscenes, Models, Animations, Sounds, Particles, Walks | watch a map's scenes |
| 8 | Parties | Members and their figures, items, money, quests, shops | Files, Settings | |
| 8 | Painting | Texts, buttons, boxes, lists and a field to type in, and how the player works them. Gives cutouts | Pictures | |
| 8 | Unity/Interface | Draws the cutouts of windows and menus, and the pointer | Pictures | |
| 8 | Dialogs | Dialog files, variables, windows and their text | Files, Settings, Parties | |
| 8 | Orders | The dialogs' commands on characters; the party behind its leader; several parties | Dialogs, Walks, Animations, Particles, Parties | |
| 8 | Talks | Who faces whom, the view of a talk, starting one | Dialogs, Orders, Leader, Scenes | talk to people, shop, and get on in the story |
| 9 | Saves 2: the story | The story's half of a save file | Saves 1, Parties, Dialogs | |
| 9 | Flow | The start of the program, a new game, loading screens, pause, skipping | Saves 2, Dialogs, Scenes | begin a new game, save, and load it, here and in the original |
| 10 | Skills | Pickups, world skills, minigames, photographs | Dialogs, Orders, Parties, Leader | use a character's skill, play the minigames, take pictures |
| 11 | MysTech | Devices, bugs and what they do | Files, Parties | |
| 11 | Battles 1: the rules | Turns, the AI's choice, damage, effects. In two or three pieces | MysTech, Parties, Dialogs | |
| 11 | Battles 2: in the map | The field, how fighters move, the battle's view | Battles 1, Walks, Animations, Scenes, Particles | |
| 11 | Battles 3: the screen | Gauges, lists, targets, results | Battles 1 and 2, Unity/Interface | fight, and play the story through |
| 12 | Menus | The main menu, options, users, credits | Settings, Saves 2, Sounds | start the game as it starts |
| 12 | Screens | Goals, equipment, inventory, MysTech's bench, collectables | Menus, Parties, MysTech | everything |

[Our own tools](#our-own-tools) come on top of these.

## The order, and why it holds

The user decided it: basics first, battle and menus last. Each step was checked against the "builds on" of its parts.
Where one step meets something that comes later, this is how it gets by:

| Step | What is not there yet | Until then |
|---|---|---|
| 3 | Dialogs that triggers and the player start | `IRequests` logs the entry. Lines of the console run |
| 3 | The leader's model | The view follows a box |
| 3 to 9 | The main menu | [The start menu](#our-own-tools) had a list of maps, which is now the map inspector's alone. Since step 12 has begun the main menu is there, but for the pages that are not written |
| 5 | Dialogs that choose the music | A list of ours plays a map's music |
| 7 | Dialogs that start scenes | A list of ours plays the scripts of the map |
| 8 to 10 | Battles | `IRequests` logs that one was asked for, and it does not start ([decision 4](#decided-by-the-user)) |
| 9 | MysTech's and the battle's own rules | Their share of the story is a record already. `Saves` reads and writes it; the rules come in step 11 |

Three places where the order is chosen on purpose:

- **The level's half of the saves comes in step 3, long before one can play.** A save shows what a level's record has to
  hold. If something is missing there, it is cheap to add while three parts build on it and dear when twenty do.
- **Sound comes before scenes,** as scenes speak, and their timing goes by the voices.
- **`Parties` comes before `Dialogs`,** as the dialogs' conditions ask who is in it. What a character's figures are
  belongs to `Parties`; what a battle does with them belongs to `Battles`.

## Our own tools

They are copied, not written anew. A tool sits on top of everything: it may read every record and call every contract,
and no part knows that it is there. What is copied is what a tool shows; where it got its facts from is tied to the new
records. So a tool, or a page of one, goes in when the parts it shows are written, and not before.

| Tool | Comes in step | In the player's build |
|---|---|---|
| Start menu: the game's folder, choices, start | 1 | Yes |
| Flying about, list of maps | 2 | No |
| Frame rate | 2 | Yes |
| List of saves | 3 | Until step 12 |
| NPC viewer | 4 | No, a scene of its own |
| Map inspector | 4 | No, a scene of its own |
| Lists of a map's music and scenes | 5, 7 | No |
| Debug menu: characters, party, inventory | 8 | Yes |
| Debug menu: MysTech | 11 | Yes |

## How a part is tested and put in

- **Without Unity:** `dotnet run --project check` builds every assembly without engine references, each with only the
  references that its `.asmdef` names, and runs `Overdue.Tests`. It needs nothing but the .NET SDK. So a writer finds a
  forbidden reference and a failing test without the Editor.
- **Its own tests** come with the spec: made-up files and levels, bytes or a record in, values or a record out.
- **`Play` has a test of the whole game:** a made-up map of a few rooms with a door, a lift, a walker and a dialog. The
  test enters it, walks, saves, loads and leaves, without Unity. Every part that is put in adds a case.
- **In Unity** few tests are needed, in `Overdue.Unity.Tests`: the made-up level is prepared, shown and dropped, and
  nothing is left behind.
- **Putting in** is a step of its own: contract to `Contracts/<Part>`, code to `Rules/<Part>`, tests to `Tests/<Part>`,
  and the lines in `Play` that make the part and give it its place in the frame. The writer of a part does not touch
  `Play`.
- **A contract that turns out too small** is changed by whoever wrote it, never by a part that needs more. All parts
  that build on it are then built and tested again.

## Decided by the user

All on 2026-12-24.

1. **Our own traces move the player,** not Unity's physics. Characters and doors need them in any case, and only with
   them does the whole game run in a test. How the walk feels is specified closely and played early, in step 3.
2. **The list of where the game's texts and tables lie goes into the public project.** It holds names and positions, and
   no text or table itself. It is one file, put in by whoever prepares the parts and never by a writer.
3. **The names of the game's program files may stand where the player or the check of the version needs them,** and
   nowhere else.
4. **There is no battle until battles are written.** One that is asked for does not start and does not count as won: the
   request is logged, and the story waits there until step 11. What comes later in the story is tried from saves.
5. **Our additions and mends** (skipping scenes, stuck doors and the like) **are made with the parts,** each off until
   the player turns it on. The spec of a part says what is the game's and what is ours.
6. **The NPC viewer and the map inspector stay out of the player's build.** The start menu and the debug menu are in it.
