using Overdue.Holding;
using Overdue.Levels;
using Overdue.Movers;
using Overdue.Orders;
using Overdue.Particles;
using Overdue.Settings;
using Overdue.Showing;
using Overdue.Stories;
using Overdue.Talks;
using Overdue.Timing;
using Overdue.Walks;

namespace Overdue.Play
{
    /// <summary>
    /// The share of a tick and of a frame that is about who and what moves in the level by itself: movers, people who
    /// walk or fly, people who talk, and what the dialogs have told somebody to do.
    /// </summary>
    internal sealed class PeopleTurn
    {
        private readonly IMovers movers;
        private readonly IWalks walks;
        private readonly TalkSystem talks;
        private readonly IOrders orders;
        private readonly IAimOrders aim;

        // All null while there is no level.
        private Level level;
        private ITalksRun talking;
        private IAimOrdersRun aiming;

        public PeopleTurn(
            Parts parts, Requests requests, IMachine machine, IParticles particles, Shown shown, Clock clock,
            Holds holds, Choices choices)
        {
            movers = new MoverSystem(requests, machine, choices);
            walks = new Walkers(parts.Dice, requests, holds);
            talks = new TalkSystem(holds, parts.DialogCommands);
            orders = new OrderSystem(
                parts.Levels, parts.ModelLights, parts.Party.Members, parts.Settings, holds, requests,
                parts.DialogCommands, parts.ConsoleCommands, parts.Log);
            aim = new AimOrders(shown, clock, particles, requests, parts.DialogCommands, parts.Log);
        }

        /// <summary>Those who talk, for the windows of the dialogs.</summary>
        public ITalks Talks => talks;

        /// <summary>The movers of the level; null while there is none.</summary>
        public IMoversRun Moving { get; private set; }

        /// <summary>Who walks by ticks; null while there is no level.</summary>
        public IWalksRun Walking { get; private set; }

        /// <summary>What the dialogs have told somebody to do; null while there is no level.</summary>
        public IOrdersRun Ordering { get; private set; }

        /// <summary>Takes up what moves in a level. The leader comes after this, as he goes by it.</summary>
        public void Enter(Level entered)
        {
            level = entered;
            Moving = movers.Enter(entered);
            Walking = walks.Enter(entered, Moving);
        }

        /// <summary>
        /// Takes up who talks in the level, and brings in the party. Asked last, before the first entry of the dialogs.
        /// </summary>
        /// <param name="story">The one that is played; null for a level that is only looked at.</param>
        /// <param name="isNew">Whether nobody has been in the level yet. False for one of a save.</param>
        public void BringIn(Story story, bool isNew, LeaderTurn leader)
        {
            story ??= new Story();
            talking = talks.Enter(level, Walking, leader.Ahead);
            Ordering = orders.Enter(level, story, isNew, Moving, Walking, leader.View);
            aiming = aim.Enter(level, story);
        }

        /// <summary>See <see cref="IOrders.EndSplit"/>.</summary>
        public void EndSplit(Story story) => orders.EndSplit(story);

        /// <summary>To be asked when the windows of the dialogs are closed, as that ends their talks.</summary>
        public void Leave()
        {
            talks.Leave();
            orders.Leave();
            aim.Leave();
            level = null;
            Moving = null;
            Walking = null;
            talking = null;
            Ordering = null;
            aiming = null;
        }

        /// <summary>One tick: all that moves in one loop over the entities, each by the one who drives it.</summary>
        public void Tick()
        {
            talking.Tick();
            foreach (Entity entity in level.Entities)
            {
                switch (entity.Driver)
                {
                    case Driver.Mover:
                        Moving.Tick(entity);
                        break;
                    case Driver.Walk:
                        Walking.Tick(entity);
                        break;
                    case Driver.Flight:
                        aiming.Tick(entity);
                        break;
                }
            }
        }

        /// <summary>One frame, before the dialogs: what waited for somebody to be done runs.</summary>
        public void Frame() => Ordering.Frame();

        /// <summary>
        /// The leader has met somebody or something in this frame: what the dialogs have for that runs, and who stands
        /// in his way gives way.
        /// </summary>
        public void Meet(Entity met)
        {
            aiming.Meet(level.Leader, met);
            if (level.Leader != null && level.Find(met.Number) == met)
            {
                Walking.Push(met, level.Leader);
            }
        }
    }
}
