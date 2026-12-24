using System;
using System.Collections.Generic;
using System.Linq;
using Overdue.Files;

namespace Overdue.Settings
{
    /// <summary>The player's settings, with their numbers from the installed game.</summary>
    internal sealed class SettingTable
    {
        private const string NUMBERS = "SettingNumbers";

        // A row of the numbers, and where in it each of those that count begins.
        private const int ROW_SIZE = 36;
        private const int LOWEST = 0;
        private const int HIGHEST = 4;
        private const int START = 8;

        // Without the numbers.
        private const float NO_END = -1f;
        private const float START_OF_ALL = 1f;

        private static readonly string[] USERS_NAMES =
        {
            "u_e_sensitivity", "u_e_m_yaw", "u_e_m_pitch", "u_e_pri_x_sensitivity", "u_e_pri_y_sensitivity",
            "u_e_sec_x_sensitivity", "u_e_sec_y_sensitivity", "u_e_cam_fardist", "u_e_cam_lift", "u_e_cam_lagfactor",
            "u_e_cam_fwddist",
            "u_i_sensitivity", "u_i_m_yaw", "u_i_m_pitch", "u_i_cam_fardist", "u_i_cam_lift", "u_i_cam_lagfactor",
            "u_i_pri_x_sensitivity", "u_i_pri_y_sensitivity", "u_i_sec_x_sensitivity", "u_i_sec_y_sensitivity",
            "u_i_cam_oh", "u_i_cam_ov", "u_i_cam_ih", "u_i_cam_iv", "u_i_cam_fwddist",
            "u_savealways", "u_subtitles",
        };

        private static readonly string[] EVERYBODYS_NAMES =
        {
            "u_gl_mode", "u_gl_gamma", "u_vid_fullscreen", "u_msound_mastervolume", "u_msound_ambientvolume",
            "u_msound_interfacevolume", "u_msound_dialogvolume", "u_msound_musicvolume", "u_msound_3d_provider",
            "u_usefancy2dgraphics",
        };

        private readonly Dictionary<string, Setting> byName;

        public SettingTable(IGameTexts texts)
        {
            byte[] numbers = texts.Table(NUMBERS);
            string[] names = USERS_NAMES.Concat(EVERYBODYS_NAMES).ToArray();
            bool hasNumbers = numbers.Length == names.Length * ROW_SIZE;
            Setting[] all = names.Select((name, row) => hasNumbers
                ? Read(name, numbers, row * ROW_SIZE)
                : new Setting(name, NO_END, NO_END, START_OF_ALL)).ToArray();
            Users = all.Take(USERS_NAMES.Length).ToArray();
            Everybodys = all.Skip(USERS_NAMES.Length).ToArray();
            byName = all.ToDictionary(setting => setting.Name, StringComparer.OrdinalIgnoreCase);
        }

        /// <summary>Those that each user has for himself, in their order in his file.</summary>
        public IReadOnlyList<Setting> Users { get; }

        /// <summary>Those that all users share, in their order in the file.</summary>
        public IReadOnlyList<Setting> Everybodys { get; }

        public IEnumerable<Setting> All => Users.Concat(Everybodys);

        /// <summary>Finds a setting by its name, whose case does not count.</summary>
        public bool TryFind(string name, out Setting setting) => byName.TryGetValue(name, out setting);

        private static Setting Read(string name, byte[] numbers, int row) => new Setting(
            name,
            BitConverter.ToSingle(numbers, row + LOWEST),
            BitConverter.ToSingle(numbers, row + HIGHEST),
            BitConverter.ToSingle(numbers, row + START));
    }
}
