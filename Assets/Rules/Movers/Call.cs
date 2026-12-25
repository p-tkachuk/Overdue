using Overdue.Levels;

namespace Overdue.Movers
{
    /// <summary>Calls a train to a corner, when it is used.</summary>
    internal sealed class Call : Thing
    {
        private const string TRAIN = "target";
        private const string CORNER = "pathtarget";

        private readonly Surroundings around;
        private readonly string train;

        public Call(Entity entity, Surroundings around)
            : base(entity)
        {
            this.around = around;
            train = Wording.TextOf(entity, TRAIN);
        }

        /// <summary>Who uses it says to which corner; for nobody the level does.</summary>
        public override void Use(Entity user)
        {
            string name = user == null ? around.Level.CalledCorner : Wording.TextOf(user, CORNER);
            Entity corner = around.Corners.Find(name);
            if (corner == null)
            {
                return;
            }

            foreach (Thing thing in around.Names.Find(train))
            {
                if (thing is Train called && around.IsThere(thing.Entity))
                {
                    called.ComeTo(corner);
                }
            }
        }
    }
}
