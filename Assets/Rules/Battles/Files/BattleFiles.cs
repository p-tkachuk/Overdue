using System;
using System.Globalization;
using System.IO;
using Overdue.Basics;
using Overdue.Files;

namespace Overdue.Battles
{
    /// <summary>Finds the files of a battle and has them read. Keeps nothing, so that any thread may ask.</summary>
    public sealed class BattleFiles : IBattleFiles
    {
        private readonly IGameFiles files;
        private readonly Action<string> log;

        /// <param name="log">Takes one line for a file that cannot be read.</param>
        public BattleFiles(IGameFiles files, Action<string> log)
        {
            this.files = files;
            this.log = log;
        }

        public BattleLayout Layout(string mapName, int number)
        {
            string name = mapName + number.ToString(CultureInfo.InvariantCulture);
            return Read($"battle/{mapName}/{name}/{name}.bed", LayoutReader.Read);
        }

        public Tactics Tactics(string path) => Read(path, TacticsReader.Read);

        private T Read<T>(string path, Func<string, T> read) where T : class
        {
            try
            {
                return files.TryRead(path, out byte[] file) ? read(GameText.ENCODING.GetString(file)) : null;
            }
            catch (Exception exception) when (exception is InvalidDataException || exception is IOException)
            {
                log($"{path} cannot be read: {exception.Message}");
                return null;
            }
        }
    }
}
