using System.Collections.Generic;
using Overdue.Settings;

namespace Overdue.Tools.StartMenu
{
    /// <summary>The names of all <see cref="Choices"/> and what the start menu says about them.</summary>
    internal static class StartSwitches
    {
        /// <summary>What we add to the game.</summary>
        public static SwitchGroup Improvements(Choices choices) => new SwitchGroup(
            "IMPROVEMENTS",
            new StartSwitch(
                "Skippable cinematics",
                "Hold Escape over a cinematic to skip it; the game has no way to skip one. Off, every cinematic " +
                "plays to its end.",
                () => choices.CanSkipScenes, isOn => choices.CanSkipScenes = isOn),
            new StartSwitch(
                "Improved graphics",
                "Draws the picture finer: letters with slants in place of stairs, smooth edges, sharp textures seen at " +
                "a slant, and the 3D world at twice the screen's size, which is slower. A wide window is used to its " +
                "sides by signs, the menu's background, the photo camera, the opening scene and a shuttle ride.",
                () => choices.HasSmoothPictures, isOn => choices.HasSmoothPictures = isOn));

        /// <summary>What is about the display alone.</summary>
        public static StartSwitch Sync(Choices choices) => new StartSwitch(
            "V-sync",
            "Each frame waits for the display's refresh, so the picture does not tear. Off, more frames are drawn " +
            "than the display shows, which can tear the picture.",
            () => choices.WaitsForScreen, isOn => choices.WaitsForScreen = isOn);

        /// <summary>What we mend in the game.</summary>
        public static IReadOnlyList<SwitchGroup> Fixes(Choices choices) => new[]
        {
            Story(choices), PictureAndSound(choices), MenusAndGameplay(choices),
        };

        private static SwitchGroup Story(Choices choices) => new SwitchGroup(
            "STORY",
            new StartSwitch(
                "Blocked ways",
                "The last door before the lab building's exit to the Sunder strip opens, and the strip's way back into " +
                "the service tunnel ends by the lab. The lift in Ghalla's area comes down when you come in from the " +
                "junkyard. In the game that door never opens, and the lift stays at the top.",
                () => choices.MendsBlockedWays, isOn => choices.MendsBlockedWays = isOn),
            new StartSwitch(
                "Tower door",
                "The outer door of the tower on Hephaestus opens once the Abbot's two tasks are done. In the game it " +
                "stays shut until the party has left the planet for good.",
                () => choices.MendsTowerDoor, isOn => choices.MendsTowerDoor = isOn),
            new StartSwitch(
                "Skill books",
                "The seller in the Mystech Museum no longer offers the book of Rho's skill to a party that has it or " +
                "has read it. In the game he does, and to learn it twice breaks the skills.",
                () => choices.MendsMisspeltAnswers, isOn => choices.MendsMisspeltAnswers = isOn),
            new StartSwitch(
                "Quests",
                "Rukh in Sender Station gives the Flashpak that he speaks of, one helmet is given and not two, " +
                "Brywelle teaches once, the burgomaster asks for the missing photograph, and Julian walks instead " +
                "of sliding. What you took in the Bricks, the Tours and the hovel is not back when you come in by " +
                "another way. Photographs count of those who stand in a gap.",
                () => choices.MendsQuests, isOn => choices.MendsQuests = isOn),
            new StartSwitch(
                "Goals in Fatima",
                "The goal to find Detta is given, goals that are met before they are given do not stay open, and one " +
                "that is given before the goal it belongs to is still listed under it.",
                () => choices.MendsGoals, isOn => choices.MendsGoals = isOn),
            new StartSwitch(
                "Valesta's bracelet",
                "Valesta in Rowdy's can be given the bracelet back that you find at Frank's, if you carry it and " +
                "nobody wears it. The game has this talk but never comes to it. You can keep the bracelet too: all " +
                "that she gives for it is a blank slip of paper.",
                () => choices.MendsBracelet, isOn => choices.MendsBracelet = isOn));

        private static SwitchGroup PictureAndSound(Choices choices) => new SwitchGroup(
            "PICTURE AND SOUND",
            new StartSwitch(
                "Moving billboards",
                "The screens that show advertisements play the pictures that their models have. In the game each " +
                "stands still on one.",
                () => choices.HasMovingBillboards, isOn => choices.HasMovingBillboards = isOn),
            new StartSwitch(
                "Missing floors and walls",
                "Some places have a hole in the picture where a floor or a wall should be, such as on the left as you " +
                "step off a lift at the top in the Bricks. The game's maps leave these out by mistake. With this on " +
                "they are drawn.",
                () => choices.MendsSight, isOn => choices.MendsSight = isOn),
            new StartSwitch(
                "Missing sounds",
                "Some doors, winds, machines and enemies are silent, as the game asks for their sounds under a wrong " +
                "name. With this on the sound that is meant is played, Fatima has her sounds in the lounge of " +
                "Sender Station too, the buttons of a lift click when you point at them, and a door that shut out of " +
                "your hearing no longer sounds on and on.",
                () => choices.MendsMissingSounds, isOn => choices.MendsMissingSounds = isOn),
            new StartSwitch(
                "Cinematic music",
                "The music of a level does not play over cinematics that have their own, and comes back after those " +
                "that silence it for good. Two levels get the track that was meant for them.",
                () => choices.MendsSceneMusic, isOn => choices.MendsSceneMusic = isOn),
            new StartSwitch(
                "Cinematic effects",
                "A few commands in the cinematics are misspelt or break off, and the game ignores them. With this on " +
                "they are carried out as they were meant.",
                () => choices.MendsSceneCommands, isOn => choices.MendsSceneCommands = isOn),
            new StartSwitch(
                "Battles",
                "A battle no longer freezes for good when an enemy joins as the last one falls. Four states show the " +
                "picture that the game has for them, a goon strikes with his own blow, and Hecatomb shows who casts " +
                "it. Monsters that join are lit like the place, a health bar stays inside its frame, and nobody " +
                "begins a battle with more than full health.",
                () => choices.MendsBattles, isOn => choices.MendsBattles = isOn));

        private static SwitchGroup MenusAndGameplay(Choices choices) => new SwitchGroup(
            "MENUS AND GAMEPLAY",
            new StartSwitch(
                "Item messages",
                "A message tells you of things that you get and of which the game says nothing, such as the berries " +
                "on Tensil or what somebody hands you in a talk.",
                () => choices.TellsOfGifts, isOn => choices.TellsOfGifts = isOn),
            new StartSwitch(
                "Corrected texts",
                "The terminals in Rictus' ship name the right room, prizes are called what they are, a berry is told " +
                "of only when one was soaked, and the picture of a skill that gets better shows it grow.",
                () => choices.MendsMessages, isOn => choices.MendsMessages = isOn),
            new StartSwitch(
                "Autosaves",
                "The saves that the game makes by itself also keep what you have taken or beaten in the levels, and " +
                "your photographs. In the game these things are back after such a save is loaded, and the " +
                "photographs are gone.",
                () => choices.KeepsAllInAutosaves, isOn => choices.KeepsAllInAutosaves = isOn),
            new StartSwitch(
                "Full cinematics in the menu",
                "Some cinematics have several parts. In the game, one that you watch again from the menu stops after " +
                "the first part, and the music from before can play on under it or under a loaded game. With this " +
                "on, all parts play, without that music.",
                () => choices.PlaysWholeCinematics, isOn => choices.PlaysWholeCinematics = isOn),
            new StartSwitch(
                "Mouse wheel in lists",
                "The mouse's wheel scrolls the lists of the menus. In the game it chooses the row above or below, as " +
                "the arrows do. In shops it still chooses.",
                () => choices.ScrollsListsByWheel, isOn => choices.ScrollsListsByWheel = isOn),
            new StartSwitch(
                "Leftover aim in battles",
                "What you aim with as a battle ends is forgotten. In the game it is still there in the next one: an " +
                "attack can keep you from moving, and a skill for all enemies lets anybody strike enemies that are " +
                "out of reach.",
                () => choices.MendsLeftoverAim, isOn => choices.MendsLeftoverAim = isOn));
    }
}
