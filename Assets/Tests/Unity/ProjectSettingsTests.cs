using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Overdue.Tests
{
    /// <summary>The project's settings and files that the program counts on.</summary>
    public sealed class ProjectSettingsTests
    {
        [Test]
        public void ColoursAreDrawnAsTheyAreStored()
        {
            Assert.That(PlayerSettings.colorSpace, Is.EqualTo(ColorSpace.Gamma));
        }

        [Test]
        public void ThereAreVoicesForAFullLevel()
        {
            // Up to 120 sounds are heard at once.
            Assert.That(AudioSettings.GetConfiguration().numRealVoices, Is.EqualTo(128));
        }

        [Test]
        public void TheProgramBeginsWithTheSceneMain()
        {
            Assert.That(EditorBuildSettings.scenes.Where(scene => scene.enabled).Select(scene => scene.path),
                Is.EqualTo(new[] { "Assets/Scenes/Main.unity" }));
        }

        [Test]
        public void TheProjectsVersionHasTwoNumbersAsABuildGetsItsThird()
        {
            Assert.That(PlayerSettings.bundleVersion, Does.Match(@"^\d+\.\d+$"));
        }

        [Test]
        public void OurShadersCompile()
        {
            Shader[] shaders = AssetDatabase.FindAssets("t:Shader", new[] { "Assets/Shaders" })
                .Select(AssetDatabase.GUIDToAssetPath).Select(AssetDatabase.LoadAssetAtPath<Shader>).ToArray();

            Assert.That(shaders, Is.Not.Empty);
            foreach (Shader shader in shaders)
            {
                var material = new Material(shader);
                ShaderUtil.CompilePass(material, 0, true);
                Assert.That(ShaderUtil.GetShaderMessages(shader).Select(message => message.message), Is.Empty,
                    shader.name);
                Object.DestroyImmediate(material);
            }
        }
    }
}
