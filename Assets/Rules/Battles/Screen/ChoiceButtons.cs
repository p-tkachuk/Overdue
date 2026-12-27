using System;
using System.Collections.Generic;
using System.Linq;

namespace Overdue.Battles
{
    /// <summary>
    /// The buttons that can be up for who is asked. Those of each kind are their own, so that one that was just pressed
    /// does not seem to be the next one at its place.
    /// </summary>
    internal sealed class ChoiceButtons
    {
        private const string FOLDER = "graphics/interface/battle/";
        private const string COMMAND = FOLDER + "icon_choice_";
        private const string ENEMY = FOLDER + "monster_icons/";
        private const string FACE = FOLDER + "character_";
        private const string USUAL = "_norm";
        private const string USUAL_ENEMY = "_normal";

        private const int TOP = 363;
        private const int SIZE = 32;
        private const int STEP = 33;
        private const int INDENT = 2;
        private const int PLACE_STEP = 32;
        private const int FACE_TOP = 397;
        private const int FACE_SIZE = 64;

        private readonly ChoiceState state;
        private readonly ChoiceUp up;
        private readonly ChoiceAsked asked;
        private readonly ChoiceCommands commands;
        private readonly ChoiceIcons icons;
        private readonly ChoicePlaces places;
        private readonly ChoiceAiming aiming;
        private readonly ChoiceFlow flow;
        private readonly ChoiceWords words;
        private readonly ChoiceSounds sounds;
        private readonly IReadOnlyList<ChoiceButton> ofCommands;
        private readonly IReadOnlyList<ChoiceButton> ofEnemies;
        private readonly IReadOnlyList<ChoiceButton> ofParty;
        private readonly IReadOnlyList<ChoiceButton> ofPlaces;

        public ChoiceButtons(
            ChoiceState state, ChoiceUp up, ChoiceAsked asked, ChoiceCommands commands, ChoiceIcons icons,
            ChoicePlaces places, ChoiceAiming aiming, ChoiceFlow flow, ChoiceWords words, ChoiceSounds sounds)
        {
            this.state = state;
            this.up = up;
            this.asked = asked;
            this.commands = commands;
            this.icons = icons;
            this.places = places;
            this.aiming = aiming;
            this.flow = flow;
            this.words = words;
            this.sounds = sounds;
            ofCommands = ChoiceCommands.ALL.Select(OfCommand).ToArray();
            ofEnemies = Enumerable.Range(0, ChoiceIcons.MOST).Select(OfEnemy).ToArray();
            ofParty = Enumerable.Range(0, Stories.Party.MOST).Select(OfFace).ToArray();
            ofPlaces = Enumerable.Range(0, ChoicePlaces.MOST).Select(OfPlace).ToArray();
        }

        /// <summary>All that there are, up or not.</summary>
        public IEnumerable<ChoiceButton> All => ofCommands.Concat(ofEnemies).Concat(ofParty).Concat(ofPlaces);

        /// <summary>The left side of what is up for who is asked.</summary>
        public int Left => asked.Left;

        /// <summary>Those that are up now, as they have to look.</summary>
        public IReadOnlyList<ChoiceButton> Up()
        {
            switch (up.Stage)
            {
                case ChoosingOf.Command:
                    return Commands().ToArray();
                case ChoosingOf.Target:
                    return Enemies().Concat(Faces()).ToArray();
                case ChoosingOf.Place:
                    return Places().ToArray();
                default:
                    return Array.Empty<ChoiceButton>();
            }
        }

        private IEnumerable<ChoiceButton> Commands()
        {
            for (int place = 0; place < ofCommands.Count; place++)
            {
                Deed deed = ChoiceCommands.ALL[place].Deed;
                if (ChoiceCommands.AreFor(state.Asked) && commands.IsThere(deed, state.Asked))
                {
                    ofCommands[place].Control.X = asked.Left + INDENT + (STEP * place);
                    ofCommands[place].Control.IsDim = commands.IsDim(deed, state.Asked);
                    yield return ofCommands[place];
                }
            }
        }

        private IEnumerable<ChoiceButton> Enemies()
        {
            for (int place = 0; place < icons.Places.Count; place++)
            {
                Fighter enemy = icons.At(place);
                ofEnemies[place].Name = enemy == null ? "dead" : enemy.Record.Text("battle_icon");
                ofEnemies[place].Control.X = asked.Left + INDENT + (STEP * place);
                ofEnemies[place].Control.IsDim = enemy == null;
                yield return ofEnemies[place];
            }
        }

        private IEnumerable<ChoiceButton> Faces()
        {
            for (int place = 0; place < state.Party.Count; place++)
            {
                ofParty[place].Name = state.Party[place].Record.Name.ToLowerInvariant() + "_plaque";
                ofParty[place].Control.X = asked.LeftAt(place);
                yield return ofParty[place];
            }
        }

        private IEnumerable<ChoiceButton> Places()
        {
            for (int place = 0; place < places.Icons; place++)
            {
                ofPlaces[place].Control.X = asked.Left + (PLACE_STEP * place);
                yield return ofPlaces[place];
            }
        }

        private ChoiceButton OfCommand(ChoiceCommand command) => new ChoiceButton(
            SIZE, TOP, COMMAND, USUAL, ".png", () => words.Say(command.Words),
            () => flow.Start(command.Deed, false)) { Name = command.Picture };

        private ChoiceButton OfEnemy(int place) => new ChoiceButton(
            SIZE, TOP, ENEMY, USUAL_ENEMY, ".png", () => aiming.AimAtIcon(place),
            () => Choose(flow.IsAimedAtTarget, () => flow.ChooseAt(icons.At(place))));

        private ChoiceButton OfFace(int place) => new ChoiceButton(
            FACE_SIZE, FACE_TOP, FACE, USUAL, ".tga", () => aiming.AimAtFace(place),
            () => Choose(flow.IsAimedAtTarget, () => flow.ChooseAt(state.InParty(place))));

        private ChoiceButton OfPlace(int place) => new ChoiceButton(
            SIZE, TOP, COMMAND, USUAL, ".png", () => aiming.AimAtPlace(place),
            () => Choose(flow.CanStep, flow.ChooseStep))
        {
            Name = ChoiceCommands.ALL[(int)Deed.Move].Picture,
        };

        // What is clicked is chosen, though a key may have aimed elsewhere; but something has to be aimed at. It is
        // heard whatever comes of it.
        private void Choose(bool isAimed, Action choose)
        {
            if (isAimed)
            {
                choose();
                sounds.Select();
            }
        }
    }
}
