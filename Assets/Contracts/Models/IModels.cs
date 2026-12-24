using System.IO;

namespace Overdue.Models
{
    /// <summary>
    /// The game's model files. May be asked from any thread. Kept by the part Models; asked by the keeping of decoded
    /// things (<c>IKept</c>), and for names by all who show somebody.
    /// </summary>
    public interface IModels
    {
        /// <summary>
        /// Takes apart what the game's data writes for a model, such as "models/clerk/clerk.mda!SUIT".
        /// </summary>
        ModelName Name(string written);

        /// <summary>Reads the model of a file, by <see cref="ModelName.Path"/>. It is new each time.</summary>
        /// <returns>Null when there is no such file.</returns>
        /// <exception cref="InvalidDataException">It cannot be read.</exception>
        IModel Read(string path);
    }

    /// <summary>What the game's data writes for a model: a file, and one of the looks it has.</summary>
    public readonly struct ModelName
    {
        public ModelName(string path, string look)
        {
            Path = path;
            Look = look;
        }

        /// <summary>The file, by which a model is read and kept.</summary>
        public string Path { get; }

        /// <summary>The look it is to have, for <see cref="IModel.Look"/>; null when none is named.</summary>
        public string Look { get; }
    }
}
