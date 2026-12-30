using System.Collections.Generic;
using System.Numerics;
using Overdue.Files;
using Overdue.Mystech;
using Overdue.Painting;
using Overdue.Parties;
using Overdue.Settings;
using Overdue.Showing;
using Overdue.Stories;
using Overdue.Timing;

namespace Overdue.Battles
{
    /// <summary>
    /// How the player chooses for the party: what goes on in a frame, and what others may know of it. The steps of a
    /// choice are in <see cref="ChoiceFlow"/>.
    /// </summary>
    public sealed class PlayersChoice : IPlayersChoice
    {
        private readonly IControlBoard board;
        private readonly Pointer pointer;
        private readonly Clock clock;
        private readonly ChoiceState state = new ChoiceState();
        private readonly ChoiceIcons icons = new ChoiceIcons();
        private readonly ChoiceBouge bouge;
        private readonly ChoiceAim aim;
        private readonly ChoiceWords words;
        private readonly ChoiceThings things;
        private readonly ChoiceSkills skills;
        private readonly ChoiceDevices devices;
        private readonly ChoiceUp up;
        private readonly ChoiceFlow flow;
        private readonly ChoiceKeys keys;
        private readonly ChoiceScreen screen;

        /// <param name="board">For this part alone.</param>
        /// <param name="pointer">The same that the board follows.</param>
        /// <param name="clock">For the bars of bouge.</param>
        /// <param name="choices">Whether what a choice has left that was cut off is forgotten.</param>
        public PlayersChoice(
            IControlBoard board, Pointer pointer, IField field, IFighterEffects effects, IThings things,
            IGameRecords records, IDevices devices, ISpells spells, IBattleView view, IGameTexts texts,
            IMachine machine, Clock clock, Choices choices)
        {
            this.board = board;
            this.pointer = pointer;
            this.clock = clock;
            words = new ChoiceWords(texts);
            bouge = new ChoiceBouge(state);
            aim = new ChoiceAim(state, icons);
            var sounds = new ChoiceSounds(machine);
            var gear = new ChoiceGear(records, things, devices);
            var sight = new ChoiceSight(state, field);
            var uses = new ChoiceUses(things, effects);
            var places = new ChoicePlaces(state);
            var numbers = new ChoiceNumbers(state, icons);
            var taken = new ChoiceTaken();
            up = new ChoiceUp(state, uses);
            var asked = new ChoiceAsked(state, up);
            var aiming = new ChoiceAiming(state, icons, places, numbers, taken, aim, words, view);
            this.things = new ChoiceThings(state, gear, uses, words, sounds, texts);
            skills = new ChoiceSkills(state, gear, uses, sight, bouge, words, sounds, texts);
            this.devices = new ChoiceDevices(state, gear, sight, spells, words, texts);
            var commands = new ChoiceCommands(state, gear, places, skills, bouge);
            var start = new ChoiceStart(state, places, this.things, skills, this.devices, gear, sight, aiming);
            flow = new ChoiceFlow(
                state, up, asked, new ChoiceRun(state, view, texts), commands, start, this.devices, taken, aim, aiming,
                sounds, choices);
            keys = new ChoiceKeys(state, up, flow, numbers, aim, aiming, words);
            var buttons = new ChoiceButtons(
                state, up, asked, commands, icons, places, aiming, flow, words, sounds);
            screen = new ChoiceScreen(board, state, up, flow, buttons, words);
        }

        public IReadOnlyList<Fighter> Party => state.Party;

        public Fighter Asked => state.Asked;

        public bool IsAiming => state.IsFight && up.Stage == ChoosingOf.Target;

        public IReadOnlyList<Fighter> Icons => icons.Places;

        public Aimed Aimed => aim.Aimed;

        public int AimedIcon => aim.Icon;

        public int AimedFace => aim.Face;

        public bool IsWholeSide => aim.IsWholeSide;

        public bool IsKind => aim.IsKind;

        public string Help => words.Help;

        // Also for one who has no list of MysTech, while it would be up.
        public ChoiceCost Cost => state.IsFight && up.Stage == ChoosingOf.Row ? state.Rows.Cost : default;

        public IReadOnlyList<float> ShownBouge => bouge.Shown;

        public void Begin(Battle battle, ICourse course, Party party)
        {
            flow.Begin();
            words.Hide();
            screen.Clear();
            state.Begin(battle, course, party);
            icons.Begin(battle);
            bouge.Begin();
            things.Begin();
            skills.Begin();
            devices.Begin();
        }

        public bool Press(string key) => state.IsFight && keys.Press(key);

        public void Frame(bool isPointers)
        {
            if (state.IsFight)
            {
                icons.Follow(state.Battle);
                bouge.Run(clock.Seconds);
                flow.Follow(isPointers ? pointer.Place : (Vector2?)null);
                aim.Follow(IsAiming);
                screen.Frame(isPointers);
            }
            else
            {
                flow.Rest();
                words.Hide();
                screen.Rest();
            }

            if (state.Battle != null)
            {
                aim.Tell(state.Battle);
                state.Tell();
            }
        }

        public void Paint(List<Cutout> to) => board.Paint(to);
    }
}
