using System.Collections.Generic;
using Overdue.Files;
using Overdue.Holding;
using Overdue.Menus;
using Overdue.Orders;
using Overdue.Painting;
using Overdue.Parties;
using Overdue.Showing;
using Overdue.Stories;
using Overdue.Timing;

namespace Overdue.Screens
{
    /// <summary>
    /// The screen of a shop: it opens when a dialog has opened one, shows what there is to buy and to sell, and has the
    /// player choose, trade and leave.
    /// </summary>
    public sealed class ShopScreen : IScreen
    {
        // The time is not among them: people walk and dialogs run on.
        private const Things HELD = Things.Keys | Things.Pointer | Things.Leader;

        private readonly IStoryOrders orders;
        private readonly IControlBoard board;
        private readonly IThings things;
        private readonly IGameRecords records;
        private readonly IGameTexts texts;
        private readonly Holds holds;
        private readonly Clock clock;
        private readonly ShopSounds sounds;
        private readonly SidePainter sides;
        private readonly HelpLine help;
        private Party party;

        // Both null while it is closed.
        private OpenShop shop;
        private ShopControls controls;

        /// <param name="orders">Says which shop is open, and is asked to leave it.</param>
        /// <param name="board">For this screen alone.</param>
        /// <param name="things">Says what people think of a thing.</param>
        public ShopScreen(
            IStoryOrders orders, IControlBoard board, IPainter painter, IPanels panels, IThings things,
            IGameRecords records, IGameTexts texts, IMachine machine, Holds holds, Clock clock, Pointer pointer)
        {
            this.orders = orders;
            this.board = board;
            this.things = things;
            this.records = records;
            this.texts = texts;
            this.holds = holds;
            this.clock = clock;
            sounds = new ShopSounds(machine);
            sides = new SidePainter(painter, panels, texts);
            help = new HelpLine(painter, texts, pointer);
        }

        public bool IsOpen => shop != null;

        public void Begin(Story story)
        {
            party = story.Party;

            // While it is closed, what the holder has is that of the menus.
            if (IsOpen)
            {
                Close();
            }
        }

        public void Press(string key, HeldKeys held)
        {
            if (!IsOpen || shop.Slide.IsWayOut)
            {
                return;
            }

            if (!controls.Offer(key, held))
            {
                shop.Press(key, held);
                controls.Refresh();
            }
        }

        public void Type(char letter)
        {
        }

        public void Frame()
        {
            if (!IsOpen)
            {
                board.Frame(false);
                if (orders.Shop != null)
                {
                    Open();
                }

                return;
            }

            // Somebody may have cleared them as a level was left.
            holds.Take(Holder.Menu, HELD);
            shop.Slide.MoveOn(clock.RealSeconds);
            if (shop.Slide.IsOut)
            {
                Close();

                // At the very end: it runs a dialog, which may want what was held, and may open the next shop.
                orders.LeaveShop();
                return;
            }

            controls.Frame();
        }

        public void Paint(List<Cutout> to)
        {
            if (!IsOpen)
            {
                return;
            }

            to.Add(Cutout.OverAll(ShopColors.BLACK));
            sides.Paint(to, shop, shop.Buying);
            sides.Paint(to, shop, shop.Selling);
            board.Paint(to);
            help.Paint(to, shop, controls);
        }

        private void Open()
        {
            holds.Take(Holder.Menu, HELD);
            shop = new OpenShop(orders.Shop, party, new ShopFaces(things, records, texts, party), sounds);
            controls = new ShopControls(board, shop, texts, sounds);
            sounds.Play(ShopSounds.COMES_OR_GOES);
        }

        private void Close()
        {
            board.Clear();
            shop = null;
            controls = null;
            holds.LetGo(Holder.Menu, HELD);
        }
    }
}
