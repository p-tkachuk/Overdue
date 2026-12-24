using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;

namespace Overdue.Tests
{
    /// <summary>The project's files, found from the folder that the tests are started in.</summary>
    public static class ProjectFiles
    {
        /// <summary>The folder Assets, as a path with forward slashes and without one at the end.</summary>
        public static string Assets
        {
            get
            {
                for (var folder = new DirectoryInfo(Environment.CurrentDirectory); folder != null; folder = folder.Parent)
                {
                    string assets = Path.Combine(folder.FullName, "Assets");
                    if (File.Exists(Path.Combine(assets, "Basics", "Overdue.Basics.asmdef")))
                    {
                        return assets.Replace('\\', '/');
                    }
                }

                throw new DirectoryNotFoundException("The tests have to be started in the project's folder.");
            }
        }

        /// <summary>The files with an ending below Assets: the path from there, and the text.</summary>
        public static IEnumerable<(string Path, string Text)> Find(string ending)
        {
            string assets = Assets;
            return Directory.GetFiles(assets, "*" + ending, SearchOption.AllDirectories)
                .Select(file => (file.Replace('\\', '/').Substring(assets.Length + 1), File.ReadAllText(file)));
        }

        /// <summary>The assemblies that the .asmdef files describe.</summary>
        public static IReadOnlyList<AssemblyFile> Assemblies() =>
            Find(".asmdef").Select(file => new AssemblyFile(file.Path, file.Text)).ToList();
    }

    /// <summary>One .asmdef file.</summary>
    public sealed class AssemblyFile
    {
        public AssemblyFile(string path, string text)
        {
            Folder = path.Substring(0, path.LastIndexOf('/'));
            Name = Regex.Match(text, "\"name\"\\s*:\\s*\"([^\"]*)\"").Groups[1].Value;
            IsPlain = Regex.IsMatch(text, "\"noEngineReferences\"\\s*:\\s*true");
            string references = Regex.Match(text, "\"references\"\\s*:\\s*\\[([^\\]]*)\\]").Groups[1].Value;
            References = Regex.Matches(references, "\"([^\"]*)\"").Cast<Match>().Select(name => name.Groups[1].Value)
                .ToList();
        }

        /// <summary>Where it is, from Assets.</summary>
        public string Folder { get; }

        public string Name { get; }

        /// <summary>Whether it is built without Unity.</summary>
        public bool IsPlain { get; }

        public IReadOnlyList<string> References { get; }
    }
}
