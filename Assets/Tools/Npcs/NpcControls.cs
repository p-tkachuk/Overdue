using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Overdue.Tools.Npcs
{
    /// <summary>
    /// The buttons of the NPC viewer below the list of what the guest can do: they play, stop, turn and look, and show
    /// how things stand.
    /// </summary>
    internal sealed class NpcControls
    {
        private const float TURN = 45f;

        private static readonly float[] SPEEDS = { 0.25f, 0.5f, 1f, 2f };

        private readonly Rehearsal rehearsal;
        private readonly OrbitCamera orbit;
        private readonly Func<float> speed;
        private readonly Button pause;
        private readonly Button loop;
        private readonly Button hold;
        private readonly Button goBack;
        private readonly Button circle;
        private readonly List<(float Speed, Button Button)> speeds = new List<(float, Button)>();

        /// <param name="speed">How fast the time runs now.</param>
        /// <param name="setSpeed">Has it run faster or slower.</param>
        /// <param name="turn">Turns the guest by so many degrees.</param>
        /// <param name="frame">Looks at the whole guest.</param>
        /// <param name="cleared">Is told when nothing is chosen any more.</param>
        public NpcControls(
            NpcViewerPanel panel, Rehearsal rehearsal, OrbitCamera orbit, Func<float> speed, Action<float> setSpeed,
            Action<float> turn, Action frame, Action cleared)
        {
            this.rehearsal = rehearsal;
            this.orbit = orbit;
            this.speed = speed;
            pause = panel.AddButton(panel.PlayRow, "Pause", rehearsal.TogglePause);
            panel.AddButton(panel.PlayRow, "< Frame", () => rehearsal.Step(-1));
            panel.AddButton(panel.PlayRow, "Frame >", () => rehearsal.Step(1));
            panel.AddButton(panel.PlayRow, "Clear", () =>
            {
                rehearsal.Clear();
                cleared();
            });
            loop = panel.AddButton(panel.ModeRow, "Loop", () => Change(() => rehearsal.Loops = !rehearsal.Loops));
            hold = panel.AddButton(
                panel.ModeRow, "Hold end", () => Change(() => rehearsal.HoldsEnd = !rehearsal.HoldsEnd));
            goBack = panel.AddButton(
                panel.ModeRow, "Backwards", () => Change(() => rehearsal.GoesBack = !rehearsal.GoesBack));
            foreach (float one in SPEEDS)
            {
                speeds.Add((one, panel.AddButton(
                    panel.SpeedRow, FormattableString.Invariant($"x{one:0.##}"), () => setSpeed(one))));
            }

            panel.AddButton(panel.ViewRow, "Turn -45", () => turn(-TURN));
            panel.AddButton(panel.ViewRow, "Turn +45", () => turn(TURN));
            circle = panel.AddButton(panel.ViewRow, "Circle", () => orbit.AutoTurns = !orbit.AutoTurns);
            panel.AddButton(panel.ViewRow, "Frame view", frame);
        }

        /// <summary>Shows how things stand. Asked once a frame.</summary>
        public void Refresh()
        {
            NpcViewerPanel.SetLabel(pause, rehearsal.IsPaused ? "Play" : "Pause");
            NpcViewerPanel.ShowOn(pause, rehearsal.IsPaused);
            NpcViewerPanel.ShowOn(loop, rehearsal.Loops);
            NpcViewerPanel.ShowOn(hold, rehearsal.HoldsEnd);
            NpcViewerPanel.ShowOn(goBack, rehearsal.GoesBack);
            NpcViewerPanel.ShowOn(circle, orbit.AutoTurns);
            foreach ((float one, Button button) in speeds)
            {
                NpcViewerPanel.ShowOn(button, Mathf.Approximately(one, speed()));
            }
        }

        // It counts for what is chosen next, and for what plays at once.
        private void Change(Action change)
        {
            change();
            if (rehearsal.Chosen >= 0 && !rehearsal.IsPaused)
            {
                rehearsal.Play(rehearsal.Chosen);
            }
        }
    }
}
