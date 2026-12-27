using Overdue.Levels;

namespace Overdue.Scenes
{
    /// <summary>
    /// What somebody has in his hand though no script has given it to him. Kept by the part Scenes, which shows what is
    /// in hands; asked by the battles.
    /// </summary>
    public interface IHands
    {
        /// <summary>
        /// Puts a thing into somebody's hand: in every frame one spot of its model lies on one of his, wherever he goes
        /// and whatever he plays. It is seen when he is. That ends when one of the two is no longer in the level.
        /// </summary>
        /// <param name="thing">Something in the level that no script has.</param>
        /// <param name="ownSpot">The spot of the thing's model by which it is held, such as "glue_a".</param>
        /// <param name="spot">The spot of the holder's model, such as "hand_r".</param>
        void Hold(Entity thing, string ownSpot, Entity holder, string spot);
    }
}
