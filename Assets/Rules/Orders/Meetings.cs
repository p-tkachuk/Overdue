using System.Collections.Generic;
using Overdue.Asking;
using Overdue.Levels;
using Overdue.Stories;

namespace Overdue.Orders
{
    /// <summary>Runs the entries that wait for two classes to meet. The map itself stands here as null.</summary>
    internal sealed class Meetings
    {
        private const string MAP_CLASS = "worldspawn";

        // The variables of the story that name the two, by the order of their classes in the pair.
        private const string FIRST = "collideA";
        private const string SECOND = "collideB";

        private readonly Level level;
        private readonly Story story;
        private readonly IRequests requests;

        public Meetings(Level level, Story story, IRequests requests)
        {
            this.level = level;
            this.story = story;
            this.requests = requests;
        }

        /// <summary>Whether somebody is still in the level. The map always is.</summary>
        public bool IsThere(Entity who) => who == null || level.Find(who.Number) == who;

        /// <summary>
        /// Two have met: runs the entries for their classes, in the order in which they were named, until one of the
        /// two is gone.
        /// </summary>
        public void Meet(Entity one, Entity other)
        {
            // An entry can name further ones, and take either of the two away.
            IList<ClassPair> pairs = story.Pairs;
            for (int index = 0; index < pairs.Count && IsThere(one) && IsThere(other); index++)
            {
                ClassPair pair = pairs[index];
                if (IsOf(one, pair.First) && IsOf(other, pair.Second))
                {
                    Run(pair, one, other);
                }
                else if (IsOf(other, pair.First) && IsOf(one, pair.Second))
                {
                    Run(pair, other, one);
                }
            }
        }

        private static bool IsOf(Entity who, string className) =>
            who == null ? StoryWords.IsSame(className, MAP_CLASS) : who.Says(EntityWords.CLASS, className);

        private void Run(ClassPair pair, Entity first, Entity second)
        {
            story.Variables.Set(FIRST, first?.Number ?? Others.WORLD);
            story.Variables.Set(SECOND, second?.Number ?? Others.WORLD);
            requests.RunEntry(pair.Entry);
        }
    }
}
