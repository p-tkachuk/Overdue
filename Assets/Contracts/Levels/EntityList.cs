using System;
using System.Collections;
using System.Collections.Generic;

namespace Overdue.Levels
{
    /// <summary>
    /// A level's entities by number. Finding one takes the logarithm of their count, and so does the step of a walk
    /// through them after something was removed.
    /// </summary>
    internal sealed class EntityList : IReadOnlyList<Entity>
    {
        private readonly List<Entity> entities = new List<Entity>();

        /// <summary>One above all numbers ever given, so that no number comes back.</summary>
        public int NextNumber { get; private set; }

        public int Count => entities.Count;

        public Entity this[int index] => entities[index];

        public Entity Find(int number)
        {
            int index = FirstFrom(number);
            return index < entities.Count && entities[index].Number == number ? entities[index] : null;
        }

        public void Add(Entity entity)
        {
            if (entity.Number < NextNumber)
            {
                throw new ArgumentException($"Number {entity.Number} comes after {NextNumber - 1}.", nameof(entity));
            }

            entities.Add(entity);
            NextNumber = entity.Number + 1;
        }

        public void Remove(Entity entity)
        {
            int index = FirstFrom(entity.Number);
            if (index < entities.Count && entities[index] == entity)
            {
                entities.RemoveAt(index);
            }
        }

        public IEnumerator<Entity> GetEnumerator()
        {
            int index = 0;
            while (index < entities.Count)
            {
                Entity entity = entities[index];
                yield return entity;
                // Where it stood something else may stand by now.
                bool isThere = index < entities.Count && entities[index] == entity;
                index = isThere ? index + 1 : FirstFrom(entity.Number + 1);
            }
        }

        IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

        // Where the first entity with this number or a higher one stands; the count when there is none.
        private int FirstFrom(int number)
        {
            int low = 0;
            int high = entities.Count;
            while (low < high)
            {
                int middle = low + (high - low) / 2;
                if (entities[middle].Number < number)
                {
                    low = middle + 1;
                }
                else
                {
                    high = middle;
                }
            }

            return low;
        }
    }
}
