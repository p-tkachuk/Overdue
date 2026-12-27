using Overdue.Parties;
using Overdue.Stories;

namespace Overdue.Battles
{
    /// <summary>
    /// Says how much better than usual somebody is, for his level. Usual is the mean of the seven characters and a
    /// monster. Only the plain attributes count, and not what gear and effects add to the figures.
    /// </summary>
    internal sealed class UsualFigures
    {
        private const string MONSTER = "monster";
        private const int CHARACTERS = 7;
        private const int ALL = CHARACTERS + 1;

        private readonly IMembers members;

        public UsualFigures(IMembers members)
        {
            this.members = members;
        }

        /// <summary>Below 0 for one who is worse.</summary>
        public float MightEdge(Fighter of) => Edge(of.Member).Might;

        public float BeatEdge(Fighter of)
        {
            Attributes edge = Edge(of.Member);
            return (edge.Might + edge.Agility) / 2f;
        }

        public float BlockEdge(Fighter of)
        {
            Attributes edge = Edge(of.Member);
            return (edge.Agility + edge.Wisdom) / 2f;
        }

        // For each attribute by itself. The mean of two is as far from usual as the two are in the mean.
        private Attributes Edge(Member member)
        {
            float might = 0f;
            float agility = 0f;
            float wisdom = 0f;
            for (int index = 0; index < ALL; index++)
            {
                Attributes one = members.AttributesAt(NameOf(index), member.Level);
                might += one.Might;
                agility += one.Agility;
                wisdom += one.Wisdom;
            }

            Attributes own = member.Attributes;
            return new Attributes(own.Might - might / ALL, own.Agility - agility / ALL, own.Wisdom - wisdom / ALL);
        }

        // Every name that is not a character's stands for a monster.
        private static string NameOf(int index) => index switch
        {
            0 => "Boots",
            1 => "Grumpos",
            2 => "PAL",
            3 => "Rho",
            4 => "Democratus",
            5 => "Stiletto",
            6 => "Paco",
            _ => MONSTER,
        };
    }
}
