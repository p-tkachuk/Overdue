using Overdue.Stories;
using Overdue.Tools.Interface;
using UnityEngine;
using UnityEngine.UI;
using static Overdue.Tools.Interface.Style;

namespace Overdue.Tools.DebugMenu
{
    /// <summary>A hexagon whose nodes are lit by clicks: those of the bug chosen, or else those that a new one gets.</summary>
    internal sealed class BugComposer
    {
        private const float PAD = DebugPage.PAD;
        private const float NODE = 34f;
        private const float REACH = 48f;

        // What a new bug has before any is lit or put out.
        private const Nodes FIRST_NODES = Nodes.White | Nodes.Red | Nodes.Yellow;

        private readonly DebugDesk desk;
        private readonly MystechChoice choice;

        // Each lies over its node while that is not lit.
        private readonly GameObject[] covers = new GameObject[Bug.NODES];
        private readonly Text title;
        private readonly Text text;
        private readonly DebugButton delete;
        private readonly DebugButton letGo;

        public BugComposer(DebugDesk desk, DebugKit kit, Transform panel, float width, float top, MystechChoice choice)
        {
            this.desk = desk;
            this.choice = choice;
            Place(Shape("Divider", panel, LINE, null).rectTransform, PAD, top, width - 2f * PAD, 1f);
            var middle = new Vector2(PAD + REACH + NODE / 2f + 6f, top + (DebugPage.HEIGHT - top) / 2f);
            for (int node = 0; node < Bug.NODES; node++)
            {
                covers[node] = BuildNode(kit, panel, node, middle);
            }

            float left = middle.x + REACH + NODE / 2f + 26f;
            float textWidth = width - left - PAD;
            title = kit.Label(panel, string.Empty, 18, TEXT, left, top + 14f, textWidth, 26f, FontStyle.Bold);
            text = kit.Label(
                panel, string.Empty, 14, TEXT_MUTED, left, top + 42f, textWidth, 66f, alignment: TextAnchor.UpperLeft);
            float buttonTop = DebugPage.HEIGHT - PAD - 40f;
            delete = kit.Button(
                panel, "Delete this bug", left, buttonTop, 160f,
                "Takes the bug out of the device that it sits in, and out of the box.", Delete);
            letGo = kit.Button(
                panel, "Done", left + 170f, buttonTop, 90f, "Chooses no bug. Escape does too.", () =>
                {
                    choice.Bug = null;
                    desk.Invalidate();
                });
        }

        /// <summary>The nodes that a new bug gets.</summary>
        public Nodes NewNodes { get; private set; } = FIRST_NODES;

        public void Begin() => NewNodes = FIRST_NODES;

        public void Show()
        {
            BoxedBug bug = choice.Bug;
            Nodes lit = bug?.Bug.Nodes ?? NewNodes;
            for (int node = 0; node < covers.Length; node++)
            {
                covers[node].SetActive((lit & (Nodes)(1 << node)) == 0);
            }

            delete.IsShown = letGo.IsShown = bug != null;
            if (bug == null)
            {
                title.text = "A new bug";
                text.text = "Light the nodes that it is to have, then press + at its kind. Click a bug of the box to "
                    + "change it.";
                return;
            }

            Thing holder = desk.Play.Box.HolderOf(bug);
            title.text = desk.Play.Box.NameOf(bug.Bug.Kind);
            text.text = (holder == null ? "In the box. " : $"In {desk.Play.Things.ShownName(holder)}. ")
                + "Click its nodes to change them, or click a slot or a node of the device to put it there.";
        }

        private GameObject BuildNode(DebugKit kit, Transform panel, int node, Vector2 middle)
        {
            Vector2 place = HexGlyph.PlaceOf(node) * REACH;
            Image edge = Shape("Node", panel, BugColors.OfNode(node), kit.Circle, NODE / 2f);
            Place(edge.rectTransform, middle.x + place.x - NODE / 2f, middle.y - place.y - NODE / 2f, NODE, NODE);
            var button = edge.gameObject.AddComponent<Button>();
            DebugKit.Quiet(button);
            button.transition = Selectable.Transition.None;
            button.onClick.AddListener(() => Turn(node));
            kit.Help(edge.gameObject, node == 0
                ? "The white node. Every bug has it."
                : $"The {BugColors.NameOf(node)} node. Click to give it to the bug or to take it away.");
            Image cover = Shape("Off", edge.transform, FIELD, kit.Circle, NODE / 2f - 3f);
            Inset(cover.rectTransform, 3f);
            cover.raycastTarget = false;
            return cover.gameObject;
        }

        private void Turn(int node)
        {
            var turned = (Nodes)(1 << node);
            if (turned == Nodes.White)
            {
                return;
            }

            if (choice.Bug == null)
            {
                NewNodes ^= turned;
                desk.Invalidate();
                return;
            }

            desk.Do(desk.Play.Box.SetNodes(choice.Bug, choice.Bug.Bug.Nodes ^ turned), null);
        }

        private void Delete()
        {
            string name = desk.Play.Box.NameOf(choice.Bug.Bug.Kind);
            desk.Do(desk.Play.Box.Delete(choice.Bug), $"The {name} is gone.");
        }
    }
}
