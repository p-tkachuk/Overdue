using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Overdue.Maps;
using Overdue.Showing;
using UnityEngine;
using Vector2 = System.Numerics.Vector2;
using Vector3 = System.Numerics.Vector3;

namespace Overdue.Tests
{
    /// <summary>
    /// That Unity has nothing to say about what the view hands to it. Unity's own runner fails a test for an error in
    /// the log, but not for a warning.
    /// </summary>
    public sealed class LogTests
    {
        private const float REACH = 1000f;

        // How far from the middle of the view a window can be and still be seen, as a cosine.
        private const float SEEN = 0.5f;

        private readonly List<string> said = new List<string>();

        [Test]
        public void ASkySeenThroughOtherWindowsWithEveryTurnIsNoReasonForAWarning()
        {
            using var level = new DrawnLevel();
            string[] pictures = Enumerable.Range(0, 6)
                .Select(side => level.Paint($"side {side}", (byte)(40 * side + 40), 0, 0)).ToArray();
            level.SetSky(1f, Vector3.UnitZ, pictures);
            SkyPiece[] windows = Enumerable.Range(0, 6).SelectMany(WindowsOf).ToArray();
            level.Prepare();
            var seen = new HashSet<string>();
            Application.logMessageReceived += Listen;
            try
            {
                foreach (float pitch in new[] { 0f, 60f, -60f, 90f, -90f })
                {
                    for (float yaw = 0; yaw <= 360; yaw += 45)
                    {
                        level.Shown.Eye = new Eye(Vector3.Zero, new Vector3(pitch, yaw, 0), 90);
                        ShowThrough(level, windows, pitch, yaw);
                        seen.Add(string.Join(" ", level.Map.SkyPieces.Select(piece => piece.Side)));
                        level.Draw();
                    }
                }
            }
            finally
            {
                Application.logMessageReceived -= Listen;
            }

            Assert.That(seen.Count, Is.GreaterThan(10), "The eye has to see other windows as it turns.");
            Assert.That(said, Is.Empty);
        }

        private void Listen(string message, string trace, LogType type)
        {
            if (type != LogType.Log)
            {
                said.Add($"{type}: {message}");
            }
        }

        // Leaves only the windows that lie about where the eye looks.
        private static void ShowThrough(DrawnLevel level, SkyPiece[] windows, float pitch, float yaw)
        {
            const float RADIANS = MathF.PI / 180;
            var ahead = new Vector3(
                MathF.Cos(pitch * RADIANS) * MathF.Cos(yaw * RADIANS),
                MathF.Cos(pitch * RADIANS) * MathF.Sin(yaw * RADIANS), -MathF.Sin(pitch * RADIANS));
            level.Map.SkyPieces.Clear();
            level.Map.SkyPieces.AddRange(windows.Where(window =>
                Vector3.Dot(Vector3.Normalize(window.First.Way + window.Third.Way), ahead) > SEEN));
        }

        // Strips beside each other on one side of the box: one on the first side, two on the second, and so on.
        private static IEnumerable<SkyPiece> WindowsOf(int side)
        {
            Vector3[] ahead =
            {
                Vector3.UnitX, Vector3.UnitY, -Vector3.UnitX, -Vector3.UnitY, Vector3.UnitZ, -Vector3.UnitZ,
            };
            Vector3 up = side < 4 ? Vector3.UnitZ : Vector3.UnitX;
            Vector3 right = Vector3.Cross(ahead[side], up);
            int count = side + 1;
            return Enumerable.Range(0, count).Select(strip =>
            {
                float left = strip / (float)count;
                float end = (strip + 1) / (float)count;
                return new SkyPiece(side, Corner(left, 0), Corner(end, 0), Corner(end, 1), Corner(left, 1));
            });

            SkyCorner Corner(float across, float down) => new SkyCorner(
                (ahead[side] + right * (2 * across - 1) + up * (1 - 2 * down)) * REACH, new Vector2(across, down));
        }
    }
}
