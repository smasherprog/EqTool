using EQTool.Services;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System;
using System.IO;
using System.Security.AccessControl;
using System.Security.Principal;

namespace EQtoolsTests
{
    [TestClass]
    public class UpdateServiceTests
    {
        private string baseDirectory;
        private string newVersion;

        [TestInitialize]
        public void Setup()
        {
            baseDirectory = Path.Combine(Path.GetTempPath(), "UpdateServiceTests-" + Guid.NewGuid().ToString("N"));
            newVersion = Path.Combine(baseDirectory, "NewVersion");
            _ = Directory.CreateDirectory(newVersion);
        }

        [TestCleanup]
        public void Cleanup()
        {
            _ = UpdateService.TryDeleteDirectory(baseDirectory, out _);
        }

        [TestMethod]
        public void ReadOnlyLeftoverFolderIsDeletedAndReused()
        {
            var file = Path.Combine(newVersion, "old.dll");
            File.WriteAllText(file, "old");
            File.SetAttributes(file, FileAttributes.ReadOnly);
            new DirectoryInfo(newVersion).Attributes |= FileAttributes.ReadOnly;

            Assert.AreEqual(newVersion, UpdateService.GetNewVersionDirectory(baseDirectory));
            Assert.IsFalse(Directory.Exists(newVersion));
        }

        [TestMethod]
        public void FolderThatCannotBeDeletedDoesNotBlockUpdate()
        {
            using (File.Open(Path.Combine(newVersion, "locked.dll"), FileMode.Create, FileAccess.Write, FileShare.None))
            {
                var result = UpdateService.GetNewVersionDirectory(baseDirectory);

                Assert.AreNotEqual(newVersion, result);
                Assert.AreEqual(baseDirectory, Directory.GetParent(result).FullName);
                Assert.IsFalse(Directory.Exists(result));
            }
        }

        [TestMethod]
        public void FolderWithoutDeletePermissionDoesNotBlockUpdate()
        {
            // Same failure as a player reported: the files are deleted but the empty folder can't be.
            File.WriteAllText(Path.Combine(newVersion, "old.dll"), "old");
            using (var user = WindowsIdentity.GetCurrent())
            {
                var denyFolder = new FileSystemAccessRule(user.User, FileSystemRights.Delete, AccessControlType.Deny);
                var denyParent = new FileSystemAccessRule(user.User, FileSystemRights.DeleteSubdirectoriesAndFiles, AccessControlType.Deny);
                ChangeRule(newVersion, a => a.AddAccessRule(denyFolder));
                ChangeRule(baseDirectory, a => a.AddAccessRule(denyParent));
                try
                {
                    var result = UpdateService.GetNewVersionDirectory(baseDirectory);

                    Assert.AreNotEqual(newVersion, result);
                    Assert.IsTrue(Directory.Exists(newVersion));
                    _ = Directory.CreateDirectory(result);
                    File.WriteAllText(Path.Combine(result, "new.dll"), "new");
                }
                finally
                {
                    ChangeRule(baseDirectory, a => a.RemoveAccessRuleSpecific(denyParent));
                    ChangeRule(newVersion, a => a.RemoveAccessRuleSpecific(denyFolder));
                }
            }
        }

        private static void ChangeRule(string directory, Action<DirectorySecurity> change)
        {
            var info = new DirectoryInfo(directory);
            var security = info.GetAccessControl(AccessControlSections.Access);
            change(security);
            info.SetAccessControl(security);
        }

        [TestMethod]
        public void FolderDescriptionHasNoAccountName()
        {
            new DirectoryInfo(newVersion).Attributes |= FileAttributes.ReadOnly;

            var result = UpdateService.DescribeDirectory(newVersion);

            StringAssert.Contains(result, "ReadOnly");
            StringAssert.Contains(result, "Owned by current user");
            Assert.IsFalse(result.Contains(Environment.UserName, StringComparison.OrdinalIgnoreCase), result);
        }

        [TestMethod]
        public void CleanupDeletesEveryUpdateFolderAndZip()
        {
            var fallback = Path.Combine(baseDirectory, "NewVersion-abc");
            var other = Path.Combine(baseDirectory, "maps");
            var zip = Path.Combine(baseDirectory, "EqTool.zip");
            _ = Directory.CreateDirectory(fallback);
            _ = Directory.CreateDirectory(other);
            File.WriteAllText(zip, "zip");

            UpdateService.DeleteOldFiles(baseDirectory);

            Assert.IsFalse(Directory.Exists(newVersion));
            Assert.IsFalse(Directory.Exists(fallback));
            Assert.IsFalse(File.Exists(zip));
            Assert.IsTrue(Directory.Exists(other));
        }
    }
}
