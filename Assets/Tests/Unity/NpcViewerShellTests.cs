using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Overdue.Tools.Npcs;
using UnityEngine;
using UnityEngine.UI;

namespace Overdue.Tests
{
    /// <summary>The panels and the room of the NPC viewer, without anybody in it.</summary>
    public sealed class NpcViewerShellTests
    {
        private GameObject parent;

        [SetUp]
        public void CreateParent() => parent = new GameObject("NpcViewerShellTests");

        [TearDown]
        public void DestroyParent() => Object.DestroyImmediate(parent);

        [Test]
        public void TheListMakesOnlyTheRowsInView()
        {
            var panel = new NpcViewerPanel(parent.transform, _ => { }, _ => { });
            Canvas.ForceUpdateCanvases();

            panel.Characters.SetEntries(5000, index => ($"Somebody {index}", "a detail"));
            panel.Characters.Refresh();

            Text[] titles = panel.Characters.Root.GetComponentsInChildren<Text>()
                .Where(text => text.text.StartsWith("Somebody")).ToArray();
            Assert.That(titles.Length, Is.InRange(1, 100));
            Assert.That(titles[0].text, Is.EqualTo("Somebody 0"));
        }

        [Test]
        public void TheRoomStandsOnItsFloor()
        {
            var created = new List<Object>();
            var template = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
            created.Add(template);
            try
            {
                Bounds room = ViewerRoom.Build(parent.transform, template, created).GetComponent<Renderer>().bounds;

                Assert.That(room.min.y, Is.EqualTo(0f).Within(0.001f));
                Assert.That(room.size.x, Is.EqualTo(1024f * 0.0254f).Within(0.001f));
            }
            finally
            {
                created.ForEach(Object.DestroyImmediate);
            }
        }
    }
}
