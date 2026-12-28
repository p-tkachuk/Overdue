using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Overdue.Files;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Overdue.Tests
{
    /// <summary>What the scenes hold as they are saved: Main, and those of our own tools.</summary>
    public sealed class MainSceneTests
    {
        private const string MAIN = "Assets/Scenes/Main.unity";
        private const string NPC_VIEWER = "Assets/Scenes/NpcViewer.unity";
        private const string MAP_INSPECTOR = "Assets/Scenes/MapInspector.unity";
        private const string TEXT_PLACES = "Assets/App/TextPlaces.txt";

        [Test]
        public void OnlyMainIsBuiltForThePlayer() =>
            Assert.That(EditorBuildSettings.scenes.Select(scene => scene.path), Is.EqualTo(new[] { MAIN }));

        [TestCase(MAIN)]
        [TestCase(NPC_VIEWER)]
        [TestCase(MAP_INSPECTOR)]
        public void EverythingOfOursInItHasWhatItNeeds(string path)
        {
            Scene main = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
            try
            {
                MonoBehaviour[] ours = main.GetRootGameObjects()
                    .SelectMany(root => root.GetComponentsInChildren<MonoBehaviour>(true)).ToArray();

                Assert.That(ours, Has.None.Null, "A script is missing.");
                Assert.That(ours.Where(IsOurs), Is.Not.Empty);
                Assert.That(ours.Where(IsOurs).SelectMany(Unset), Is.Empty);
            }
            finally
            {
                EditorSceneManager.CloseScene(main, true);
            }
        }

        [Test]
        public void NobodyListensInItAsThePartThatPlaysMakesItsOwnEar()
        {
            Scene main = EditorSceneManager.OpenScene(MAIN, OpenSceneMode.Additive);
            try
            {
                Assert.That(
                    main.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<AudioListener>(true)),
                    Is.Empty);
            }
            finally
            {
                EditorSceneManager.CloseScene(main, true);
            }
        }

        [Test]
        public void TheListOfTextsHasNoMistake()
        {
            string list = AssetDatabase.LoadAssetAtPath<TextAsset>(TEXT_PLACES).text;

            Assert.That(() => new GameTexts("nowhere", list), Throws.Nothing);
        }

        private static bool IsOurs(MonoBehaviour one) => one.GetType().Namespace?.StartsWith("Overdue.") ?? false;

        private static IEnumerable<string> Unset(MonoBehaviour one)
        {
            SerializedProperty property = new SerializedObject(one).GetIterator();
            while (property.NextVisible(true))
            {
                if (property.propertyType == SerializedPropertyType.ObjectReference
                    && property.objectReferenceValue == null)
                {
                    yield return $"{one.GetType().Name}.{property.propertyPath}";
                }
            }
        }
    }
}
