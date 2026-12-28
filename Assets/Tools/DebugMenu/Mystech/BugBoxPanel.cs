using System.Collections.Generic;
using System.Linq;
using Overdue.Stories;
using Overdue.Tools.Interface;
using UnityEngine;
using UnityEngine.UI;
using static Overdue.Tools.Interface.Style;

namespace Overdue.Tools.DebugMenu
{
    /// <summary>The petals and the box: a row for each kind of bugs, and below them the nodes of the one chosen.</summary>
    internal sealed class BugBoxPanel
    {
        private const float PAD = DebugPage.PAD;
        private const float ROWS_TOP = 92f;
        private const float ROW_STEP = 56f;
        private const float CELL_STEP = 55f;
        private const float NAME_WIDTH = 142f;

        // As far as the slider of the petals goes. More can be typed.
        private const int USUAL_PETALS = 99;

        private readonly DebugDesk desk;
        private readonly MystechChoice choice;
        private readonly NumberRow petals;
        private readonly (Text Name, DebugButton Add)[] rows = new (Text, DebugButton)[BugChanges.RowCount];
        private readonly BugCell[,] cells = new BugCell[BugChanges.RowCount, BugBox.PLACES];
        private readonly BugComposer composer;

        public BugBoxPanel(DebugDesk desk, DebugKit kit, Transform parent, float left, MystechChoice choice)
        {
            this.desk = desk;
            this.choice = choice;
            float width = DebugPage.WIDTH - left;
            RectTransform panel = kit.Panel(parent, left, 0f, width, DebugPage.HEIGHT, PANEL);
            kit.Heading(panel, "PETALS AND BUGS", PAD, 10f, 300f);
            kit.Button(
                panel, "Empty the box", width - PAD - 132f, 8f, 130f, "Deletes every bug that sits in no device.",
                () => desk.Do(desk.Play.Box.DeleteFree(), "The free bugs are gone."), 28f, 14);
            kit.Button(
                panel, "Fill the box", width - PAD - 260f, 8f, 120f, "Puts bugs with many nodes on every free place.",
                () => desk.Do(desk.Play.Box.Fill(), "The box is full."), 28f, 14);
            petals = new NumberRow(
                kit, panel, PAD, 40f, width - 2f * PAD, "Petals", "The petals that the party has.", 1,
                wanted => desk.Do(desk.Play.Goods.SetPetals(wanted), null));
            for (int row = 0; row < rows.Length; row++)
            {
                BuildRow(kit, panel, row);
            }

            composer = new BugComposer(desk, kit, panel, width, ROWS_TOP + rows.Length * ROW_STEP + 8f, choice);
        }

        public void Begin() => composer.Begin();

        public void Show()
        {
            int held = desk.Play.Party.Count(BugBox.PETAL);
            petals.Show(held, 0, Mathf.Max(USUAL_PETALS, held), $"up to {GoodsChanges.MOST_OF_ONE}");
            for (int row = 0; row < rows.Length; row++)
            {
                int kind = BugChanges.KindAt(row);
                IList<BoxedBug> bugs = desk.Play.Box.Of(kind);
                rows[row].Name.text = desk.Play.Box.NameOf(kind);
                rows[row].Name.color = Color.Lerp(BugColors.OfKind(kind), TEXT, 0.35f);
                rows[row].Add.IsEnabled = desk.Play.Box.HasRoomFor(kind);
                for (int place = 0; place < BugBox.PLACES; place++)
                {
                    BoxedBug bug = place < bugs.Count ? bugs[place] : null;
                    Thing holder = bug == null ? null : desk.Play.Box.HolderOf(bug);
                    cells[row, place].Show(
                        bug?.Bug, bug != null && bug == choice.Bug, holder != null,
                        bug == null ? "A free place." : Describe(bug.Bug, holder));
                }
            }

            composer.Show();
        }

        private void BuildRow(DebugKit kit, Transform panel, int row)
        {
            int kind = BugChanges.KindAt(row);
            float top = ROWS_TOP + row * ROW_STEP;
            Text name = kit.Label(panel, string.Empty, 15, TEXT, PAD, top, NAME_WIDTH, BugCell.SIZE);
            DebugButton add = kit.Button(
                panel, "+", PAD + NAME_WIDTH, top + 10f, 30f, "Adds one with the nodes that are lit below.",
                () => desk.Do(
                    desk.Play.Box.Add(kind, composer.NewNodes), $"The box has a new {desk.Play.Box.NameOf(kind)}."),
                30f, 18);
            rows[row] = (name, add);
            for (int index = 0; index < BugBox.PLACES; index++)
            {
                int place = index;
                cells[row, index] = new BugCell(
                    kit, panel, PAD + NAME_WIDTH + 40f + index * CELL_STEP, top, () => Pick(kind, place));
            }
        }

        // The one that is chosen already is let go.
        private void Pick(int kind, int place)
        {
            BoxedBug bug = desk.Play.Box.Of(kind)[place];
            choice.Bug = bug == choice.Bug ? null : bug;
            desk.Invalidate();
        }

        private string Describe(Bug bug, Thing holder) =>
            $"{desk.Play.Box.NameOf(bug.Kind)}, {bug.Count} {(bug.Count == 1 ? "node" : "nodes")}: "
            + string.Join(", ", Enumerable.Range(0, Bug.NODES).Where(bug.Has).Select(BugColors.NameOf))
            + (holder == null ? "." : $". It sits in {desk.Play.Things.ShownName(holder)}.") + " Click to choose it.";
    }
}
