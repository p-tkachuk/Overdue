namespace Overdue.Settings
{
    /// <summary>The lines that are carried out once a frame.</summary>
    internal sealed class GameConsole : IConsole
    {
        private readonly LineRunner runner;
        private readonly Buttons buttons;
        private readonly LineRun run;

        /// <param name="run">The one that all of its lines belong to.</param>
        public GameConsole(LineRunner runner, Buttons buttons, LineRun run)
        {
            this.runner = runner;
            this.buttons = buttons;
            this.run = run;
        }

        public void Add(string lines) => run.Lines.AddBehind(lines);

        /// <summary>Puts the line of a key behind those that wait. If it is for a button, the key holds that.</summary>
        public void Add(string line, int key) => run.Lines.AddBehind(line, key);

        public void Run()
        {
            // A command that asks for this has its lines carried out anyway, as soon as it is done.
            if (!runner.IsRunning)
            {
                buttons.BeginRun();
                runner.Run(run);
            }
        }

        public void Wait() => runner.Wait();
    }
}
