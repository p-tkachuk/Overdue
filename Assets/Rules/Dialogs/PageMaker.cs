using System.Collections.Generic;
using System.Linq;

namespace Overdue.Dialogs
{
    /// <summary>Works out what a window shows now.</summary>
    internal static class PageMaker
    {
        private static readonly (WindowFlags Flag, WindowTraits Trait)[] TRAITS =
        {
            (WindowFlags.NoBox, WindowTraits.NoBox),
            (WindowFlags.Whole, WindowTraits.Whole),
            (WindowFlags.Subtitle, WindowTraits.Subtitle),
            (WindowFlags.Aside, WindowTraits.Aside),
            (WindowFlags.Backdrop, WindowTraits.Backdrop),
        };

        /// <param name="opened">When it opened.</param>
        public static WindowPage Make(WindowEntry window, long opened, Names names) => new WindowPage
        {
            Window = window.Number,
            Opened = opened,
            Traits = TraitsOf(window),
            Title = Together(window.Titles, names),
            Body = Together(window.Bodies, names),
            Choices = ChoicesOf(window, names),
            HasChoices = window.Choices.Count > 0,
            Pictures = window.Pictures.Where(one => IsShown(one.Condition, names)).Select(one => PictureOf(one, names))
                .ToArray(),
            Prints = window.Prints.Where(one => IsShown(one.Text.Condition, names)).Select(one => PrintOf(one, names))
                .ToArray(),
            Style = window.Style,
            Font = window.Font,
            Left = WholeOf(window.Left, names),
            Top = WholeOf(window.Top, names),
            Width = WholeOf(window.Width, names),
            Height = WholeOf(window.Height, names),
            Colors = window.Colors,
        };

        /// <param name="condition">Null for what always shows.</param>
        public static bool IsShown(Operand condition, Names names) => condition == null || condition.Number(names) != 0;

        private static WindowTraits TraitsOf(WindowEntry window) => TRAITS.Where(one => window.Has(one.Flag))
            .Aggregate(WindowTraits.None, (traits, one) => traits | one.Trait);

        private static string Together(List<WindowText> texts, Names names) => string.Concat(
            texts.Where(one => IsShown(one.Condition, names)).Select(one => Filled(one, names)));

        private static string Filled(WindowText text, Names names) =>
            Places.Fill(text.Text, new OperandValues(text.Values, names));

        private static IReadOnlyList<PageChoice> ChoicesOf(WindowEntry window, Names names)
        {
            var choices = new List<PageChoice>();
            for (int number = 0; number < window.Choices.Count; number++)
            {
                WindowText text = window.Choices[number].Text;
                if (IsShown(text.Condition, names))
                {
                    choices.Add(new PageChoice(
                        number, Places.FillAll(text.Text, new OperandValues(text.Values, names))));
                }
            }

            return choices;
        }

        private static PagePicture PictureOf(WindowPicture picture, Names names)
        {
            int left = WholeOf(picture.Left, names) ?? 0;
            int top = WholeOf(picture.Top, names) ?? 0;
            int? width = WholeOf(picture.Width, names);
            int? height = WholeOf(picture.Height, names);

            // With one of them left out it has its own size.
            bool hasSize = width != null && height != null;
            return new PagePicture(
                Filling.Fill(picture.Name, names), left, top, hasSize ? width : null, hasSize ? height : null,
                picture.IsBehind);
        }

        private static PagePrint PrintOf(WindowPrint print, Names names) => new PagePrint(
            Filled(print.Text, names), WholeOf(print.Left, names) ?? 0, WholeOf(print.Top, names) ?? 0,
            ShareOf(print.Red, names), ShareOf(print.Green, names), ShareOf(print.Blue, names),
            ShareOf(print.Alpha, names), print.Font);

        private static int? WholeOf(Operand number, Names names) =>
            number == null ? (int?)null : Whole.Of(number.Number(names));

        private static float ShareOf(Operand number, Names names) => (float)(number?.Number(names) ?? 0);
    }
}
