using System;
using System.Collections.Generic;
using Overdue.Files;
using Overdue.Menus;
using Overdue.Mystech;
using Overdue.Painting;
using Overdue.Parties;
using Overdue.Showing;
using Overdue.Timing;

namespace Overdue.Screens
{
    /// <summary>
    /// The bench, on which the player puts bugs into his MysTech devices and takes them out, feeds them and lets them
    /// go.
    /// </summary>
    public sealed class BenchPage : IMenuPage
    {
        // The number of the dialogs that opens the bench to the player.
        private const string OPENS_BENCH = "elementor_active";

        // After so long the chosen bug gets faint, or is itself again.
        private const float BLINK_SECONDS = 0.5f;

        private readonly Clock clock;
        private readonly IBenchPainter painter;
        private readonly BenchControls controls = new BenchControls();
        private readonly BenchState state;
        private readonly BenchWords words;
        private readonly BenchDevices bench;
        private readonly BenchHand hand;
        private readonly BenchMouse mouse;
        private readonly BenchHelp help;

        private bool isKnown;
        private float sinceBlink;

        /// <param name="pointer">Where the pointer is and which buttons of the mouse are down.</param>
        /// <param name="painter">Paints all but the controls.</param>
        public BenchPage(
            IDevices devices, IBugs bugs, IThings things, IGameTexts texts, IMachine machine, Pointer pointer,
            Clock clock, IBenchPainter painter)
        {
            this.clock = clock;
            this.painter = painter;
            state = new BenchState(controls);
            words = new BenchWords(texts, bugs);
            var voice = new BenchVoice(state, machine);
            var places = new BenchPlaces(state, controls, devices);
            bench = new BenchDevices(state, controls, places, voice, devices, things);
            hand = new BenchHand(state, controls, places, bench, words, voice, devices, bugs, clock);
            mouse = new BenchMouse(state, controls, hand, pointer);
            help = new BenchHelp(state, controls, places, words, devices);
            Connect();
        }

        public string Name => words.Of(isKnown ? "Elementor" : "ElementorUnknown");

        public string Help => words.Of("WorkWithElementorDevices");

        public bool CanOpen => isKnown && bench.HasAny;

        public bool HidesFoot => true;

        public Control First =>
            state.Carried != null && !controls.Bin.IsDim ? controls.Bin : controls.InBox(0, 0);

        public Control Last => controls.Clear;

        public void Open(IMenuDesk desk)
        {
            state.Open(desk, clock.RealNow);
            isKnown = desk.Story.Variables.Number(OPENS_BENCH) != 0.0;
            sinceBlink = 0f;
            controls.Clear.Text = words.Of("ClearHost");
            hand.LetGo();
            bench.Open();
        }

        public void Show(int item)
        {
            controls.PutOn(state.Desk.Board);
            bench.Place();
            mouse.Begin();
        }

        public void Hide() => controls.TakeFrom(state.Desk.Board);

        public void Frame()
        {
            mouse.Frame();
            Blink();
            help.Update();
        }

        public bool Press(string key, HeldKeys held)
        {
            if (!state.Desk.Board.Walk(key, held))
            {
                return false;
            }

            if (state.Carried == null && state.WithKeys is BenchSpot spot && IsForBugs(spot))
            {
                hand.Look(spot);
            }

            return true;
        }

        public bool MayLeave(bool closes, Action go) => true;

        public void PaintUnder(List<Cutout> to) => painter.PaintUnder(to, state);

        public void PaintOver(List<Cutout> to) => painter.PaintOver(to, state);

        // Whether a bug can be there.
        private static bool IsForBugs(BenchSpot spot) => spot.Part == BenchPart.Box || spot.Part == BenchPart.Device;

        private void Connect()
        {
            controls.Field.Finished = bench.TakeName;
            controls.Clear.Clicked = Behind(bench.Empty);
            controls.Next.Clicked = Behind(() => bench.Turn(1));
            controls.Previous.Clicked = Behind(() => bench.Turn(-1));
            controls.Leaf.Clicked = Behind(hand.Feed);
            controls.Bin.Clicked = Behind(hand.Release);
            foreach (var place in controls.Spots)
            {
                BenchSpot spot = place.Value;
                if (IsForBugs(spot))
                {
                    ((PushButton)place.Key).Clicked = Behind(() => hand.Click(spot));
                }
            }
        }

        // A click can come in the frame in which he has come to the button, and that counts first.
        private Action Behind(Action click) => () =>
        {
            mouse.Come();
            click();
        };

        private void Blink()
        {
            sinceBlink += clock.RealSeconds;
            if (sinceBlink >= BLINK_SECONDS)
            {
                sinceBlink = 0f;
                state.IsFaint = !state.IsFaint;
            }
        }
    }
}
