using System;
using Overdue.Showing;
using Overdue.Unity.Interface;
using UnityEditor;
using UnityEngine;

namespace Overdue.Tests
{
    /// <summary>The one place that says what is tested.</summary>
    internal static class InterfaceViewUnderTest
    {
        private const string FOLDER = "Assets/Shaders/Interface/";

        public static IInterfaceView Create(Camera camera) =>
            new InterfaceView(camera, new InterfaceShaders(Load("Cutout"), Load("Veil")));

        public static void SetFine(IInterfaceView view, bool isFine) => ((InterfaceView)view).IsFine = isFine;

        public static void SetGoesToSides(IInterfaceView view, bool goes) => ((InterfaceView)view).GoesToSides = goes;

        public static void End(IInterfaceView view) => ((IDisposable)view).Dispose();

        private static Shader Load(string name) => AssetDatabase.LoadAssetAtPath<Shader>($"{FOLDER}{name}.shader");
    }
}
