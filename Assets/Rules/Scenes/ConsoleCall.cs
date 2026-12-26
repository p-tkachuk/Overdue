using Overdue.Asking;
using Overdue.Basics;

namespace Overdue.Scenes
{
    /// <summary>
    /// A command of the console that a script calls. Its words stand for nothing else than themselves.
    /// </summary>
    internal sealed class ConsoleCall : ICall
    {
        private readonly string[] words;

        public ConsoleCall(string name, params string[] words)
        {
            Name = name;
            this.words = words;
        }

        public string Name { get; }

        public int Count => words.Length;

        public string Rest => string.Join(" ", words);

        public string Text(int index) => index >= 0 && index < words.Length ? words[index] : "";

        public double Number(int index) => LeadingNumber.Of(Text(index));

        public string Word(int index) => Text(index);

        /// <summary>Nothing happens: no script waits for an answer.</summary>
        public void Answer(int index, double value)
        {
        }

        public void Answer(int index, string text)
        {
        }
    }
}
