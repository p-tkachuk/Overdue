using Overdue.Asking;

namespace Overdue.Settings
{
    /// <summary>A line as a call of another part's command.</summary>
    internal sealed class Call : ICall
    {
        private readonly Line line;
        private readonly Variables variables;

        public Call(Line line, Variables variables)
        {
            this.line = line;
            this.variables = variables;
        }

        public string Name => line.Name;

        public int Count => line.Count;

        public string Rest => line.Rest;

        public string Text(int index) => line.Text(index);

        public double Number(int index) => GameNumber.Read(line.Text(index));

        // No word of the console stands for anything else.
        public string Word(int index) => line.Text(index);

        public void Answer(int index, double value) => Answer(index, GameNumber.Write(value));

        public void Answer(int index, string text)
        {
            string name = line.Text(index);
            if (name.Length > 0)
            {
                variables.Set(name, text);
            }
        }
    }
}
