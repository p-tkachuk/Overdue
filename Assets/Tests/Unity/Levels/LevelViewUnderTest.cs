using System;
using Overdue.Chance;
using Overdue.Files;
using Overdue.Pictures;
using Overdue.Showing;
using Overdue.Unity.Levels;
using UnityEditor;
using UnityEngine;

namespace Overdue.Tests
{
    /// <summary>The one place that says what is tested.</summary>
    internal static class LevelViewUnderTest
    {
        private const string FOLDER = "Assets/Shaders/Levels/";

        public static ILevelView Create(
            Camera camera, IKept<Picture> pictures, Picture missing, ModelSource models) => new LevelView(
            camera, pictures, missing,
            new LevelShaders(
                Load("Surface"), Load("Sky"), Load("FogBody"), Load("Gamma"), Load("Model"), Load("Patch")),
            new Dice(1), models);

        public static void SetFitsSpace(ILevelView view, bool fits) => ((LevelView)view).FitsSpace = fits;

        public static void End(ILevelView view) => ((IDisposable)view).Dispose();

        private static Shader Load(string name) => AssetDatabase.LoadAssetAtPath<Shader>($"{FOLDER}{name}.shader");
    }
}
