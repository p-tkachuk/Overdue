using Overdue.Settings;

namespace Overdue.Saves
{
    /// <summary>The block that says what the keys do.</summary>
    internal static class SavedKeys
    {
        private const int SETS = 4;
        private const int KEYS = 256;

        /// <summary>The block with its head.</summary>
        public static byte[] Write(IKeys keys)
        {
            var block = new BlockBuilder();
            for (int set = 0; set < SETS; set++)
            {
                for (int key = 0; key < KEYS; key++)
                {
                    string line = keys.Line(set, key);
                    if (string.IsNullOrEmpty(line))
                    {
                        block.Byte(0);
                    }
                    else
                    {
                        block.Byte(1).Text(line);
                    }
                }
            }

            return block.Whole(keys.InUse).ToBlock(BlockKinds.KEYS);
        }
    }
}
