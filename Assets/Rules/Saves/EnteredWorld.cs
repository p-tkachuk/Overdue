using System.Collections.Generic;
using System.Numerics;
using Overdue.Levels;

namespace Overdue.Saves
{
    /// <summary>Makes the block of the world for a level that comes from no save.</summary>
    internal static class EnteredWorld
    {
        // What every world has.
        private const int ALWAYS_ONE = 8;
        private const int THE_MARK = 64;
        private const int IN_USE = 1;
        private const string NAME = "worldspawn";

        // The world is a body, whatever the program says of it.
        private const Stops STOPS = Stops.Body;

        private const string FOG = "fog";

        private static readonly Vector3 USUAL_ANGLES = new Vector3(45f, 120f, 0f);

        /// <returns>With its head.</returns>
        public static byte[] Make(Entity world)
        {
            var block = new NewBlock(world);
            Draft numbers = block.Numbers;
            NewWords.Write(block);
            NewWords.WriteLook(block);
            numbers.Whole(ALWAYS_ONE, 1);
            numbers.Three(EntityPlaces.LIGHTING_COLOR, ColorOf(world.Words));
            numbers.Three(EntityPlaces.ANGLES, AnglesOf(world.Words));
            numbers.Whole(NewPlaces.GROUND_BITS, THE_MARK);
            numbers.Whole(NewPlaces.IS_IN_USE, IN_USE);
            numbers.Whole(EntityPlaces.STOPS, SavedNames.NumberOf(STOPS));

            // The field that has the model of others.
            numbers.Field(EntityPlaces.MODEL, EntityPlaces.WORD_SIZE, block.Text(FOG));
            numbers.Field(EntityPlaces.CLASS, EntityPlaces.WORD_SIZE, NAME);
            NewEntityMaker.WriteNobody(numbers);
            return block.Bytes;
        }

        private static Vector3 ColorOf(IReadOnlyDictionary<string, string> words)
        {
            float One(string key) => words.Find(key).Length > 0 ? (float)words.Number(key) : 1f;
            return words.Find(WordKeys.COLOR).Length > 0
                ? words.Three(WordKeys.COLOR)
                : new Vector3(One(WordKeys.RED), One(WordKeys.GREEN), One(WordKeys.BLUE));
        }

        private static Vector3 AnglesOf(IReadOnlyDictionary<string, string> words)
        {
            if (words.Find(WordKeys.ANGLES).Length > 0)
            {
                return words.Three(WordKeys.ANGLES);
            }

            return words.Find(WordKeys.ANGLE).Length > 0
                ? new Vector3(0f, (float)words.Number(WordKeys.ANGLE), 0f) : USUAL_ANGLES;
        }
    }
}
