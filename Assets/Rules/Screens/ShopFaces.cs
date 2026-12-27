using System.Collections.Generic;
using Overdue.Files;
using Overdue.Parties;
using Overdue.Shops;
using Overdue.Stories;

namespace Overdue.Screens
{
    /// <summary>
    /// The faces under the list, which show how a thing suits seven people. Each has a place of its own, which is empty
    /// when the party has no record of that one.
    /// </summary>
    internal sealed class ShopFaces
    {
        private const int LEFT = 30;
        private const int TOP = 403;
        private const int STEP = 40;

        // The last points of a face that count for the line of help, from its left side and top.
        private const int REACH = 32;

        // The box around them all.
        private const int BOX_RIGHT = 310;
        private const int BOX_TOP = 397;

        private static readonly IReadOnlyList<string> NAMES = new[]
        {
            "boots", "grumpos", "pal", "rho", "democratus", "stiletto", "paco",
        };

        private readonly IThings things;
        private readonly IGameRecords records;
        private readonly IGameTexts texts;
        private readonly Party party;
        private readonly Liking?[] likings = new Liking?[NAMES.Count];

        public ShopFaces(IThings things, IGameRecords records, IGameTexts texts, Party party)
        {
            this.things = things;
            this.records = records;
            this.texts = texts;
            this.party = party;
        }

        /// <summary>From now on they show how the thing of a line suits everybody.</summary>
        /// <param name="line">Null for none; then no face is there.</param>
        public void LookAt(ShopLine line)
        {
            GameRecord thing = line == null ? null : records.Find(line.Name);
            for (int place = 0; place < NAMES.Count; place++)
            {
                Member member = thing == null ? null : party.Find(NAMES[place]);
                likings[place] = member == null ? (Liking?)null : things.Likes(member, thing);
            }
        }

        public void Paint(in SidePen pen)
        {
            for (int place = 0; place < NAMES.Count; place++)
            {
                if (likings[place] is Liking liking)
                {
                    pen.Picture($"{NAMES[place]}_face{Look(liking)}", LEFT + STEP * place, TOP);
                }
            }
        }

        /// <summary>What the line of help says over a place of the screen; null when that is not among them.</summary>
        public string Help(int x, int y)
        {
            if (x < LEFT || x > BOX_RIGHT || y < BOX_TOP)
            {
                return null;
            }

            int place = (x - LEFT) / STEP;
            bool isOnFace = place < NAMES.Count && (x - LEFT) % STEP <= REACH && y >= TOP && y <= TOP + REACH;
            return !isOnFace ? texts.Text("FacesHint")
                : likings[place] is Liking liking ? texts.Text(Opinion(liking), Capital(NAMES[place]))
                : texts.Text("FaceBoxHint");
        }

        // The last letter of the picture's name.
        private static char Look(Liking liking) => liking switch
        {
            Liking.Better => 'h',
            Liking.Worse => 'a',
            Liking.CannotWear => 'b',
            _ => 'n',
        };

        private static string Opinion(Liking liking) => liking switch
        {
            Liking.Better => "FaceLikesIt",
            Liking.Worse => "FaceDislikesIt",
            Liking.CannotWear => "FaceCannotUseIt",
            _ => "FaceThinksItOk",
        };

        private static string Capital(string name) => char.ToUpperInvariant(name[0]) + name.Substring(1);
    }
}
