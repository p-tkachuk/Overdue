using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Overdue.Painting;
using Overdue.Settings;
using Overdue.Showing;

namespace Overdue.Menus
{
    /// <summary>The setup that says which key does what: a list of actions, of which each can get a new key.</summary>
    internal sealed class OptionKeySetup : OptionSetup
    {
        private const int LEFT = 208, TOP = 300, WIDTH = 406, HEIGHT = 145, NAME_WIDTH = 140, KEY_WIDTH = 90;

        private const int HEAD = 29, TITLE_END = 280;

        // Until a key comes; nobody waits as long as that.
        private const float ASKED_SECONDS = 900f;

        private const float REFUSED_SECONDS = 2f;

        private const string NO_KEY = "--", ASKING = "BackspaceToClear", BACKSPACE = "BACKSPACE";

        private const int FUNCTION_KEYS = 12;

        // The names of the actions, and of what each is good for.
        private static readonly IReadOnlyList<(string Name, string Use)> ACTIONS = new[]
        {
            ("MoveForward", "MoveAwayFromCamera"), ("MoveLeft", "MoveTowardLeftEdgeOfScreen"),
            ("MoveRight", "MoveTowardRightEdgeOfScreen"), ("MoveBack", "MoveTowardCamera"),
            ("WorldSkill", "WorldSkillHelp"), ("LastItem", "LastItemHelp"),
            ("CycleCharacters", "MakeNextPartyMemberTheLeader"), ("WorldSelect", "WorldSelectHelp"),
        };

        // The keys that nobody can choose, with what is said then.
        private static readonly IReadOnlyDictionary<string, string> REFUSED = MakeRefused();

        private readonly IKeys keys;
        private readonly OptionKeyAction[] actions = ACTIONS.Select(_ => new OptionKeyAction()).ToArray();
        private readonly PickList list;

        // Whether the line of help tells of the chosen row.
        private bool isTold;

        // Whether the next key is for the chosen row.
        private bool isKeyWanted;

        public OptionKeySetup(OptionTools tools, IKeys keys, Action close)
            : base(tools, MakeQuestions(tools), close)
        {
            this.keys = keys;
            list = new PickList(LEFT, TOP)
            {
                Width = WIDTH, Height = HEIGHT, Font = OptionTools.TEXT_FONT,
                TextColor = OptionTools.CYAN, ChosenColor = OptionTools.CHOSEN,
                Columns = new[] { NAME_WIDTH, KEY_WIDTH, KEY_WIDTH }, HasChosen = TellOfRow, Started = WantKey,
            };
            list.Ways = MakeWays(null, null);
            Lay(list, list);
        }

        public override bool HasChange => actions.Any(action => action.HasChange);

        public override int HeadHeight => HEAD;

        public override void Frame(Control pointedAt)
        {
            base.Frame(pointedAt);
            if (isTold && pointedAt != null && pointedAt != list)
            {
                isTold = false;
                SetHelp();
            }
        }

        public override void PaintUnder(List<Cutout> to)
        {
            Tools.WriteInMiddle(
                to, OptionTools.HEAD_FONT, "ControlSetup", TITLE_MIDDLE, TITLE_END - Tools.HeadHeight);
            int row = Math.Max(1, Tools.HeightOf(OptionTools.TEXT_FONT));
            Tools.Panels.Panel(
                to, new Vector2(LEFT, TOP), new Vector2(WIDTH, HEIGHT / row * row), string.Empty,
                Desk.Board.WithKeys == list);
        }

        protected override void Read()
        {
            for (int at = 0; at < actions.Length; at++)
            {
                actions[at].Begin(keys.KeysOf(keys.Choosable[at]));
            }

            isKeyWanted = false;
            list.Top = 0;
            Fill();
        }

        protected override void Write()
        {
            for (int at = 0; at < actions.Length; at++)
            {
                keys.Choose(keys.Choosable[at], actions[at].Keys);
            }
        }

        protected override void GoToStart()
        {
            for (int at = 0; at < actions.Length; at++)
            {
                actions[at].GoTo(keys.FirstKeysOf(keys.Choosable[at]));
            }

            Fill();
        }

        private static OptionQuestions MakeQuestions(OptionTools tools) => new OptionQuestions(tools)
        {
            Accepting = new[]
            {
                "AcceptControlsQuestion", "AcceptChangesMadeToControlSettings", "KeepModifyingControlSettings",
                "AbortControlSetupHelp",
            },
            Aborting = new[]
            {
                "AbortControlsQuestion", "AbortChangesMadeToControlSettings", "KeepModifyingControlSettings",
            },

            // The second is spelled like that among the texts.
            Reloading = new[]
            {
                "DefaultControlsQuestion", "LoadDefaulsForYourControlSettings", "DefaultControlsNoHelp",
            },
        };

        private static IReadOnlyDictionary<string, string> MakeRefused()
        {
            var refused = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
            {
                [OptionWays.TAB] = "TabKeyFixed",
            };
            foreach (string arrow in new[] { "UPARROW", "DOWNARROW", OptionWays.LEFT, OptionWays.RIGHT })
            {
                refused[arrow] = "ArrowKeysFixed";
            }

            foreach (string button in new[] { "MOUSE1", "MOUSE2", "MOUSE3" })
            {
                refused[button] = "MouseButtonFixed";
            }

            for (int number = 1; number <= FUNCTION_KEYS; number++)
            {
                refused["F" + number] = "ThatKeyCannotBeAssigned";
            }

            return refused;
        }

        // All rows anew, with none of them chosen.
        private void Fill()
        {
            list.Rows.Clear();
            for (int at = 0; at < actions.Length; at++)
            {
                list.Rows.Add(MakeRow(at));
            }

            list.Chosen = -1;
            isTold = false;
            SetHelp();
        }

        private ListRow MakeRow(int at) => new ListRow(
            actions[at].Keys.Select(key => key.Length == 0 ? NO_KEY : key).Prepend(Tools.Text(ACTIONS[at].Name))
                .ToArray());

        private void SetHelp() => list.Help = isKeyWanted ? Tools.Text(ASKING)
            : isTold ? Tools.Text(
                "SelectToConfigure", Tools.Text(ACTIONS[list.Chosen].Name), Tools.Text(ACTIONS[list.Chosen].Use))
            : Tools.Text("SelectAnActionConfigure");

        private void TellOfRow()
        {
            Tools.Move();
            Desk.Say(null, 0f);
            isTold = HasRow;
            SetHelp();
        }

        private bool HasRow => list.Chosen >= 0 && list.Chosen < actions.Length;

        private void WantKey()
        {
            if (HasRow)
            {
                isKeyWanted = true;
                SetHelp();
                Desk.Say(Tools.Text(ASKING), ASKED_SECONDS);
                Desk.Catch(TakeKey);
            }
        }

        private void TakeKey(string key)
        {
            if (REFUSED.TryGetValue(key, out string why))
            {
                Tools.Refuse();
                Desk.Say(Tools.Text(why), REFUSED_SECONDS);
                Desk.Catch(TakeKey);
                return;
            }

            isKeyWanted = false;
            if (!OptionWays.IsSame(key, OptionWays.ESCAPE))
            {
                ChangeKeys(key);
            }

            SetHelp();
            Desk.Say(null, 0f);
        }

        private void ChangeKeys(string key)
        {
            OptionKeyAction action = actions[list.Chosen];
            if (OptionWays.IsSame(key, BACKSPACE))
            {
                action.Clear();
            }
            else
            {
                Array.ForEach(actions, one => one.Lose(key));
                action.Take(key);
            }

            for (int at = 0; at < actions.Length; at++)
            {
                list.Rows[at] = MakeRow(at);
            }

            isTold = false;
        }
    }
}
