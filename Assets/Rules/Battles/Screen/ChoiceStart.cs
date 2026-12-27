namespace Overdue.Battles
{
    /// <summary>What comes up behind a command.</summary>
    internal sealed class ChoiceStart
    {
        private readonly ChoiceState state;
        private readonly ChoicePlaces places;
        private readonly ChoiceThings things;
        private readonly ChoiceSkills skills;
        private readonly ChoiceDevices devices;
        private readonly ChoiceGear gear;
        private readonly ChoiceSight sight;
        private readonly ChoiceAiming aiming;

        public ChoiceStart(
            ChoiceState state, ChoicePlaces places, ChoiceThings things, ChoiceSkills skills, ChoiceDevices devices,
            ChoiceGear gear, ChoiceSight sight, ChoiceAiming aiming)
        {
            this.state = state;
            this.places = places;
            this.things = things;
            this.skills = skills;
            this.devices = devices;
            this.gear = gear;
            this.sight = sight;
            this.aiming = aiming;
        }

        /// <summary>For one who is asked. <see cref="Deed.Use"/> has nothing behind it.</summary>
        /// <param name="isByNumber">Then it is also aimed at once, where nothing has to be taken first.</param>
        public void Begin(Deed deed, bool isByNumber)
        {
            switch (deed)
            {
                case Deed.Attack:
                    BeginStrike(isByNumber);
                    break;
                case Deed.Move:
                    BeginStep(isByNumber);
                    break;
                case Deed.Item:
                    things.Start();
                    Show(things);
                    break;
                case Deed.Mystech:
                    if (!isByNumber)
                    {
                        devices.Start(state.Asked);
                    }

                    Show(devices);
                    break;
                default:
                    Show(skills);
                    break;
            }
        }

        private void BeginStrike(bool isByNumber)
        {
            aiming.Take(new ChoiceStrike(gear.WeaponOf(state.Asked), sight));
            if (isByNumber)
            {
                aiming.AimStrikeAtFirst();
            }
        }

        private void BeginStep(bool isByNumber)
        {
            state.Stage = ChoosingOf.Place;
            places.Start();
            if (isByNumber)
            {
                aiming.AimAtFirstPlace();
            }
        }

        private void Show(ChoiceRows rows)
        {
            state.Rows = rows;
            state.Stage = ChoosingOf.Row;
            rows.ListOf(state.Asked)?.ScrollUp();
        }
    }
}
