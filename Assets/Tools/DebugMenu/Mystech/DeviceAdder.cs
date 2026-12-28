using System;
using System.Collections.Generic;
using System.Linq;
using Overdue.Parties;
using Overdue.Stories;
using Overdue.Tools.Interface;
using UnityEngine;
using UnityEngine.UI;
using static Overdue.Tools.Interface.Style;

namespace Overdue.Tools.DebugMenu
{
    /// <summary>The list over a device from which the party gets a new one.</summary>
    internal sealed class DeviceAdder
    {
        private const float WIDTH = DevicePanel.WIDTH;
        private const float HEIGHT = DebugPage.HEIGHT;
        private const float PAD = DebugPage.PAD;
        private const float LIST_TOP = 94f;

        private readonly DebugDesk desk;
        private readonly Action<Thing> added;
        private readonly GameObject whole;
        private readonly InputField search;
        private readonly ItemList list;
        private IReadOnlyList<GameRecord> records;
        private bool isNew;

        /// <param name="added">Takes the new device.</param>
        public DeviceAdder(DebugDesk desk, DebugKit kit, Transform parent, float left, Action<Thing> added)
        {
            this.desk = desk;
            this.added = added;
            RectTransform room = UiKit.CreateRect("Device Adder", parent);
            Place(room, left, 0f, WIDTH, HEIGHT);
            whole = room.gameObject;
            RectTransform panel = kit.Panel(room, 0f, 0f, WIDTH, HEIGHT, PANEL);
            kit.Label(panel, "Add a device", 18, CYAN, PAD, 8f, 300f, 30f, FontStyle.Bold);
            kit.Button(panel, "×", WIDTH - PAD - 34f, 8f, 32f, "Closes this list. Escape does too.", Turn, 32f);
            search = kit.Field(
                panel, PAD, 48f, WIDTH - 2f * PAD, "Search by name", "Shows only what has these words.",
                _ => ShowFromTop(), false);
            list = new ItemList(
                kit, panel, PAD, LIST_TOP, WIDTH - 2f * PAD, HEIGHT - LIST_TOP - PAD, 120f,
                "Click to give the party one.", Add);
            whole.SetActive(false);
        }

        public bool IsOpen { get; private set; }

        public void Turn()
        {
            IsOpen = !IsOpen;
            search.SetTextWithoutNotify(string.Empty);
            ShowFromTop();
        }

        public void Close() => IsOpen = false;

        public void Show()
        {
            whole.SetActive(IsOpen);
            if (!IsOpen)
            {
                return;
            }

            PlayedStory play = desk.Play;
            (GameRecord Record, Thing Thing, bool IsFixed)[] found = play.Goods.Find(Category.Devices, search.text)
                .Select(record => (Record: record, Thing: new Thing(record.Name)))
                .Select(one => (one.Record, one.Thing, IsFixed: play.Devices.IsFixed(one.Thing)))
                .OrderBy(one => one.IsFixed).ToArray();
            records = found.Select(one => one.Record).ToArray();
            list.Set(found.Select(one => new ItemEntry
            {
                Name = play.Things.ShownName(one.Thing),
                Detail = play.Describe(one.Thing),
                Tag = one.IsFixed ? "own bugs" : "takes bugs",
            }).ToArray(), !isNew, "No device matches.");
            isNew = false;
        }

        public void Tick()
        {
            if (IsOpen && records != null)
            {
                list.Tick();
            }
        }

        private void ShowFromTop()
        {
            isNew = true;
            desk.Invalidate();
        }

        private void Add(int at)
        {
            string problem = desk.Play.Bench.Add(records[at], out Thing made);
            desk.Do(problem, $"The party has a new {desk.Play.Goods.ShownName(records[at])}.");
            if (made != null)
            {
                added(made);
            }
        }
    }
}
