using System.Collections.Generic;
using System.Linq;
using Overdue.Stories;
using Overdue.Tools.Interface;
using UnityEngine;
using UnityEngine.UI;
using static Overdue.Tools.Interface.Style;

namespace Overdue.Tools.DebugMenu
{
    /// <summary>
    /// The MysTech devices at the left, the one chosen in the middle with its slots and nodes, and the box of bugs at the
    /// right. A bug is chosen in the box and then goes where the next click is.
    /// </summary>
    internal sealed class MystechPage : DebugPage
    {
        private const float DEVICES_WIDTH = 372f;
        private const float DEVICE_LEFT = DEVICES_WIDTH + 14f;
        private const float BOX_LEFT = DEVICE_LEFT + DevicePanel.WIDTH + 14f;

        private readonly MystechChoice choice = new MystechChoice();
        private readonly ItemList list;
        private readonly DebugButton add;
        private readonly DevicePanel device;
        private readonly DeviceAdder adder;
        private readonly BugBoxPanel box;
        private readonly GameObject cover;
        private readonly Text coverText;

        private IReadOnlyList<OwnedDevice> devices = new OwnedDevice[0];

        public MystechPage(DebugDesk desk, DebugKit kit, RectTransform root)
            : base(desk, kit, root)
        {
            RectTransform left = kit.Panel(root, 0f, 0f, DEVICES_WIDTH, HEIGHT, PANEL);
            kit.Heading(left, "DEVICES", PAD, 10f, 200f);
            list = new ItemList(
                kit, left, PAD, 36f, DEVICES_WIDTH - 2f * PAD, HEIGHT - 102f, 72f, "Click to see and change it.",
                at => Choose(devices[at].Thing));
            add = kit.Button(
                left, "Add a device", PAD, HEIGHT - 58f, DEVICES_WIDTH - 2f * PAD, "Gives the party a new device.",
                () => adder.Turn(), 44f);
            device = new DevicePanel(desk, kit, root, DEVICE_LEFT, choice);
            adder = new DeviceAdder(desk, kit, root, DEVICE_LEFT, Choose);
            box = new BugBoxPanel(desk, kit, root, BOX_LEFT, choice);

            // Over all of it while nothing here can change.
            Image shade = Shape("Cover", root, new Color(0.02f, 0.03f, 0.04f, 0.94f), kit.Rounded);
            Place(shade.rectTransform, 0f, 0f, WIDTH, HEIGHT);
            coverText = kit.Label(
                shade.transform, string.Empty, 22, TEXT, 0f, 0f, WIDTH, HEIGHT, alignment: TextAnchor.MiddleCenter);
            cover = shade.gameObject;
        }

        public override void Begin()
        {
            choice.Device = null;
            choice.Bug = null;
            adder.Close();
            box.Begin();
        }

        public override void Refresh()
        {
            string reason = Play.Bench.WhyFixed;
            cover.SetActive(reason != null);
            coverText.text = reason;

            // Without its tables there is nothing to show under it either.
            if (Play.Bugs.Kinds.Count == 0)
            {
                return;
            }

            devices = Play.Bench.All();
            choice.Device = devices.FirstOrDefault(one => one.Thing == choice.Device?.Thing) ?? devices.FirstOrDefault();
            if (!Play.Box.Has(choice.Bug))
            {
                choice.Bug = null;
            }

            list.Set(devices.Select(EntryOf).ToArray(), true, "The party has none.");
            add.IsChosen = adder.IsOpen;
            device.Show();
            adder.Show();
            box.Show();
        }

        public override void Tick()
        {
            list.Tick();
            adder.Tick();
        }

        public override bool GoBack()
        {
            bool isAny = adder.IsOpen || choice.Bug != null;
            if (adder.IsOpen)
            {
                adder.Close();
            }
            else
            {
                choice.Bug = null;
            }

            Desk.Invalidate();
            return isAny;
        }

        private ItemEntry EntryOf(OwnedDevice one)
        {
            bool isReady = DevicePanel.IsReady(Play, one.Thing);
            return new ItemEntry
            {
                Name = Play.Things.ShownName(one.Thing),
                Detail = $"{(one.Wearer == null ? "Carried" : $"Worn by {one.Wearer.Name}")}, {Play.Describe(one.Thing)}",
                Tag = isReady ? "ready" : "not ready",
                IsWarning = !isReady,
                IsChosen = one == choice.Device,
            };
        }

        private void Choose(Thing thing)
        {
            choice.Device = new OwnedDevice(thing, null, false);
            adder.Close();
            Desk.Invalidate();
        }
    }
}
