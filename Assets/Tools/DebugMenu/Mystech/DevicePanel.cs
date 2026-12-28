using System.Linq;
using Overdue.Mystech;
using Overdue.Stories;
using Overdue.Tools.Interface;
using UnityEngine;
using UnityEngine.UI;
using static Overdue.Tools.Interface.Style;

namespace Overdue.Tools.DebugMenu
{
    /// <summary>The device chosen: its rows of slots with what each does, its nodes, and what goes for all of it.</summary>
    internal sealed class DevicePanel
    {
        public const float WIDTH = 590f;

        private const float HEIGHT = DebugPage.HEIGHT;
        private const float PAD = DebugPage.PAD;
        private const float SLOTS_TOP = 118f;
        private const float SLOT_WIDTH = 92f;
        private const float SLOT_HEIGHT = 62f;
        private const float COLUMN_STEP = SLOT_WIDTH + 8f;
        private const float ROW_STEP = 70f;
        private const float NODES_TOP = SLOTS_TOP + Device.ROWS * ROW_STEP + 34f;
        private const float NODE_SIZE = 72f;
        private const float NODE_REACH = 118f;

        private readonly DebugDesk desk;
        private readonly MystechChoice choice;
        private readonly GameObject whole;
        private readonly Text nothing;
        private readonly Text title;
        private readonly Text state;
        private readonly Text hint;
        private readonly Text[] rowTexts = new Text[Device.ROWS];
        private readonly DeviceSeat[,] slots = new DeviceSeat[Device.ROWS, Device.COLUMNS];
        private readonly DeviceSeat[] nodes = new DeviceSeat[Bug.NODES];
        private readonly DebugButton openAll;
        private readonly DebugButton takeAll;

        public DevicePanel(DebugDesk desk, DebugKit kit, Transform parent, float left, MystechChoice choice)
        {
            this.desk = desk;
            this.choice = choice;
            RectTransform panel = kit.Panel(parent, left, 0f, WIDTH, HEIGHT, PANEL);
            nothing = kit.Label(
                panel, "The party has no device. Add one at the left.", 17, TEXT_FAINT, 0f, 0f, WIDTH, 300f,
                alignment: TextAnchor.MiddleCenter);
            RectTransform room = UiKit.CreateRect("Device", panel);
            UiKit.Stretch(room);
            whole = room.gameObject;
            title = kit.Label(room, string.Empty, 24, TEXT, PAD, 10f, WIDTH - 2f * PAD, 34f, FontStyle.Bold);
            state = kit.Label(room, string.Empty, 15, TEXT_MUTED, PAD, 44f, WIDTH - 2f * PAD, 24f);

            BuildSlots(kit, room);
            var middle = new Vector2(PAD + NODE_REACH + NODE_SIZE / 2f, NODES_TOP + NODE_REACH + NODE_SIZE / 2f - 4f);
            BuildNodes(kit, room, middle);

            float buttonLeft = middle.x + NODE_REACH + NODE_SIZE / 2f + 24f;
            float buttonWidth = WIDTH - buttonLeft - PAD;
            float buttonTop = HEIGHT - PAD - 3f * 46f;
            hint = kit.Label(
                room, string.Empty, 14, TEXT_MUTED, buttonLeft, NODES_TOP, buttonWidth, 130f,
                alignment: TextAnchor.UpperLeft);
            openAll = kit.Button(
                room, "Open every slot", buttonLeft, buttonTop, buttonWidth, "Opens all twelve slots.",
                () => desk.Do(desk.Play.Bench.OpenAll(Shown), "Every slot is open."), 38f);
            takeAll = kit.Button(
                room, "Take all bugs out", buttonLeft, buttonTop + 46f, buttonWidth, "Every bug goes back to the box.",
                () => desk.Do(desk.Play.Bench.Empty(Shown), "The bugs are back in the box."), 38f);
            kit.Button(
                room, "Remove the device", buttonLeft, buttonTop + 92f, buttonWidth,
                "Takes the device away, off whoever wears it. The bugs of the box go back there.", Remove, 38f);
        }

        private Thing Shown => choice.Device.Thing;

        /// <summary>Whether a battle can do something with a device.</summary>
        public static bool IsReady(PlayedStory play, Thing thing) =>
            play.Devices.Look(thing).State == DeviceState.Ready;

        public void Show()
        {
            whole.SetActive(choice.Device != null);
            nothing.gameObject.SetActive(choice.Device == null);
            if (choice.Device == null)
            {
                return;
            }

            PlayedStory play = desk.Play;
            Device inside = play.Devices.Look(Shown);
            bool isFixed = choice.Device.IsFixed;
            bool isReady = inside.State == DeviceState.Ready;
            Member wearer = choice.Device.Wearer;
            title.text = play.Things.ShownName(Shown);
            state.text = (wearer == null ? "Carried. " : $"Worn by {wearer.Name}. ") + Explain(inside.State);
            state.color = isReady ? TEXT_MUTED : ERROR;
            hint.text = isFixed ? "This device came with its bugs, and they stay in it."
                : choice.Bug != null ? $"Click a slot or a node for the {play.Box.NameOf(choice.Bug.Bug.Kind)}."
                : "Choose a bug in the box, then click a slot, or a node that the bug of a slot covers.";
            openAll.IsEnabled = takeAll.IsEnabled = !isFixed;
            ShowSlots(inside, isFixed);
            ShowNodes(inside, isFixed);
        }

        private void BuildSlots(DebugKit kit, Transform room)
        {
            kit.Heading(room, "SLOTS", PAD, SLOTS_TOP - 26f, 300f);
            float textLeft = PAD + Device.COLUMNS * COLUMN_STEP + 8f;
            for (int row = 0; row < Device.ROWS; row++)
            {
                float top = SLOTS_TOP + row * ROW_STEP;
                for (int column = 0; column < Device.COLUMNS; column++)
                {
                    (int atRow, int atColumn) = (row, column);
                    slots[row, column] = new DeviceSeat(
                        kit, room, PAD + column * COLUMN_STEP, top, SLOT_WIDTH, SLOT_HEIGHT, false,
                        () => ClickSlot(atRow, atColumn), () => ClearSlot(atRow, atColumn));
                }

                rowTexts[row] = kit.Label(
                    room, string.Empty, 14, TEXT_MUTED, textLeft, top, WIDTH - textLeft - PAD, SLOT_HEIGHT);
            }
        }

        private void BuildNodes(DebugKit kit, Transform room, Vector2 middle)
        {
            kit.Heading(room, "NODES", PAD, NODES_TOP - 24f, 300f);
            for (int node = 0; node < Bug.NODES; node++)
            {
                Seat seat = Seat.OnNode(node);
                Vector2 place = HexGlyph.PlaceOf(node) * NODE_REACH;
                nodes[node] = new DeviceSeat(
                    kit, room, middle.x + place.x - NODE_SIZE / 2f, middle.y - place.y - NODE_SIZE / 2f, NODE_SIZE,
                    NODE_SIZE, true, () => Click(seat), () => TakeOut(seat));
            }
        }

        private void ShowSlots(Device inside, bool isFixed)
        {
            for (int row = 0; row < Device.ROWS; row++)
            {
                for (int column = 0; column < Device.COLUMNS; column++)
                {
                    DeviceSlot slot = inside.Slot(row, column);
                    slots[row, column].Show(
                        slot.Bug, LINE_STRONG, slot.IsOpen ? string.Empty : "closed", !isFixed,
                        slot.IsOpen && !isFixed,
                        isFixed ? "A slot of this device."
                            : !slot.IsOpen ? "Closed. Click to open it."
                            : "A slot. The cross takes the bug out, or closes an empty slot.");
                }

                rowTexts[row].text = desk.Play.Bench.DescribeRow(Shown, row);
            }
        }

        private void ShowNodes(Device inside, bool isFixed)
        {
            for (int node = 0; node < Bug.NODES; node++)
            {
                bool isReached = inside.Reaches(node);
                Color own = BugColors.OfNode(node);
                nodes[node].Show(
                    inside.OnNode(node), isReached ? own : Color.Lerp(PANEL, own, 0.25f), string.Empty, !isFixed,
                    inside.OnNode(node) != null && !isFixed,
                    $"The {BugColors.NameOf(node)} node. "
                    + (isReached ? "A bug in a slot covers it." : "No bug in a slot covers it."));
            }
        }

        private static string Explain(DeviceState state) => state switch
        {
            DeviceState.Ready => "Ready to be used.",
            DeviceState.SlotsEmpty => "Not ready: it has no bug in a slot.",
            DeviceState.SlotIdle => "Not ready: a bug in a slot puts nothing out.",
            _ => "Not ready: a row without a bug comes before one that has some.",
        };

        private void ClickSlot(int row, int column)
        {
            if (desk.Play.Devices.Look(Shown).Slot(row, column).IsOpen)
            {
                Click(Seat.InSlot(row, column));
            }
            else
            {
                desk.Do(desk.Play.Bench.SetOpen(Shown, row, column, true), "The slot is open.");
            }
        }

        private void ClearSlot(int row, int column)
        {
            if (desk.Play.Devices.Look(Shown).Slot(row, column).Bug != null)
            {
                TakeOut(Seat.InSlot(row, column));
            }
            else
            {
                desk.Do(desk.Play.Bench.SetOpen(Shown, row, column, false), "The slot is closed.");
            }
        }

        private void TakeOut(Seat seat)
        {
            bool isOfBox = desk.Play.Box.On(Shown, seat) != null;
            desk.Do(
                desk.Play.Bench.TakeOut(Shown, seat),
                isOfBox ? "The bug is back in the box." : "The bug is gone: it was the device's own.");
        }

        // Puts the bug that is chosen there, or else chooses the one that is there, so that its nodes can be changed.
        private void Click(Seat seat)
        {
            BoxedBug there = desk.Play.Box.On(Shown, seat);
            if (choice.Bug != null && choice.Bug != there)
            {
                string problem = desk.Play.Bench.Put(Shown, seat, choice.Bug);
                if (problem == null)
                {
                    choice.Bug = null;
                }

                desk.Do(problem, "The bug is in its place.");
            }
            else if (there != null)
            {
                choice.Bug = there;
                desk.Invalidate();
            }
            else
            {
                desk.Do(
                    desk.Play.Devices.Look(Shown).At(seat) == null
                        ? "Choose a bug in the box first, then click here."
                        : "This bug came with the device and is not one of the box's.", null);
            }
        }

        private void Remove()
        {
            string name = title.text;
            desk.Do(desk.Play.Bench.Remove(Shown), $"{name} is gone.");
        }
    }
}
