using System;
using System.IO;
using System.Threading.Tasks;

namespace Overdue.Unity.Sounds
{
    /// <summary>Bytes that lie on the disk for a while. They are written beside the frames.</summary>
    internal sealed class UnpackedFile : IDisposable
    {
        private const string ENDING = ".mp3";

        private readonly Task writing;

        /// <param name="folder">It is made when it is not there.</param>
        public UnpackedFile(string folder, byte[] bytes)
        {
            // No other name is like it, also none of a program that was ended before it could clear up.
            string place = Path.Combine(folder, Guid.NewGuid().ToString("N") + ENDING);
            Place = place;
            writing = Task.Run(() =>
            {
                Directory.CreateDirectory(folder);
                File.WriteAllBytes(place, bytes);
            });
        }

        public string Place { get; }

        /// <summary>Whether it is there, or will never be.</summary>
        public bool IsWritten => writing.IsCompleted;

        /// <summary>Why it could not be written; null when it is there.</summary>
        public string Failure => writing.Exception?.GetBaseException().Message;

        /// <summary>Takes it away. Nobody may have it open.</summary>
        public void Dispose()
        {
            try
            {
                writing.Wait();
            }
            catch (AggregateException)
            {
                // What is there of it goes all the same.
            }

            try
            {
                File.Delete(Place);
            }
            catch (Exception wrong) when (wrong is IOException || wrong is UnauthorizedAccessException)
            {
                // It stays. It is in nobody's way.
            }
        }
    }
}
