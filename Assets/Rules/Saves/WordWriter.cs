using Overdue.Basics;

namespace Overdue.Saves
{
    /// <summary>Writes the words of an entity into the fields that a save has for some of them.</summary>
    internal static class WordWriter
    {
        public static void Write(EntityChange change)
        {
            foreach ((int at, string key) in EntityPlaces.WORDS)
            {
                Put(change, at, change.Now.Words.Find(key));
            }

            // A train has something else in this field.
            if (change.Class != Classes.TRAIN)
            {
                WriteTarget(change);
            }

            double pause = LeadingNumber.Of(change.Now.Words.Find(WordKeys.WAIT));
            if (EntityWords.IsAnotherPause(pause, change.Saved))
            {
                change.Numbers.Number(EntityPlaces.WAIT, (float)pause);
            }
        }

        private static void WriteTarget(EntityChange change)
        {
            string target = change.Now.Words.Find(WordKeys.TARGET);
            if (target.Length > 0)
            {
                Put(change, EntityPlaces.TARGET, target);
                return;
            }

            // A line for the console and an empty field are read from a thing of the map that has both a line and a
            // target, when the target is gone. The line must not take its place then.
            if (change.Saved.Word(EntityPlaces.TARGET).Length > 0)
            {
                Put(change, EntityPlaces.TARGET, change.Now.Words.Find(WordKeys.COMMAND));
            }
        }

        private static void Put(EntityChange change, int at, string text)
        {
            if (text != change.Saved.Word(at))
            {
                change.Numbers.Field(at, EntityPlaces.WORD_SIZE, text);
            }
        }
    }
}
