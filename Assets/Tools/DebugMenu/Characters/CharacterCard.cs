using System;
using Overdue.Stories;
using Overdue.Tools.Interface;
using UnityEngine;
using UnityEngine.UI;
using static Overdue.Tools.Interface.Style;

namespace Overdue.Tools.DebugMenu
{
    /// <summary>
    /// One character of the list. A click chooses them, and the switch puts them in the party or takes them out.
    /// </summary>
    internal sealed class CharacterCard
    {
        public const float WIDTH = 392f;
        public const float HEIGHT = 82f;

        private const float BAR_WIDTH = 200f;

        private readonly Image edge;
        private readonly Text name;
        private readonly Text detail;
        private readonly GameObject bar;
        private readonly RectTransform filled;
        private readonly Text points;
        private readonly DebugSwitch isIn;
        private readonly DebugButton lead;
        private string who;

        public CharacterCard(
            DebugKit kit, Transform parent, Action<string> choose, Action<string, bool> turn, Action<string> makeLeader)
        {
            edge = Shape("Character", parent, LINE, kit.Rounded, DebugKit.CORNER + 1f);
            Image back = Shape("Inside", edge.transform, Color.white, kit.Rounded, DebugKit.CORNER);
            Inset(back.rectTransform, 1f);
            var button = back.gameObject.AddComponent<Button>();
            DebugKit.Quiet(button);
            Tint(button, back, RAISED, RAISED_HOVER, LINE, RAISED);
            kit.Help(back.gameObject, "Click to see and change this character.");
            button.onClick.AddListener(() => choose(who));
            name = kit.Label(edge.transform, string.Empty, 19, TEXT, 14f, 8f, 230f, 26f, FontStyle.Bold);
            detail = kit.Label(edge.transform, string.Empty, 14, TEXT_MUTED, 14f, 34f, 260f, 20f);

            Image track = Shape("Hit Points", edge.transform, SWITCH_OFF, kit.Circle, 3f);
            Place(track.rectTransform, 14f, 62f, BAR_WIDTH, 6f);
            track.raycastTarget = false;
            bar = track.gameObject;
            Image fill = Shape("Left", track.transform, CYAN, kit.Circle, 3f);
            fill.raycastTarget = false;
            filled = fill.rectTransform;
            points = kit.Label(
                edge.transform, string.Empty, 13, TEXT_MUTED, BAR_WIDTH + 24f, 55f, 150f, 20f,
                alignment: TextAnchor.MiddleRight);

            isIn = kit.Switch(
                edge.transform, WIDTH - DebugSwitch.WIDTH - 14f, 12f,
                "In the party or not. Whoever leaves goes out of the level and keeps everything.", on => turn(who, on));
            lead = kit.Button(
                edge.transform, "Lead", WIDTH - DebugSwitch.WIDTH - 86f, 10f, 62f,
                "Makes this character the leader, whom you walk as.", () => makeLeader(who), 28f, 14);
        }

        public RectTransform Rect => edge.rectTransform;

        /// <param name="canTurn">Whether the character can come into the party, or leave it.</param>
        /// <param name="canLead">Whether who leads can change.</param>
        public void Show(Person person, bool isChosen, bool canTurn, bool canLead)
        {
            Member member = person.Member;
            who = person.Name;
            name.text = who;
            name.color = person.IsInParty ? TEXT : TEXT_MUTED;
            edge.color = isChosen ? CYAN : LINE;
            string level = member == null ? string.Empty : $"Level {member.Level}";
            detail.text = person.Standing switch
            {
                Standing.Leads => $"{level}, leads the party",
                Standing.Waits => "In another party of this level",
                Standing.Unmet => "Not met yet",
                _ => level,
            };
            detail.color = person.Standing == Standing.Leads ? CYAN : TEXT_MUTED;
            isIn.Show(person.IsInParty, canTurn);
            lead.IsShown = person.Standing == Standing.IsIn;
            lead.IsEnabled = canLead;

            bar.SetActive(member != null);
            points.gameObject.SetActive(member != null);
            if (member != null)
            {
                float share = member.MostHealth > 0f ? Mathf.Clamp01(member.Health / member.MostHealth) : 0f;
                Place(filled, 0f, 0f, BAR_WIDTH * share, 6f);
                points.text = $"{NumberRow.Written((long)member.Health)} / {NumberRow.Written((long)member.MostHealth)}";
            }
        }
    }
}
