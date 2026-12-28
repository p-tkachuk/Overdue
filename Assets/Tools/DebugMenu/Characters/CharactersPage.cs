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
    /// Everybody who can be in the party at the left, with who is in it and who leads. At the right all there is to the
    /// one chosen: figures, gear and skills.
    /// </summary>
    internal sealed class CharactersPage : DebugPage
    {
        private const float CARD_STEP = 90f;
        private const float LEFT = CharacterCard.WIDTH + 24f;
        private const float SHEET_WIDTH = WIDTH - LEFT;
        private const float SHEET_TOP = 76f;
        private const float GEAR_LEFT = FiguresPanel.WIDTH + 14f;
        private const float GEAR_WIDTH = SHEET_WIDTH - GEAR_LEFT;

        private readonly List<CharacterCard> cards = new List<CharacterCard>();
        private readonly Text membersHeading;
        private readonly Text othersHeading;
        private readonly Text title;
        private readonly Text subtitle;
        private readonly RectTransform unmet;
        private readonly Text unmetText;
        private readonly DebugButton unmetJoin;
        private readonly RectTransform sheet;
        private readonly DebugButton wearBest;
        private readonly FiguresPanel figures;
        private readonly GearPanel gear;
        private readonly SkillsPanel skills;
        private readonly GearPicker picker;

        // By name, as somebody can get a record while the menu is open.
        private string chosen;
        private Person person;

        public CharactersPage(DebugDesk desk, DebugKit kit, RectTransform root)
            : base(desk, kit, root)
        {
            membersHeading = kit.Heading(root, string.Empty, 2f, 0f, CharacterCard.WIDTH);
            othersHeading = kit.Heading(root, "NOT IN THE PARTY", 2f, 0f, CharacterCard.WIDTH);
            kit.Button(
                root, "Heal the whole party", 0f, HEIGHT - 44f, CharacterCard.WIDTH,
                "Full hit points, NRG and shields for everybody in the party.",
                () => Desk.Do(Play.Figures.HealParty(), "The whole party is as good as new."), 44f);
            title = kit.Label(root, string.Empty, 28, TEXT, LEFT, 0f, 700f, 38f, FontStyle.Bold);
            subtitle = kit.Label(root, string.Empty, 15, TEXT_MUTED, LEFT, 38f, 660f, 24f);

            unmet = UiKit.CreateRect("Not Met", root);
            Place(unmet, LEFT, SHEET_TOP, SHEET_WIDTH, 170f);
            RectTransform panel = kit.Panel(unmet, 0f, 0f, SHEET_WIDTH, 170f, PANEL);
            unmetText = kit.Label(panel, string.Empty, 17, TEXT_MUTED, 24f, 20f, SHEET_WIDTH - 60f, 60f);
            unmetJoin = kit.Button(
                panel, "Put in the party", 24f, 100f, 220f, "Puts this character in the party.",
                () => Turn(person.Name, true), 44f);

            sheet = UiKit.CreateRect("Sheet", root);
            Place(sheet, LEFT, 0f, SHEET_WIDTH, HEIGHT);
            kit.Button(
                sheet, "Heal", SHEET_WIDTH - 112f, 8f, 112f, "Full hit points, NRG and shields.",
                () => Desk.Do(Play.Figures.Heal(person.Member), $"{person.Name} is as good as new."), 40f);
            wearBest = kit.Button(
                sheet, "Equip best carried", SHEET_WIDTH - 332f, 8f, 208f,
                "Puts on the best of what the party carries, as the game's page of the party does.",
                () => Desk.Do(Play.Gear.WearBest(person.Member), $"{person.Name} wears the best the party carries."),
                40f);

            figures = new FiguresPanel(desk, kit, sheet, SHEET_TOP);
            gear = new GearPanel(desk, kit, sheet, GEAR_LEFT, SHEET_TOP, GEAR_WIDTH, place => picker.Turn(place));
            skills = new SkillsPanel(desk, kit, sheet, GEAR_LEFT, SHEET_TOP + GearPanel.HEIGHT + 12f, GEAR_WIDTH);
            picker = new GearPicker(desk, kit, sheet, SHEET_TOP);
        }

        public override void Begin()
        {
            chosen = null;
            picker.Close();
        }

        public override void Refresh()
        {
            IReadOnlyList<Person> all = Play.People.All();
            person = all.FirstOrDefault(one => PlayedStory.IsSame(one.Name, chosen)) ?? all.FirstOrDefault();
            chosen = person?.Name;
            ShowCards(all);
            title.text = person?.Name ?? "No characters";
            subtitle.text = person == null
                ? "The game's data has none." : GoodsChanges.Describe(person.Record);

            bool isMet = person?.Member != null;
            sheet.gameObject.SetActive(isMet);
            unmet.gameObject.SetActive(person != null && !isMet);
            if (isMet)
            {
                wearBest.IsEnabled = !Play.IsInBattle;
                figures.Show(person.Member);
                gear.Show(person.Member, picker.OpenAt);
                skills.Show(person.Member);
                picker.Show(person.Member);
            }
            else
            {
                picker.Close();
                ShowUnmet();
            }
        }

        public override void Tick() => picker.Tick();

        public override bool GoBack() => picker.GoBack();

        private void ShowUnmet()
        {
            if (person != null)
            {
                string reason = Play.People.WhyFixed;
                unmetText.text = $"{person.Name} has not been in the party yet, and has nothing to change until then. "
                    + reason;
                unmetJoin.IsEnabled = reason == null && !IsFull;
            }
        }

        private bool IsFull => Play.Party.Members.Count >= Party.MOST;

        private void ShowCards(IReadOnlyList<Person> all)
        {
            while (cards.Count < all.Count)
            {
                cards.Add(new CharacterCard(Kit, Root, Choose, Turn, Lead));
            }

            int members = all.Count(one => one.IsInParty);
            membersHeading.text = $"IN THE PARTY ({members} OF {Party.MOST})";
            othersHeading.gameObject.SetActive(members < all.Count);
            float top = 26f;
            for (int index = 0; index < cards.Count; index++)
            {
                if (index == members)
                {
                    Place(othersHeading.rectTransform, 2f, top + 2f, CharacterCard.WIDTH, 20f);
                    top += 28f;
                }

                bool isShown = index < all.Count;
                cards[index].Rect.gameObject.SetActive(isShown);
                if (isShown)
                {
                    Person one = all[index];
                    bool canTurn = Play.People.WhyFixed == null && one.Standing != Standing.Waits
                        && (one.IsInParty ? members > 1 : !IsFull);
                    Place(cards[index].Rect, 0f, top, CharacterCard.WIDTH, CharacterCard.HEIGHT);
                    cards[index].Show(one, one == person, canTurn, Play.People.WhyFixed == null);
                    top += CARD_STEP;
                }
            }
        }

        private void Choose(string name)
        {
            chosen = name;
            Desk.Invalidate();
        }

        private void Turn(string name, bool isIn) => Desk.Do(
            isIn ? Play.People.Join(name) : Play.People.Leave(name),
            isIn ? $"{name} is in the party." : $"{name} has left the party.");

        private void Lead(string name) => Desk.Do(Play.People.Lead(name), $"{name} leads the party.");
    }
}
