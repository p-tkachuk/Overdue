#if UNITY_EDITOR
using System.ComponentModel;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;
using Debug = UnityEngine.Debug;

namespace Overdue.Tools.Release
{
    /// <summary>
    /// Numbers each build as it is made: the first two numbers are the project's version, the third is how many commits
    /// the code has. The project's version itself stays as it is. It works in the Unity Editor and is in no build.
    /// </summary>
    internal sealed class BuildNumber : IPreprocessBuildWithReport, IPostprocessBuildWithReport
    {
        private const char BETWEEN = '.';

        public int callbackOrder => 0;

        public void OnPreprocessBuild(BuildReport report)
        {
            if (TryCountCommits(out int commits))
            {
                PlayerSettings.bundleVersion = Of(PlayerSettings.bundleVersion, commits);
                Debug.Log($"This build is Overdue {PlayerSettings.bundleVersion}");
            }
            else
            {
                Debug.LogWarning("Git does not tell how many commits there are, so this build has no number of its own.");
            }
        }

        public void OnPostprocessBuild(BuildReport report) =>
            PlayerSettings.bundleVersion = FirstTwo(PlayerSettings.bundleVersion);

        /// <param name="version">The project's. A third number, which a build that failed has left there, is dropped.</param>
        internal static string Of(string version, int commits) =>
            FirstTwo(version) + BETWEEN + commits.ToString(CultureInfo.InvariantCulture);

        private static string FirstTwo(string version) =>
            string.Join(BETWEEN.ToString(), version.Split(BETWEEN).Take(2));

        private static bool TryCountCommits(out int commits)
        {
            commits = 0;
            var start = new ProcessStartInfo("git", "rev-list --count HEAD")
            {
                WorkingDirectory = Path.GetDirectoryName(Application.dataPath),
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardOutput = true,
            };
            try
            {
                using Process git = Process.Start(start);
                string answer = git.StandardOutput.ReadToEnd();
                git.WaitForExit();
                return git.ExitCode == 0
                    && int.TryParse(answer.Trim(), NumberStyles.None, CultureInfo.InvariantCulture, out commits);
            }
            // There is no Git here.
            catch (Win32Exception)
            {
                return false;
            }
        }
    }
}
#endif
