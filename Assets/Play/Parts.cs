using System;
using Overdue.Asking;
using Overdue.Chance;
using Overdue.Collision;
using Overdue.Files;
using Overdue.Levels;
using Overdue.Maps;
using Overdue.Models;
using Overdue.Mystech;
using Overdue.Painting;
using Overdue.Parties;
using Overdue.Pictures;
using Overdue.Settings;
using Overdue.Skills;
using Overdue.Sounds;

namespace Overdue.Play
{
    /// <summary>
    /// The parts of the game, made to read one installed copy. They live as long as it is played from, and keep nothing
    /// that belongs to a story or a level.
    /// </summary>
    public sealed class Parts : IDisposable
    {
        // A map's pictures take up to some 12 MB, so those of many levels stay.
        private const long PICTURES_KEPT = 256L << 20;

        // All model files together have 325 MB, and the largest has 3.4.
        private const long MODELS_KEPT = 256L << 20;

        // Unpacked samples take four times the room of most files, and many levels have the same steps and doors.
        private const long SOUNDS_KEPT = 128L << 20;

        // Each font has 4 MB, and the painter keeps those that it has painted with.
        private const long LETTERS_KEPT = 32L << 20;

        private readonly Kept<Picture> pictures;
        private readonly Kept<Picture> tracedLetters;
        private readonly Kept<IModel> models;
        private readonly Kept<Sound> sounds;

        // Null before the program has asked for it.
        private UsualThings usual;

        /// <param name="saveFolder">
        /// The folder under whose "save" the settings and saves are written: the game's own.
        /// </param>
        /// <param name="log">Takes a line for the log, on any thread.</param>
        /// <param name="choices">The player's; null for those at the start.</param>
        /// <param name="modsFolder">
        /// Where the page of small games keeps its own file; null for the folder of the saves.
        /// </param>
        public Parts(
            IGameFiles files, IGameTexts texts, string saveFolder, Action<string> log, Choices choices = null,
            string modsFolder = null)
        {
            Choices = choices ?? new Choices();
            Log = log;
            SaveFolder = saveFolder;
            ModsFolder = modsFolder ?? saveFolder;
            Files = files;
            Texts = texts;
            PictureFiles = new PictureFiles(files, texts);

            // A picture is looked for under every ending, whichever its name has.
            pictures = new Kept<Picture>(
                PictureFiles.Read, picture => picture.Size, PICTURES_KEPT, log, goesByEnding: false);
            tracedLetters = new Kept<Picture>(
                path => LetterTracer.Trace(pictures.ForReaders.Get(path)), picture => picture.Size, LETTERS_KEPT, log,
                goesByEnding: false);
            Maps = new MapFiles(files, texts, pictures.ForReaders, Choices);
            Weathers = new Weathers();
            ModelFiles = new ModelFiles(files, texts, pictures.ForReaders);
            models = new Kept<IModel>(ModelFiles.Read, model => model.Size, MODELS_KEPT, log);
            sounds = new Kept<Sound>(new SoundFiles(files, Choices).Read, sound => sound.Size, SOUNDS_KEPT, log);
            ModelLights = new ModelLights();
            Kinds = new KindTable(files);
            Spaces = new Spaces();
            Levels = new LevelMaker(Kinds, ModelLights, Weathers, Spaces);
            Conditions = new Conditions();
            Party = new PartySystem(files, texts);
            Drops = new DropTable(Party.Records, Party.Things, Dice);
            Magic = new MystechSystem(texts, Party.Records, Party.Things, Dice);
            Spells = new Spells(texts, Party.Records, Magic.Bugs, Dice);
            ConsoleCommands = new Commands(log);
            DialogCommands = new Commands(log);
            var settings = new SettingsSystem(files, texts, ConsoleCommands, saveFolder, log);
            Settings = settings.Settings;
            Keys = settings.Keys;
            Console = settings.Console;
        }

        /// <summary>What the player has chosen in the start menu.</summary>
        public Choices Choices { get; }

        public IGameFiles Files { get; }

        public IGameTexts Texts { get; }

        /// <summary>For all that goes by chance.</summary>
        public Dice Dice { get; } = new Dice(Environment.TickCount);

        public IPictures PictureFiles { get; }

        /// <summary>The pictures as they are drawn, kept from level to level.</summary>
        public IKept<Picture> Pictures => pictures;

        /// <summary>The pictures of letters, drawn finer than the game has them, by the same paths.</summary>
        public IKept<Picture> TracedLetters => tracedLetters;

        public IMaps Maps { get; }

        public IWeathers Weathers { get; }

        public IModels ModelFiles { get; }

        /// <summary>The models by their files' paths, kept from level to level.</summary>
        public IKept<IModel> Models => models;

        /// <summary>The sounds by the names that the game's data gives them, kept from level to level.</summary>
        public IKept<Sound> Sounds => sounds;

        public IModelLights ModelLights { get; }

        /// <summary>The game's table of who and what can be in a level.</summary>
        public IKinds Kinds { get; }

        /// <summary>Makes the space of a level, in which everybody moves.</summary>
        public ICollision Spaces { get; }

        /// <summary>Makes what is in a level.</summary>
        public ILevels Levels { get; }

        /// <summary>Works out the conditions of the maps and the models.</summary>
        public IConditions Conditions { get; }

        /// <summary>The rules of the party.</summary>
        public PartySystem Party { get; }

        /// <summary>What chests hold and monsters leave behind.</summary>
        public IDrops Drops { get; }

        /// <summary>The rules of the devices and petals.</summary>
        public MystechSystem Magic { get; }

        /// <summary>What the devices do in a battle.</summary>
        public ISpells Spells { get; }

        /// <summary>What lines of the console can call.</summary>
        public ICommands ConsoleCommands { get; }

        /// <summary>What the dialogs can call.</summary>
        public ICommands DialogCommands { get; }

        public ISettings Settings { get; }

        public IKeys Keys { get; }

        public IConsole Console { get; }

        /// <summary>Takes a line for the log, on any thread.</summary>
        internal Action<string> Log { get; }

        /// <summary>Where settings and saves are written.</summary>
        internal string SaveFolder { get; }

        /// <summary>Where the page of small games writes. Its file is not the game's of the same name.</summary>
        internal string ModsFolder { get; }

        /// <summary>Whether all that was asked for ahead has been read.</summary>
        internal bool IsReady => pictures.IsReady && models.IsReady && sounds.IsReady;

        /// <summary>
        /// Has all read that can be seen and heard in any level, such as windows and letters, on a thread of its own, and
        /// keeps it. Nobody waits for it.
        /// </summary>
        /// <param name="last">What else is to be done on that thread, behind the rest; null for nothing.</param>
        public void ReadUsual(Action last = null) =>
            usual ??= new UsualThings(Files, pictures, sounds, last, Choices.HasSmoothPictures ? tracedLetters : null);

        /// <summary>The next picture for <see cref="Showing.Shown.Soon"/>, each once; null for none.</summary>
        internal Picture TakeSoon() => usual?.TakeTraced();

        public void Dispose()
        {
            usual?.Dispose();

            // The threads that read models and those that trace letters ask for pictures.
            models.Dispose();
            tracedLetters.Dispose();
            pictures.Dispose();
            sounds.Dispose();
        }

        /// <summary>Lets go of what is too much, when a level has been left and before the next one is made.</summary>
        internal void EndLevel()
        {
            models.EndLevel();
            pictures.EndLevel();
            tracedLetters.EndLevel();
            sounds.EndLevel();
        }
    }
}
