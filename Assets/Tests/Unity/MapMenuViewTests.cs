using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Overdue.Tools.Flying;
using UnityEngine;
using UnityEngine.UI;

namespace Overdue.Tests
{
    public sealed class MapMenuViewTests
    {
        private static readonly string[] MAP_NAMES = { "first", "second", "third" };

        private GameObject parent;

        [SetUp]
        public void CreateParent() => parent = new GameObject("MapMenuViewTests");

        [TearDown]
        public void DestroyParent() => Object.DestroyImmediate(parent);

        [Test]
        public void ShowsOneButtonPerMapInGivenOrder()
        {
            MapMenuView.Create(parent.transform, MAP_NAMES, _ => { });

            Button[] buttons = parent.GetComponentsInChildren<Button>();
            CollectionAssert.AreEqual(MAP_NAMES, buttons.Select(button => button.name));
            CollectionAssert.AreEqual(
                MAP_NAMES, buttons.Select(button => button.GetComponentInChildren<Text>().text));
        }

        [Test]
        public void ClickingAButtonReportsItsMap()
        {
            var chosen = new List<string>();
            MapMenuView.Create(parent.transform, MAP_NAMES, chosen.Add);

            parent.GetComponentsInChildren<Button>()[1].onClick.Invoke();

            CollectionAssert.AreEqual(new[] { "second" }, chosen);
        }

        [Test]
        public void ClosingHidesTheMenu()
        {
            MapMenuView view = MapMenuView.Create(parent.transform, MAP_NAMES, _ => { });

            view.IsOpen = false;

            Assert.IsFalse(view.IsOpen);
            Assert.IsEmpty(parent.GetComponentsInChildren<Button>());
        }
    }
}
