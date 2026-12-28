using System.Globalization;
using Overdue.Files;
using Overdue.Parties;
using Overdue.Stories;

namespace Overdue.Battles
{
    /// <summary>What is told of one of the party: how he will be when he has got the experience.</summary>
    internal sealed class ResultMember
    {
        // From here on the number needs all the room.
        private const int GREAT_EXPERIENCE = 999_999;

        public ResultMember(Member member, int gain, IMembers members, IGameTexts texts)
        {
            int experience = member.Experience + gain;
            NewLevel = members.LevelAt(experience);
            Rises = NewLevel > member.Level;

            Name = member.Name;
            Face = ResultLook.FaceOf(member.Name);
            Level = texts.Text("BootyLevel", NewLevel);
            Experience = experience < GREAT_EXPERIENCE ? texts.Text("BootyXp", experience) : Write(experience);
            Gain = Write(gain);
            Missing = Write(members.ExperienceAt(NewLevel + 1) - experience);
            Line = texts.Text(Rises ? "GainsXpLevelUp" : "GainsXp", member.Name, gain);
        }

        public int NewLevel { get; }

        /// <summary>Whether that is a higher one than he has.</summary>
        public bool Rises { get; }

        public string Name { get; }

        /// <summary>The path of its picture.</summary>
        public string Face { get; }

        /// <summary>These are the texts on his plate.</summary>
        public string Level { get; }

        public string Experience { get; }

        public string Gain { get; }

        /// <summary>What he still needs for the level after the new one.</summary>
        public string Missing { get; }

        /// <summary>What the first page says of him.</summary>
        public string Line { get; }

        private static string Write(int number) => number.ToString(CultureInfo.InvariantCulture);
    }
}
