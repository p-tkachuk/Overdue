using System;
using System.IO;
using System.Runtime.CompilerServices;

namespace Overdue.Check
{
    /// <summary>
    /// Builds every assembly that needs no Unity and runs Overdue.Tests:
    /// <c>dotnet run --project check [-- a part of "Class.Method"]</c>.
    /// </summary>
    public static class Program
    {
        /// <returns>0 when all is well, 1 for an error or a failed test, 2 when no test has the name.</returns>
        public static int Main(string[] args)
        {
            string root = Path.GetFullPath(Path.Combine(Path.GetDirectoryName(OwnPath()), ".."));
            if (!Projects.Build(root, out string tests))
            {
                Console.WriteLine("Not built: see the errors above.");
                return 1;
            }

            // The tests look at the project's files from here.
            Environment.CurrentDirectory = root;
            return Runner.Run(tests, args.Length > 0 ? args[0] : null);
        }

        private static string OwnPath([CallerFilePath] string path = null) => path;
    }
}
