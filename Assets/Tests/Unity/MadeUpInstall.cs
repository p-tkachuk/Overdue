using System.IO;

namespace Overdue.Tests
{
    /// <summary>A folder that looks like an installed game, with empty files.</summary>
    internal static class MadeUpInstall
    {
        /// <returns>The install's folder, which holds the one with the data.</returns>
        public static string Create(string parent)
        {
            string install = Path.Combine(parent, "install");
            string data = Path.Combine(install, "anoxdata");
            Directory.CreateDirectory(data);
            foreach (string name in new[] { "MAPS.dat", "GAMEFLOW.dat", "MODELS.dat" })
            {
                File.WriteAllBytes(Path.Combine(data, name), new byte[0]);
            }

            return install;
        }
    }
}
