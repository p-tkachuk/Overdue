using System;
using System.Collections.Generic;
using System.Linq;
using Overdue.App;
using Overdue.Holding;
using Overdue.Levels;
using Overdue.Models;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Overdue.Tools.Npcs
{
    /// <summary>
    /// Shows everybody and everything of the game's table that has a model, one after another in a room with nothing
    /// else, with what they can do and the looks that they have. The room is a level of the program like any other,
    /// so they are read, moved, lit and drawn as in the game. It is in a scene of its own, beside the program and
    /// before it in each frame.
    /// </summary>
    [DefaultExecutionOrder(-100)]
    public sealed class NpcViewer : MonoBehaviour
    {
        // The look that a class has when none is named.
        private const string OWN_LOOK = "(chosen)";
        private const string NO_DESCRIPTION = "none";

        private const Things HELD = Things.Keys | Things.Pointer | Things.Leader | Things.View;

        [SerializeField] private Program program;
        [SerializeField] private Shader roomShader;

        private readonly List<UnityEngine.Object> created = new List<UnityEngine.Object>();
        private readonly OrbitCamera orbit = new OrbitCamera();
        private readonly HashSet<NpcGroup> shownGroups = new HashSet<NpcGroup>
        {
            NpcGroup.Party, NpcGroup.Npc, NpcGroup.Enemy, NpcGroup.Other,
        };

        private NpcViewerPanel panel;

        // Null until the room is there.
        private NpcCatalog catalog;
        private Rehearsal rehearsal;
        private NpcControls controls;
        private NpcKeys keys;

        // What the list has now, and who of it was picked last.
        private IReadOnlyList<EntityKind> found = Array.Empty<EntityKind>();
        private EntityKind shown;

        // Null when nobody is there.
        private Guest guest;
        private float yaw;

        internal NpcViewerPanel Panel => panel;

        private void Start()
        {
            panel = new NpcViewerPanel(transform, Pick, Play);
            ViewerRoom.Build(transform, roomShader, created);
            if (program.Folder.Data == null)
            {
                panel.Status.text = "There is no copy of the game. The scene Main asks for its folder.";
                return;
            }

            panel.Status.text = "The game is being read...";
            program.Open();
            program.Game.Enter(() => program.Parts.Levels.Enter(new EmptyRoom(), new Arrival()));
        }

        private void OnDestroy() => created.ForEach(Destroy);

        private void Update()
        {
            if (program.Game == null)
            {
                return;
            }

            program.Game.Holds.Take(Holder.Tool, HELD);
            Keyboard keyboard = Keyboard.current;
            if (catalog == null && !Begin())
            {
                return;
            }

            if (keyboard != null)
            {
                keys.Read(keyboard);
            }

            orbit.Follow(Mouse.current, keyboard != null && keyboard.shiftKey.isPressed, NpcViewerPanel.IsPointerOver);
            program.Game.Views[Holder.Tool] = orbit.ToEye();
            rehearsal.Frame();
            controls.Refresh();
            panel.Characters.Refresh();
            panel.Animations.Refresh();
            panel.Frame.text = FrameText();
        }

        // Once the room is there. False as long as it is not.
        private bool Begin()
        {
            program.Game.Views[Holder.Tool] = orbit.ToEye();
            if (program.Game.Level == null)
            {
                return false;
            }

            catalog = new NpcCatalog(program.Parts.Kinds);
            rehearsal = new Rehearsal(program.Game.Clock);
            controls = new NpcControls(
                panel, rehearsal, orbit, () => program.Game.Clock.Rate, rate => program.Game.Clock.Rate = rate, Turn,
                LookAtAll, () => panel.Animations.Select(-1, false));
            keys = new NpcKeys(panel, rehearsal, StepGuest, StepSequence, LookAtAll);
            AddGroups();
            panel.Search.onValueChanged.AddListener(_ => Filter());
            Filter();
            return true;
        }

        private void AddGroups()
        {
            foreach (NpcGroup group in Enum.GetValues(typeof(NpcGroup)))
            {
                Button button = null;
                button = panel.AddButton(panel.KindRow, $"{group} {catalog.CountOf(group)}", () =>
                {
                    if (!shownGroups.Remove(group))
                    {
                        shownGroups.Add(group);
                    }

                    NpcViewerPanel.ShowOn(button, shownGroups.Contains(group));
                    Filter();
                });
                NpcViewerPanel.ShowOn(button, shownGroups.Contains(group));
            }
        }

        private void Filter()
        {
            found = catalog.Find(panel.Search.text, shownGroups);
            panel.Characters.SetEntries(found.Count, index => LinesOf(found[index]));
            panel.Status.text = $"{found.Count} of {catalog.Kinds.Count} classes";
            panel.Characters.Select(IndexOfShown(), true);
        }

        private int IndexOfShown() => found.ToList().IndexOf(shown);

        private void Pick(int index)
        {
            panel.Characters.Select(index, true);
            Show(found[index], null);
        }

        private void StepGuest(int by)
        {
            if (found.Count > 0)
            {
                int at = IndexOfShown();
                Pick(at < 0 ? 0 : Mathf.Clamp(at + by, 0, found.Count - 1));
            }
        }

        /// <param name="look">Null for the one that the class has.</param>
        private void Show(EntityKind kind, string look)
        {
            guest?.Leave();
            shown = kind;
            guest = Guest.Bring(program.Parts, program.Game.Level, kind, look, yaw);
            rehearsal.Take(guest);
            IReadOnlyList<Sequence> sequences = rehearsal.Sequences;
            panel.Animations.SetEntries(sequences.Count, index => (LineOf(sequences[index]), string.Empty));
            if (guest == null)
            {
                panel.Info.text = $"{kind.Name}\n{kind.Model}\nIt cannot be shown; the log says why.";
                panel.SetProfiles(Array.Empty<string>(), null, null);
                return;
            }

            IReadOnlyList<string> looks = guest.Model.LookNames;
            panel.SetProfiles(
                looks.Count == 0 ? looks : looks.Prepend(OWN_LOOK).ToArray(), look ?? OWN_LOOK,
                picked => Show(kind, picked == OWN_LOOK ? null : picked));
            panel.Info.text = InfoOf(kind, guest);
            LookAtAll();
        }

        private void Play(int index)
        {
            panel.Animations.Select(index, true);
            rehearsal.Play(index);
        }

        private void StepSequence(int by)
        {
            int count = rehearsal.Sequences.Count;
            if (count > 0)
            {
                Play(rehearsal.Chosen < 0 ? 0 : (rehearsal.Chosen + by + count) % count);
            }
        }

        private void Turn(float degrees)
        {
            yaw = Mathf.Repeat(yaw + degrees, 360f);
            guest?.Turn(yaw);
        }

        private void LookAtAll()
        {
            if (guest != null)
            {
                orbit.Frame(guest.Bounds());
            }
        }

        private string FrameText()
        {
            if (guest == null)
            {
                return string.Empty;
            }

            int frame = guest.Entity.Look.Moment.Frame;
            string within = rehearsal.SequenceOf(frame) is Sequence sequence
                ? $"   {sequence.Name} {frame - sequence.First + 1} of {sequence.Count}" : string.Empty;
            return $"Frame {frame}{within}{(rehearsal.IsPaused ? "   (paused)" : string.Empty)}";
        }

        private static (string, string) LinesOf(EntityKind kind) =>
            (kind.Name, $"{kind.Nature}  {kind.Model}{(IsDescribed(kind) ? $"  - {kind.Description}" : string.Empty)}");

        private static bool IsDescribed(EntityKind kind) =>
            kind.Description.Length > 0 && kind.Description != NO_DESCRIPTION;

        private static string LineOf(Sequence sequence) =>
            $"{sequence.Name}   {sequence.Count} frames from {sequence.First}";

        private static string InfoOf(EntityKind kind, Guest guest)
        {
            System.Numerics.Vector3 size = kind.Highest - kind.Lowest;
            return string.Join(
                "\n",
                $"{kind.Name}   ({NpcCatalog.GroupOf(kind)}, {kind.Nature})",
                $"Model: {guest.Entity.Look.Model}",
                $"Frames: {guest.Model.FrameCount}   animations: {guest.Model.Sequences.Count}",
                FormattableString.Invariant(
                    $"Scale: {kind.Scale.X:0.##} {kind.Scale.Y:0.##} {kind.Scale.Z:0.##}   box: {size.X:0} x {size.Y:0} x {size.Z:0}"),
                FormattableString.Invariant(
                    $"Walk {kind.WalkSpeed:0}   run {kind.RunSpeed:0}   solid {(kind.IsSolid ? "yes" : "no")}"),
                IsDescribed(kind) ? $"Description: {kind.Description}" : string.Empty);
        }
    }
}
