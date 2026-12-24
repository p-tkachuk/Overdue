using Overdue.Settings;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Overdue.App
{
    /// <summary>
    /// Carries out the choices on how Unity draws. They are values of the project's render pipeline and quality level,
    /// which outlive a run in the Editor, so what they were is put back as the program ends.
    /// </summary>
    public sealed class PictureQuality
    {
        private const int EDGE_SAMPLES = 4;
        private const float FINER_SCALE = 2f;

        private readonly UniversalRenderPipelineAsset pipeline;
        private readonly int samplesBefore;
        private readonly float scaleBefore;
        private readonly AnisotropicFiltering filteringBefore;
        private readonly int syncBefore;

        public PictureQuality()
        {
            pipeline = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
            if (pipeline != null)
            {
                samplesBefore = pipeline.msaaSampleCount;
                scaleBefore = pipeline.renderScale;
            }

            filteringBefore = QualitySettings.anisotropicFiltering;
            syncBefore = QualitySettings.vSyncCount;
        }

        /// <summary>Draws as chosen; asked again whenever a choice changes.</summary>
        public void Apply(Choices choices)
        {
            bool isFiner = choices.HasSmoothPictures;
            Set(isFiner ? EDGE_SAMPLES : 1, isFiner ? FINER_SCALE : 1f,
                isFiner ? AnisotropicFiltering.ForceEnable : AnisotropicFiltering.Disable,
                choices.WaitsForScreen ? 1 : 0);
        }

        /// <summary>Puts back what was set before.</summary>
        public void Restore() => Set(samplesBefore, scaleBefore, filteringBefore, syncBefore);

        private void Set(int samples, float scale, AnisotropicFiltering filtering, int sync)
        {
            if (pipeline != null)
            {
                pipeline.msaaSampleCount = samples;
                pipeline.renderScale = scale;
            }

            QualitySettings.anisotropicFiltering = filtering;
            QualitySettings.vSyncCount = sync;
        }
    }
}
