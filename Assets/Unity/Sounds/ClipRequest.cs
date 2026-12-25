using System;
using System.IO;
using UnityEngine;
using UnityEngine.Networking;

namespace Overdue.Unity.Sounds
{
    /// <summary>Has Unity read an MP3 from the disk, beside the frames.</summary>
    internal sealed class ClipRequest : IDisposable
    {
        private readonly UnityWebRequest request;
        private readonly DownloadHandlerAudioClip handler;
        private readonly UnityWebRequestAsyncOperation reading;

        public ClipRequest(string place)
        {
            request = UnityWebRequestMultimedia.GetAudioClip(new Uri(Path.GetFullPath(place)), AudioType.MPEG);
            handler = (DownloadHandlerAudioClip)request.downloadHandler;

            // Unpacked as a whole it would hold up the frame that asks for the clip.
            handler.compressed = true;
            reading = request.SendWebRequest();
        }

        public bool IsDone => request.isDone;

        /// <summary>How many bytes the file has.</summary>
        public long Size => (long)request.downloadedBytes;

        /// <summary>The clip, which then belongs to the one who asks; null when it cannot be played.</summary>
        public AudioClip Take(out string failure)
        {
            failure = null;
            if (request.result != UnityWebRequest.Result.Success)
            {
                failure = request.error;
                return null;
            }

            AudioClip clip = handler.audioClip;
            if (clip == null || clip.samples == 0)
            {
                failure = "it is no MP3.";
                Hidden.LetGo(clip);
                return null;
            }

            return clip;
        }

        public void Dispose() => Dispose(null);

        /// <param name="file">What it reads, to be let go of too; null when it lies there for good.</param>
        public void Dispose(UnpackedFile file)
        {
            request.Abort();
            file?.Dispose();

            // Unity may have the file open for a frame more, and then it could not be taken away above.
            reading.completed += _ =>
            {
                request.Dispose();
                file?.Dispose();
            };
        }
    }
}
