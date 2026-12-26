using System.Linq;
using Overdue.Stories;

namespace Overdue.Saves
{
    /// <summary>The figures of a member: a row of numbers, each at its place.</summary>
    internal static class SavedFigures
    {
        /// <summary>How many bytes it has.</summary>
        public const int SIZE = 92;

        private const int MIGHT = 0;
        private const int AGILITY = 4;
        private const int WISDOM = 8;

        // How far behind these three they stand a second time.
        private const int AGAIN = 12;

        private const int EXPERIENCE = 24;
        private const int LEVEL = 28;
        private const int MOST_HEALTH = 32;
        private const int HEALTH = 36;
        private const int MOST_NRG = 40;
        private const int NRG = 44;
        private const int MOST_BOUGE = 48;
        private const int BOUGE = 52;
        private const int SHIELDS = 64;
        private const int MOST_SHIELDS = 68;
        private const int NRG_AT_ONCE = 72;
        private const int BODY_BONUS = 80;
        private const int MIND_BONUS = 84;

        // Whole numbers of which nobody knows what they are. They lie in Member.Unread one behind the other.
        private static readonly int[] UNKNOWN = { 56, 60, 76, 88 };

        /// <param name="figures">Has its size.</param>
        /// <param name="member">Gets them.</param>
        public static void Read(Piece figures, Member member)
        {
            member.Attributes =
                new Attributes(figures.Number(MIGHT), figures.Number(AGILITY), figures.Number(WISDOM));
            member.Experience = figures.Whole(EXPERIENCE);
            member.Level = figures.Whole(LEVEL);
            member.ToldLevel = member.Level;
            member.MostHealth = figures.Number(MOST_HEALTH);
            member.Health = figures.Number(HEALTH);
            member.MostNrg = figures.Number(MOST_NRG);
            member.Nrg = figures.Number(NRG);
            member.MostBouge = figures.Number(MOST_BOUGE);
            member.Bouge = figures.Number(BOUGE);
            member.Shields = figures.Whole(SHIELDS);
            member.MostShields = figures.Whole(MOST_SHIELDS);
            member.NrgAtOnce = figures.Whole(NRG_AT_ONCE);
            member.BodyBonus = figures.Whole(BODY_BONUS);
            member.MindBonus = figures.Whole(MIND_BONUS);
            member.Unread = UNKNOWN.Any(at => figures.Whole(at) != 0)
                ? UNKNOWN.SelectMany(at => figures.Part(at, Piece.NUMBER_SIZE).Copy()).ToArray() : null;
        }

        public static byte[] Write(Member member)
        {
            var bytes = new byte[SIZE];
            var figures = new Draft(bytes, 0);
            WriteAttributes(figures, member.Attributes, 0);
            WriteAttributes(figures, member.Attributes, AGAIN);
            figures.Whole(EXPERIENCE, member.Experience);
            figures.Whole(LEVEL, member.Level);
            figures.Number(MOST_HEALTH, member.MostHealth);
            figures.Number(HEALTH, member.Health);
            figures.Number(MOST_NRG, member.MostNrg);
            figures.Number(NRG, member.Nrg);
            figures.Number(MOST_BOUGE, member.MostBouge);
            figures.Number(BOUGE, member.Bouge);
            figures.Whole(SHIELDS, member.Shields);
            figures.Whole(MOST_SHIELDS, member.MostShields);
            figures.Whole(NRG_AT_ONCE, member.NrgAtOnce);
            figures.Whole(BODY_BONUS, member.BodyBonus);
            figures.Whole(MIND_BONUS, member.MindBonus);
            if (member.Unread != null)
            {
                var unread = new Piece(member.Unread, 0, member.Unread.Length);
                for (int index = 0; index < UNKNOWN.Length; index++)
                {
                    figures.Whole(UNKNOWN[index], unread.Whole(index * Piece.NUMBER_SIZE));
                }
            }

            return bytes;
        }

        private static void WriteAttributes(Draft figures, Attributes attributes, int behind)
        {
            figures.Number(MIGHT + behind, attributes.Might);
            figures.Number(AGILITY + behind, attributes.Agility);
            figures.Number(WISDOM + behind, attributes.Wisdom);
        }
    }
}
