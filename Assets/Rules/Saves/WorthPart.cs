using System;
using System.Collections.Generic;
using System.Linq;
using Overdue.Basics;
using Overdue.Levels;
using Overdue.Stories;

namespace Overdue.Saves
{
    /// <summary>
    /// What experience is worth: nine blocks, a name and eight numbers. All are made from one stretch of bytes, into
    /// which the name is written first and then one number after the other. So what an older name has left there stands
    /// in each of them.
    /// </summary>
    internal sealed class WorthPart : IStoryPart
    {
        // Where the stretch begins in a block, behind the byte that says what the block is about.
        private const int STRETCH = 1;

        private const int STRETCH_SIZE = 257;

        // It stands at the beginning of the stretch, as a number does in the other blocks.
        private const int NAME_SIZE = 256;

        // The blocks by their first byte, in the order of the file.
        private enum About
        {
            Name = 1,
            Master = 2,
            Levels = 3,
            Experience = 4,
            BattlesPart = 5,
            MonsterShares = 6,
            QuestShares = 7,
            PerMonsterShare = 8,
            PerQuestShare = 9,
        }

        public (uint Module, uint Kind) Kind => BlockKinds.WORTH;

        public Action<Story> Read(IReadOnlyList<Piece> contents)
        {
            foreach (Piece content in contents)
            {
                FormatGuard.Require(
                    content.Length == STRETCH + STRETCH_SIZE, "What experience is worth has not its size in the save.");
                FormatGuard.Require(
                    content.Byte(0) >= (int)About.Name && content.Byte(0) <= (int)About.PerQuestShare,
                    "The save has something about experience that nobody knows.");
            }

            return story =>
            {
                foreach (Piece content in contents)
                {
                    Read((About)content.Byte(0), content.From(STRETCH), story.Worth);
                }
            };
        }

        public IEnumerable<byte[]> Write(Story story, Level level)
        {
            LevelWorth worth = story.Worth;
            var stretch = new byte[STRETCH_SIZE];
            worth.Unread?.CopyTo(stretch, 0);
            WriteName(worth.Name, stretch);
            var blocks = new List<byte[]> { Block(About.Name, stretch) };
            for (About about = About.Master; about <= About.PerQuestShare; about++)
            {
                new Draft(stretch, 0).Number(0, NumberOf(about, worth));
                blocks.Add(Block(about, stretch));
            }

            return blocks;
        }

        private static byte[] Block(About about, byte[] stretch) =>
            new BlockBuilder().Byte((int)about).Bytes(stretch).ToArray();

        // What stands behind its 0 stays there.
        private static void WriteName(string name, byte[] stretch)
        {
            byte[] letters = GameText.ENCODING.GetBytes(name ?? string.Empty);
            int length = Math.Min(letters.Length, NAME_SIZE - 1);
            Array.Copy(letters, stretch, length);
            stretch[length] = 0;
        }

        private static void Read(About about, Piece stretch, LevelWorth worth)
        {
            switch (about)
            {
                case About.Name:
                    string name = stretch.Field(0, NAME_SIZE);
                    byte[] bytes = stretch.Copy();
                    worth.Name = name.Length > 0 ? name : null;
                    worth.Unread = bytes.Any(one => one != 0) ? bytes : null;
                    break;
                case About.Master:
                    worth.Master = stretch.Number(0);
                    break;
                case About.Levels:
                    worth.Levels = stretch.Number(0);
                    break;
                case About.Experience:
                    worth.Experience = stretch.Number(0);
                    break;
                case About.BattlesPart:
                    worth.BattlesPart = stretch.Number(0);
                    break;
                case About.MonsterShares:
                    worth.MonsterShares = stretch.Number(0);
                    break;
                case About.QuestShares:
                    worth.QuestShares = stretch.Number(0);
                    break;
                case About.PerMonsterShare:
                    worth.PerMonsterShare = stretch.Number(0);
                    break;
                case About.PerQuestShare:
                    worth.PerQuestShare = stretch.Number(0);
                    break;
            }
        }

        private static float NumberOf(About about, LevelWorth worth) => about switch
        {
            About.Master => worth.Master,
            About.Levels => worth.Levels,
            About.Experience => worth.Experience,
            About.BattlesPart => worth.BattlesPart,
            About.MonsterShares => worth.MonsterShares,
            About.QuestShares => worth.QuestShares,
            About.PerMonsterShare => worth.PerMonsterShare,
            About.PerQuestShare => worth.PerQuestShare,
            _ => 0f,
        };
    }
}
