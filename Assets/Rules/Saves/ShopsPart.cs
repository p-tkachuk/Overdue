using System.Collections.Generic;
using System.Linq;
using Overdue.Basics;
using Overdue.Levels;
using Overdue.Stories;

namespace Overdue.Saves
{
    /// <summary>The shops that dialogs have made, with what they sell.</summary>
    internal sealed class ShopsPart : SinglePart
    {
        // The block begins with it.
        private const int MARK = 1495282175;

        public ShopsPart()
            : base(BlockKinds.SHOPS)
        {
        }

        public override IEnumerable<byte[]> Write(Story story, Level level)
        {
            var block = new BlockBuilder().Whole(MARK).Whole(story.Shops.All.Count);
            foreach (Shop shop in story.Shops.All)
            {
                SavedThing.WriteAll(block, shop.Things);
                string[] refused = shop.Refused.Take(byte.MaxValue).ToArray();
                block.Text(shop.Name).Byte(refused.Length);
                foreach (string type in refused)
                {
                    block.Text(type);
                }

                block.Whole(shop.Unread);
            }

            return new[] { block.ToArray() };
        }

        protected override void Read(PieceReader reader, Story story)
        {
            FormatGuard.Require(reader.Whole() == MARK, "The shops of the save do not begin as they should.");
            for (int left = reader.Count(); left > 0; left--)
            {
                story.Shops.All.Add(ReadShop(reader));
            }
        }

        private static Shop ReadShop(PieceReader reader)
        {
            // Its name comes only behind them.
            var things = new List<Thing>();
            SavedThing.ReadAll(reader, things);
            var shop = new Shop(reader.Text());
            foreach (Thing thing in things)
            {
                shop.Things.Add(thing);
            }

            for (int left = reader.Byte(); left > 0; left--)
            {
                shop.Refused.Add(reader.Text());
            }

            shop.Unread = reader.Whole();
            return shop;
        }
    }
}
