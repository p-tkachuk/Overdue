using System.Numerics;
using Overdue.Levels;

namespace Overdue.Saves
{
    /// <summary>
    /// Makes the blocks of entities that no save had: what the first program needs to know of them, as they are at
    /// rest. What they do now is laid over that as over a block that a save had.
    /// </summary>
    internal sealed class NewEntityMaker
    {
        // The first program has no room for this number, or a higher one.
        private const int END_OF_NUMBERS = 2048;

        // What each of them has, whatever it is.
        private const int IN_USE = 1;
        private const int MARK = 65536;
        private const char OWN_LETTER = 'a';
        private const int OWN_NUMBER = 1;

        private readonly NewClasses classes;
        private readonly NewKinds kinds;

        /// <param name="sounds">Get those that the new ones make.</param>
        public NewEntityMaker(Level level, SoundNames sounds)
        {
            classes = new NewClasses(level, sounds);
            kinds = new NewKinds(level);
        }

        /// <summary>
        /// Whether one that no save had gets into the file. What is seen with somebody would lie there on its own, and
        /// what a script made would stand there beside the one that the script makes when it begins again.
        /// </summary>
        public static bool CanMake(Entity entity) =>
            entity.Look.SeenWith == null && !entity.IsOfScript && entity.Number < END_OF_NUMBERS;

        /// <returns>Its own block, and behind it that about how it walks if it can.</returns>
        public byte[] Make(Entity entity)
        {
            var block = new NewBlock(entity);
            WriteItself(entity, block.Numbers);
            NewWords.Write(block);
            if (entity.Kind == null)
            {
                NewWords.WriteLook(block);
                classes.Write(block);
            }
            else
            {
                kinds.Write(block);
            }

            return NewWalk.IsFor(entity.Kind)
                ? new BlockBuilder().Bytes(block.Bytes).Bytes(NewWalk.Make(entity)).ToArray() : block.Bytes;
        }

        /// <summary>Writes into a new block that it knows no other entity.</summary>
        public static void WriteNobody(Draft numbers)
        {
            for (int index = 0; index < NewPlaces.COUNT_OF_OTHERS; index++)
            {
                numbers.Whole(NewPlaces.OTHERS + index * Piece.NUMBER_SIZE, EntityBits.NOBODY);
            }
        }

        private static void WriteItself(Entity entity, Draft numbers)
        {
            numbers.Whole(EntityPlaces.NUMBER, entity.Number);
            numbers.Three(EntityPlaces.SCALE, Vector3.One);
            numbers.Three(EntityPlaces.PLACE, entity.Place);
            numbers.Three(EntityPlaces.PLACE_AGAIN, entity.Place);
            numbers.Three(EntityPlaces.THIRD_PLACE, entity.Place);
            numbers.Three(EntityPlaces.ANGLES, entity.Angles);
            numbers.Whole(NewPlaces.IS_IN_USE, IN_USE);
            numbers.Whole(EntityPlaces.STOPS, SavedNames.NumberOf(entity.Stops));
            numbers.Byte(EntityPlaces.OWN_LETTER, OWN_LETTER);
            numbers.Byte(EntityPlaces.OWN_NUMBER, OWN_NUMBER);
            if (entity.Look.Body != 0)
            {
                numbers.Field(EntityPlaces.MODEL, EntityPlaces.WORD_SIZE, Words.OfBody(entity.Look.Body));
            }

            numbers.Field(
                EntityPlaces.CLASS, EntityPlaces.WORD_SIZE,
                entity.Kind?.Name ?? Classes.NameInSave(entity.Words.Find(WordKeys.CLASS)));
            WriteNobody(numbers);
            numbers.Whole(NewPlaces.MARK, MARK);
            numbers.Three(EntityPlaces.LOWEST, entity.Lowest);
            numbers.Three(EntityPlaces.HIGHEST, entity.Highest);
            numbers.Three(EntityPlaces.BOX_SIZE, entity.Highest - entity.Lowest);
            EntitySpace.Write(entity, numbers);
        }
    }
}
