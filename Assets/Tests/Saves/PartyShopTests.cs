using System.Linq;
using NUnit.Framework;
using Overdue.Stories;

namespace Overdue.Tests
{
    /// <summary>The shops that dialogs have made.</summary>
    internal sealed class PartyShopTests : SavedPartyTestBase
    {
        private static readonly (uint, uint, byte[]) BLOCK = PartyBlocks.Shops(
            2, 2, "Rope", 100, "Knife", 1, PartyBlocks.OWN, 1, 0, "oil", 3, "Chandler", (byte)2, "weapon", "aux", 12,
            0, "Empty Hall", (byte)0, 0);

        [Test]
        public void ShopsAreRead()
        {
            ShopStock shops = Read(BLOCK).Shops;

            Assert.That(shops.All.Select(one => (one.Name, one.Things.Count, one.Refused.Count, one.Unread)),
                Is.EqualTo(new[] { ("Chandler", 2, 2, 12), ("Empty Hall", 0, 0, 0) }));
            Shop chandler = shops.All[0];
            Assert.That(chandler.Things.Select(one => (one.Name, one.Count)), Is.EqualTo(new[] { ("Rope", 100), ("Knife", 1) }));
            Assert.That(chandler.Things[1].Find("oil").Whole, Is.EqualTo(3));
            Assert.That(chandler.Refused, Is.EqualTo(new[] { "weapon", "aux" }));
            Assert.That((shops.Active, chandler.Picture, chandler.Slogan), Is.EqualTo(((Shop)null, (string)null, (string)null)));
        }

        [Test]
        public void ShopsAreWritten()
        {
            var chandler = new Shop("Chandler") { Picture = "rope.tga", Slogan = "All that floats", Unread = 12 };
            chandler.Things.Add(new Thing("Rope", 100));
            chandler.Things.Add(new Thing("Knife"));
            chandler.Things[1].Own.Add(new OwnValue("oil", 3));
            chandler.Refused.Add("weapon");
            chandler.Refused.Add("aux");

            UnpackedSave written = Write(story =>
            {
                story.Shops.All.Add(chandler);
                story.Shops.All.Add(new Shop("Empty Hall"));
                story.Shops.Active = chandler;
            });

            Assert.That(Only(written, PartyBlocks.SHOPS), Is.EqualTo(BLOCK.Item3));
        }
    }
}
