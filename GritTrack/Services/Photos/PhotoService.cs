namespace GritTrack.Services.Photos
{
    /// <summary>The real camera + gallery, through MAUI's MediaPicker.</summary>
    public class PhotoService : IPhotoService
    {
        // /* ---------- setup ---------- */

        /// <summary>The app's own folder where saved assignment photos live.</summary>
        private static string PhotoFolder => Path.Combine(FileSystem.AppDataDirectory, "assignment-photos");

        // /* ---------- getting a photo ---------- */

        /// <summary>Checks for a camera, asks for permission if needed, then takes the shot and keeps a copy.</summary>
        public async Task<PhotoResult> TakePhotoAsync()
        {
            if (!MediaPicker.Default.IsCaptureSupported)
                return new PhotoResult(PhotoStatus.NotAvailable, null, "This device doesn't have a camera GritTrack can use. Pick a photo from the gallery instead.");

            try
            {
                // ask for the camera the first time. if they say no, tell them how to fix it
                PermissionStatus permission = await Permissions.CheckStatusAsync<Permissions.Camera>();
                if (permission != PermissionStatus.Granted)
                    permission = await Permissions.RequestAsync<Permissions.Camera>();

                if (permission != PermissionStatus.Granted)
                    return new PhotoResult(PhotoStatus.PermissionDenied, null, "Camera access is off for GritTrack. Turn it on in your device Settings, or pick a photo from the gallery.");

                FileResult? photo = await MediaPicker.Default.CapturePhotoAsync();
                return await KeepCopyAsync(photo);
            }
            catch (FeatureNotSupportedException)
            {
                return new PhotoResult(PhotoStatus.NotAvailable, null, "The camera isn't available right now. Pick a photo from the gallery instead.");
            }
            catch (PermissionException)
            {
                return new PhotoResult(PhotoStatus.PermissionDenied, null, "Camera access is off for GritTrack. Turn it on in your device Settings, or pick a photo from the gallery.");
            }
            catch (Exception)
            {
                return new PhotoResult(PhotoStatus.Failed, null, "Couldn't save that photo. Try again.");
            }
        }

        /// <summary>Lets them pick one photo from the gallery and keeps a copy.</summary>
        public async Task<PhotoResult> PickFromGalleryAsync()
        {
            try
            {
                IEnumerable<FileResult>? photos = await MediaPicker.Default.PickPhotosAsync(new MediaPickerOptions { SelectionLimit = 1 });
                return await KeepCopyAsync(photos?.FirstOrDefault());
            }
            catch (PermissionException)
            {
                return new PhotoResult(PhotoStatus.PermissionDenied, null, "GritTrack isn't allowed to open your photos. Turn that on in your device Settings.");
            }
            catch (Exception)
            {
                return new PhotoResult(PhotoStatus.Failed, null, "Couldn't open that photo. Try a different one.");
            }
        }

        // /* ---------- saved photos ---------- */

        /// <summary>Full path to a saved photo inside the app's photo folder.</summary>
        public string GetFullPath(string fileName) => Path.Combine(PhotoFolder, fileName);

        /// <summary>Deletes a saved photo. a blank name or a missing file is fine.</summary>
        public void Delete(string? fileName)
        {
            if (string.IsNullOrEmpty(fileName))
                return;

            try
            {
                File.Delete(GetFullPath(fileName));
            }
            catch (IOException)
            {
                // a leftover file isn't worth bothering the user about
            }
        }

        /// <summary>
        /// The picker hands back a temporary file that can vanish, so the app
        /// keeps its own copy under a new name.
        /// </summary>
        private async Task<PhotoResult> KeepCopyAsync(FileResult? photo)
        {
            if (photo is null)
                return new PhotoResult(PhotoStatus.Cancelled, null, string.Empty);

            Directory.CreateDirectory(PhotoFolder);

            string extension = Path.GetExtension(photo.FileName);
            string fileName = Guid.NewGuid().ToString("N") + (string.IsNullOrEmpty(extension) ? ".jpg" : extension);

            await using (Stream source = await photo.OpenReadAsync())
            await using (FileStream target = File.Create(GetFullPath(fileName)))
            {
                await source.CopyToAsync(target);
            }

            return new PhotoResult(PhotoStatus.Saved, fileName, "Photo saved.");
        }
    }
}
