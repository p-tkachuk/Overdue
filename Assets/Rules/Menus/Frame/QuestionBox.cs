using System.Collections.Generic;
using System.Linq;
using Overdue.Painting;
using Overdue.Showing;

namespace Overdue.Menus
{
    /// <summary>
    /// The box in which the player is asked something: how it comes and goes, its answers, and which one he chooses.
    /// </summary>
    internal sealed class QuestionBox
    {
        private const string ASKED = "ask", ANSWERED = "backout", USUAL_HELP = "ChooseAnOptionToContinue";

        private const string ESCAPE = "ESCAPE";

        private const float GROW_SECONDS = 0.25f, DARKEN_SECONDS = 0.2f;

        // How dark the face is behind the text, of 1.
        private const float DARK = 0.8f;

        private const int ANSWER_TOP = 290, ANSWER_WIDTH = 64, ANSWER_HEIGHT = 24;

        private static readonly IReadOnlyList<int> LEFT_OF_TWO = new[] { 237, 338 };
        private static readonly IReadOnlyList<int> LEFT_OF_THREE = new[] { 212, 288, 364 };

        private readonly MenuTools tools;
        private readonly QuestionFace face;
        private Stage stage;
        private float passed;
        private Question question;
        private Answer chosen;
        private Control hadKeys;

        public QuestionBox(MenuTools tools)
        {
            this.tools = tools;
            face = new QuestionFace(tools);
        }

        private enum Stage
        {
            /// <summary>There is no question.</summary>
            None,
            Comes,
            GetsDark,
            Waits,
            GetsBright,
            Goes,
        }

        /// <summary>From the question on until the box has gone.</summary>
        public bool IsThere => stage != Stage.None;

        /// <summary>Whether the answers are on their board.</summary>
        public bool HasAnswers => stage == Stage.GetsDark || stage == Stage.Waits || stage == Stage.GetsBright;

        /// <summary>
        /// What the player points at while he points at no answer: the same for every question, with the help of the
        /// last one. It is on no board.
        /// </summary>
        public Control Itself { get; } = new PushButton(0, 0);

        // How much of the stage is over, from 0 to 1.
        private float Share => passed / Seconds;

        private float Seconds => stage == Stage.Comes || stage == Stage.Goes ? GROW_SECONDS : DARKEN_SECONDS;

        public void Ask(Question asked)
        {
            question = asked;
            hadKeys = tools.Board.WithKeys;
            Itself.Help = asked.Help ?? tools.Texts.Text(USUAL_HELP);
            tools.Play(ASKED);
            GoOn(Stage.Comes);
        }

        /// <summary>The menu closes, and nobody is told of an answer any more.</summary>
        public void Drop() => (stage, hadKeys) = (Stage.None, null);

        /// <summary>A key goes down while there is a question. It is for nobody else.</summary>
        public void Press(string key, HeldKeys held)
        {
            if ((HasAnswers && tools.QuestionBoard.Offer(key, held)) || stage != Stage.Waits)
            {
                return;
            }

            if (key == ESCAPE)
            {
                Choose(question.Answers[1]);
            }
            else
            {
                tools.QuestionBoard.Walk(key, held);
            }
        }

        public void Frame(float seconds)
        {
            if (stage == Stage.None || stage == Stage.Waits)
            {
                return;
            }

            passed += seconds;
            if (passed < Seconds)
            {
                return;
            }

            switch (stage)
            {
                case Stage.Comes:
                    GoOn(Stage.GetsDark);
                    ShowAnswers();
                    break;
                case Stage.GetsDark:
                    GoOn(Stage.Waits);
                    break;
                case Stage.GetsBright:
                    GoOn(Stage.Goes);
                    tools.QuestionBoard.Clear();
                    break;
                default:
                    End();
                    break;
            }
        }

        public void Paint(List<Cutout> to)
        {
            if (!IsThere)
            {
                return;
            }

            face.PaintBack(to, Grown());
            if (HasAnswers)
            {
                face.PaintText(to, question, Darkness(), stage == Stage.Waits ? 1f : Darkness());
                tools.QuestionBoard.Paint(to);
            }
        }

        private void GoOn(Stage to) => (stage, passed) = (to, 0f);

        private void Choose(Answer answer)
        {
            if (stage == Stage.Waits)
            {
                chosen = answer;
                tools.Play(ANSWERED);
                GoOn(Stage.GetsBright);
            }
        }

        // The answer can ask the next question, or close the menu. Then the keys do not go back.
        private void End()
        {
            stage = Stage.None;
            chosen.Chosen?.Invoke();
            if (!IsThere && hadKeys != null)
            {
                tools.Board.GoTo(hadKeys);
            }
        }

        private void ShowAnswers()
        {
            var lefts = question.Answers.Count == LEFT_OF_TWO.Count ? LEFT_OF_TWO : LEFT_OF_THREE;
            PushButton[] buttons = question.Answers.Select((answer, index) => Make(answer, lefts[index])).ToArray();
            for (int index = 0; index < buttons.Length; index++)
            {
                PushButton after = buttons[(index + 1) % buttons.Length];
                PushButton before = buttons[(index + buttons.Length - 1) % buttons.Length];
                buttons[index].Ways = new Ways { Next = after, Right = after, Before = before, Left = before };
                tools.QuestionBoard.Add(buttons[index]);
            }

            tools.QuestionBoard.GoTo(buttons[0]);
        }

        private PushButton Make(Answer answer, int left) => new PushButton(left, ANSWER_TOP)
        {
            Text = answer.Name,
            Help = answer.Help ?? Itself.Help,
            Width = ANSWER_WIDTH,
            Height = ANSWER_HEIGHT,
            Font = "_anox10sub",
            TextColor = QuestionFace.TEXT,
            Picture = MenuTools.PathOf("mm_user_dim"),
            BrightPicture = MenuTools.PathOf("mm_user_dim_hi"),
            PressedPicture = MenuTools.PathOf("mm_user_bright"),
            DimPicture = MenuTools.PathOf("mm_user_dim_dead"),
            Clicked = () => Choose(answer),
        };

        private float Grown() => stage switch
        {
            Stage.Comes => Share,
            Stage.Goes => 1f - Share,
            _ => 1f,
        };

        private float Darkness() => stage switch
        {
            Stage.GetsDark => DARK * Share,
            Stage.GetsBright => DARK * (1f - Share),
            _ => DARK,
        };
    }
}
