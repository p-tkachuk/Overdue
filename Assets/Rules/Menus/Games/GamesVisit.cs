using System;
using System.Collections.Generic;
using Overdue.Flow;
using Overdue.Pictures;
using Overdue.Showing;
using Overdue.Stories;

namespace Overdue.Menus
{
    /// <summary>What the page of the games knows from the opening of the menu until it closes.</summary>
    internal sealed class GamesVisit
    {
        // Numbers of the story: 1 at a place to save, and above 1 when it takes such a place.
        private const string AT_PLACE = "anox_using_timeminder", DIFFICULTY = "anox_game_difficulty";

        // The text of the story that says where the player is.
        private const string DESTINATION = "MapLoadDestination$";

        private const int PICTURE_SIZE = 256;

        private readonly Variables variables;
        private readonly bool wasAtPlace;

        /// <summary>The menu opens: looks where the player is, and takes a picture of it.</summary>
        public GamesVisit(IMenuDesk desk, IMachine machine)
        {
            Desk = desk;
            variables = desk.Story.Variables;
            wasAtPlace = variables.Number(AT_PLACE) == 1.0;
            variables.Set(AT_PLACE, 0.0);
            Whereabouts = GamesText.Lines(variables.Text(DESTINATION));
            IsInGame = desk.WhyNotSave != SaveHindrance.NoGame;
            if (IsInGame)
            {
                machine.Photograph(PICTURE_SIZE, PICTURE_SIZE, taken => Photograph = taken);
            }
        }

        public IMenuDesk Desk { get; }

        public bool IsInGame { get; }

        /// <summary>The lines that say where the player is in his game.</summary>
        public IReadOnlyList<string> Whereabouts { get; }

        /// <summary>The picture that goes with what is saved; null before it is taken, and outside a game.</summary>
        public Picture Photograph { get; private set; }

        /// <summary>Whether the game was saved while the menu was open.</summary>
        public bool HasSaved { get; set; }

        /// <summary>Whether the game can only be saved at certain places, and the player stands at none.</summary>
        public bool IsAtWrongPlace => variables.Number(DIFFICULTY) > 1.0 && !wasAtPlace;

        /// <summary>Goes on with another game when the menu is gone.</summary>
        /// <param name="warning">Makes the question that is asked first when he would lose something.</param>
        public void LeaveFor(Action game, Func<Action, Question> warning)
        {
            void Leave() => Desk.Close(game);
            if (IsInGame && !HasSaved)
            {
                Desk.Ask(warning(Leave));
            }
            else
            {
                Leave();
            }
        }
    }
}
