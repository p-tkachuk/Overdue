using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Security;
using System.Text;
using System.Text.Json;

namespace Overdue.Check
{
    /// <summary>
    /// Makes a .NET project for each .asmdef file that needs no Unity, with the references that stand there and no
    /// others, and builds them all. So the .asmdef files are the only list of who may refer to whom.
    /// </summary>
    internal static class Projects
    {
        private const string TESTS = "Overdue.Tests";

        /// <param name="tests">The built Overdue.Tests.</param>
        /// <returns>Whether everything was built without an error or a warning.</returns>
        public static bool Build(string root, out string tests)
        {
            string output = Path.Combine(root, "check", "bin", "projects");
            List<Source> sources = Find(Path.Combine(root, "Assets"));
            foreach (Source source in sources)
            {
                Write(PathOf(output, source.Name), Project(root, output, source, sources));
            }

            string all = Path.Combine(output, "all.slnx");
            Write(all, "<Solution>\n" + string.Concat(sources.Select(source =>
                $"  <Project Path=\"{source.Name}/{source.Name}.csproj\" />\n")) + "</Solution>\n");
            tests = Path.Combine(output, TESTS, "bin", TESTS + ".dll");
            var start = new ProcessStartInfo("dotnet") { UseShellExecute = false };
            foreach (string word in new[] { "build", all, "--nologo", "-tl:off", "-v:quiet", "-clp:NoSummary" })
            {
                start.ArgumentList.Add(word);
            }

            using Process build = Process.Start(start);
            build.WaitForExit();
            if (build.ExitCode == 0)
            {
                Console.WriteLine("Built: " + string.Join(", ", sources.Select(source => source.Name)));
            }

            return build.ExitCode == 0;
        }

        private static List<Source> Find(string assets) =>
            Directory.GetFiles(assets, "*.asmdef", SearchOption.AllDirectories)
                .Select(path => new Source(path)).Where(source => source.IsPlain)
                .OrderBy(source => source.Name, StringComparer.Ordinal).ToList();

        private static string PathOf(string output, string name) => Path.Combine(output, name, name + ".csproj");

        private static string Project(string root, string output, Source source, List<Source> all)
        {
            var text = new StringBuilder();
            bool isTests = source.Name == TESTS;
            text.Append($@"<Project Sdk=""Microsoft.NET.Sdk"">
  <PropertyGroup>
    <TargetFramework>{(isTests ? "net10.0" : "netstandard2.1")}</TargetFramework>
    <LangVersion>9.0</LangVersion>
    <Optimize>true</Optimize>
    <AssemblyName>{source.Name}</AssemblyName>
    <OutputPath>bin/</OutputPath>
    <AppendTargetFrameworkToOutputPath>false</AppendTargetFrameworkToOutputPath>
    <EnableDefaultCompileItems>false</EnableDefaultCompileItems>
    <DisableTransitiveProjectReferences>true</DisableTransitiveProjectReferences>
    <TreatWarningsAsErrors>true</TreatWarningsAsErrors>
    <EnableSourceLink>false</EnableSourceLink>
    <EnableSourceControlManagerQueries>false</EnableSourceControlManagerQueries>
  </PropertyGroup>
  <ItemGroup>
    <Compile Include=""{SecurityElement.Escape(source.Folder)}/**/*.cs""");
            // A folder below that has an .asmdef of its own is another assembly.
            string[] others = Directory.GetFiles(source.Folder, "*.asmdef", SearchOption.AllDirectories)
                .Select(Path.GetDirectoryName).Where(folder => folder != source.Folder).ToArray();
            text.Append($" Exclude=\"{SecurityElement.Escape(string.Join(";", others.Select(one => one + "/**")))}\" />\n");
            foreach (string name in source.References)
            {
                if (all.Any(one => one.Name == name))
                {
                    text.Append($"    <ProjectReference Include=\"../{name}/{name}.csproj\" />\n");
                }
                else
                {
                    // The build then says that the name is missing, as Unity would.
                    Console.WriteLine($"{source.Name} refers to {name}, which is not built without Unity.");
                }
            }

            if (isTests)
            {
                string unit = Path.Combine(root, "check", "lib", "nunit.framework.dll");
                text.Append($"    <Reference Include=\"{SecurityElement.Escape(unit)}\" />\n");
            }

            return text.Append("  </ItemGroup>\n</Project>\n").ToString();
        }

        // Only when it is not there already, so that nothing is built twice.
        private static void Write(string path, string text)
        {
            if (!File.Exists(path) || File.ReadAllText(path) != text)
            {
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                File.WriteAllText(path, text);
            }
        }

        /// <summary>One .asmdef file.</summary>
        private sealed class Source
        {
            public Source(string path)
            {
                Folder = Path.GetDirectoryName(path);
                using JsonDocument file = JsonDocument.Parse(File.ReadAllText(path));
                JsonElement root = file.RootElement;
                Name = root.GetProperty("name").GetString();
                IsPlain = root.TryGetProperty("noEngineReferences", out JsonElement plain) && plain.GetBoolean();
                References = root.TryGetProperty("references", out JsonElement references)
                    ? references.EnumerateArray().Select(name => name.GetString()).ToList()
                    : new List<string>();
            }

            public string Folder { get; }

            public string Name { get; }

            public bool IsPlain { get; }

            public List<string> References { get; }
        }
    }
}
