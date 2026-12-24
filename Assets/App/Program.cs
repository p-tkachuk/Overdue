using System;
using System.IO;
using Overdue.Play;
using Overdue.Settings;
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

        private ChoicesFile choicesFile;
        private PictureQuality quality;

        public Game Game { get; private set; }

        public GameFolder Folder { get; private set; }

        /// <summary>What the player chose. After a change, <see cref="KeepChoices"/> has to be called.</summary>
        public Choices Choices { get; private set; }

        /// <summary>Carries out the choices as they are now, and keeps them for later runs.</summary>
        public void KeepChoices()
        {
            quality.Apply(Choices);
            choicesFile.Write(Choices);
        }

        private void Awake()
        {
            string ours = Application.persistentDataPath;
            Folder = new GameFolder(Path.Combine(ours, FOLDER_FILE), Environment.GetCommandLineArgs());
            choicesFile = new ChoicesFile(Path.Combine(ours, CHOICES_FILE));
            Choices = choicesFile.Read();
            quality = new PictureQuality();
            quality.Apply(Choices);
            Game = new Game(null);
        }

        private void Update() => Game.Frame(new FrameInput(Time.unscaledDeltaTime));

        private void OnDestroy() => quality.Restore();
    }
}
