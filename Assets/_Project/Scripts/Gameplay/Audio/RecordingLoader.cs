using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using Stilargo.Core.Audio;
using UnityEngine;
using UnityEngine.Networking;

namespace Stilargo.Gameplay.Audio
{
    /// <summary>
    /// Loads the recorded takes listed in <c>Audio.json</c> from <c>StreamingAssets/Audio</c>, which ships next to
    /// the exe, and swaps them into the <see cref="SoundBank"/> cue by cue. A missing file is skipped with a warning,
    /// so the cue falls back to its synthesised sound; a file that is there but can't be decoded is an error.
    /// </summary>
    public sealed class RecordingLoader : MonoBehaviour
    {
        private const string FolderName = "Audio";

        private SoundBank _bank;

        public void Load(IReadOnlyList<CueRecording> recordings, SoundBank bank)
        {
            if (recordings == null)
            {
                throw new ArgumentNullException(nameof(recordings));
            }

            _bank = bank ?? throw new ArgumentNullException(nameof(bank));
            foreach (CueRecording recording in recordings)
            {
                StartCoroutine(LoadCue(recording));
            }
        }

        private IEnumerator LoadCue(CueRecording recording)
        {
            var close = new List<AudioClip>();
            var distant = new List<AudioClip>();
            yield return LoadFiles(recording.CloseFiles, close);
            yield return LoadFiles(recording.DistantFiles, distant);
            if (close.Count == 0)
            {
                Debug.LogWarning($"No close recordings of {recording.Cue} could be loaded; it keeps its synthesised sound.");
                DestroyAll(distant);
                yield break;
            }

            _bank.UseRecordings(recording, close, distant);
        }

        /// <summary>Adds each file that exists to <paramref name="into"/>; a missing one is skipped with a warning.</summary>
        public static IEnumerator LoadFiles(IReadOnlyList<string> files, List<AudioClip> into)
        {
            foreach (string file in files)
            {
                string path = Path.Combine(Application.streamingAssetsPath, FolderName, file);
                if (!File.Exists(path))
                {
                    Debug.LogWarning($"Sound file '{file}' is missing; expected it at '{path}'. Skipping it.");
                    continue;
                }

                yield return LoadClip(path, into);
            }
        }

        private static IEnumerator LoadClip(string path, List<AudioClip> into)
        {
            using (UnityWebRequest request = UnityWebRequestMultimedia.GetAudioClip(new Uri(path).AbsoluteUri, AudioTypeOf(path)))
            {
                ((DownloadHandlerAudioClip)request.downloadHandler).streamAudio = false;
                yield return request.SendWebRequest();
                if (request.result != UnityWebRequest.Result.Success)
                {
                    throw new InvalidOperationException($"Sound file '{path}' could not be read: {request.error}");
                }

                AudioClip clip = DownloadHandlerAudioClip.GetContent(request);
                if (clip == null || clip.length <= 0f)
                {
                    throw new InvalidOperationException($"Sound file '{path}' is not a valid audio clip.");
                }

                clip.name = Path.GetFileNameWithoutExtension(path);
                into.Add(clip);
            }
        }

        private static AudioType AudioTypeOf(string path)
        {
            string extension = Path.GetExtension(path).ToLowerInvariant();
            if (extension == ".ogg")
            {
                return AudioType.OGGVORBIS;
            }

            if (extension == ".wav")
            {
                return AudioType.WAV;
            }

            throw new ArgumentException($"Sound file '{path}' must be .ogg or .wav.", nameof(path));
        }

        private static void DestroyAll(List<AudioClip> clips)
        {
            foreach (AudioClip clip in clips)
            {
                Destroy(clip);
            }
        }
    }
}
