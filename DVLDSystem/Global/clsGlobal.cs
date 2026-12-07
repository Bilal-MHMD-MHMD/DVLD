using System;
using System.Configuration;
using System.IO;
using Microsoft.Win32;
using DVLDSystem_Business;

namespace DVLDSystem.Global
{
    internal static class clsGlobal
    {
        /// <summary>The logged-in user. Every transaction is recorded with this user's ID.</summary>
        public static clsUser CurrentUser { get; set; }

        public static int UserID => CurrentUser?.UserID ?? -1;

        public static bool Can(enPermissions p) => CurrentUser != null && CurrentUser.HasPermission(p);

        // ---------------- Remember me (stored in the current Windows user's registry) ----------------
        private const string KeyPath = @"HKEY_CURRENT_USER\SOFTWARE\DVLDSystem";

        public static void RememberCredentials(string userName, string password)
        {
            try
            {
                Registry.SetValue(KeyPath, "UserName", userName ?? "", RegistryValueKind.String);
                Registry.SetValue(KeyPath, "Password", password ?? "", RegistryValueKind.String);
            }
            catch { /* not critical */ }
        }

        public static void ForgetCredentials() => RememberCredentials("", "");

        public static bool GetStoredCredentials(out string userName, out string password)
        {
            userName = password = "";
            try
            {
                userName = Registry.GetValue(KeyPath, "UserName", "") as string ?? "";
                password = Registry.GetValue(KeyPath, "Password", "") as string ?? "";
            }
            catch { }
            return userName != "";
        }

        // ---------------- People images ----------------
        public static string ImagesFolder
        {
            get
            {
                string folder = ConfigurationManager.AppSettings["PeopleImagesFolder"];
                if (string.IsNullOrWhiteSpace(folder))
                    folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "DVLD-People-Images");
                Directory.CreateDirectory(folder);
                return folder;
            }
        }

        /// <summary>Copies a chosen picture into the images folder with a unique name and returns the new path.</summary>
        public static string CopyImageToStore(string sourcePath)
        {
            string dest = Path.Combine(ImagesFolder, Guid.NewGuid().ToString("N") + Path.GetExtension(sourcePath));
            File.Copy(sourcePath, dest, true);
            return dest;
        }

        public static void TryDeleteStoredImage(string path)
        {
            try
            {
                if (!string.IsNullOrEmpty(path) && File.Exists(path) &&
                    Path.GetFullPath(path).StartsWith(Path.GetFullPath(ImagesFolder), StringComparison.OrdinalIgnoreCase))
                    File.Delete(path);
            }
            catch { /* file in use: ignore */ }
        }
    }
}
