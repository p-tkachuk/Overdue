using System;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Threading;

namespace Overdue.Files
{
    /// <summary>
    /// One of the game's programs, in which texts and tables lie. It is read once, when something of it is asked for the
    /// first time.
    /// </summary>
    internal sealed class GameProgram
    {
        private const string BYTE_IN_BASE_16 = "x2";

        private static readonly char[] SEPARATORS = { '/', '\\' };

        private readonly string checksum;
        private readonly Lazy<byte[]> content;

        /// <param name="folder">The folder with the game's data.</param>
        /// <param name="path">The way from there to the program.</param>
        /// <param name="checksum">The SHA-256, in base 16, of the version that the list of texts was made for.</param>
        public GameProgram(string folder, string path, string checksum)
        {
            this.checksum = checksum;
            FileName = path.Substring(path.LastIndexOfAny(SEPARATORS) + 1);
            content = new Lazy<byte[]>(() => Read(folder, path), LazyThreadSafetyMode.ExecutionAndPublication);
        }

        /// <summary>Its file's name, without folders.</summary>
        public string FileName { get; }

        /// <summary>The whole file; null when it is missing or cannot be read.</summary>
        public byte[] Content => content.Value;

        /// <summary>
        /// Whether the copy has no such program or another version of it. Looks through the whole file at each call.
        /// </summary>
        public bool Differs()
        {
            if (Content == null)
            {
                return true;
            }

            using SHA256 hasher = SHA256.Create();
            string own = string.Concat(hasher.ComputeHash(Content).Select(part => part.ToString(BYTE_IN_BASE_16)));
            return !string.Equals(own, checksum, StringComparison.OrdinalIgnoreCase);
        }

        private static byte[] Read(string folder, string path)
        {
            try
            {
                return File.ReadAllBytes(Path.Combine(folder, path));
            }
            // A path with characters that no path can have leads to no program.
            catch (Exception error) when (error is IOException || error is UnauthorizedAccessException
                || error is ArgumentException || error is NotSupportedException)
            {
                return null;
            }
        }
    }
}
