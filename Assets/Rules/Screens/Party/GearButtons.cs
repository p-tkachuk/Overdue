using Overdue.Files;
using Overdue.Mystech;
using Overdue.Parties;
using Overdue.Stories;

namespace Overdue.Screens
{
    /// <summary>The two buttons that change all gear of a member at once.</summary>
    internal sealed class GearButtons
    {
        private readonly PartyState state;
        private readonly GearSlots slots;
        private readonly PartyVoice voice;
        private readonly IThings things;
        private readonly IDevices devices;
        private readonly ISpells spells;
        private readonly IGameTexts texts;

        public GearButtons(
            PartyState state, PartyControls controls, GearSlots slots, PartyVoice voice, IThings things,
            IDevices devices, ISpells spells, IGameTexts texts)
        {
            this.state = state;
            this.slots = slots;
            this.voice = voice;
            this.things = things;
            this.devices = devices;
            this.spells = spells;
            this.texts = texts;
            controls.Best.Clicked = PutBestOn;
            controls.AllOff.Clicked = TakeAllOff;
        }

        private void PutBestOn()
        {
            Member member = state.Member;
            voice.Play(PartyVoice.SELECT);
            things.Sort(state.Party);
            things.WearBest(state.Party, member, device => spells.Worth(devices.Look(device), member));
            slots.Fill(member);
            voice.Say(texts.Text("BestItemsEquipped"));
        }

        // But for the weapon.
        private void TakeAllOff()
        {
            voice.Play(PartyVoice.SELECT);
            for (int number = 0; number < GearSlots.COUNT; number++)
            {
                if (number != GearSlots.WEAPON && slots.At(number) != null)
                {
                    things.TakeOff(state.Party, state.Member, slots.At(number));
                }
            }

            slots.Fill(state.Member);
            voice.Say(texts.Text("AllItemsUnequipped"));
        }
    }
}
