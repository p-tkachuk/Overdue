using System;
using System.Collections.Generic;
using System.Linq;
using Overdue.Levels;
using Overdue.Models;
using Overdue.Stories;

namespace Overdue.Play
{
    /// <summary>
    /// Has the models read of those who come into a level later than itself, and what is on them. A model has to be
    /// there before its pictures can be asked for, so that takes two steps.
    /// </summary>
    internal sealed class ModelsAhead
    {
        private const string PARTY_CLASS = "character_";

        private readonly Parts parts;
        private readonly Func<string, bool> isMet;

        /// <param name="isMet">Whether a condition of a model's look is met now.</param>
        public ModelsAhead(Parts parts, Func<string, bool> isMet)
        {
            this.parts = parts;
            this.isMet = isMet;
        }

        /// <summary>The class of a member of the party.</summary>
        public static string ClassOf(Member member) => PARTY_CLASS + member.Name.ToLowerInvariant();

        /// <summary>The model of a class, as the game's data writes it; null for none.</summary>
        public string ModelOf(string className) => parts.Kinds.Find(className)?.Model;

        /// <summary>Whether there is a model, and one that is read.</summary>
        public static bool IsOfFile(string model) =>
            !string.IsNullOrEmpty(model) && model != Look.SQUARE && model != Look.HYPERCUBE;

        /// <summary>
        /// The first step for those in which the party goes about. May be asked from any thread, while nobody changes the
        /// party.
        /// </summary>
        /// <param name="story">Null for none.</param>
        public void AskForParty(Story story)
        {
            foreach (string model in OfParty(story))
            {
                Ask(model);
            }
        }

        /// <summary>The second one for them.</summary>
        /// <param name="story">Null for none.</param>
        public void AskForPicturesOfParty(Story story)
        {
            foreach (string model in OfParty(story))
            {
                AskForPictures(model);
            }
        }

        /// <summary>Both steps for a model, for <see cref="ReadingOn"/>.</summary>
        /// <param name="model">As the game's data writes it.</param>
        public IEnumerable<Action> Steps(string model) =>
            new Action[] { () => Ask(model), () => AskForPictures(model) };

        /// <summary>The first step alone. May be asked from any thread.</summary>
        /// <param name="model">As the game's data writes it.</param>
        public void Ask(string model) => parts.Models.Ahead(parts.ModelFiles.Name(model).Path);

        /// <summary>The second one, by how it looks now. When the model has been read.</summary>
        /// <param name="model">As the game's data writes it.</param>
        public void AskForPictures(string model)
        {
            ModelName name = parts.ModelFiles.Name(model);
            ModelLook look = parts.Models.Get(name.Path)?.Look(name.Look, isMet);
            if (look == null)
            {
                return;
            }

            foreach (Skin skin in look.Skins)
            {
                for (Skin drawn = skin; drawn != null; drawn = drawn.Again)
                {
                    foreach (Pass pass in drawn.Passes)
                    {
                        parts.Pictures.Ahead(pass.Picture);
                    }
                }
            }
        }

        private IEnumerable<string> OfParty(Story story) => story == null
            ? Array.Empty<string>()
            : story.Party.Members.Select(member => ModelOf(ClassOf(member))).Where(IsOfFile);
    }
}
