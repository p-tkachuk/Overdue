using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Overdue.Painting;
using Overdue.Settings;
using Overdue.Showing;

namespace Overdue.Battles
{
    /// <summary>The small pictures of what is on somebody. There is room for three, one below the other.</summary>
    internal sealed class PlaqueEffects
    {
        private const string PICTURE = ScreenPictures.FOLDER + "icon_effect_", ENDING = ".tga";
        private const int LEFT = 64, TOP = 2, STEP = 20;

        // Those that have a picture. Of more than there is room for, those are seen that stand first here.
        private readonly string[] names =
        {
            "fatimascreen", "firefury", "stealth", "myssphere",
            "psyslave", "nuts", "winky", "bane", "burn", "freeze", "poison", "haste", "slow",
            "tractorhold", "yammer", "color_stun", "invulnerable", "regenerate", "see_hp",
            "prot_statuseffects", "prot_mind", "prot_physical", "prot_psyslave", "prot_nuts", "prot_winky", "prot_bane",
            "prot_burn", "prot_freeze", "prot_poison", "prot_slow", "deadish",
        };

        // Of these the game has the pictures too, but never shows them.
        private readonly HashSet<string> forgotten = new HashSet<string> { "nuts", "bane", "prot_bane", "haste" };

        private readonly string[] pictures;
        private readonly Dictionary<string, int> places = new Dictionary<string, int>();
        private readonly IPainter painter;
        private readonly Choices choices;

        // The places in the list of those that are painted now, the first one first.
        private readonly int[] seen = new int[3];

        public PlaqueEffects(IPainter painter, Choices choices)
        {
            this.painter = painter;
            this.choices = choices;
            pictures = names.Select(one => PICTURE + one + ENDING).ToArray();
            for (int at = 0; at < names.Length; at++)
            {
                places.Add(names[at], at);
            }
        }

        /// <param name="x">The left side of the plaque on the screen.</param>
        /// <param name="y">Its top.</param>
        public void Paint(List<Cutout> to, int x, int y, IList<EffectOn> effects)
        {
            int many = 0;
            for (int at = 0; at < effects.Count; at++)
            {
                string name = effects[at].Name;
                if (places.TryGetValue(name, out int place) && (choices.MendsBattles || !forgotten.Contains(name)))
                {
                    many = Insert(place, many);
                }
            }

            for (int at = 0; at < many; at++)
            {
                painter.Picture(
                    to, pictures[seen[at]], new Vector2(x + LEFT, y + TOP + STEP * at), null, Vector4.One);
            }
        }

        // Puts it where it belongs among those that are seen; the last one falls out when there is no room.
        private int Insert(int place, int many)
        {
            int at = many;
            while (at > 0 && seen[at - 1] > place)
            {
                if (at < seen.Length)
                {
                    seen[at] = seen[at - 1];
                }

                at--;
            }

            if (at == seen.Length)
            {
                return many;
            }

            seen[at] = place;
            return many == seen.Length ? many : many + 1;
        }
    }
}
