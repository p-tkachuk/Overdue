using System;
using System.IO;
using Overdue.Files;
using UnityEngine;

namespace Overdue.App
{
    /// <summary>Where the player's copy of the game is: found, or chosen by the player and kept between runs.</summary>
    public sealed class GameFolder
    {
        private readonly string file;

        /// <param name="file">The file of ours that keeps the player's choice.</param>
        /// <param name="commandLine">The program's own, which may name the folder.</param>
        public GameFolder(string file, string[] commandLine)
        {
            this.file = file;
            Data = GameInstall.Find(commandLine, Remembered());
        }

        /// <summary>The folder with the game's data; null when there is none.</summary>
        public string Data { get; private set; }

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
