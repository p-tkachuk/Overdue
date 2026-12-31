using System.Collections.Generic;
using Overdue.Settings;

namespace Overdue.Dialogs
{
    /// <summary>
    /// Mends what was read from a file as the player has chosen. Each mend knows the entries that it is for, and
    /// changes nothing in another file.
    /// </summary>
    internal static class AllMends
    {
        /// <param name="name">That of the file.</param>
        /// <param name="read">All that was read from it.</param>
        public static void Apply(string name, List<Entry> read, Choices choices)
        {
            var file = new MendedFile(name, read);
            if (choices.MendsTowerDoor)
            {
                TowerDoorMend.Apply(name, read);
            }

            if (choices.MendsBlockedWays)
            {
                LiftPlaceMend.Apply(file);
            }

            if (choices.MendsMisspeltAnswers)
            {
                AnswerMend.Apply(read);
            }

            if (choices.MendsQuests)
            {
                PeopleMend.Apply(file);
                BurgomasterMend.Apply(file);
            }

            if (choices.MendsGoals)
            {
                GoalMend.Apply(file);
            }

            if (choices.MendsBracelet)
            {
                BraceletMend.Apply(file);
            }

            if (choices.MendsMessages)
            {
                PrizeMend.Apply(file);
                SkillPanelMend.Apply(file);
                CaptionMend.Apply(file);
            }

            if (choices.MendsSceneMusic)
            {
                MusicLineMend.Apply(read);
            }

            if (choices.MendsMissingSounds)
            {
                ArrivalSoundMend.Apply(file);
                LiftWindowMend.Apply(file);
            }

            if (choices.TellsOfGifts)
            {
                GiftMessageMend.Apply(file);
            }
        }
    }
}
