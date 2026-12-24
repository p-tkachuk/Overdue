namespace Overdue.Settings
{
    /// <summary>
    /// The game's console: lines that dialogs, scripts, triggers, keys and files send, and that are carried out in
    /// their order. Kept by the part Settings; asked by Play, which hands it what others ask for.
    /// </summary>
    public interface IConsole
    {
        /// <summary>Puts lines behind those that wait. They are carried out in the next <see cref="Run"/>.</summary>
        void Add(string lines);

        /// <summary>
        /// Carries out the lines that wait. Asked once a frame, before anybody looks at the buttons, and once between a
        /// level's loading and its entry, so that what the level before has left is done by then. Not asked while a
        /// level is loading.
        /// </summary>
        void Run();

        /// <summary>
        /// Asked by a command that is being carried out: the lines behind it wait for the next <see cref="Run"/>. So a
        /// change of the level keeps the lines that are meant for the new one.
        /// </summary>
        void Wait();
    }
}
