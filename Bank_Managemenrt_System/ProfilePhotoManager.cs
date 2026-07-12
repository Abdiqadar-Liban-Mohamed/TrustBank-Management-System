using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Threading;

namespace Bank_Managemenrt_System
{
    public static class ProfilePhotoManager
    {
        private static string ProfileDirectory =>
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "TrustBank", "Profiles");

        public static string GetPhotoPath(string username)
        {
            if (string.IsNullOrWhiteSpace(username)) return null;
            var safe = SanitizeUsername(username);
            foreach (var ext in new[] { ".jpg", ".jpeg", ".png" })
            {
                var path = Path.Combine(ProfileDirectory, safe + ext);
                if (File.Exists(path)) return path;
            }
            return null;
        }

        public static Image LoadPhoto(string username)
        {
            var path = GetPhotoPath(username);
            if (string.IsNullOrEmpty(path)) return null;
            try { return LoadImageWithoutLock(path); }
            catch { return null; }
        }

        public static bool SavePhoto(string username, string sourcePath, out string error)
        {
            error = null;
            username = username?.Trim();
            sourcePath = sourcePath?.Trim();

            if (string.IsNullOrWhiteSpace(username))
            {
                error = "You must be logged in to upload a photo.";
                return false;
            }

            if (string.IsNullOrWhiteSpace(sourcePath) || !File.Exists(sourcePath))
            {
                error = "Please select a valid image file.";
                return false;
            }

            var ext = Path.GetExtension(sourcePath)?.ToLowerInvariant();
            if (ext != ".jpg" && ext != ".jpeg" && ext != ".png")
            {
                error = "Only JPG or PNG images are allowed.";
                return false;
            }

            try
            {
                Directory.CreateDirectory(ProfileDirectory);
                var safe = SanitizeUsername(username);
                var saveAsPng = ext == ".png";
                var targetPath = Path.Combine(ProfileDirectory, safe + (saveAsPng ? ".png" : ".jpg"));

                DeleteExistingPhotos(safe);

                using (var source = LoadImageWithoutLock(sourcePath))
                using (var bitmap = CreateSaveableBitmap(source))
                {
                    if (saveAsPng)
                        bitmap.Save(targetPath, ImageFormat.Png);
                    else
                        SaveAsJpeg(bitmap, targetPath);
                }

                return true;
            }
            catch (Exception ex)
            {
                error = "Failed to save photo.\n" + ex.Message;
                return false;
            }
        }

        public static bool RemovePhoto(string username, out string error)
        {
            error = null;
            if (string.IsNullOrWhiteSpace(username))
            {
                error = "You must be logged in to remove a photo.";
                return false;
            }

            try
            {
                DeleteExistingPhotos(SanitizeUsername(username));
                return true;
            }
            catch (Exception ex)
            {
                error = "Failed to remove photo.\n" + ex.Message;
                return false;
            }
        }

        private static void DeleteExistingPhotos(string safeUsername)
        {
            foreach (var oldExt in new[] { ".jpg", ".jpeg", ".png" })
            {
                var oldPath = Path.Combine(ProfileDirectory, safeUsername + oldExt);
                if (!File.Exists(oldPath)) continue;

                TryDeleteFile(oldPath);
            }
        }

        private static void TryDeleteFile(string path)
        {
            for (var attempt = 0; attempt < 5; attempt++)
            {
                try
                {
                    File.Delete(path);
                    return;
                }
                catch (IOException) when (attempt < 4)
                {
                    Thread.Sleep(80);
                }
            }

            File.Delete(path);
        }

        private static Image LoadImageWithoutLock(string path)
        {
            var bytes = File.ReadAllBytes(path);
            using (var stream = new MemoryStream(bytes))
            using (var img = Image.FromStream(stream))
            {
                return new Bitmap(img);
            }
        }

        private static Bitmap CreateSaveableBitmap(Image source)
        {
            var bitmap = new Bitmap(source.Width, source.Height, PixelFormat.Format32bppArgb);
            bitmap.SetResolution(source.HorizontalResolution, source.VerticalResolution);

            using (var g = Graphics.FromImage(bitmap))
            {
                g.Clear(Color.Transparent);
                g.CompositingQuality = System.Drawing.Drawing2D.CompositingQuality.HighQuality;
                g.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.HighQualityBicubic;
                g.DrawImage(source, 0, 0, source.Width, source.Height);
            }

            return bitmap;
        }

        private static void SaveAsJpeg(Image bitmap, string path)
        {
            var encoder = ImageCodecInfo.GetImageEncoders().First(c => c.FormatID == ImageFormat.Jpeg.Guid);
            using (var encParams = new EncoderParameters(1))
            {
                encParams.Param[0] = new EncoderParameter(Encoder.Quality, 92L);
                bitmap.Save(path, encoder, encParams);
            }
        }

        private static string SanitizeUsername(string username)
        {
            var invalid = Path.GetInvalidFileNameChars();
            return new string(username.Select(ch => invalid.Contains(ch) ? '_' : ch).ToArray());
        }
    }
}
