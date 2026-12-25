using Overdue.Levels;

namespace Overdue.Movers
{
    /// <summary>Something in the level that this part moves or changes. Each kind has a class of its own.</summary>
    internal abstract class Thing
    {
        protected Thing(Entity entity) => Entity = entity;

        public Entity Entity { get; }

        /// <summary>What is used together, however many of it have the name: itself, or its team.</summary>
        public virtual object Together => this;

        /// <summary>The level is taken up, new or from a save.</summary>
        public virtual void Enter()
        {
        }

        /// <summary>A tick, for one that a mover drives.</summary>
        public virtual void Tick()
        {
        }

        public abstract void Use();

        /// <summary>A door that opens uses it, by its name.</summary>
        public virtual void UseByDoor() => Use();
    }
}
