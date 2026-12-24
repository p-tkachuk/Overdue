using System;
using System.IO;
using Overdue.Files;
using Overdue.Play;
using Overdue.Settings;
using Overdue.Unity.Levels;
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

        [SerializeField] private TextAsset textPlaces;
        [SerializeField] private Camera levelCamera;
        [SerializeField] private LevelShaders levelShaders;

        private ChoicesFile choicesFile;
        private PictureQuality quality;
        private LevelView levelView;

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
            quality.Apply(Choices);
            choicesFile.Write(Choices);
        }

        /// <summary>
        /// Makes the game from the copy in the folder. What was played before is dropped. There has to be a copy.
        /// </summary>
        public void Open()
        {
            Close();
            Parts = new Parts(new GameFiles(Folder.Data), Folder.Texts, Application.persistentDataPath, Debug.Log);
            levelView = new LevelView(
                levelCamera, Parts.Pictures, Parts.PictureFiles.Missing, levelShaders, Parts.Dice);
            Game = new Game(Parts, levelView);
        }

        private void Awake()
        {
            string ours = Application.persistentDataPath;
            Folder = new GameFolder(
                Path.Combine(ours, FOLDER_FILE), textPlaces.text, Environment.GetCommandLineArgs());
            choicesFile = new ChoicesFile(Path.Combine(ours, CHOICES_FILE));
            Choices = choicesFile.Read();
            quality = new PictureQuality();
            quality.Apply(Choices);
        }

        private void Update() => Game?.Frame(new FrameInput(Time.unscaledDeltaTime));

        private void OnDestroy()
        {
            Close();
            quality.Restore();
        }

        private void Close()
        {
            Game?.Leave();
            Game = null;
            levelView?.Dispose();
            levelView = null;
            Parts?.Dispose();
            Parts = null;
        }
    }
}
