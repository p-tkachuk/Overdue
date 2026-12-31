using System;
using System.IO;
using Overdue.Files;
using Overdue.Holding;
using Overdue.Play;
using Overdue.Settings;
using Overdue.Unity.Interface;
using Overdue.Unity.Levels;
using Overdue.Unity.Sounds;
using UnityEngine;

namespace Overdue.App
{
    /// <summary>
    /// The program: it puts everything together, gives the game each frame, and keeps the choices and the game's folder
    /// between runs. It is the first thing in the scene Main.
    /// </summary>
    public sealed class Program : MonoBehaviour
    {
        private const string CHOICES_FILE = "choices.txt";
        private const string FOLDER_FILE = "game-folder.txt";

        // For packed sounds, which Unity reads from the disk only. It is in the folder for what may be deleted.
        private const string SOUNDS_FOLDER = "sounds";

        // The model that the game's data has for the pointer that floats in the level.
        private const string POINTER = "models/cursor/cursor.md2";

        [SerializeField] private TextAsset textPlaces;
        [SerializeField] private Camera levelCamera;
        [SerializeField] private LevelShaders levelShaders;
        [SerializeField] private InterfaceShaders interfaceShaders;

        private ChoicesFile choicesFile;
        private PictureQuality quality;
        private LevelView levelView;
        private InterfaceView interfaceView;
        private SoundOutput soundOutput;
        private TemporaryFolder unpackedSounds;
        private FilesAhead files;
        private CompiledAhead compiled;
        private Controls controls;
        private WindowFill windowFill;

        /// <summary>The game; null before <see cref="Open"/>.</summary>
        public Game Game { get; private set; }

        /// <summary>The parts that read the copy in the folder; null before <see cref="Open"/>.</summary>
        public Parts Parts { get; private set; }

        public GameFolder Folder { get; private set; }

        /// <summary>What the player chose. After a change, <see cref="KeepChoices"/> has to be called.</summary>
        public Choices Choices { get; private set; }

        /// <summary>Carries out the choices as they are now, and keeps them for later runs.</summary>
        public void KeepChoices()
        {
            CarryOutChoices();
            choicesFile.Write(Choices);
        }

        /// <summary>
        /// Makes the game from the copy in the folder. What was played before is dropped. There has to be a copy. Nothing
        /// is played yet: a tool can choose what.
        /// </summary>
        public void Open()
        {
            Close();
            Parts = new Parts(
                new GameFiles(Folder.Data), Folder.Texts, Folder.Data, Debug.Log, Choices,
                Application.persistentDataPath);
            var models = new ModelSource(
                Parts.ModelFiles, Parts.Models, Parts.ModelLights, condition => Game.IsMet(condition), POINTER);
            levelView = new LevelView(
                levelCamera, Parts.Pictures, Parts.PictureFiles.Missing, levelShaders, Parts.Dice, models);
            interfaceView = new InterfaceView(levelCamera, interfaceShaders);
            soundOutput = new SoundOutput(unpackedSounds.Place, Debug.LogWarning);
            CarryOutChoices();
            Game = new Game(Parts, levelView, interfaceView, soundOutput);
            controls = new Controls();

            // Only now every part has added its commands, which the game's own lines call.
            Parts.Settings.Load(LastUser.Find(Parts.Settings, Folder.Data));
            windowFill = new WindowFill(Parts.Settings, WindowFill.Fill);
            Game game = Game;
            files = new FilesAhead(Folder.Data, () => game.IsLoading);

            // The menu lists the saved games, and each of them has to be read for that.
            Parts.ReadUsual(() => game.SavedGames.All());
        }

        /// <summary>Makes the game and begins as it does for the player: with its logos and then its menu.</summary>
        public void Play()
        {
            Open();
            Game.Start();
        }

        private void Awake()
        {
            // The log is what a player sends along with a report.
            Debug.Log($"Overdue {Application.version}");
            compiled = new CompiledAhead(CompiledAhead.OfTheProgram());
            string ours = Application.persistentDataPath;
            Folder = new GameFolder(
                Path.Combine(ours, FOLDER_FILE), textPlaces.text, Environment.GetCommandLineArgs());
            choicesFile = new ChoicesFile(Path.Combine(ours, CHOICES_FILE));
            Choices = choicesFile.Read();
            unpackedSounds = new TemporaryFolder(Path.Combine(Application.temporaryCachePath, SOUNDS_FOLDER));
            unpackedSounds.Empty();
            quality = new PictureQuality();
            CarryOutChoices();
        }

        private void Update()
        {
            if (Game == null)
            {
                return;
            }

            Game.Frame(controls.Read(Time.unscaledDeltaTime));
            windowFill.Follow();
            if (Game.IsOver)
            {
                Quit();
                return;
            }

            if (Game.TakePointerMove() is System.Numerics.Vector2 place)
            {
                controls.MovePointer(place);
            }

            if (Game.Holds.Of(Things.Pointer) == Holder.Tool)
            {
                controls.LeavePointer();
            }
            else
            {
                // Without the focus nothing answers the mouse. A pointer shows that, and a click ends it.
                controls.PutPointerAway(Game.IsPointerAway && Application.isFocused, isSeen: !Application.isFocused);
            }
        }

        // Not only as the program ends: when scripts change while it is played in the Editor, Unity asks this too, and
        // then forgets all that is here. What outlives that, like the ear and the quality, can only be let go before.
        private void OnDisable()
        {
            Close();
            compiled?.Dispose();
            compiled = null;
            quality?.Restore();
            quality = null;
        }

        private void Quit()
        {
            Close();
            controls.PutPointerAway(false, isSeen: true);
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        private void CarryOutChoices()
        {
            quality.Apply(Choices);
            if (interfaceView != null)
            {
                interfaceView.IsFine = Choices.HasSmoothPictures;
                interfaceView.GoesToSides = Choices.HasSmoothPictures;
            }

            if (levelView != null)
            {
                levelView.FitsSpace = Choices.HasSmoothPictures;
            }
        }

        private void Close()
        {
            files?.Dispose();
            files = null;
            Game?.Leave();
            Game?.Flow.AwaitFiles();
            Game = null;
            controls?.Dispose();
            soundOutput?.Dispose();
            soundOutput = null;
            interfaceView?.Dispose();
            interfaceView = null;
            levelView?.Dispose();
            levelView = null;
            Parts?.Dispose();
            Parts = null;
        }
    }
}
