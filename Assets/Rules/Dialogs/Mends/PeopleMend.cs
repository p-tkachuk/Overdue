using System.Collections.Generic;
using System.Linq;
using static Overdue.Dialogs.Written;

namespace Overdue.Dialogs
{
    /// <summary>
    /// Mends slips in what people do: who gives a thing twice or not at all, teaches again what is known, does not see
    /// what somebody wears, speaks of whom nobody has met, or is not where he should be. Each changes only an entry that
    /// is as it is known.
    /// </summary>
    internal static class PeopleMend
    {
        private const string FLASHPAK = "PAX Flashpak";

        private const string LESSON = "@cst", NIGHT_LESSON = "cst";
        private const string WEAPON = "@weapon";

        private const string MET_SANTA = "talked_to_santa", SANTA = "@mended_santa";

        // Where he stands once the scene is over in which he walks to the bridge.
        private const string BY_THE_BRIDGE = "622 504 -177";

        // The entries that are mended, each by its bank and its number in it; and others as the files write them.
        private const int GIVER = 41, HIS_PROMISE = 7595, HIS_GIFT = 7517;
        private const int HELMETS = 127120, WITHOUT_A_WORD = 2, WITH_A_MESSAGE = 4;
        private const int TEACHER = 40, HER_TALK = 1601;
        private const int NIGHT_TEACHER = 99, HER_NIGHT_TALK = 1001;
        private const string TO_THE_LESSON = "99:1080";
        private const int HOSTESS = 58, HER_GREETING = 5566;
        private const string OF_THE_ABSENT = "58:5567", OF_NOBODY = "58:5573";
        private const int TOWER = 160093, OTHER_WAY_OUT = 195;
        private const int ARRIVAL = 92, ITS_BEGINNING = 1;

        public static void Apply(MendedFile file)
        {
            if (file.Is("scommons"))
            {
                GiveFlashpak(file);
                TeachOnce(file);
            }
            else if (file.Is("scommonnight"))
            {
                TeachOnceByNight(file);
            }
            else if (file.Is("bricksb"))
            {
                GiveOneHelmet(file);
            }
            else if (file.Is("slounge"))
            {
                SeeWeapons(file);
            }
            else if (file.Is("sexmach"))
            {
                SpeakOfWhomTheyKnow(file);
            }
            else if (file.Is("hephtower1"))
            {
                EndWaiting(file);
            }
            else if (file.Is("limbus"))
            {
                KeepByTheBridge(file);
            }
        }

        // He says that he gives it, and then an entry is to run that is not there.
        private static void GiveFlashpak(MendedFile file)
        {
            if (file.Window(GIVER, HIS_PROMISE)?.Next?.Trim() == $"{GIVER}:{HIS_GIFT}" && !file.Has(GIVER, HIS_GIFT))
            {
                file.Put(
                    GIVER, HIS_GIFT, Message(FLASHPAK).Prepend(Line($"addnew_to_inventory \"{FLASHPAK}\"")).ToArray());
            }
        }

        // The first of the two comes without a word, and the other with a message.
        private static void GiveOneHelmet(MendedFile file)
        {
            SwitchCommand first = file.Switch(HELMETS, WITHOUT_A_WORD)?.Commands.FirstOrDefault();
            SwitchEntry second = file.Switch(HELMETS, WITH_A_MESSAGE);
            if (first?.Gift() != null && second?.AllCommands().Any(one => one.Gift() != null) == true)
            {
                file.Change(HELMETS, WITHOUT_A_WORD, one => Unless(one.Gift() != null, one));
            }
        }

        // They ask for a book that there is not. Who has had the lesson is a master of the skill.
        private static void TeachOnce(MendedFile file) => file.Change(
            TEACHER, HER_TALK, one => one.Says("is_in_inventory", "Cultural Symbology Thesis", LESSON)
                ? AskForLesson(LESSON) : Just(one));

        private static void TeachOnceByNight(MendedFile file)
        {
            SwitchEntry talk = file.Switch(NIGHT_TEACHER, HER_NIGHT_TALK);
            if (talk != null && talk.AllCommands().Any(one => one.GoesTo(TO_THE_LESSON)))
            {
                file.Put(NIGHT_TEACHER, HER_NIGHT_TALK, AskForLesson(NIGHT_LESSON).Concat(talk.Commands).ToArray());
            }
        }

        private static IEnumerable<SwitchCommand> AskForLesson(string answer) => new[]
        {
            Line("get_world_skill_level analyze " + answer), Set(answer, Is(answer, Operator.Equal, 2)),
        };

        // Each asks for one weapon, and does not count one that is worn.
        private static void SeeWeapons(MendedFile file)
        {
            foreach (SwitchEntry entry in file.Switches.ToArray())
            {
                if (entry.Commands.Any(IsForWeapon))
                {
                    file.Change(entry, one => IsForWeapon(one)
                        ? Just(Line($"is_owned \"{one.Word(1)}\" {WEAPON}")) : Just(one));
                }
            }
        }

        private static bool IsForWeapon(SwitchCommand command) =>
            command.Says("is_in_inventory") && command.Word(2) == WEAPON;

        // She asks after somebody who has never been with the party.
        private static void SpeakOfWhomTheyKnow(MendedFile file)
        {
            SwitchEntry talk = file.Switch(HOSTESS, HER_GREETING);
            if (talk != null && talk.Commands.Count > 0 && talk.Commands.Last().GoesTo(OF_THE_ABSENT))
            {
                file.Put(HOSTESS, HER_GREETING, talk.Commands.Take(talk.Commands.Count - 1)
                    .Append(If(Is("func_charinparty[stiletto]", Operator.Equal, 1), Goto(OF_THE_ABSENT)))
                    .Append(Goto(OF_NOBODY)).ToArray());
            }
        }

        // The other way out of the same talk ends the waiting, the goal, and what was set for the talk.
        private static void EndWaiting(MendedFile file) => file.Change(
            TOWER, OTHER_WAY_OUT, one => one.Kind == CommandKind.Console && one.Text == "map slounge frommysterium"
                ? new[]
                {
                    Set("hephtower1_grumpos_waiting", 0), Set("FOUND_3KEYS_NOTE", 1),
                    Line("complete_quest \"Seek Grand Mysterium Abbotless\""), one,
                }
                : Just(one));

        // The map has him where he is before that scene. This comes first, as what follows begins the scene.
        private static void KeepByTheBridge(MendedFile file)
        {
            SwitchEntry begin = file.Switch(ARRIVAL, ITS_BEGINNING);
            if (begin != null && begin.AllCommands().Any(one => one.Kind == CommandKind.Set && one.Sets(MET_SANTA)))
            {
                Operand isThere = Both(
                    Is(MET_SANTA, Operator.Equal, 1), Is("limbus_battle_started", Operator.Equal, 0));
                file.Put(ARRIVAL, ITS_BEGINNING, begin.Commands.Prepend(If(
                    isThere, Line($"AI_GrabEntity santa {SANTA}"), Line($"AI_SetXYZ {SANTA} {BY_THE_BRIDGE}"),
                    Line($"AI_ReleaseEntity {SANTA}"))).ToArray());
            }
        }
    }
}
