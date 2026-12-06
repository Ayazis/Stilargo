using System;
using System.IO;
using System.Linq;
using Stilargo.Core.Rendering;
using UnityEngine;

namespace Stilargo.Infrastructure.Config
{
    /// <summary>
    /// The shape of <c>PhotoTour.json</c>. The tour runs only when the exe is started with
    /// <c>-photoTour &lt;folder&gt;</c>; otherwise the file is not read and the game plays normally.
    /// </summary>
    [Serializable]
    public sealed class PhotoTourConfig
    {
        public const string FileName = "PhotoTour.json";
        public const string CommandLineFlag = "-photoTour";

        // JsonUtility maps field names to JSON keys, so these fields are named like the keys instead of _camelCase.
        [SerializeField] private float warmupSeconds = PhotoTourSettings.DefaultWarmupSeconds;
        [SerializeField] private float settleSeconds = PhotoTourSettings.DefaultSettleSeconds;
        [SerializeField] private bool isFogLifted = PhotoTourSettings.DefaultIsFogLifted;
        [SerializeField] private PhotoPoseEntry[] poses = Array.Empty<PhotoPoseEntry>();

        public static PhotoTourSettings Load()
        {
            string folder = FolderFrom(Environment.GetCommandLineArgs());
            if (folder == null)
            {
                return PhotoTourSettings.Off;
            }

            return ConfigFile.Read<PhotoTourConfig>(FileName).ToSettings(Path.GetFullPath(folder));
        }

        /// <summary>The folder after <see cref="CommandLineFlag"/>, or null when the flag is absent.</summary>
        public static string FolderFrom(string[] arguments)
        {
            int index = Array.IndexOf(arguments, CommandLineFlag);
            if (index < 0)
            {
                return null;
            }

            if (index + 1 >= arguments.Length)
            {
                throw new InvalidOperationException($"{CommandLineFlag} needs a folder to write the screenshots to.");
            }

            return arguments[index + 1];
        }

        public PhotoTourSettings ToSettings(string outputFolder)
        {
            try
            {
                return new PhotoTourSettings(outputFolder, warmupSeconds, settleSeconds, poses.Select(pose => pose.ToPose()))
                    .WithFogLifted(isFogLifted);
            }
            catch (ArgumentException exception)
            {
                throw new InvalidOperationException($"{FileName} is invalid: {exception.Message}", exception);
            }
        }
    }
}
