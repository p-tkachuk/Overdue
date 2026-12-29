using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using Overdue.Files;
using Overdue.Pictures;
using Overdue.Sounds;

namespace Overdue.Play
{
    /// <summary>
    /// Has the pictures and sounds read that belong to no level: windows, letters, menus, the camera, the small games of
    /// the dialogs. Any of them can be wanted from one frame to the next, and together they take some 160 MB, so they are
    /// read once and stay. That goes on beside the game, one after the other.
    /// </summary>
    internal sealed class UsualThings : IDisposable
    {
        // What some menus move over their fields lies among the walls of the maps.
        private const string NOISE = "textures/joey/proc_whitenoise.atd";

        // The pointer and some signs. Other folders in this one belong to levels.
        private const string SIGNS = "graphics";

        // Those first that are wanted first.
        private static readonly IReadOnlyList<string> PICTURES = new[]
        {
            "graphics/fonts", "graphics/interface", "graphics/menu", "graphics/photo", "gameflow",
        };

        private static readonly IReadOnlyList<string> ENDINGS = new[] { ".tga", ".pcx", ".png", ".bmp", ".jpg", ".atd" };

        // Sounds are asked for by the way from their folder.
        private const string SOUNDS = "sound/", WAVE = ".wav";
        private static readonly IReadOnlyList<string> SOUND_FOLDERS = new[] { "ui", "player" };

        private readonly IGameFiles files;
        private readonly Kept<Picture> pictures;
        private readonly Kept<Sound> sounds;
        private readonly Action last;
        private readonly Thread thread;
        private volatile bool isOver;

        /// <param name="last">What else is to be done on the same thread, behind the rest; null for nothing.</param>
        public UsualThings(IGameFiles files, Kept<Picture> pictures, Kept<Sound> sounds, Action last)
        {
            this.files = files;
            this.pictures = pictures;
            this.sounds = sounds;
            this.last = last;
            thread = new Thread(Read)
            {
                Name = "Usual things", IsBackground = true, Priority = ThreadPriority.BelowNormal,
            };
            thread.Start();
        }

        /// <summary>Ends it, behind the thing that is being read.</summary>
        public void Dispose()
        {
            isOver = true;
            thread.Join();
        }

        private void Read()
        {
            try
            {
                // The sounds are few and small, and the first click wants one.
                Keep(SOUND_FOLDERS.SelectMany(folder => FilesIn(SOUNDS + folder)).Where(path => HasEnding(path, WAVE))
                    .Select(path => path.Substring(SOUNDS.Length)), sounds.KeepForGood);
                Keep(files.List(SIGNS, string.Empty).Concat(PICTURES.SelectMany(FilesIn))
                    .Where(path => ENDINGS.Any(ending => HasEnding(path, ending))).Prepend(NOISE), pictures.KeepForGood);
                if (!isOver)
                {
                    last?.Invoke();
                }
            }
            catch (Exception problem) when (problem is IOException || problem is UnauthorizedAccessException)
            {
                // A folder cannot be looked through. Who needs something out of it asks for it by its name.
            }
        }

        private void Keep(IEnumerable<string> paths, Action<string> keep)
        {
            foreach (string path in paths.TakeWhile(path => !isOver))
            {
                keep(path);
            }
        }

        private IEnumerable<string> FilesIn(string folder) =>
            files.List(folder, string.Empty).Concat(files.Folders(folder).SelectMany(FilesIn));

        private static bool HasEnding(string path, string ending) =>
            path.EndsWith(ending, StringComparison.OrdinalIgnoreCase);
    }
}
