using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Overdue.Painting;
using Overdue.Showing;

namespace Overdue.Menus
{
    /// <summary>
    /// One of the three columns on the page of the games. The player chooses it by pointing at it; before that its
    /// controls are not seen, but can get the keys.
    /// </summary>
    internal abstract class GamesColumn
    {
        /// <summary>The picture of a shade.</summary>
        protected const string SHADE = "fs_alphasquare";

        private const int TOP = 30, WIDTH = 120, HEIGHT = 220;

        private readonly PanelColumn look;

        // Whether the line that opened the menu wants another column.
        private bool isShut;

        /// <param name="name">The name of the text on it.</param>
        /// <param name="picture">Which of the moving pictures it has.</param>
        protected GamesColumn(GamesTools tools, GamesSheet sheet, int left, string name, int picture)
        {
            Tools = tools;
            Sheet = sheet;
            look = new PanelColumn
            {
                From = new Vector2(left, TOP), Size = new Vector2(WIDTH, HEIGHT), Name = tools.Text(name),
                Picture = picture,
            };
            Cover = new PushButton(left, TOP)
            {
                Width = WIDTH, Height = HEIGHT, IsUnseen = true, NeverHasKeys = true,
            };
        }

        /// <summary>The button over all of it that is there to be pointed at, until it is chosen.</summary>
        public PushButton Cover { get; }

        /// <summary>What is in it.</summary>
        public abstract IReadOnlyList<Control> Controls { get; }

        /// <summary>Whether it cannot be used now.</summary>
        public bool IsDim => isShut || WhyNot != null;

        /// <summary>Why it cannot be used, whatever the line wants; null when it can.</summary>
        public virtual string WhyNot => null;

        /// <summary>Which control a key of another column leads to; null to pass it over.</summary>
        public abstract Control Entry { get; }

        /// <summary>The same for a player who comes from outside the page.</summary>
        public virtual Control EntryFromOutside => Entry;

        protected GamesTools Tools { get; }

        protected GamesSheet Sheet { get; }

        /// <summary>What belongs to this opening of the menu.</summary>
        protected GamesVisit Visit { get; private set; }

        protected Vector2 From => look.From;

        protected Vector2 Size => look.Size;

        public void Open(GamesVisit visit) => (Visit, isShut) = (visit, false);

        /// <summary>It is dim until the menu opens again.</summary>
        public void Shut() => isShut = true;

        public void Choose(bool isChosen)
        {
            look.IsChosen = isChosen;
            Cover.IsHidden = isChosen;
            foreach (Control control in Controls)
            {
                control.IsUnseen = control.IsDim = !isChosen;
            }
        }

        /// <summary>Has its buttons show the shade under their texts, or the texts alone.</summary>
        public void SetBacks(bool haveBack)
        {
            foreach (PushButton button in Controls.OfType<PushButton>())
            {
                button.HasBack = haveBack;
            }
        }

        public bool Has(Control control) => control != null && Controls.Contains(control);

        public void PaintFrame(List<Cutout> to, bool hasPicture)
        {
            look.IsDim = IsDim;
            Tools.Panels.Column(to, look, hasPicture);
        }

        public void PaintName(List<Cutout> to)
        {
            look.IsDim = IsDim;
            Tools.Panels.ColumnName(to, look);
        }

        /// <summary>Adds what is told of it on the sheet while it is chosen.</summary>
        /// <param name="isFancy">Whether the player wants more than plain pictures.</param>
        public abstract void PaintSheet(List<Cutout> to, bool isFancy);

        /// <summary>Has the keys up and down lead round among controls that stand below each other.</summary>
        protected static void LeadRound(IReadOnlyList<Control> controls)
        {
            for (int at = 0; at < controls.Count; at++)
            {
                controls[at].Ways = new Ways
                {
                    Up = controls[(at + controls.Count - 1) % controls.Count],
                    Down = controls[(at + 1) % controls.Count],
                };
            }
        }

        /// <summary>A button of which only the text and a shade under it are seen.</summary>
        protected static PushButton MakeButton(int left, int top, int width, int height)
        {
            string shade = GamesTools.PathOf(SHADE);
            return new PushButton(left, top)
            {
                Width = width, Height = height, IsStretched = true, Picture = shade, BrightPicture = shade,
                PressedPicture = shade, DimPicture = shade,
            };
        }
    }
}
