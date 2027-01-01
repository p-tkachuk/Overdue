namespace Overdue.Settings
{
    /// <summary>
    /// What the player chooses in the start menu. What we add to the game or mend in it is off until it is turned on.
    /// Kept by App in a file of ours; changed by the start menu, read by the parts they are for when they need them, and
    /// never copied.
    /// </summary>
    public sealed class Choices
    {
        /// <summary>Whether a scene can be skipped.</summary>
        public bool CanSkipScenes { get; set; }

        /// <summary>
        /// Whether ways are free that the game's data blocks: a door that it lets go nowhere opens after all, the way
        /// back from behind that door ends where it should, and a lift is at the lower end for a party that comes in
        /// there.
        /// </summary>
        public bool MendsBlockedWays { get; set; }

        /// <summary>
        /// Whether the door of a tower that the dialogs keep shut until nobody can walk through it any more opens once
        /// the tasks before it are done.
        /// </summary>
        public bool MendsTowerDoor { get; set; }

        /// <summary>
        /// Whether a condition of a dialog that misspells the answer it asks about reads that answer after all. So a
        /// trader does not offer a book again that the party has read.
        /// </summary>
        public bool MendsMisspeltAnswers { get; set; }

        /// <summary>Whether the screens that show advertisements play them, and do not stand still.</summary>
        public bool HasMovingBillboards { get; set; }

        /// <summary>
        /// Whether the parts of a level are drawn that can be seen from where the view is, but that the map's own table of
        /// sight leaves out from there: they see the view, and it does not see them. A map takes it up as it is read.
        /// </summary>
        public bool MendsSight { get; set; }

        /// <summary>
        /// Whether the dialogs that give a thing twice or not at all, teach again what is known, or hold somebody to what
        /// is over, do what they are there for; whether a map is entered under one spelling of its name, so that
        /// what is gone from it is not back; whether one who has to run and cannot is seen to walk; and whether a
        /// photograph counts of somebody who is seen in it through a gap.
        /// </summary>
        public bool MendsQuests { get; set; }

        /// <summary>Whether goals that the data never gives or never closes come and go as they should.</summary>
        public bool MendsGoals { get; set; }

        /// <summary>
        /// Whether somebody who has lost a bracelet can be given it back, by a talk that the dialogs have and never come
        /// to.
        /// </summary>
        public bool MendsBracelet { get; set; }

        /// <summary>Whether messages and captions that tell something wrong tell what is so.</summary>
        public bool MendsMessages { get; set; }

        /// <summary>Whether a message tells of a thing that the party gets and of which the game says nothing.</summary>
        public bool TellsOfGifts { get; set; }

        /// <summary>
        /// Whether sounds are heard that the game's data leaves silent: one whose name is misspelt is found, somebody
        /// who comes and goes with sounds everywhere does so also in the one place where the dialogs leave them out, and
        /// the buttons in the window of a lift are heard as the player points at them. And whether a door, a lift or a
        /// train that came to rest while nobody could hear it stays silent, and does not begin to hum where it stands.
        /// </summary>
        public bool MendsMissingSounds { get; set; }

        /// <summary>
        /// Whether the music of a level is silent under a scene that has its own, and comes back after one that has
        /// silenced it.
        /// </summary>
        public bool MendsSceneMusic { get; set; }

        /// <summary>Whether commands of the scenes that are misspelt or lack a number are carried out.</summary>
        public bool MendsSceneCommands { get; set; }

        /// <summary>
        /// Whether what battles show wrongly is shown rightly: a state without its picture, a blow without its movement,
        /// a light that stays, somebody else in a spell, a bar that is too long; whether a battle goes on for one who
        /// joins it as the last enemy falls; and whether nobody of the party begins one with more health than his most.
        /// </summary>
        public bool MendsBattles { get; set; }

        /// <summary>
        /// Whether what the player was aiming with is forgotten, with its marks, when his choice is over or is cut off by
        /// the end of a battle or a change of the party, so that it neither judges nor marks anybody in the next one.
        /// </summary>
        public bool MendsLeftoverAim { get; set; }

        /// <summary>
        /// Whether the saves that the program makes by itself keep what is gone from the levels, and the pictures taken.
        /// </summary>
        public bool KeepsAllInAutosaves { get; set; }

        /// <summary>
        /// Whether a scene that is watched again from the menu goes on with those that belong to it, and without the
        /// music of before.
        /// </summary>
        public bool PlaysWholeCinematics { get; set; }

        /// <summary>
        /// Whether the mouse's wheel scrolls the lists of the menus, and does not choose the row before or after.
        /// </summary>
        public bool ScrollsListsByWheel { get; set; }

        /// <summary>
        /// Whether everything is drawn finer: edges and pictures are smoothed, and letters are drawn anew with slants in
        /// place of their stairs (<see cref="Pictures.Picture.IsTraced"/>). A wide window is then used to its sides too:
        /// by what belongs there (<see cref="Showing.Cutout.Sides"/>), by the frame of the photo camera, and
        /// by a scene in open space (<see cref="Showing.Eye.IsInSpace"/>).
        /// </summary>
        public bool HasSmoothPictures { get; set; }

        /// <summary>
        /// Whether each frame waits for the screen (V-sync). It changes nothing of the game, and is on from the start.
        /// </summary>
        public bool WaitsForScreen { get; set; } = true;
    }
}
