using System.Collections.Generic;
using System.Linq;
using Overdue.Stories;
using Overdue.Tools.Interface;
using UnityEngine;
using UnityEngine.UI;
using static Overdue.Tools.Interface.Style;

namespace Overdue.Tools.DebugMenu
{
    /// <summary>
    /// The list over the figures from which something is put on at one place: all that fits, with a box for searching.
    /// </summary>
    internal sealed class GearPicker
    {
        private const float WIDTH = FiguresPanel.WIDTH;
        private const float PAD = DebugPage.PAD;
        private const float LIST_TOP = 94f;

        private readonly DebugDesk desk;
        private readonly GameObject whole;
        private readonly Text title;
        private readonly InputField search;
        private readonly ItemList list;
        private IReadOnlyList<GearChoice> choices;
        private Member member;
        private bool isNew;

        public GearPicker(DebugDesk desk, DebugKit kit, Transform parent, float top)
        {
            this.desk = desk;
            float height = DebugPage.HEIGHT - top;
            RectTransform room = UiKit.CreateRect("Gear Picker", parent);
            Place(room, 0f, top, WIDTH, height);
            whole = room.gameObject;
            RectTransform panel = kit.Panel(room, 0f, 0f, WIDTH, height, PANEL);
            title = kit.Label(panel, string.Empty, 18, CYAN, PAD, 8f, WIDTH - 80f, 30f, FontStyle.Bold);
            kit.Button(
                panel, "×", WIDTH - PAD - 34f, 8f, 32f, "Closes this list. Escape does too.", () => GoBack(), 32f);
            search = kit.Field(
                panel, PAD, 48f, WIDTH - 2f * PAD, "Search by name or by what it does",
                "Shows only what has these words.", _ => ShowFromTop(), false);
            list = new ItemList(
                kit, panel, PAD, LIST_TOP, WIDTH - 2f * PAD, height - LIST_TOP - PAD, 110f, "Click to put it on.", Pick);
            whole.SetActive(false);
        }

        /// <summary>The place that the list is open for; null while it is closed.</summary>
        public int? OpenAt { get; private set; }

        /// <summary>Opens the list for a place, or closes it when it is open for this one.</summary>
        public void Turn(int place)
        {
            OpenAt = OpenAt == place ? (int?)null : place;
            search.SetTextWithoutNotify(string.Empty);
            ShowFromTop();
        }

        public void Close()
        {
            OpenAt = null;
            whole.SetActive(false);
        }

        /// <returns>False when it was closed.</returns>
        public bool GoBack()
        {
            bool wasOpen = OpenAt != null;
            Close();
            desk.Invalidate();
            return wasOpen;
        }

        public void Show(Member shown)
        {
            member = shown;
            whole.SetActive(OpenAt != null);
            if (!(OpenAt is int place))
            {
                return;
            }

            PlayedStory play = desk.Play;
            title.text = $"{play.Gear.NameOf(place)} for {member.Name}";
            Thing worn = play.Gear.Worn(member)[place];
            choices = play.Gear.Choices(member, place)
                .Where(choice => play.Goods.Says(choice.Record, choice.Carried, search.text)).ToArray();
            list.Set(choices.Select(choice => EntryOf(play, choice, worn)).ToArray(), !isNew, "Nothing that fits matches.");
            isNew = false;
        }

        public void Tick()
        {
            if (OpenAt != null && choices != null)
            {
                list.Tick();
            }
        }

        private static ItemEntry EntryOf(PlayedStory play, GearChoice choice, Thing worn)
        {
            Thing shown = choice.Carried ?? new Thing(choice.Record.Name);
            bool isWorn = choice.Carried == null && PlayedStory.IsSame(worn?.Name, choice.Record.Name);
            return new ItemEntry
            {
                Name = play.Things.ShownName(shown),
                Detail = play.Describe(shown),
                Tag = choice.Carried != null ? "carried" : isWorn ? "worn" : string.Empty,
                IsChosen = isWorn,
            };
        }

        private void ShowFromTop()
        {
            isNew = true;
            desk.Invalidate();
        }

        private void Pick(int at)
        {
            GearChoice choice = choices[at];
            string problem = desk.Play.Gear.PutOn(member, OpenAt.Value, choice);
            string name = desk.Play.Things.ShownName(choice.Carried ?? new Thing(choice.Record.Name));
            desk.Do(problem, $"{member.Name} wears the {name}.");
            if (problem == null)
            {
                Close();
            }
        }
    }
}
