using System;
using System.Linq;

namespace Overdue.Tests
{
    /// <summary>The 38 settings of spec.md, 3, in their order, with made-up numbers.</summary>
    internal static class SettingNames
    {
        /// <summary>The first row of those that are every user's.</summary>
        public const int EVERYBODYS = 28;

        public static readonly string[] ALL =
        {
            "u_e_sensitivity", "u_e_m_yaw", "u_e_m_pitch", "u_e_pri_x_sensitivity", "u_e_pri_y_sensitivity",
            "u_e_sec_x_sensitivity", "u_e_sec_y_sensitivity", "u_e_cam_fardist", "u_e_cam_lift", "u_e_cam_lagfactor",
            "u_e_cam_fwddist",
            "u_i_sensitivity", "u_i_m_yaw", "u_i_m_pitch", "u_i_cam_fardist", "u_i_cam_lift", "u_i_cam_lagfactor",
            "u_i_pri_x_sensitivity", "u_i_pri_y_sensitivity", "u_i_sec_x_sensitivity", "u_i_sec_y_sensitivity",
            "u_i_cam_oh", "u_i_cam_ov", "u_i_cam_ih", "u_i_cam_iv", "u_i_cam_fwddist",
            "u_savealways", "u_subtitles",
            "u_gl_mode", "u_gl_gamma", "u_vid_fullscreen", "u_msound_mastervolume", "u_msound_ambientvolume",
            "u_msound_interfacevolume", "u_msound_dialogvolume", "u_msound_musicvolume", "u_msound_3d_provider",
            "u_usefancy2dgraphics",
        };

        /// <summary>
        /// Made up: whole numbers and fractions by turns, and no range for every fifth, which has -1 for both ends.
        /// </summary>
        public static (float Lowest, float Highest, float Start) Numbers(int row) => row % 5 == 4
            ? (-1f, -1f, row)
            : (row / 8f, row + 10f, row % 2 == 0 ? row : row + 0.25f);

        /// <summary>The start of a setting as it is written: a fraction with six digits.</summary>
        public static string Start(string setting)
        {
            int row = Array.IndexOf(ALL, setting);
            return row % 5 != 4 && row % 2 == 1 ? row + ".250000" : row.ToString();
        }

        /// <summary>The lines of a written file, for settings that are as they are at first.</summary>
        public static string Lines(bool areEverybodys, params (string Name, string Value)[] changed) =>
            string.Concat(ALL.Where((_, row) => row >= EVERYBODYS == areEverybodys).Select(name =>
            {
                string value = changed.Where(one => one.Name == name).Select(one => one.Value).FirstOrDefault();
                return $"set {name} \"{value ?? Start(name)}\"\r\n";
            }));
    }
}
