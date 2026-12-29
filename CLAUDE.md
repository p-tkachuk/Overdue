# Overdue, for an agent

The README is taken in here whole: what the program is, how to open and check it, where things go, and the steps to
put in a part. What follows is only what it does not say.

@README.md

## Then read

- [docs/architecture.md](docs/architecture.md): the ten rules, the shared contracts, the lifetimes, the order of parts.
- [docs/code-map.md](docs/code-map.md): every part's way in, where `Play` makes it, the frame as it runs, a glossary of
  the code's words, and a table of where to look for a kind of change.

Do not audit the repository to find your way. The code map names the file; the first comment of every type says what it
is, and every contract's first comment says who keeps it and who asks.

## What the check does not do

- `check` does **not** build `Assets/App`, `Assets/Tools`, `Assets/Unity` or `Assets/Tests/Unity`. Only Unity does,
  with the README's command and the Editor closed. If you changed one of those folders and could not run it, say so.
- A run with a name still builds everything first: 17 to 47 seconds when measured, before the first test.
- Its runner knows only `[Test]`, `[TestCase]`, `[SetUp]`, `[TearDown]`, `[OneTimeSetUp]`, `[OneTimeTearDown]`. A test
  with another NUnit attribute is reported as failed.
- Beside what the README names, `Assets/Tests/Rules` also fails an assembly that is not called by its folder, and
  anything up to `Play` that uses Unity. Contracts may be longer than 400 lines.

## Rules that nothing checks

- **Nothing of the game goes into the repository:** no file, no text, no table of it. Tests bring made-up data
  (`Assets/Tests/MadeUp`), and need no installed copy. `.gitignore` refuses the game's file endings; do not get around
  it.
- **How the game behaves comes from the user's specs, not from you.** Each part was written outside this repository,
  from a spec and the contracts it may see, by a writer who was told to use nothing they remember or can find about
  this game, about Quake 2, from which it was made and whose licence this program does not have, or about other
  rebuilds. The specs are not published; the code map tells how a part comes to be. When a change needs a fact about
  the game that the code does not give, and no spec that the user has given you, ask the user. Do not fill it in from
  memory.
- One record for each fact (`Level`, `Entity`, `Story`). What a save needs is in a record, never only in a part.
- Parts reach each other through contracts, and `Play` puts them together with `new`. A contract that is too small is
  changed on purpose, with all that builds on it built and tested again. Do not work around it from inside a part.
- What we add to the game is off until the player turns it on (`Choices`).

## How the code is written

- Plain words, and names for what a thing means to the one who calls it. Read a file or two of the part before you
  write in it, and keep to its words; the glossary in the code map has the ones with an exact meaning.
- Every type has a `<summary>` that says what it is. Comments describe behaviour that is not plain from the code.
- `sealed` classes, constants in `UPPER_CASE`, fields without a prefix, no number without a name but 0, 1 and 2.
- Tests are named as sentences (`ALongFrameIsOneTickAndNotMore`) and use `Assert.That`.
- Map space everywhere: Z up, one unit an inch, `System.Numerics`, angles in degrees. Only `Assets/Unity` turns it
  into Unity's.
- Unity's Mono is not .NET: hand a `Vector4` on with `in`. The architecture has the two known traps.
- Commit messages say what the program does now, with the part in front: `Battles: each track ends in its own time`.

## Traps

- **Search in `Assets/` only.** Beside it lie folders that git does not have: `Library/` with thousands of files of
  Unity's packages, and, in the copy of whoever prepares the parts, working folders with old copies of the code. From
  the top, use `git ls-files` or `git grep`. The program's code is under `Assets/` and nowhere else.
- Every file and folder under `Assets/` has a `.meta` beside it, in git. Unity writes it for a new file when it next
  opens the project; commit the two together, and move or delete them together.
- The `*.csproj` and `Overdue.slnx` at the top are Unity's and ignored. The projects that `check` builds are written to
  `check/bin/projects`.
- The frame in `docs/architecture.md` is a sketch of the design. The one that runs is `Game.Frame` in
  `Assets/Play/Game.cs` with `LevelTurn.cs`.
