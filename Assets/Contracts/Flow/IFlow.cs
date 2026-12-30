using System.Collections.Generic;
using Overdue.Levels;
using Overdue.Saves;
using Overdue.Stories;

namespace Overdue.Flow
{
    /// <summary>
    /// Which level is played and with which story: the ways from map to map, a new game, the saved games, and scenes
    /// that are watched once more. Kept by the part Flow, one for the program. Play asks it where the player goes, and
    /// takes him there; menus ask it for the rest. The lines of the console about all this are commands of this part.
    /// On some of the ways into a map it saves the story by itself, as the player leaves the level that he is in.
    /// All that it writes it writes while the game goes on, as a hard disk takes some tenths of a second for a save.
    /// Whoever asks this part for something of that finds it.
    /// All is asked from the thread that the level runs on.
    /// </summary>
    public interface IFlow
    {
        /// <summary>
        /// The program begins: the player goes into the first map, whose dialogs show the main menu. Play has begun a
        /// new story before.
        /// </summary>
        void Start();

        /// <summary>
        /// The player goes to a map through a way out of the level. A map that is not there leads nowhere.
        /// </summary>
        /// <param name="start">The name of the start where he comes in; null or empty for the usual one.</param>
        void Go(string mapName, string start);

        /// <summary>A new game begins, instead of what is played.</summary>
        /// <returns>False when the copy lacks what a new game begins with. Then nothing changes.</returns>
        bool BeginNewGame(Difficulty difficulty);

        /// <summary>A saved game goes on, instead of what is played.</summary>
        /// <param name="save">
        /// As a line of the console names it: the number of a slot, or the name of a file, of the user or, behind his
        /// name and a "/", of another one.
        /// </param>
        /// <param name="entry">
        /// The entry of the dialogs that runs when its level is there; null for none. With a save of a story alone it
        /// does not run: the map that comes has its own.
        /// </param>
        /// <returns>False when it is not there or cannot be read. Then nothing changes.</returns>
        bool Load(string save, string entry = null);

        /// <summary>The scenes that the player has seen and can watch once more, by their numbers.</summary>
        IReadOnlyList<SeenScene> SeenScenes();

        /// <summary>
        /// Shows such a scene, instead of what is played: from the game that was saved as it began. Afterwards the
        /// player goes into the first map.
        /// </summary>
        /// <returns>False when its saved game is not there or cannot be read. Then nothing changes.</returns>
        bool Watch(SeenScene scene);

        /// <summary>
        /// Where the player is to go, and forgets it: of all that was asked for since the last time the first. Null for
        /// nowhere. Play asks when nobody is at work in the level: behind the lines of the console, and at the end of a
        /// frame before it is shown; and not while a level is on its way. If he goes on with a save, the keys have its
        /// lines from here on.
        /// </summary>
        Journey Take();

        /// <summary>
        /// Has the dialogs say what the map is called that comes next. Asked between the two levels, when the first is
        /// left; for the save of a story alone when that story is there. Not asked for the level of a save, whose story
        /// knows it.
        /// </summary>
        void Announce(string mapName);

        /// <summary>
        /// A level is there, with everybody in it. Asked after all other parts, and before its first entry runs. If the
        /// player goes on with a save, the story gets its photographs here.
        /// </summary>
        void Enter(Story story, Level level);

        /// <summary>One frame of a level, of the clock's length, after its scenes have had theirs.</summary>
        void Frame();

        /// <summary>The level is left, and there is none until the next <see cref="Enter"/>.</summary>
        void Leave();

        /// <summary>
        /// Waits until all is written that is being written, or could not be. The program must not end before that.
        /// </summary>
        void AwaitFiles();

        /// <summary>
        /// A scene begins, and nothing of it has been done yet: keeps the game as it is now, so that the scene can be
        /// watched once more. Asked for each that the part Scenes tells of as it begins.
        /// </summary>
        /// <param name="title">What its script is called in a list.</param>
        /// <param name="script">The name that it was asked for by.</param>
        void Note(int number, string title, string script);

        /// <summary>
        /// Why the player may not save now. For the menu, which asks before it takes hold of anything itself. Dialogs
        /// save whenever they want to.
        /// </summary>
        SaveHindrance WhyNotSave();

        /// <summary>
        /// Saves the game as it is now into a slot of the user, with the photographs of its story, whatever
        /// <see cref="WhyNotSave"/> says.
        /// </summary>
        /// <param name="picture">
        /// The file of the picture that the list of saves shows for it; null for none. Nobody changes it any more.
        /// </param>
        /// <returns>Tells when it is written. Never null.</returns>
        ISaveOnItsWay Save(int slot, byte[] picture = null);
    }

    /// <summary>
    /// A save from when it is asked for until its files are written. It never waits, so it can be asked in every frame.
    /// </summary>
    public interface ISaveOnItsWay
    {
        /// <summary>Whether all of it is written, or could not be.</summary>
        bool IsOver { get; }

        /// <summary>
        /// Whether it is over and the slot has it now. If it is over and this is false, the slot has what it had.
        /// </summary>
        bool IsWritten { get; }
    }

    /// <summary>Where the player goes: into a map, or on with a saved game.</summary>
    public sealed class Journey
    {
        /// <summary>Into a map as nobody has been in it yet. The story goes on.</summary>
        public Journey(string mapName)
        {
            MapName = mapName;
        }

        /// <summary>Into the level of a save, with its story.</summary>
        public Journey(ISave save)
        {
            Save = save;
            MapName = save.MapName;
        }

        /// <summary>
        /// With the story of a save that has no level, into a map as nobody has been in it yet.
        /// </summary>
        public Journey(ISave save, string mapName)
        {
            Save = save;
            MapName = mapName;
        }

        public string MapName { get; }

        /// <summary>The one with whose story the player goes on; null when he goes on with the one that he has.</summary>
        public ISave Save { get; }

        /// <summary>
        /// Whether the map is entered as nobody has been in it yet. Else it is the level of <see cref="Save"/>.
        /// </summary>
        public bool IsNew => Save == null || Save.Line != null;

        /// <summary>
        /// The name of the start where the player comes in; null for the map's usual one, and for the level of a save.
        /// </summary>
        public string Start { get; set; }

        /// <summary>
        /// Whether one scene leads over to the next, so that the wait is to look like a pause between them.
        /// </summary>
        public bool IsBetweenScenes { get; set; }

        /// <summary>
        /// The entry of the dialogs that Play runs last of all, when the level of a save is there; null for none, and
        /// whenever <see cref="IsNew"/>: Play knows the map's own.
        /// </summary>
        public string Entry { get; set; }
    }

    /// <summary>A scene that the player has seen.</summary>
    public sealed class SeenScene
    {
        public SeenScene(int number, string title, string script)
        {
            Number = number;
            Title = title;
            Script = script;
        }

        /// <summary>Its script's own number. No two in the list have the same.</summary>
        public int Number { get; }

        /// <summary>What the list calls it.</summary>
        public string Title { get; }

        /// <summary>The name of its script.</summary>
        public string Script { get; }
    }

    public enum Difficulty
    {
        Easy = 1,
        Normal = 2,
        Hard = 3,
    }

    /// <summary>Why the player may not save. When several hold, the first in this list is given.</summary>
    public enum SaveHindrance
    {
        /// <summary>He may.</summary>
        None,

        /// <summary>No game is in progress.</summary>
        NoGame,

        /// <summary>Somebody else than the player has the leader: a talk, a battle or a scene.</summary>
        LeaderHeld,

        /// <summary>The dialogs forbid it for now.</summary>
        Forbidden,

        /// <summary>At this difficulty the player can only save at certain places, and he is at none.</summary>
        WrongPlace,
    }
}
