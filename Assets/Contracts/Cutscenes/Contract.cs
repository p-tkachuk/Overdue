using System;
using System.Collections.Generic;
using System.Numerics;

namespace Overdue.Cutscenes
{
    /// <summary>
    /// Everything the rest of the program asks of the cutscene system. Nothing outside may need more than this, and
    /// what is behind it is the writer's own design. All places are in map space: Z up, in map units. Angles are pitch, yaw
    /// and roll in degrees, and a positive pitch looks down. May be asked from any thread. What it gives belongs to the
    /// one who asked for it. See spec.md.
    /// </summary>
    public interface ICutscenes
    {
        /// <summary>Reads a script file.</summary>
        /// <exception cref="System.IO.InvalidDataException">The file is one that has to be refused.</exception>
        ICutscene Read(byte[] file);

        /// <summary>
        /// Splits the text of a command node into its commands. What is wrong is told in <paramref name="warnings"/>,
        /// which may be null, and left out of the result.
        /// </summary>
        /// <param name="actor">The actor the node belongs to, from 0; <see cref="CutsceneLimits.SCENE"/> for the
        /// scene.</param>
        IReadOnlyList<ICutsceneCommand> Split(int actor, string text, ICollection<string> warnings);

        /// <summary>The animation a command asks for; false for a command that is not about animations.</summary>
        bool TryGetAnimation(ICutsceneCommand command, out AnimationRequest animation);

        /// <summary>The view's way back from a scene's camera to the player's.</summary>
        /// <param name="placeRate">How fast the view's place moves as the glide begins, in units a second.</param>
        /// <param name="lookRate">The same for the point it looks at.</param>
        IGlide Glide(View from, View to, Vector3 placeRate, Vector3 lookRate);

        /// <summary>A shaking of the view, still at first.</summary>
        IQuake Quake();

        /// <summary>The beam of a script's "beam" command; null when there are too few arguments.</summary>
        IBeam Beam(IReadOnlyList<string> arguments);

        /// <summary>The beam of a dialog's command, by the words after its name; null when there are too few.</summary>
        IBeam DialogBeam(IReadOnlyList<string> words);

        /// <summary>The pitch and yaw that look along a direction, roll 0.</summary>
        Vector3 AnglesOf(Vector3 direction);

        /// <summary>The direction, of length 1, that a pitch and yaw look along.</summary>
        Vector3 DirectionOf(Vector3 angles);
    }

    public static class CutsceneLimits
    {
        /// <summary>How many actors a script has.</summary>
        public const int ACTORS = 70;

        /// <summary>The "actor" of a command for the whole scene.</summary>
        public const int SCENE = -1;

        /// <summary>The seconds of one step of the clock.</summary>
        public const float TICK = 0.1f;
    }

    /// <summary>A script as read.</summary>
    public interface ICutscene
    {
        int Id { get; }

        string Title { get; }

        int Version { get; }

        bool HasInterrupt { get; }

        /// <summary>What was wrong in the file and could be passed over.</summary>
        IReadOnlyList<string> Warnings { get; }

        /// <summary>
        /// The script with the places that are written relative to two bodies worked out for these two. The script
        /// itself does not change.
        /// </summary>
        /// <param name="isSame">Whether both are the same body.</param>
        ICutscene Between(Body source, Body target, bool isSame);

        /// <summary>A playing of the script, not started yet.</summary>
        IPlayback Play();
    }

    /// <summary>Something that stands in the map: its place, the corners of its box around it, and its yaw.</summary>
    public readonly struct Body
    {
        public Body(Vector3 place, Vector3 lowest, Vector3 highest, float yaw)
        {
            Place = place;
            Lowest = lowest;
            Highest = highest;
            Yaw = yaw;
        }

        public Vector3 Place { get; }

        public Vector3 Lowest { get; }

        public Vector3 Highest { get; }

        public float Yaw { get; }
    }

    /// <summary>A script being played. One of the starts comes first, then steps.</summary>
    public interface IPlayback
    {
        /// <summary>Starts with the camera taken over from a view.</summary>
        /// <param name="fieldOfView">In degrees across; 0 for the usual one.</param>
        void Start(Vector3 viewPlace, Vector3 viewAngles, float fieldOfView);

        /// <summary>Starts beside the game, which keeps its camera.</summary>
        void StartBesideTheGame();

        /// <summary>Starts from the beginning again, for a script that goes round.</summary>
        void StartAgain();

        /// <summary>Starts as the script after another, which goes on from where that one is.</summary>
        void StartAfter(IPlayback previous);

        /// <summary>Goes on by a time.</summary>
        /// <returns>Whether the script still has something to come.</returns>
        bool Step(float seconds);

        /// <summary>
        /// The commands that came up since the last call, in order, those of the start included. What is wrong with one
        /// is told in <paramref name="warnings"/>, which may be null.
        /// </summary>
        IReadOnlyList<ICutsceneCommand> TakeCommands(ICollection<string> warnings);

        /// <summary>The script's own time in seconds.</summary>
        float Time { get; }

        /// <summary>The actor that is the camera.</summary>
        int Camera { get; }

        /// <summary>The camera's angle of view, in degrees across.</summary>
        float FieldOfView { get; }

        /// <summary>How fast the camera moves, in units a second.</summary>
        Vector3 CameraRate { get; }

        /// <summary>How fast what the camera looks at moves, in units a second.</summary>
        Vector3 LookRate { get; }

        Vector3 PlaceOf(int actor);

        Vector3 AnglesOf(int actor);

        Vector3 ScaleOf(int actor);

        /// <summary>Whether the script does anything with the actor.</summary>
        bool IsUsed(int actor);

        /// <summary>Whether the script gives the actor a size.</summary>
        bool IsScaled(int actor);

        /// <summary>
        /// An actor is given something of the map that stands at a place, and moves from there. Does nothing for a
        /// number that is no actor.
        /// </summary>
        /// <param name="always">Whether to do it even when the actor is past its first place.</param>
        void Anchor(int actor, Vector3 place, bool always);

        /// <summary>Puts an actor at a place now. Does nothing for a number that is no actor.</summary>
        void Put(int actor, Vector3 place);
    }

    /// <summary>One command of a script.</summary>
    public interface ICutsceneCommand
    {
        /// <summary>The actor it is for, or <see cref="CutsceneLimits.SCENE"/>.</summary>
        int Actor { get; }

        /// <summary>Its name, in lower case.</summary>
        string Name { get; }

        /// <summary>Its arguments as written.</summary>
        IReadOnlyList<string> Arguments { get; }

        /// <summary>An argument; empty when there is none at that index.</summary>
        string Text(int index);

        /// <summary>An argument as a whole number.</summary>
        int Whole(int index);

        /// <summary>An argument as a real number.</summary>
        float Real(int index);

        /// <summary>An argument as a whole number that may be written in base 16 or 8.</summary>
        long Code(int index);
    }

    public enum AnimationKind
    {
        Once,
        Loop,
        Hold,
        Frame,
        Clear,
    }

    /// <summary>What a command asks of an actor's animations.</summary>
    public readonly struct AnimationRequest
    {
        public AnimationRequest(AnimationKind kind, int group, char letter, int frame, bool isAtOnce)
        {
            Kind = kind;
            Group = group;
            Letter = letter;
            Frame = frame;
            IsAtOnce = isAtOnce;
        }

        public AnimationKind Kind { get; }

        /// <summary>The group's number, from 0; 0 for <see cref="AnimationKind.Clear"/>.</summary>
        public int Group { get; }

        /// <summary>The animation's letter; '\0' for none.</summary>
        public char Letter { get; }

        /// <summary>The frame to show, for <see cref="AnimationKind.Frame"/>; else 0.</summary>
        public int Frame { get; }

        /// <summary>Whether what plays is broken off rather than waited for.</summary>
        public bool IsAtOnce { get; }
    }

    /// <summary>A view: where it is, and the point it looks at.</summary>
    public readonly struct View
    {
        public View(Vector3 place, Vector3 look)
        {
            Place = place;
            Look = look;
        }

        public Vector3 Place { get; }

        public Vector3 Look { get; }
    }

    public interface IGlide
    {
        View Now { get; }

        /// <summary>One frame.</summary>
        /// <param name="seconds">How long it lasts.</param>
        /// <returns>Whether the glide is over; <see cref="Now"/> is then the player's view.</returns>
        bool Step(float seconds);
    }

    public interface IQuake
    {
        bool IsShaking { get; }

        /// <summary>What is added to the view's angles.</summary>
        Vector3 Turn { get; }

        /// <summary>What is added to the view's place.</summary>
        Vector3 Shift { get; }

        /// <summary>How much the water's waves are raised; 0 for not at all.</summary>
        float Swell { get; }

        /// <param name="turn">The most each angle is off.</param>
        /// <param name="along">The most the place is off along the camera's forward, right and up.</param>
        /// <param name="cameraAngles">The camera's angles now.</param>
        void Start(Vector3 turn, Vector3 along, Vector3 cameraAngles);

        /// <summary>The view is still at once. The water goes on as it was, calming down or not.</summary>
        void Stop();

        /// <summary>One frame.</summary>
        /// <param name="seconds">How long it lasts.</param>
        /// <param name="random">Gives a new number from 0 to 1 at each call, each as likely as the next.</param>
        void Step(float seconds, Func<float> random);

        /// <summary>The water is still at once.</summary>
        void StillWater();
    }

    public interface IBeam
    {
        /// <summary>The spot on the source's model where the beam starts; null for the source's place.</summary>
        string SourceSpot { get; }

        /// <summary>The spot on the target's model where the beam ends; null for the target's place.</summary>
        string TargetSpot { get; }

        /// <summary>Who the beam goes to, as written; empty for a dialog's beam.</summary>
        string Target { get; }

        /// <summary>The actor the beam goes to, from 0; null when the target is not given by a number.</summary>
        int? TargetActor { get; }

        /// <summary>The number of the beam's picture; 0 for none.</summary>
        int Picture { get; }

        /// <summary>One frame, after it was drawn.</summary>
        /// <returns>Whether the beam is still there.</returns>
        bool Step(float frameSeconds);

        /// <summary>The beam is gone: nothing of it is seen, and <see cref="Step"/> says so.</summary>
        void Kill();

        /// <summary>The squares that show the beam now; none when it cannot be seen.</summary>
        IReadOnlyList<BeamSquare> Squares(Vector3 source, Vector3 target, BeamSurroundings surroundings);
    }

    /// <summary>What a beam's squares depend on besides its ends.</summary>
    public sealed class BeamSurroundings
    {
        public Vector3 Eye { get; set; }

        /// <summary>The clock in seconds.</summary>
        public float Seconds { get; set; }

        /// <summary>
        /// The size of the beam's picture; 0 when it could not be had, and the beam is drawn without.
        /// </summary>
        public int PictureWidth { get; set; }

        public int PictureHeight { get; set; }

        /// <summary>Gives a new number from 0 to 1 at each call, each as likely as the next.</summary>
        public Func<float> Random { get; set; }
    }

    /// <summary>
    /// A square of a beam, all of one colour, drawn by adding it to the picture. Its corners go round it: A and D are at
    /// the end nearer the beam's source, B and C at the other, and A and B are on the same side.
    /// </summary>
    public readonly struct BeamSquare
    {
        public BeamSquare(Vector3 color, bool hasPicture, BeamCorner a, BeamCorner b, BeamCorner c, BeamCorner d)
        {
            Color = color;
            HasPicture = hasPicture;
            A = a;
            B = b;
            C = c;
            D = d;
        }

        public Vector3 Color { get; }

        public bool HasPicture { get; }

        public BeamCorner A { get; }

        public BeamCorner B { get; }

        public BeamCorner C { get; }

        public BeamCorner D { get; }
    }

    public readonly struct BeamCorner
    {
        public BeamCorner(Vector3 place, float alpha, Vector2 inPicture)
        {
            Place = place;
            Alpha = alpha;
            InPicture = inPicture;
        }

        public Vector3 Place { get; }

        public float Alpha { get; }

        /// <summary>Where in the picture it lies, in whole pictures; the picture repeats.</summary>
        public Vector2 InPicture { get; }
    }
}
