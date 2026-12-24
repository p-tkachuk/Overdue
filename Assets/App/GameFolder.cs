using System;
using System.Collections.Generic;
using System.IO;
using Overdue.Files;
using UnityEngine;

namespace Overdue.App
{
    /// <summary>Where the player's copy of the game is: found, or chosen by the player and kept between runs.</summary>
    public sealed class GameFolder
    {
        private readonly string file;
        private readonly string textPlaces;

        /// <param name="file">The file of ours that keeps the player's choice.</param>
        /// <param name="textPlaces">The list of where the texts and tables of a copy lie.</param>
        /// <param name="commandLine">The program's own, which may name the folder.</param>
        public GameFolder(string file, string textPlaces, string[] commandLine)
        {
            this.file = file;
            this.textPlaces = textPlaces;
            Data = GameInstall.Find(commandLine, Remembered());
            FindTexts();
        }

        /// <summary>The folder with the game's data; null when there is none.</summary>
        public string Data { get; private set; }

        /// <summary>The texts and tables of the copy in it; null when there is none.</summary>
        public IGameTexts Texts { get; private set; }

        /// <summary>Takes the game in this folder from now on, and in later runs.</summary>
        /// <returns>Whether it holds the game.</returns>
        public bool Use(string folder)
        {
            string found = GameInstall.ToDataFolder(folder);
            if (found == null)
            {
                return false;
            }

            Data = found;
            FindTexts();
            try
            {
                File.WriteAllText(file, found);
            }
            catch (Exception error) when (error is IOException || error is UnauthorizedAccessException)
            {
                Debug.LogWarning($"The game's folder could not be kept for the next run: {error.Message}");
            }

            return true;
        }

        /// <summary>
        /// The game's programs in this folder that are of another version than ours was made for, by their names.
        /// </summary>
        public IReadOnlyList<string> Differing() => Texts?.Differing ?? Array.Empty<string>();

        private void FindTexts() => Texts = Data == null ? null : new GameTexts(Data, textPlaces);

        private string Remembered()
        {
            try
            {
                return File.Exists(file) ? File.ReadAllText(file).Trim() : null;
            }
            catch (Exception error) when (error is IOException || error is UnauthorizedAccessException)
            {
                Debug.LogWarning($"The folder chosen before could not be read: {error.Message}");
                return null;
            }
        }
    }
}
