using Overdue.Levels;

namespace Overdue.Saves
{
    /// <summary>The block of an entity that had none, while it is written, beside what its words say.</summary>
    internal sealed class NewBlock
    {
        public NewBlock(Entity entity)
        {
            Entity = entity;
            Class = Classes.Of(entity);
            Flags = entity.Words.Whole(WordKeys.FLAGS);
            Bytes = BlockBuilder.Empty(BlockKinds.ENTITY, EntityPlaces.SIZE);
            Numbers = new Draft(Bytes, Block.HEAD_SIZE);
        }

        /// <summary>It is only read.</summary>
        public Entity Entity { get; }

        /// <summary>Its class in small letters.</summary>
        public string Class { get; }

        /// <summary>What its word for them says, see <see cref="FlagBits"/>.</summary>
        public int Flags { get; }

        /// <summary>The block with its head.</summary>
        public byte[] Bytes { get; }

        /// <summary>To write into it, by the <see cref="EntityPlaces"/> and the <see cref="NewPlaces"/>.</summary>
        public Draft Numbers { get; }

        /// <summary>Whether any of some bits is set in the flags.</summary>
        public bool HasFlag(int bits) => (Flags & bits) != 0;

        public bool Has(string key) => Text(key).Length > 0;

        public string Text(string key) => Entity.Words.Find(key);

        /// <summary>The number of a word; 0 for none.</summary>
        public double Number(string key) => Entity.Words.Number(key);

        /// <summary>The same, but another one instead of 0.</summary>
        public float Number(string key, float usual) => Entity.Words.Number(key, usual);

        public int Whole(string key) => Entity.Words.Whole(key);

        public int Whole(string key, int usual) => Whole(key) is int number && number != 0 ? number : usual;
    }
}
