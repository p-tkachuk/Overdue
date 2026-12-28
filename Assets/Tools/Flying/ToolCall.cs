using System;
using System.Globalization;
using System.Linq;
using Overdue.Asking;

namespace Overdue.Tools.Flying
{
    /// <summary>A command as the dialogs give one, asked by a tool. Nobody hears an answer.</summary>
    internal sealed class ToolCall : ICall
    {
        private readonly string[] words;

        public ToolCall(string name, params string[] words)
        {
            Name = name;
            this.words = words;
        }

        public string Name { get; }

        public int Count => words.Length;

        public string Rest => string.Join(" ", words.Select(word => $"\"{word}\""));

        public string Text(int index) => index < words.Length ? words[index] : string.Empty;

        public double Number(int index) => double.TryParse(
            Text(index), NumberStyles.Float, CultureInfo.InvariantCulture, out double number) ? number : 0.0;

        public string Word(int index) => Text(index);

        public void Answer(int index, double value)
        {
        }

        public void Answer(int index, string text)
        {
        }
    }
}
