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

        public string Text(int index) => line.Text(index);

        public double Number(int index) => GameNumber.Read(line.Text(index));

        public void Answer(int index, double value)
        {
            string name = line.Text(index);
            if (name.Length > 0)
            {
                variables.Set(name, GameNumber.Write(value));
            }
        }
    }
}
