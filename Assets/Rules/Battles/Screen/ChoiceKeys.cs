namespace Overdue.Battles
{
    /// <summary>What the keys do while the player chooses.</summary>
    internal sealed class ChoiceKeys
    {
        // The number that 0 stands for.
        private const int TENTH = 10;

        private readonly ChoiceState state;
        private readonly ChoiceUp up;
        private readonly ChoiceFlow flow;
        private readonly ChoiceNumbers numbers;
        private readonly ChoiceAim aim;
        private readonly ChoiceAiming aiming;
        private readonly ChoiceWords words;

        public ChoiceKeys(
            ChoiceState state, ChoiceUp up, ChoiceFlow flow, ChoiceNumbers numbers, ChoiceAim aim,
            ChoiceAiming aiming, ChoiceWords words)
        {
            this.state = state;
            this.up = up;
            this.flow = flow;
            this.numbers = numbers;
            this.aim = aim;
            this.aiming = aiming;
            this.words = words;
        }

        /// <summary>One goes down in a fight.</summary>
        /// <returns>Whether it is one of them, also when nothing came of it.</returns>
        public bool Press(string key)
        {
            switch (key)
            {
                case "TAB":
                case "MOUSE2":
                    flow.GoBack();
                    return true;
                case "ESCAPE":
                    flow.GoBack();
                    numbers.Last = ChoiceNumbers.NONE;
                    return true;
                case "ENTER":
                case "KP_ENTER":
                case "SPACE":
                    Choose();
                    return true;
                case "MOUSE1":
                    return true;
                default:
                    return PressNumber(key);
            }
        }

        // Whoever has the last number is chosen, and not who is aimed at. A step goes to the aimed spot all the same,
        // but while the numbers are for the enemies one of them has to have it.
        private void Choose()
        {
            Fighter who = numbers.WhoHasLast;
            if (flow.CanStep)
            {
                if (who != null || (numbers.Last != ChoiceNumbers.NONE && !numbers.IsForEnemies))
                {
                    flow.ChooseStep();
                }
            }
            else if (flow.IsAimedAtTarget && who != null)
            {
                flow.ChooseAt(who);
            }
        }

        private bool PressNumber(string key)
        {
            if (key.Length != 1 || key[0] < '0' || key[0] > '9')
            {
                return false;
            }

            int number = key[0] == '0' ? TENTH : key[0] - '0';
            numbers.Last = number;
            if (state.Asked != null && up.Stage is ChoosingOf stage && Take(stage, number))
            {
                words.Show();
            }

            return true;
        }

        // Whether the line of help shows the last words then.
        private bool Take(ChoosingOf stage, int number)
        {
            int place = number - 1;
            switch (stage)
            {
                case ChoosingOf.Command:
                    if (place >= ChoiceCommands.ALL.Count)
                    {
                        return false;
                    }

                    flow.Start(ChoiceCommands.ALL[place].Deed, true);
                    return true;
                case ChoosingOf.Row:
                    return flow.TakeRow(place, true);
                case ChoosingOf.Place:
                    AimAtPlace(place);
                    return true;
                default:
                    AimAtTarget(place);
                    return true;
            }
        }

        private void AimAtPlace(int place)
        {
            if (place < ChoicePlaces.MOST)
            {
                aiming.AimAtPlace(place);
            }
            else
            {
                aim.DropWhom();
                words.Say("SelectLocation");
            }
        }

        private void AimAtTarget(int place)
        {
            if (numbers.IsForEnemies)
            {
                aiming.AimAtIcon(place);
            }
            else
            {
                aiming.AimAtFace(place);
            }
        }
    }
}
