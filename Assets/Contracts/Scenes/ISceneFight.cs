using Overdue.Levels;

namespace Overdue.Scenes
{
    /// <summary>
    /// What the scripts of a battle need to know of it, and tell it. Kept by the part Battles, which gives it to
    /// <see cref="IScenes"/> for as long as one goes on; asked by scenes.
    /// </summary>
    public interface ISceneFight
    {
        /// <summary>
        /// Who or what a script means by a number of the battle's layout, to which it ties somebody or the view.
        /// </summary>
        /// <param name="number">That of a spot, or of somebody in the battle.</param>
        /// <param name="isWhoIsThere">
        /// For the number of a spot: whether the one who stands on it is meant and not the spot. For the number of
        /// somebody it is the other way round: his spot is meant and not he himself.
        /// </param>
        /// <returns>Null for nobody.</returns>
        Entity Find(int number, bool isWhoIsThere);

        /// <summary>It is the moment to show what the deed that goes on has done.</summary>
        void ShowDamage();

        /// <summary>
        /// It is the moment from which something spreads from the one who uses a skill, as a ring around him.
        /// </summary>
        /// <param name="speed">By how many units a second it gets wider.</param>
        void Spread(float speed);

        /// <summary>
        /// The script has made somebody who is to stay as one who fights. He waits for that until somebody has come into
        /// the battle who needs a body, which can be long after this script.
        /// </summary>
        void Mark(Entity made);

        /// <summary>Whether scripts may move somebody; not one whom the battle keeps in his place.</summary>
        bool CanMove(Entity who);

        /// <summary>Whether scripts may turn somebody at whom they are aimed.</summary>
        bool CanTurn(Entity who);
    }
}
