using System;
using System.Drawing;
using System.IO;
using System.Windows.Forms;

namespace Bank_Managemenrt_System
{
    public static class AssetManager
    {
        private static string AssetsFolder =>
            Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Assets");

        public static Image LoadImage(string fileName)
        {
            try
            {
                var path = Path.Combine(AssetsFolder, fileName);
                if (!File.Exists(path)) return null;
                return Image.FromFile(path);
            }
            catch
            {
                return null;
            }
        }

        public static void SetPicture(PictureBox pictureBox, string fileName)
        {
            var image = LoadImage(fileName);
            if (image != null)
                pictureBox.Image = image;
        }
    }
}
