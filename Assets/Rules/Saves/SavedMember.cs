using System.IO;
using System.Numerics;
using Overdue.Basics;
using Overdue.Stories;

namespace Overdue.Saves
{
    /// <summary>Reads and writes all that a save has about a member of the party.</summary>
    internal static class SavedMember
    {
        private const int PLACE_SIZE = 3 * Piece.NUMBER_SIZE;

        /// <exception cref="InvalidDataException">It is not as it should be, or ends before.</exception>
        public static Member Read(PieceReader reader)
        {
            var member = new Member(reader.Text());
            SavedThing.ReadAll(reader, member.Worn);
            FormatGuard.Require(reader.Whole() == SavedFigures.SIZE, "The figures of a member have not their size.");
            SavedFigures.Read(reader.Take(SavedFigures.SIZE), member);
            for (int left = reader.Count(); left > 0; left--)
            {
                member.Skills.Add(reader.Text());
            }

            for (int left = reader.Count(); left > 0; left--)
            {
                string name = reader.Text();
                member.WorldSkills.Add(new WorldSkill(name, reader.Number()));
            }

            member.Place = reader.Take(PLACE_SIZE).Three(0);
            return member;
        }

        /// <param name="place">Where he stands now. The record can say something else.</param>
        public static void Write(BlockBuilder block, Member member, Vector3 place)
        {
            block.Text(member.Name);
            SavedThing.WriteAll(block, member.Worn);
            block.Whole(SavedFigures.SIZE).Bytes(SavedFigures.Write(member)).Whole(member.Skills.Count);
            foreach (string skill in member.Skills)
            {
                block.Text(skill);
            }

            block.Whole(member.WorldSkills.Count);
            foreach (WorldSkill skill in member.WorldSkills)
            {
                block.Text(skill.Name).Number(skill.Level);
            }

            block.Number(place.X).Number(place.Y).Number(place.Z);
        }
    }
}
