using Autofac;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Security.AccessControl;
using System.Security.Principal;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using EQToolShared.Extensions;
using static EQTool.App;

namespace EQTool.Services
{
    public class UpdateService
    {
        private static void _CopyFilesRecursively(string sourcePath, string targetPath)
        {
            foreach (var file in Directory.GetFiles(sourcePath))
            {
                File.Copy(file, Paths.Combine(targetPath, Path.GetFileName(file)), true);
            }
            foreach (var directory in Directory.GetDirectories(sourcePath))
            {
                var targetDirectory = Paths.Combine(targetPath, Path.GetFileName(directory));
                _ = Directory.CreateDirectory(targetDirectory);
                _CopyFilesRecursively(directory, targetDirectory);
            }
        }
        private static void CopyFilesRecursively(string sourcePath, string targetPath)
        {
            for (var i = 0; i <= 6; i++)
            {
                try
                {
                    _CopyFilesRecursively(sourcePath, targetPath);
                    return;
                }
                catch
                {
                    if (i == 6)
                    {
                        throw;
                    }
                    Thread.Sleep(1000);
                }
            }
        }
        public class GithubAsset
        {
            public string browser_download_url { get; set; }
        }

        public class GithubVersionInfo
        {
            public List<GithubAsset> assets { get; set; }
            public string name { get; set; }
            public string tag_name { get; set; }
            public bool prerelease { get; set; }
            public DateTime created_at { get; set; }
            public DateTime published_at { get; set; }
        }

        public enum UpdateStatus
        {
            UpdatesApplied,
            OldFilesDeleted,
            NoUpdateApplied
        }

        private const string programName = "EQTool.exe";
        private const string newVersionFolderName = "NewVersion";
        private static bool permissionMessageShown = false;

        // Deletes a directory, clearing read-only flags and retrying in case something briefly has it open.
        internal static bool TryDeleteDirectory(string directory, out Exception error)
        {
            error = null;
            for (var i = 0; i < 3; i++)
            {
                if (i > 0)
                {
                    Thread.Sleep(500);
                }
                try
                {
                    var info = new DirectoryInfo(directory);
                    if (!info.Exists)
                    {
                        return true;
                    }
                    ClearReadOnly(info);
                    info.Delete(true);
                    return true;
                }
                catch (Exception ex)
                {
                    error = ex;
                }
            }
            return false;
        }

        private static void ClearReadOnly(DirectoryInfo directory)
        {
            directory.Attributes &= ~FileAttributes.ReadOnly;
            var options = new EnumerationOptions { RecurseSubdirectories = true, AttributesToSkip = FileAttributes.ReparsePoint };
            foreach (var item in directory.EnumerateFileSystemInfos("*", options))
            {
                if (item.Attributes.HasFlag(FileAttributes.ReadOnly))
                {
                    item.Attributes &= ~FileAttributes.ReadOnly;
                }
            }
        }

        // Returns a directory that doesn't exist yet to extract the update into. A leftover folder that
        // can't be deleted must not block the update, so a new name is used instead. It has to be directly
        // inside baseDirectory, as the new version copies itself to its parent directory.
        internal static string GetNewVersionDirectory(string baseDirectory, LoggingService loggingService = null)
        {
            var directory = Paths.Combine(baseDirectory, newVersionFolderName);
            // Has to be read first, as trying to delete the folder clears the read-only flag and empties it.
            var wasReadOnly = IsReadOnly(directory);
            var state = DescribeDirectory(directory);
            if (TryDeleteDirectory(directory, out var error))
            {
                if (wasReadOnly)
                {
                    var message = $"Leftover update folder was read-only, cleared it and deleted the folder. {state}";
                    LogToFile(message);
                    loggingService?.LogError(message, null);
                }
                return directory;
            }
            LogToFile($"Could not delete {directory}, using a different folder. {state}{Environment.NewLine}{DescribePermissions(directory)}{Environment.NewLine}{error}");
            loggingService?.LogError($"Could not delete leftover update folder, using a different folder. {state} {error}", null);
            return Paths.Combine(baseDirectory, $"{newVersionFolderName}-{Guid.NewGuid():N}");
        }

        private static bool IsReadOnly(string directory)
        {
            try
            {
                var info = new DirectoryInfo(directory);
                return info.Exists && info.Attributes.HasFlag(FileAttributes.ReadOnly);
            }
            catch
            {
                return false;
            }
        }

        // Facts that help tell why a folder can't be deleted. This is sent to the pigparse site, so it must
        // not contain account names.
        internal static string DescribeDirectory(string directory)
        {
            try
            {
                var info = new DirectoryInfo(directory);
                if (!info.Exists)
                {
                    return "Folder does not exist.";
                }
                var drive = new DriveInfo(info.Root.FullName);
                using (var user = WindowsIdentity.GetCurrent())
                {
                    var owner = info.GetAccessControl(AccessControlSections.Owner).GetOwner(typeof(SecurityIdentifier));
                    var isAdmin = new WindowsPrincipal(user).IsInRole(WindowsBuiltInRole.Administrator);
                    return $"Attributes: {info.Attributes}. Items: {info.GetFileSystemInfos().Length}. Owned by current user: {user.User.Equals(owner)}. Running as admin: {isAdmin}. Drive: {drive.DriveType} {drive.DriveFormat}.";
                }
            }
            catch (Exception ex)
            {
                return $"Could not read folder details: {ex.GetType().Name}.";
            }
        }

        // Contains account names, so only write this to the local log file.
        private static string DescribePermissions(string directory)
        {
            try
            {
                var security = new DirectoryInfo(directory).GetAccessControl(AccessControlSections.Owner | AccessControlSections.Access);
                var rules = security.GetAccessRules(true, true, typeof(SecurityIdentifier))
                    .Cast<FileSystemAccessRule>()
                    .Select(a => $"{a.AccessControlType} {AccountName(a.IdentityReference)}: {a.FileSystemRights}");
                return $"Owner: {AccountName(security.GetOwner(typeof(SecurityIdentifier)))}. Permissions: {string.Join("; ", rules)}";
            }
            catch (Exception ex)
            {
                return $"Could not read permissions: {ex.Message}";
            }
        }

        private static string AccountName(IdentityReference account)
        {
            try
            {
                return account.Translate(typeof(NTAccount)).Value;
            }
            catch
            {
                // An account from another computer or an older Windows install has no name here, only an id.
                return $"unknown account {account?.Value}";
            }
        }

        internal static void DeleteOldFiles(string baseDirectory)
        {
            try
            {
                var directories = Directory.GetDirectories(baseDirectory, newVersionFolderName + "-*")
                    .Append(Paths.Combine(baseDirectory, newVersionFolderName));
                foreach (var directory in directories)
                {
                    if (!TryDeleteDirectory(directory, out var error))
                    {
                        LogToFile($"Could not delete {directory} after updating. {error}");
                    }
                }
                File.Delete(Paths.Combine(baseDirectory, "EqTool.zip"));
            }
            catch (Exception ex)
            {
                LogToFile($"Could not clean up after updating. {ex}");
            }
        }

        private static void LogToFile(string message)
        {
            try
            {
                File.AppendAllText(Paths.InExecutableDirectory("Errors.txt"), $"{DateTime.Now} {message}{Environment.NewLine}");
            }
            catch { }
        }

        private static string VersionNumber(string version)
        {
            return new string(version.Where(a => char.IsDigit(a) || a == '.').ToArray()).Trim('.');
        }

        public static UpdateStatus ApplyUpdate(string parameter)
        {
            if (!string.IsNullOrWhiteSpace(parameter))
            {
                if (parameter.Contains("ping"))
                {
                    // We are in the NewVersion subfolder, updating to a new version.
                    var newVersionDirectory = Paths.ExecutableDirectory();
                    var originalDirectory = Directory.GetParent(newVersionDirectory)?.FullName;
                    CopyFilesRecursively(newVersionDirectory, originalDirectory);
                    var path = Paths.Combine(originalDirectory, programName);
                    _ = System.Diagnostics.Process.Start(new ProcessStartInfo
                    {
                        FileName = path,
                        Arguments = "pong",
                        UseShellExecute = true,
                        WorkingDirectory = originalDirectory
                    });
                    App.Current.Shutdown();
                    return UpdateStatus.UpdatesApplied;
                }
                else if (parameter.Contains("pong"))
                {
                    DeleteOldFiles(Paths.ExecutableDirectory());
                    return UpdateStatus.OldFilesDeleted;
                }
            }

            return UpdateStatus.NoUpdateApplied;
        }

        public static void CheckForUpdates(string currentversion1, string versiontype, Autofac.IContainer container, bool firstRun)
        {
            _ = Task.Factory.StartNew(() =>
            {
                IAppDispatcher appDispatcher = null;
                LoggingService loggingService = null;
                try
                {
                    appDispatcher = container.Resolve<IAppDispatcher>();
                    loggingService = container.Resolve<LoggingService>();
                }
                catch { }

                CheckForUpdates(currentversion1, versiontype, appDispatcher, loggingService, firstRun);
            });
        }
#if DEBUG
        private const bool IsDebug = true;
#else
        private const bool IsDebug = false;
#endif
        public static void CheckForUpdates(string currentversion1, string versiontype, IAppDispatcher appDispatcher, LoggingService loggingService, bool firstRun)
        {
            try
            {
                var prerelease = false;
#if BETA
                    prerelease = true;
#endif
                var currentversion = currentversion1;
                if (!string.IsNullOrWhiteSpace(currentversion))
                {
                    currentversion = currentversion1.Replace(versiontype, string.Empty);
                }

                var version = VersionNumber(currentversion);
                var json = httpclient.GetAsync(new Uri("https://api.github.com/repos/smasherprog/EqTool/releases")).Result.Content.ReadAsStringAsync().Result;
                var githubdata = JsonConvert.DeserializeObject<List<GithubVersionInfo>>(json);
                var releases = githubdata.OrderByDescending(a => a.published_at).Where(a => a.name != null && a.prerelease == prerelease && a.assets != null && a.assets.Any()).ToList();
                var release = releases.FirstOrDefault();
                var downloadurl = release.assets.Where(a => !string.IsNullOrWhiteSpace(a.browser_download_url) && a.browser_download_url.Contains(VersionType)).Select(a => a.browser_download_url).FirstOrDefault();
                var newversion = VersionNumber(release.tag_name);
                if (version != newversion && !IsDebug)
                {
                    appDispatcher?.DispatchUI(() =>
                    {
                        (App.Current as App).ShowBalloonTip(3000, "Downloading PigParse Update", "This might take a few seconds . . .", System.Windows.Forms.ToolTipIcon.Info);
                    });
                    var newVersionDir = GetNewVersionDirectory(Paths.ExecutableDirectory(), loggingService);
                    var fileBytes = App.httpclient.GetByteArrayAsync(downloadurl).Result;
                    var filename = Path.GetFileName(downloadurl);
                    if (filename.EndsWith(".zip"))
                    {
                        var zipPath = Paths.InExecutableDirectory("EqTool.zip");
                        File.WriteAllBytes(zipPath, fileBytes);
                        ZipFile.ExtractToDirectory(zipPath, newVersionDir);
                    }
                    else
                    {
                        _ = System.IO.Directory.CreateDirectory(newVersionDir);
                        File.WriteAllBytes(Paths.Combine(newVersionDir, filename), fileBytes);
                    }
                    var path = Paths.Combine(newVersionDir, programName);
                    _ = System.Diagnostics.Process.Start(new ProcessStartInfo
                    {
                        FileName = path,
                        Arguments = "ping",
                        UseShellExecute = true,
                        WorkingDirectory = newVersionDir
                    });
                    appDispatcher?.DispatchUI(() =>
                    {
                        System.Windows.Application.Current.Shutdown();
                    });
                }
            }
            catch (Exception ex)
            {
                if (ex is UnauthorizedAccessException && (firstRun || !permissionMessageShown))
                {
                    // Shown once for background checks, so the messages don't pile up while the player is away.
                    permissionMessageShown = true;
                    appDispatcher?.DispatchUI(() =>
                    {
                        MessageBox.Show("There was a permission issue with the current install location. Please move PigParse to a different directory!", "PigParse Update Failed", MessageBoxButton.OK, MessageBoxImage.Error);
                    });
                }
                else if (firstRun)
                {
                    appDispatcher?.DispatchUI(() =>
                    {
                        MessageBox.Show("There was a problem updating PigParse, please check GitHub for the latest update!", "PigParse Update Failed", MessageBoxButton.OK, MessageBoxImage.Error);
                    });
                }
                loggingService?.LogError($"Update failed {ex}", null);
                LogToFile($"Update failed {ex}");
            }
        }
    }
}
