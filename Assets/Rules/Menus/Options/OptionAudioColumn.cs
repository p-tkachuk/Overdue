using System.Collections.Generic;
using Overdue.Painting;
using Overdue.Showing;

namespace Overdue.Menus
{
    /// <summary>The column for the sound.</summary>
    internal sealed class OptionAudioColumn : OptionColumn
    {
        private const string DIMENSIONS = "msound_3d_provider";

        private const int LEFT = 494, MOVING = 0, SLIDER_LEFT = 504, BUTTON_LEFT = 499;
        private const int MASTER_TOP = 59, AMBIENT_TOP = 86, INTERFACE_TOP = 113, CINEMATIC_TOP = 140, MUSIC_TOP = 167;
        private const int DIMENSIONS_TOP = 198, DEFAULTS_TOP = 224;

        private readonly PushButton dimensions;

        public OptionAudioColumn(OptionTools tools, OptionNumbers numbers)
            : base(tools, numbers, LEFT, "AudioOptions", MOVING, "fs_audio")
        {
            Master = AddVolume(MASTER_TOP, "MasterVolume", "AdjustMasterSoundVolume", "msound_mastervolume");
            Ambient = AddVolume(
                AMBIENT_TOP, "AmbientVolume", "AdjustAmbientSoundEffectsVolume", "msound_ambientvolume");
            Interface = AddVolume(
                INTERFACE_TOP, "InterfaceVolume", "AdjustInterfaceSoundVolume", "msound_interfacevolume");
            Cinematic = AddVolume(CINEMATIC_TOP, "CinematicVolume", "AdjustSpokenDialogVolume", "msound_dialogvolume");
            Music = AddVolume(MUSIC_TOP, "MusicVolume", "AdjustBackgroundMusicVolume", "msound_musicvolume");
            dimensions = AddButton(
                BUTTON_LEFT, DIMENSIONS_TOP, LOW, true, "Specify3dAudioOptions", TurnDimensionsOff);
            PushButton defaults = AddButton(
                BUTTON_LEFT, DEFAULTS_TOP, LOW, true, "LoadDefaultValuesForAudioOptions", GoToStart);
            defaults.Text = tools.Text("Defaults");
            Defaults = defaults;
            LeadRound();
        }

        public Control Master { get; }

        public Control Ambient { get; }

        public Control Interface { get; }

        public Control Cinematic { get; }

        public Control Music { get; }

        public Control Dimensions => dimensions;

        public Control Defaults { get; }

        public override void PaintCaptions(List<Cutout> to) => PaintCaption(to, dimensions, "Text3dSoundOptions");

        // There is no such sound here, whatever the setting says.
        protected override void Name() => dimensions.Text = Tools.Text("Off");

        private Control AddVolume(int y, string title, string help, string setting) =>
            AddSlider(SLIDER_LEFT, y, title, help, setting).Control;

        private void TurnDimensionsOff() => Numbers.Want(DIMENSIONS, 0f);

        private void GoToStart()
        {
            foreach (OptionSlider slider in Sliders)
            {
                slider.GoToStart();
                slider.WriteAndUse();
            }

            TurnDimensionsOff();
        }
    }
}
