using System;
using System.IO;
using Overdue.Sounds;
using UnityEngine;

namespace Overdue.Unity.Sounds
{
    /// <summary>
    /// The clip of a sound that only Unity can unpack. It stays packed in memory, and it takes a few frames until it
    /// is there.
    /// </summary>
    internal sealed class PackedClip : KeptClip
    {
        private readonly string folder;

        // Only for a sound that does not lie on the disk by itself.
        private UnpackedFile file;
        private ClipRequest request;

        /// <param name="folder">Where a file for it may lie.</param>
        public PackedClip(Sound sound, string folder, Action<string> log)
            : base(sound, log)
        {
            this.folder = folder;
        }

        /// <summary>Whether it needs <see cref="MoveOn"/> in each frame.</summary>
        public bool IsUnderway { get; private set; }

        /// <summary>Begins to make the clip, if there is none.</summary>
        public void Begin()
        {
            if (Clip != null || IsBroken || IsUnderway)
            {
                return;
            }

            if (Sound.Place == null && Sound.Packed == null)
            {
                Break("there is nothing in it.");
                return;
            }

            IsUnderway = true;
            if (Sound.Place == null && file == null)
            {
                file = new UnpackedFile(folder, Sound.Packed);
            }

            MoveOn();
        }

        public void MoveOn()
        {
            if (request != null)
            {
                if (request.IsDone)
                {
                    Take();
                }
            }
            else if (file == null)
            {
                Ask(Sound.Place);
            }
            else if (file.IsWritten)
            {
                if (file.Failure == null)
                {
                    Ask(file.Place);
                }
                else
                {
                    Fail(file.Failure);
                }
            }
        }

        /// <summary>One that is underway begins again, as nobody knows what comes of it.</summary>
        public override AudioClip Empty()
        {
            request?.Dispose();
            request = null;
            return base.Empty();
        }

        public override void Dispose()
        {
            base.Dispose();
            if (request == null)
            {
                file?.Dispose();
            }
            else
            {
                request.Dispose(file);
            }
        }

        private void Ask(string place)
        {
            try
            {
                request = new ClipRequest(place);
            }
            catch (Exception wrong) when (wrong is ArgumentException || wrong is FormatException
                || wrong is IOException || wrong is NotSupportedException)
            {
                Fail(wrong.Message);
            }
        }

        private void Take()
        {
            AudioClip clip = request.Take(out string failure);
            long size = request.Size;
            request.Dispose();
            request = null;
            if (clip == null)
            {
                Fail(failure);
                return;
            }

            IsUnderway = false;
            Keep(clip, size);
        }

        private void Fail(string reason)
        {
            IsUnderway = false;
            file?.Dispose();
            file = null;
            Break(reason);
        }
    }
}
