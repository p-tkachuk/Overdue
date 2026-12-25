using System;
using System.Collections.Generic;
using Overdue.Models;

namespace Overdue.Unity.Levels
{
    /// <summary>The models of a level as they are drawn, each made when it is asked for the first time.</summary>
    internal sealed class ModelShelf : IDisposable
    {
        private readonly ModelSource source;
        private readonly PassShelf passes;
        private readonly Dictionary<string, ModelForm> forms = new Dictionary<string, ModelForm>();

        public ModelShelf(ModelSource source, PassShelf passes)
        {
            this.source = source;
            this.passes = passes;
        }

        /// <summary>Whether <see cref="Get"/> has nothing to wait for.</summary>
        public bool IsReady => source.Models.IsReady;

        /// <summary>Has a model read, for later.</summary>
        /// <param name="written">As the game's data writes it.</param>
        public void Ahead(string written) => source.Models.Ahead(source.Names.Name(written).Path);

        /// <summary>
        /// The model as it is to look now. When the name says nothing about that, it goes by the conditions that hold.
        /// </summary>
        /// <param name="written">As the game's data writes it.</param>
        /// <returns>Null when there is nothing to see.</returns>
        public LookForm Get(string written)
        {
            ModelName name = source.Names.Name(written);
            if (!forms.TryGetValue(name.Path, out ModelForm form))
            {
                IModel model = source.Models.Get(name.Path);
                if (model == null)
                {
                    return null;
                }

                form = new ModelForm(model, name.Path, passes);
                forms.Add(name.Path, form);
            }

            ModelLook look = form.Model.Look(name.Look, source.Holds);
            return look == null ? null : form.Get(look);
        }

        public void Dispose()
        {
            foreach (ModelForm form in forms.Values)
            {
                form.Dispose();
            }

            forms.Clear();
        }
    }
}
