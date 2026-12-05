namespace GritTrack.Services.Photos
{
    /// <summary>How a try at taking or picking a photo turned out.</summary>
    public enum PhotoStatus
    {
        Saved,
        Cancelled,        // they backed out of the camera or gallery
        PermissionDenied, // camera access is turned off for the app
        NotAvailable,     // this device has no camera we can use
        Failed
    }

    /// <summary>
    /// What happened, the saved file's name when it worked, and a message
    /// that's safe to show on screen when it didn't.
    /// </summary>
    public record PhotoResult(PhotoStatus Status, string? FileName, string Message);

    /// <summary>
    /// Takes or picks a photo and keeps a copy inside the app's own folder.
    /// PageModels use this instead of touching the camera themselves.
    /// </summary>
    public interface IPhotoService
    {
        /// <summary>Opens the camera and saves the shot into the app's folder.</summary>
        Task<PhotoResult> TakePhotoAsync();

        /// <summary>Opens the gallery and saves a copy of the pick into the app's folder.</summary>
        Task<PhotoResult> PickFromGalleryAsync();

        /// <summary>Where a saved photo lives on this device, for showing it.</summary>
        string GetFullPath(string fileName);

        /// <summary>Removes a saved photo. fine to call with null or a file that's already gone.</summary>
        void Delete(string? fileName);
    }
}
