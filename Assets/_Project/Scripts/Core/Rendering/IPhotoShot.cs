using Stilargo.Core.City;

namespace Stilargo.Core.Rendering
{
    /// <summary>One screenshot of a photo tour: a fixed pose, or one framed on something in the built town.</summary>
    public interface IPhotoShot
    {
        /// <summary>The screenshot's file name, without extension.</summary>
        string Name { get; }

        /// <summary>Where the camera stands for this shot in <paramref name="layout"/>.</summary>
        PhotoPose PoseIn(CityLayout layout);
    }
}
