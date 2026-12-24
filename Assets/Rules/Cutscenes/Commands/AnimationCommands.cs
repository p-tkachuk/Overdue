namespace Overdue.Cutscenes
{
    /// <summary>
    /// The commands that ask for an animation: group, letter, the frame for one of them, and "at once".
    /// </summary>
    internal static class AnimationCommands
    {
        private const int GROUP = 0;
        private const int LETTER = 1;
        private const int FRAME = 2;
        private const char NO_LETTER = '\0';

        public static bool TryRead(ICutsceneCommand command, out AnimationRequest animation)
        {
            switch (command.Name)
            {
                case "animonce":
                    animation = Read(command, AnimationKind.Once);
                    return true;
                case "animloop":
                    animation = Read(command, AnimationKind.Loop);
                    return true;
                case "animhold":
                    animation = Read(command, AnimationKind.Hold);
                    return true;
                case "animframe":
                    animation = Read(command, AnimationKind.Frame);
                    return true;
                case "animclear":
                    animation = new AnimationRequest(AnimationKind.Clear, 0, NO_LETTER, 0, true);
                    return true;
                default:
                    animation = default;
                    return false;
            }
        }

        private static AnimationRequest Read(ICutsceneCommand command, AnimationKind kind)
        {
            bool hasFrame = kind == AnimationKind.Frame;
            int atOnce = hasFrame ? FRAME + 1 : LETTER + 1;
            string letter = command.Text(LETTER);
            return new AnimationRequest(
                kind,
                command.Whole(GROUP),
                letter.Length > 0 ? letter[0] : NO_LETTER,
                hasFrame ? command.Whole(FRAME) : 0,
                command.Text(atOnce).Length == 0 || command.Whole(atOnce) != 0);
        }
    }
}
