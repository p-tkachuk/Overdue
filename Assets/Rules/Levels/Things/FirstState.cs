using System.Collections.Generic;
using System.Numerics;
using Overdue.Maps;
using Overdue.Models;

namespace Overdue.Levels
{
    /// <summary>
    /// Gives the things of a map all that their own words and the game's table say: where they stand, their box, their
    /// look and their sound. Where that depends on others it comes later.
    /// </summary>
    internal sealed class FirstState
    {
        private const int IS_OUT = 1;

        private readonly Level level;
        private readonly KindLook kindLook;

        /// <param name="level">One that has its lamp.</param>
        public FirstState(Level level, IModelLights lights)
        {
            this.level = level;
            kindLook = new KindLook(lights, level.Lamp);
        }

        /// <param name="thing">One of the level. Lights have to come in the order of the map.</param>
        /// <param name="name">Its class.</param>
        public void Give(Entity thing, string name)
        {
            IReadOnlyDictionary<string, string> words = thing.Words;
            thing.PutAt(words.ReadVector(MapKeys.PLACE), words.ReadAngles());
            thing.Hum = Sounds.HumOf(words, name);
            if (thing.Kind != null)
            {
                kindLook.Give(thing);
            }
            else if (BodyLook.TryFind(words, level.Map, out int body))
            {
                // What a body writes as its angles is where it goes, not how it is turned.
                thing.PutAt(thing.Place, Vector3.Zero);
                BodyLook.Give(thing, name, body, level.Map);
            }
            else
            {
                PlainThings.Give(thing, name);
            }

            if (name == MapClasses.LIGHT)
            {
                SwitchLamp(words);
            }
        }

        // Several lights can belong to a lamp. The last one says whether it is out.
        private void SwitchLamp(IReadOnlyDictionary<string, string> light)
        {
            int lamp = light.ReadWhole(MapKeys.LAMP);
            if (lamp < Lights.FIRST_SWITCHED)
            {
                return;
            }

            if (light.HasFlag(IS_OUT))
            {
                level.Lights.Out.Add(lamp);
            }
            else
            {
                level.Lights.Out.Remove(lamp);
            }
        }
    }
}
