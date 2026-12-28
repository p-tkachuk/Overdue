using System;
using System.Collections.Generic;
using System.Linq;
using Overdue.Asking;
using Overdue.Files;
using Overdue.Holding;
using Overdue.Levels;
using Overdue.Tools.Interface;
using UnityEngine;
using UnityEngine.UI;

namespace Overdue.Tools.Flying
{
    /// <summary>
    /// The panel with the music and the scenes of the map that is seen. A click on a track plays it as the music of the
    /// level, and a click on a scene closes the panel and plays the scene.
    /// </summary>
    internal sealed class LevelListsView
    {
        private const string PLAY_TRACK = "playlevelmusic";
        private const string PLAY_SCENE = "playscene";
        private const string END_SCENE = "stopscene";
        private const string ALL = "*";

        // A scene takes the view with one of its first ticks. One that shows nothing of its own never does.
        private const float LONGEST_WAIT = 1f;

        private const int CANVAS_ORDER = 5;
        private const float WIDTH = 470f;
        private const int PADDING = 14;
        private const float SPACING = 8f;
        private const float TRACK_HEIGHT = 46f;
        private const float SCENE_HEIGHT = 30f;
        private const float BUTTON_HEIGHT = 32f;

        private static readonly Color PANEL_COLOR = new Color(0.04f, 0.04f, 0.06f, 0.88f);

        private readonly IGameFiles files;
        private readonly ICommands commands;
        private readonly Holds holds;
        private readonly Font font = UiKit.LoadFont();
        private readonly GameObject root;
        private readonly Transform panel;
        private readonly Text title;
        private readonly VirtualList tracks;
        private readonly VirtualList scenes;

        private Level level;
        private string music;
        private IReadOnlyList<Track> trackNames = Array.Empty<Track>();
        private IReadOnlyList<string> sceneNames = Array.Empty<string>();

        // Whether a scene that was asked for here is seen, and until when it may still take the view.
        private bool isWatching;
        private float awaitedUntil;

        /// <param name="commands">Those of the dialogs, which play both.</param>
        public LevelListsView(Transform parent, IGameFiles files, ICommands commands, Holds holds)
        {
            this.files = files;
            this.commands = commands;
            this.holds = holds;
            Canvas canvas = UiKit.CreateCanvas("LevelLists", parent, CANVAS_ORDER, true);
            root = canvas.gameObject;
            Image background = UiKit.CreateImage("Panel", root.transform, PANEL_COLOR, true);
            RectTransform side = background.rectTransform;
            side.anchorMin = new Vector2(1f, 0f);
            side.anchorMax = Vector2.one;
            side.pivot = new Vector2(1f, 0.5f);
            side.sizeDelta = new Vector2(WIDTH, 0f);
            panel = side;
            var layout = side.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(PADDING, PADDING, PADDING, PADDING);
            layout.spacing = SPACING;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandHeight = false;

            title = AddLine(string.Empty, 24, Color.white, 32f);
            AddLine("Music: a click plays it in the level", 16, UiKit.SECONDARY_TEXT_COLOR, 22f);
            tracks = new VirtualList(panel, font, TRACK_HEIGHT, 18, 14, index => PlayTrack(trackNames[index].Name));
            AddButton("No music", () => PlayTrack(string.Empty));
            AddLine("Scenes: a click plays one, seen as the game shows it", 16, UiKit.SECONDARY_TEXT_COLOR, 22f);
            scenes = new VirtualList(panel, font, SCENE_HEIGHT, 17, 0, PlayScene);
            AddButton("End what plays", () => commands.Run(new ToolCall(END_SCENE, ALL)));
            AddLine("F9 closes this", 14, UiKit.SECONDARY_TEXT_COLOR, 18f);
            IsOpen = false;
        }

        public bool IsOpen
        {
            get => root.activeSelf;
            set => root.SetActive(value);
        }

        /// <summary>
        /// Whether a scene that was asked for here is seen now. To be asked while the tool holds nothing itself.
        /// </summary>
        public bool IsWatching()
        {
            isWatching &= holds.Of(Things.View) == Holder.Scene || Time.realtimeSinceStartup < awaitedUntil;
            return isWatching;
        }

        /// <summary>Shows what the level has, and what plays now. Once a frame while it is open.</summary>
        public void Refresh(Level now)
        {
            if (now != level)
            {
                level = now;
                trackNames = LevelLists.Tracks(files, now.Map.Name);
                sceneNames = LevelLists.Scenes(files, now.Map.Name);
                title.text = now.Map.Name;
                tracks.SetEntries(trackNames.Count, Describe);
                scenes.SetEntries(sceneNames.Count, index => (sceneNames[index], string.Empty));
                music = null;
            }

            if (music != now.Music)
            {
                music = now.Music;
                string playing = music?.Replace('\\', '/');
                tracks.Select(trackNames.ToList().FindIndex(track =>
                    string.Equals(track.Name, playing, StringComparison.OrdinalIgnoreCase)), true);
            }

            tracks.Refresh();
            scenes.Refresh();
        }

        public void Discard() => UnityEngine.Object.Destroy(root);

        private (string, string) Describe(int index) => (
            trackNames[index].Name, trackNames[index].IsOfMap ? "asked for by the dialogs of this map" : string.Empty);

        private void PlayTrack(string name) => commands.Run(new ToolCall(PLAY_TRACK, name));

        private void PlayScene(int index)
        {
            IsOpen = false;
            isWatching = commands.Run(new ToolCall(PLAY_SCENE, sceneNames[index]));
            awaitedUntil = Time.realtimeSinceStartup + LONGEST_WAIT;
        }

        private Text AddLine(string words, int size, Color color, float height)
        {
            Text line = UiKit.CreateText("Line", panel, font, size, color);
            line.text = words;
            line.gameObject.AddComponent<LayoutElement>().preferredHeight = height;
            return line;
        }

        private void AddButton(string label, Action clicked)
        {
            Image image = UiKit.CreateImage(label, panel, Color.white, true);
            image.gameObject.AddComponent<LayoutElement>().preferredHeight = BUTTON_HEIGHT;
            var button = image.gameObject.AddComponent<Button>();
            UiKit.ApplyButtonColors(button, image);
            button.onClick.AddListener(() => clicked());
            Text text = UiKit.CreateText(
                "Label", image.transform, font, 17, UiKit.TEXT_COLOR, TextAnchor.MiddleCenter);
            text.text = label;
            UiKit.Stretch(text.rectTransform);
        }
    }
}
