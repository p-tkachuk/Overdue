using System;
using System.Globalization;
using Overdue.Stories;

namespace Overdue.Saves
{
    /// <summary>In a save a quest is a thing: what is known of it are values of the thing's own.</summary>
    internal static class SavedQuest
    {
        private const string DONE = "quest_completed";

        // The keys of its parts, with their numbers behind it from 0 on.
        private const string PART = "quest_child";

        public static Quest Read(Thing thing)
        {
            var quest = new Quest(thing.Name) { IsDone = thing.Find(DONE) is OwnValue done && done.Whole != 0 };
            foreach (OwnValue value in thing.Own)
            {
                if (value.Kind == OwnKind.Text && value.Key.StartsWith(PART, StringComparison.OrdinalIgnoreCase))
                {
                    quest.Parts.Add(value.Text);
                }
            }

            return quest;
        }

        public static Thing Write(Quest quest)
        {
            var thing = new Thing(quest.Name);
            thing.Own.Add(new OwnValue(DONE, quest.IsDone ? 1 : 0));
            for (int index = 0; index < quest.Parts.Count; index++)
            {
                string key = PART + index.ToString(CultureInfo.InvariantCulture);
                thing.Own.Add(new OwnValue(key, quest.Parts[index]));
            }

            return thing;
        }
    }
}
