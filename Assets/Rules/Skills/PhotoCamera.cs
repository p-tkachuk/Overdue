using System;
using System.Collections.Generic;
using Overdue.Asking;
using Overdue.Files;
using Overdue.Holding;
using Overdue.Leading;
using Overdue.Levels;
using Overdue.Painting;
using Overdue.Pictures;
using Overdue.Settings;
using Overdue.Showing;
using Overdue.Stories;
using Overdue.Timing;

namespace Overdue.Skills
{
    /// <summary>The photo camera of the party, for one level after the other.</summary>
    public sealed class PhotoCamera : IPhotoCamera
    {
        // The game's files that change where the leader is seen from: out of his eyes, and from behind again.
        private const string VIEW_OF_CAMERA = "exec photo.cfg";
        private const string USUAL_VIEW = "exec anox.cfg";

        private readonly IConsole console;
        private readonly Views views;
        private readonly Holds holds;
        private readonly Choices choices;
        private readonly Action<string> log;

        private readonly CameraKeys keys;
        private readonly CameraScreen screen;
        private readonly Shutter shutter;
        private readonly ShownPlace place;
        private readonly Zoom zoom;

        // Null while no level is entered.
        private Level level;
        private Story story;

        // These go on from level to level.
        private bool isOut;
        private bool isHelpShown;

        /// <param name="texts">Asked for the text that says which key shows the others.</param>
        /// <param name="console">Gets the lines that change where the leader is seen from.</param>
        /// <param name="lens">Gets the angle of view.</param>
        /// <param name="machine">Takes the pictures.</param>
        /// <param name="views">Asked from where a picture was taken.</param>
        /// <param name="dialogs">Takes the command that the lines of dialogs have.</param>
        /// <param name="consoleCommands">Takes those of the console.</param>
        /// <param name="choices">
        /// Asked whether the sides of a wide window are covered, and whether somebody in a gap is found.
        /// </param>
        /// <param name="log">Takes a line for whoever looks for a mistake.</param>
        public PhotoCamera(
            IPainter painter, IGameTexts texts, IKeys keys, IConsole console, ILens lens, IMachine machine, Views views,
            Holds holds, Clock clock, ICommands dialogs, ICommands consoleCommands, Choices choices,
            Action<string> log)
        {
            this.console = console;
            this.views = views;
            this.holds = holds;
            this.choices = choices;
            this.log = log;
            this.keys = new CameraKeys(keys, holds);
            screen = new CameraScreen(painter, texts, clock, choices);
            shutter = new Shutter(machine, Keep);
            place = new ShownPlace(clock);
            zoom = new Zoom(lens, clock);
            AddLines(consoleCommands);
            dialogs.Add(PhotographSearch.COMMAND, call =>
            {
                if (IsInLevel)
                {
                    PhotographSearch.Answer(call, story.Photographs);
                }
            });
        }

        private bool IsInLevel => level != null;

        public void Enter(Level level, Story story)
        {
            Leave();
            this.level = level;
            this.story = story;
        }

        public void Leave()
        {
            shutter.Close();
            level = null;
            story = null;
        }

        public void Frame()
        {
            if (!IsInLevel || !isOut)
            {
                return;
            }

            shutter.Frame();
            if (!shutter.IsOpen)
            {
                zoom.Frame();
            }
        }

        public void Paint(List<Cutout> to)
        {
            if (IsInLevel && isOut && !shutter.IsOpen)
            {
                screen.Paint(to, story.Photographs, place, isHelpShown);
            }
        }

        private void AddLines(ICommands commands)
        {
            AddInLevel(PhotoLines.TOGGLE, () => SetOut(!isOut));
            AddInLevel(PhotoLines.ON, () => SetOut(true));
            AddInLevel(PhotoLines.OFF, () => SetOut(false));

            AddWhileOut(PhotoLines.LEFT, call => place.GoBack());
            AddWhileOut(PhotoLines.RIGHT, call => place.GoOn());
            AddWhileOut(PhotoLines.GO_TO, call => place.GoTo(call.Number(0)));
            AddWhileOut(PhotoLines.SNAPSHOT, call => shutter.Open());
            AddWhileOut(PhotoLines.DELETE, call => story.Photographs[place.Number] = null);
            AddWhileOut(PhotoLines.BEGIN_ZOOM_IN, call => zoom.BeginIn());
            AddWhileOut(PhotoLines.BEGIN_ZOOM_OUT, call => zoom.BeginOut());
            AddWhileOut(PhotoLines.BEGIN_HELP, call => isHelpShown = true);

            // These always count: a key can go up when the camera is away already, or between two levels.
            commands.Add(PhotoLines.END_ZOOM_IN, call => zoom.End());
            commands.Add(PhotoLines.END_ZOOM_OUT, call => zoom.End());
            commands.Add(PhotoLines.END_HELP, call => isHelpShown = false);

            void AddInLevel(string line, Action command) => commands.Add(line, call =>
            {
                if (IsInLevel)
                {
                    command();
                }
            });

            void AddWhileOut(string line, Action<ICall> command) => commands.Add(line, call =>
            {
                if (IsInLevel && isOut)
                {
                    command(call);
                }
            });
        }

        // Takes the camera out or puts it away. Nothing happens when it is so already.
        private void SetOut(bool isToBeOut)
        {
            if (isToBeOut == isOut)
            {
                return;
            }

            isOut = isToBeOut;
            if (isOut)
            {
                place.Show(story.Photographs);
                keys.Take();
                console.Add(VIEW_OF_CAMERA);
            }
            else
            {
                shutter.Close();
                keys.GiveBack();
                console.Add(USUAL_VIEW);
                zoom.GiveBack();
            }
        }

        // Puts a picture that was just taken into the place that is shown now.
        private void Keep(Picture picture)
        {
            if (picture == null)
            {
                log("No picture came for the photograph.");
            }
            else if (story.Photographs[place.Number] == null)
            {
                Eye eye = views[holds.Of(Things.View)];
                story.Photographs[place.Number] = new Photograph(
                    picture, PhotographedOnes.In(level, eye, choices.MendsQuests));
            }
        }
    }
}
