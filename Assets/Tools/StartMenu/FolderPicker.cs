using System;
using System.Runtime.InteropServices;
using UnityEngine;

namespace Overdue.Tools.StartMenu
{
    /// <summary>
    /// The system's dialog for choosing a folder. In the Editor it is the Editor's; in a Windows player the Windows
    /// dialog (IFileOpenDialog with FOS_PICKFOLDERS), or the older "Browse for Folder" box where that cannot be made.
    /// The dialog holds the program until it closes. Elsewhere there is none: <see cref="IsAvailable"/> is false.
    /// </summary>
    internal static class FolderPicker
    {
        /// <summary>Whether this platform has a dialog to choose a folder.</summary>
        public static bool IsAvailable =>
#if UNITY_EDITOR || UNITY_STANDALONE_WIN
            true;
#else
            false;
#endif

        /// <summary>The folder chosen; null when the dialog was closed without one, or there is no dialog.</summary>
        /// <param name="startFolder">Where the dialog opens; null or a missing folder for the system's choice.</param>
        public static string Pick(string title, string startFolder)
        {
            string start = !string.IsNullOrEmpty(startFolder) && System.IO.Directory.Exists(startFolder)
                ? startFolder
                : null;
#if UNITY_EDITOR
            string chosen = UnityEditor.EditorUtility.OpenFolderPanel(title, start ?? string.Empty, string.Empty);
            return string.IsNullOrEmpty(chosen) ? null : chosen;
#elif UNITY_STANDALONE_WIN
            try
            {
                return PickModern(title, start);
            }
            catch (Exception error) when (error is COMException || error is InvalidCastException
                || error is NotSupportedException || error is TypeLoadException || error is EntryPointNotFoundException)
            {
                Debug.LogWarning($"The Windows folder dialog could not be opened ({error.Message}); using the older one.");
                return PickOld(title);
            }
#else
            return null;
#endif
        }

#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
        private const uint FOS_PICKFOLDERS = 0x20;
        private const uint FOS_FORCEFILESYSTEM = 0x40;
        private const uint FOS_PATHMUSTEXIST = 0x800;
        private const uint SIGDN_FILESYSPATH = 0x80058000;
        private const int ERROR_CANCELLED = unchecked((int)0x800704C7);

        private static string PickModern(string title, string start)
        {
            var dialog = (IFileOpenDialog)new FileOpenDialog();
            try
            {
                dialog.GetOptions(out uint options);
                dialog.SetOptions(options | FOS_PICKFOLDERS | FOS_FORCEFILESYSTEM | FOS_PATHMUSTEXIST);
                dialog.SetTitle(title);
                if (start != null)
                {
                    Guid shellItem = typeof(IShellItem).GUID;
                    if (SHCreateItemFromParsingName(start, IntPtr.Zero, ref shellItem, out IShellItem folder) == 0)
                    {
                        dialog.SetFolder(folder);
                        Marshal.ReleaseComObject(folder);
                    }
                }

                int shown = dialog.Show(GetActiveWindow());
                if (shown == ERROR_CANCELLED)
                {
                    return null;
                }

                Marshal.ThrowExceptionForHR(shown);
                dialog.GetResult(out IShellItem result);
                try
                {
                    result.GetDisplayName(SIGDN_FILESYSPATH, out IntPtr path);
                    try
                    {
                        return Marshal.PtrToStringUni(path);
                    }
                    finally
                    {
                        Marshal.FreeCoTaskMem(path);
                    }
                }
                finally
                {
                    Marshal.ReleaseComObject(result);
                }
            }
            finally
            {
                Marshal.ReleaseComObject(dialog);
            }
        }

        // SHBrowseForFolder, which every Windows has.
        private static string PickOld(string title)
        {
            const uint BIF_RETURNONLYFSDIRS = 0x1;
            const uint BIF_NEWDIALOGSTYLE = 0x40;
            var info = new BrowseInfo
            {
                Owner = GetActiveWindow(),
                Title = title,
                Flags = BIF_RETURNONLYFSDIRS | BIF_NEWDIALOGSTYLE,
            };
            IntPtr list = SHBrowseForFolderW(ref info);
            if (list == IntPtr.Zero)
            {
                return null;
            }

            try
            {
                var path = new System.Text.StringBuilder(1024);
                return SHGetPathFromIDListW(list, path) ? path.ToString() : null;
            }
            finally
            {
                Marshal.FreeCoTaskMem(list);
            }
        }

        [DllImport("user32.dll")]
        private static extern IntPtr GetActiveWindow();

        [DllImport("shell32.dll", CharSet = CharSet.Unicode, PreserveSig = true)]
        private static extern int SHCreateItemFromParsingName(
            string path, IntPtr bindContext, ref Guid interfaceId, out IShellItem item);

        [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
        private static extern IntPtr SHBrowseForFolderW(ref BrowseInfo info);

        [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool SHGetPathFromIDListW(IntPtr list, System.Text.StringBuilder path);

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        private struct BrowseInfo
        {
            public IntPtr Owner;
            public IntPtr Root;
            public IntPtr DisplayName;
            public string Title;
            public uint Flags;
            public IntPtr Callback;
            public IntPtr Parameter;
            public int Image;
        }

        [ComImport, Guid("DC1C5A9C-E88A-4dde-A5A1-60F82A20AEF7")]
        private class FileOpenDialog
        {
        }

        // IFileOpenDialog, with the methods of IModalWindow and IFileDialog before its own, in their order; those not
        // used take plain pointers.
        [ComImport, Guid("d57c7288-d4ad-4768-be02-9d969532d960"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IFileOpenDialog
        {
            [PreserveSig] int Show(IntPtr parent);
            void SetFileTypes(uint count, IntPtr types);
            void SetFileTypeIndex(uint index);
            void GetFileTypeIndex(out uint index);
            void Advise(IntPtr events, out uint cookie);
            void Unadvise(uint cookie);
            void SetOptions(uint options);
            void GetOptions(out uint options);
            void SetDefaultFolder(IShellItem folder);
            void SetFolder(IShellItem folder);
            void GetFolder(out IShellItem folder);
            void GetCurrentSelection(out IShellItem item);
            void SetFileName([MarshalAs(UnmanagedType.LPWStr)] string name);
            void GetFileName(out IntPtr name);
            void SetTitle([MarshalAs(UnmanagedType.LPWStr)] string title);
            void SetOkButtonLabel([MarshalAs(UnmanagedType.LPWStr)] string text);
            void SetFileNameLabel([MarshalAs(UnmanagedType.LPWStr)] string label);
            void GetResult(out IShellItem item);
            void AddPlace(IShellItem item, int place);
            void SetDefaultExtension([MarshalAs(UnmanagedType.LPWStr)] string extension);
            void Close(int result);
            void SetClientGuid(ref Guid guid);
            void ClearClientData();
            void SetFilter(IntPtr filter);
            void GetResults(out IntPtr items);
            void GetSelectedItems(out IntPtr items);
        }

        [ComImport, Guid("43826D1E-E718-42EE-BC55-A1E261C37BFE"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IShellItem
        {
            void BindToHandler(IntPtr bindContext, ref Guid handler, ref Guid interfaceId, out IntPtr result);
            void GetParent(out IShellItem parent);
            void GetDisplayName(uint form, out IntPtr name);
            void GetAttributes(uint mask, out uint attributes);
            void Compare(IShellItem other, uint hint, out int order);
        }
#endif
    }
}
