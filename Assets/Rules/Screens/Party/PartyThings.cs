using System;
using System.Collections.Generic;
using System.Globalization;
using Overdue.Asking;
using Overdue.Files;
using Overdue.Mystech;
using Overdue.Painting;
using Overdue.Parties;
using Overdue.Stories;

namespace Overdue.Screens
{
    /// <summary>
    /// The list of things: all that the party carries, or what the chosen member can use of it. He uses a thing by
    /// starting its row.
    /// </summary>
    internal sealed class PartyThings
    {
        // By this name a dialog knows who has used the thing that runs it.
        private const string USER = "ANOX_ITEM_USER$";

        private readonly PartyState state;
        private readonly PartyRecords records;
        private readonly PartyVoice voice;
        private readonly PartyHelp help;
        private readonly IThings things;
        private readonly IDevices devices;
        private readonly IRequests requests;
        private readonly IGameTexts texts;
        private readonly PickList list;
        private readonly TextBox description;

        // Of each row its first thing, which stands for all that are counted there.
        private readonly List<Thing> firsts = new List<Thing>();

        public PartyThings(
            PartyState state, PartyControls controls, PartyRecords records, PartyVoice voice, PartyHelp help,
            IThings things, IDevices devices, IRequests requests, IGameTexts texts)
        {
            this.state = state;
            this.records = records;
            this.voice = voice;
            this.help = help;
            this.things = things;
            this.devices = devices;
            this.requests = requests;
            this.texts = texts;
            list = controls.Things;
            description = controls.Description;
            list.HasChosen = Come;
            list.Started = Start;
        }

        public bool IsEmpty => firsts.Count == 0;

        /// <summary>The thing of the chosen row; null for none.</summary>
        public Thing Chosen => list.Chosen >= 0 && list.Chosen < firsts.Count ? firsts[list.Chosen] : null;

        /// <summary>Lists the things anew, and chooses the first row.</summary>
        public void Fill()
        {
            Load();
            Choose(0);
        }

        /// <summary>Takes all rows out, for a page that is about something else.</summary>
        public void Empty()
        {
            Clear();
            Choose(0);
        }

        /// <summary>The player has pressed Control and a digit.</summary>
        /// <returns>Whether it is for this list.</returns>
        public bool PressDigit()
        {
            Thing chosen = Chosen;
            if (chosen == null)
            {
                return false;
            }

            if (records.IsItemWithEffect(chosen))
            {
                int row = list.Chosen;
                Load();
                Choose(row);
            }

            return true;
        }

        private static string Say(int number) => number.ToString(CultureInfo.InvariantCulture);

        private void Come()
        {
            voice.TakeBack();
            Describe();
            voice.Play(PartyVoice.MOVE);
        }

        private void Start()
        {
            Thing chosen = Chosen;
            if (chosen == null)
            {
                return;
            }

            voice.TakeBack();
            Describe();
            if (state.Member != null && things.CanUse(state.Member, records.Of(chosen)) == Usability.Now)
            {
                Use(chosen.Name);
            }
        }

        private void Use(string name)
        {
            things.Use(state.Party, state.Member, name, out string entry);
            if (entry != null)
            {
                state.Story.Variables.Set(USER, state.Member.Name);
                requests.RunEntry(entry);
            }

            Load();
            Choose(Math.Max(0, firsts.FindIndex(one => PartyRecords.IsSame(one.Name, name))));
            voice.Play(PartyVoice.GOOD);
        }

        private void Clear()
        {
            firsts.Clear();
            list.Rows.Clear();
        }

        private void Load()
        {
            things.Sort(state.Party);
            Clear();
            int count = 0;
            foreach (Thing thing in state.Party.Things)
            {
                Usability use = state.Member == null
                    ? Usability.Now : things.CanUse(state.Member, records.Of(thing));
                if (use == Usability.Never)
                {
                    continue;
                }

                string name = records.NameOf(thing);
                if (GoesIntoLastRow(thing, name))
                {
                    count += thing.Count;
                    list.Rows[list.Rows.Count - 1].Cells[0] = Say(count);
                }
                else
                {
                    count = thing.Count;
                    firsts.Add(thing);
                    list.Rows.Add(new ListRow(Say(count), name) { IsDim = use == Usability.NotNow });
                }
            }
        }

        // The devices that the player puts together are told apart, whatever they are called.
        private bool GoesIntoLastRow(Thing thing, string name) =>
            list.Rows.Count > 0 && PartyRecords.IsSame(list.Rows[list.Rows.Count - 1].Cells[1], name)
            && (records.KindOf(thing) != Slot.Mystech || devices.IsFixed(thing));

        private void Choose(int row)
        {
            list.Top = 0;
            list.Chosen = IsEmpty ? -1 : Math.Min(row, firsts.Count - 1);
            Describe();
            if (!IsEmpty)
            {
                voice.TakeBack();
                voice.Play(PartyVoice.MOVE);
            }
        }

        private void Describe()
        {
            Thing chosen = Chosen;
            description.Lines.Clear();
            description.Top = 0;
            if (chosen != null)
            {
                string text = records.DescriptionOf(chosen) ?? texts.Text("NoDescriptionAvailable");
                state.Board.Write(description, text);
            }

            list.Help = help.OfThings(state.Member != null, chosen);
        }
    }
}
