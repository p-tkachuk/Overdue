using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Overdue.Levels;
using Overdue.Models;
using Overdue.Scenes;
using Overdue.Showing;

namespace Overdue.Tests
{
    /// <summary>
    /// A script on the <see cref="SceneStage"/>, for what is heard and seen for a moment. Its first actor has the
    /// clerk, its second the guard, and its third has nobody. All three stand still. It lasts ten seconds.
    /// </summary>
    internal sealed class EffectStage
    {
        public const string NAME = "first";
        public const float LENGTH = 10f;
        private const int CLERK = 0;
        private const int GUARD = 1;
        private const int NOBODY = 2;
        public static readonly Vector3 HERE = new Vector3(100f, 200f, 0f);
        public static readonly Vector3 THERE = new Vector3(400f, 200f, 0f);
        public static readonly Vector3 NOWHERE = new Vector3(10f, 20f, 30f);

        private readonly Dictionary<int, SortedDictionary<float, string>> orders =
            new Dictionary<int, SortedDictionary<float, string>>();

        private readonly SortedDictionary<float, string> ofTheScene = new SortedDictionary<float, string>();

        public EffectStage()
        {
            Clerk = Stage.Add("9:1", "clerk", HERE);
            Guard = Stage.Add("9:2", "guard", THERE);
            Say(CLERK, 0f, "linkent=9:1");
            Say(GUARD, 0f, "linkent=9:2");
            Say(NOBODY, 0f, "floor=0");
        }

        public SceneStage Stage { get; } = new SceneStage();

        public Entity Clerk { get; }

        public Entity Guard { get; }

        public EffectKit Kit => Stage.Kit;

        public Shown Shown => Stage.Shown;

        /// <summary>Commands for the clerk's actor.</summary>
        public EffectStage Say(string text, float at = 0f) => Say(CLERK, at, text);

        public EffectStage SayOfGuard(string text, float at = 0f) => Say(GUARD, at, text);

        public EffectStage SayOfNobody(string text, float at = 0f) => Say(NOBODY, at, text);

        public EffectStage SayOfTheScene(string text, float at = 0f)
        {
            Add(ofTheScene, at, text);
            return this;
        }

        /// <summary>The script as it was written so far, under another name too.</summary>
        public EffectStage Write(string name, float length = LENGTH)
        {
            ScriptText script = new ScriptText()
                .Stands(CLERK, HERE).Stands(GUARD, THERE).Stands(NOBODY, NOWHERE).Lasts(length);
            foreach (KeyValuePair<int, SortedDictionary<float, string>> one in orders)
            {
                script.Orders(one.Key, one.Value.Select(node => (node.Key, node.Value)).ToArray());
            }

            script.Orders(ofTheScene.Select(node => (node.Key, node.Value)).ToArray());
            Stage.Write(name, script);
            return this;
        }

        /// <summary>
        /// Takes up the level and plays the script, beside the game unless it is said that it is a scene. What was
        /// asked as the level was entered is forgotten.
        /// </summary>
        public EffectStage Play(bool isScene = false, bool loops = false)
        {
            Write(NAME);
            Stage.Enter();
            GoOutOfTheBlack();
            Kit.Notes.Take();
            Kit.Notes.Ahead.Clear();
            Scene = Stage.Scenes.Play(new SceneOrder(NAME) { IsAmbient = !isScene, Loops = loops });
            return this;
        }

        public IScene Scene { get; private set; }

        // The black with which the level begins is gone before anything of the script is done.
        private void GoOutOfTheBlack()
        {
            const int PICTURES = 10;
            for (int picture = 0; picture < PICTURES; picture++)
            {
                Stage.Clock.Advance(Overdue.Timing.Clock.TICK, false, false);
                Stage.Scenes.Show(Shown);
            }
        }

        public EffectStage Tick(int count = 1)
        {
            Stage.Tick(count);
            return this;
        }

        /// <summary>What other parts were asked, and none of it any more.</summary>
        public string Heard() => Kit.Notes.Take();

        /// <summary>Gives somebody a model, which has no spots yet.</summary>
        public EffectModel GiveModel(Entity entity, string path)
        {
            var model = new EffectModel();
            Kit.Models.Add(path, model);
            entity.Look.Model = path;
            return model;
        }

        public static Lighting LitBy(Entity entity) => entity.Look.Lighting;

        private EffectStage Say(int actor, float at, string text)
        {
            if (!orders.TryGetValue(actor, out SortedDictionary<float, string> nodes))
            {
                orders.Add(actor, nodes = new SortedDictionary<float, string>());
            }

            Add(nodes, at, text);
            return this;
        }

        private static void Add(SortedDictionary<float, string> nodes, float at, string text) =>
            nodes[at] = nodes.TryGetValue(at, out string before) ? $"{before};{text}" : text;
    }
}
