using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Overdue.Holding;
using Overdue.Levels;
using Overdue.Pictures;
using Overdue.Settings;
using Overdue.Showing;
using Overdue.Skills;
using Overdue.Stories;
using Overdue.Timing;

namespace Overdue.Tests
{
    /// <summary>
    /// The camera in a level with the world, number 0, and the leader, number 1, who stands in the middle. He looks
    /// along the X axis. The keys and the console are the real ones, with the player on w, s, a and d. The files that the
    /// camera has carried out send "test_photo" and "test_anox".
    /// </summary>
    internal sealed class CameraStage : IDisposable
    {
        private const string KEYS =
            "bind w +forward; bind s +back; bind a +moveleft; bind d +moveright; bind UPARROW +forward\n"
            + "bind DOWNARROW +back; bind LEFTARROW +moveleft; bind RIGHTARROW +moveright; bind l test_l\n"
            + "bind ESCAPE test_menu; bind F11 photo_toggle";

        private readonly MadeUpProgram program = new MadeUpProgram(KEYS);
        private readonly CameraPainter painter = new CameraPainter();
        private readonly IPhotoCamera camera;
        private readonly SkillTable dialogs = new SkillTable();
        private readonly SkillDialogs variables = new SkillDialogs();

        public CameraStage()
        {
            program.Files.Write("configs/photo.cfg", "test_photo");
            program.Files.Write("configs/anox.cfg", "test_anox");
            program.Texts.Texts["PhotoKeyHint"] = "hint";
            program.For("somebody");
            camera = CameraUnderTest.Create(
                painter, program.Texts, program.Keys, program.Console, Lens, Machine, Views, Holds, Clock, dialogs,
                program.Commands, Choices, line => Log.Add(line));
            Enter();
        }

        public Level Level { get; private set; }

        public CameraSpace Space { get; private set; }

        public Story Story { get; set; } = new Story();

        public Photographs Photographs => Story.Photographs;

        public Holds Holds { get; } = new Holds();

        public Views Views { get; } = new Views();

        public Clock Clock { get; } = new Clock();

        public Choices Choices { get; } = new Choices();

        public CameraLens Lens { get; } = new CameraLens();

        public CameraMachine Machine { get; } = new CameraMachine();

        public MadeUpProgram Program => program;

        public List<string> Log { get; } = new List<string>();

        /// <summary>What a photograph shows that is taken now; null for nothing.</summary>
        public Picture View { get; set; } = new Picture(1, 1, new byte[4], false);

        /// <summary>What lay over the level in the last frame, from the back to the front.</summary>
        public string[] Screen { get; private set; } = new string[0];

        /// <summary>The same as it is drawn.</summary>
        public List<Cutout> Cutouts { get; private set; } = new List<Cutout>();

        /// <summary>Whether the camera was seen in the last frame.</summary>
        public bool IsSeen => Screen.Length > 0;

        /// <summary>The number of the place on the screen, and whether that is filled: "3" or "3 filled".</summary>
        public string Place
        {
            get
            {
                string number = Screen.Single(one => one.StartsWith("_bigfont")).Split(' ', ':')[3];
                return Screen.Any(one => one.StartsWith("photograph")) ? number + " filled" : number;
            }
        }

        public static Photograph Photo(params Photographed[] seen) =>
            new Photograph(new Picture(1, 1, new byte[4], false), seen);

        /// <summary>The player comes into a level like the first one.</summary>
        public void Enter()
        {
            Level = new Level(new EmptyMap("harbour"));
            Level.Add(0, new Dictionary<string, string> { ["classname"] = "worldspawn" });
            Level.Leader = Add("hero", Vector3.Zero, new Vector3(20f));
            Level.Space = Space = new CameraSpace(Level);
            Views[Holder.Walking] = new Eye(Vector3.Zero, Vector3.Zero, 90f);
            camera.Enter(Level, Story);
        }

        public void Leave()
        {
            camera.Leave();
            Holds.Clear();
        }

        /// <summary>Adds somebody with a model and a box, who has the words "a class" and what follows.</summary>
        /// <param name="half">Half of the size of his box, in the middle of which his place is.</param>
        /// <param name="words">Further words, each key before its value.</param>
        public Entity Add(string className, Vector3 place, Vector3 half, params string[] words)
        {
            var all = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase) { ["classname"] = className };
            for (int index = 0; index < words.Length; index += 2)
            {
                all[words[index]] = words[index + 1];
            }

            Entity made = Level.Add(all);
            made.PutAt(place, Vector3.Zero);
            made.Lowest = -half;
            made.Highest = half;
            made.Stops = Stops.Box;
            made.Look.Model = "models/somebody.mda";
            return made;
        }

        /// <summary>A line of the console, carried out at once.</summary>
        public void Tell(string line) => program.Run(line);

        /// <summary>A line of a dialog.</summary>
        /// <returns>What the variable "v" is afterwards; before it is 9.</returns>
        public double Ask(string line)
        {
            variables.Set("v", 9);
            dialogs.Run(new SkillCall(line, variables));
            return variables.Number("v");
        }

        /// <summary>The key goes down and up, and a frame goes by.</summary>
        public void Tap(string key)
        {
            program.Keys.Press(key);
            program.Keys.Release(key);
            Frame();
        }

        /// <summary>One frame, at whose end those who want a picture get one.</summary>
        public void Frame(float seconds = 0.05f, bool isStill = false)
        {
            Clock.Advance(seconds, isStill, isBattleStill: false);
            program.Console.Run();
            camera.Frame();
            Cutouts = new List<Cutout>();
            camera.Paint(Cutouts);
            Screen = Cutouts.Select(one => painter.Say(one)).ToArray();
            Machine.Develop(View);
        }

        public void Frames(int count, float seconds = 0.05f)
        {
            for (int frame = 0; frame < count; frame++)
            {
                Frame(seconds);
            }
        }

        /// <summary>Takes a photograph into the place that the camera shows.</summary>
        public void Snap()
        {
            Tell("photo_snapshot");
            Frames(4);
        }

        /// <summary>The classes of all who are seen in the photograph of the first place, parted by blanks.</summary>
        public string Seen() => string.Join(" ", Photographs[0].Seen.Select(one => one.ClassName));

        public void Dispose() => program.Dispose();
    }
}
