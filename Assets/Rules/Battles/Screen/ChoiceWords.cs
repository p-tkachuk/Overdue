using Overdue.Files;

namespace Overdue.Battles
{
    /// <summary>
    /// What was said last about the choice, and what of it the line of help shows. The words stay when the line is
    /// empty, and come back with the next key that shows them.
    /// </summary>
    internal sealed class ChoiceWords
    {
        private readonly IGameTexts texts;
        private string words = string.Empty;

        public ChoiceWords(IGameTexts texts) => this.texts = texts;

        /// <summary>What the line shows; empty for nothing.</summary>
        public string Help { get; private set; } = string.Empty;

        /// <param name="name">Of the text.</param>
        /// <param name="values">What is put into it.</param>
        public void Say(string name, params object[] values) => words = texts.Text(name, values);

        /// <summary>The line shows the last words, however old they are.</summary>
        public void Show() => Help = words;

        public void Hide() => Help = string.Empty;
    }
}
