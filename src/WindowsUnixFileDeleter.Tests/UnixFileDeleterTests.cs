// --------------------------------------------------------------------------------------------------------------------
// <copyright file="UnixFileDeleterTests.cs" company="Hämmer Electronics">
//   Copyright (c) All rights reserved.
// </copyright>
// <summary>
//   A class to test the <see cref="UnixFileDeleter" /> class.
// </summary>
// --------------------------------------------------------------------------------------------------------------------

namespace WindowsUnixFileDeleter.Tests;

/// <summary>
/// A class to test the <see cref="UnixFileDeleter"/> class. No test ever deletes a file for real, they all hand a
/// collecting action to the deleter instead of the recycle bin call.
/// </summary>
[TestClass]
public class UnixFileDeleterTests
{
    /// <summary>
    /// The directory of the running test.
    /// </summary>
    private string testDirectory = string.Empty;

    /// <summary>
    /// Creates an empty directory outside of the repository for the files of the running test.
    /// </summary>
    [TestInitialize]
    public void CreateTestDirectory()
    {
        this.testDirectory = Path.Combine(Path.GetTempPath(), $"WindowsUnixFileDeleter_{Guid.NewGuid():N}");
        Directory.CreateDirectory(this.testDirectory);
    }

    /// <summary>
    /// Removes the directory of the finished test.
    /// </summary>
    [TestCleanup]
    public void DeleteTestDirectory()
    {
        if (Directory.Exists(this.testDirectory))
        {
            Directory.Delete(this.testDirectory, true);
        }
    }

    /// <summary>
    /// Checks whether a leading dot is recognized, no matter whether a file name or a full path is given.
    /// </summary>
    [TestMethod]
    public void IsUnixFileDetectsTheLeadingDot()
    {
        Assert.IsTrue(UnixFileDeleter.IsUnixFile(".DS_Store"));
        Assert.IsTrue(UnixFileDeleter.IsUnixFile("._Icon"));
        Assert.IsTrue(UnixFileDeleter.IsUnixFile(@"C:\temp\.DS_Store"));
        Assert.IsTrue(UnixFileDeleter.IsUnixFile(@"C:\.gitignore"));
    }

    /// <summary>
    /// Checks whether everything without a leading dot is left alone. A dot somewhere inside the name is not enough,
    /// otherwise every file with an extension would be deleted.
    /// </summary>
    [TestMethod]
    public void IsUnixFileIgnoresEverythingElse()
    {
        Assert.IsFalse(UnixFileDeleter.IsUnixFile("Report.txt"));
        Assert.IsFalse(UnixFileDeleter.IsUnixFile(@"C:\temp\Report.txt"));
        Assert.IsFalse(UnixFileDeleter.IsUnixFile(@"C:\temp\"));
        Assert.IsFalse(UnixFileDeleter.IsUnixFile(string.Empty));
    }

    /// <summary>
    /// Checks whether only the files starting with a dot are handed to the deletion and the other files are left
    /// untouched.
    /// </summary>
    [TestMethod]
    public void DeleteUnixFilesDeletesOnlyTheFilesStartingWithADot()
    {
        var unixFile = this.CreateFile(".DS_Store");
        var normalFile = this.CreateFile("Report.txt");
        var deletedFiles = new List<string>();
        var deleter = new UnixFileDeleter(deletedFiles.Add);

        var result = deleter.DeleteUnixFiles(this.testDirectory);

        Assert.AreEqual(1L, result.DeletedFilesCount);
        Assert.AreEqual(0L, result.SkippedDirectoriesCount);
        CollectionAssert.AreEqual(new List<string> { unixFile }, deletedFiles);
        Assert.IsTrue(File.Exists(normalFile), "The file without a leading dot has to survive the scan.");
    }

    /// <summary>
    /// Checks whether the subdirectories are walked as well, no matter how deep they are nested.
    /// </summary>
    [TestMethod]
    public void DeleteUnixFilesWalksTheWholeTree()
    {
        var firstLevel = this.CreateFile(".DS_Store");
        var secondLevel = this.CreateFile(@"Pictures\.DS_Store");
        var thirdLevel = this.CreateFile(@"Pictures\2026\Holiday\._Icon");
        this.CreateFile(@"Pictures\2026\Holiday\Beach.jpg");
        var deletedFiles = new List<string>();
        var deleter = new UnixFileDeleter(deletedFiles.Add);

        var result = deleter.DeleteUnixFiles(this.testDirectory);

        Assert.AreEqual(3L, result.DeletedFilesCount);
        CollectionAssert.AreEquivalent(new List<string> { firstLevel, secondLevel, thirdLevel }, deletedFiles);
    }

    /// <summary>
    /// Checks whether a directory whose name starts with a dot is walked but never deleted. Only files are deleted,
    /// which is what keeps a <c>.git</c> directory alive.
    /// </summary>
    [TestMethod]
    public void DeleteUnixFilesKeepsDirectoriesStartingWithADot()
    {
        var unixFile = this.CreateFile(@".git\.DS_Store");
        var normalFile = this.CreateFile(@".git\config");
        var dotDirectory = Path.Combine(this.testDirectory, ".git");
        var deletedFiles = new List<string>();
        var deleter = new UnixFileDeleter(deletedFiles.Add);

        var result = deleter.DeleteUnixFiles(this.testDirectory);

        Assert.AreEqual(1L, result.DeletedFilesCount);
        CollectionAssert.AreEqual(new List<string> { unixFile }, deletedFiles);
        CollectionAssert.DoesNotContain(deletedFiles, dotDirectory);
        Assert.IsTrue(Directory.Exists(dotDirectory), "The directory itself is not a file and stays.");
        Assert.IsTrue(File.Exists(normalFile));
    }

    /// <summary>
    /// Checks whether a tree without any UNIX file reports nothing instead of failing.
    /// </summary>
    [TestMethod]
    public void DeleteUnixFilesWithoutAnyUnixFileReturnsZero()
    {
        this.CreateFile("Report.txt");
        this.CreateFile(@"Pictures\Beach.jpg");
        Directory.CreateDirectory(Path.Combine(this.testDirectory, "Empty"));
        var deletedFiles = new List<string>();
        var deleter = new UnixFileDeleter(deletedFiles.Add);

        var result = deleter.DeleteUnixFiles(this.testDirectory);

        Assert.AreEqual(0L, result.DeletedFilesCount);
        Assert.AreEqual(0L, result.SkippedDirectoriesCount);
        Assert.AreEqual(0, deletedFiles.Count);
    }

    /// <summary>
    /// Checks whether a second scan starts at zero again instead of adding up, because the form reuses one instance
    /// for every press of the start button.
    /// </summary>
    [TestMethod]
    public void DeleteUnixFilesStartsCountingAtZeroOnEveryCall()
    {
        this.CreateFile(".DS_Store");
        var deleter = new UnixFileDeleter(_ => { });

        var firstResult = deleter.DeleteUnixFiles(this.testDirectory);
        var secondResult = deleter.DeleteUnixFiles(this.testDirectory);

        Assert.AreEqual(1L, firstResult.DeletedFilesCount);
        Assert.AreEqual(1L, secondResult.DeletedFilesCount);
    }

    /// <summary>
    /// Checks whether a directory that can't be read is counted and skipped, while the rest of the tree is still
    /// scanned. The test takes the read right away from the current user, which is the same thing that happens on a
    /// share with directories of another user.
    /// </summary>
    [TestMethod]
    public void DeleteUnixFilesCountsADirectoryItCantRead()
    {
        this.CreateFile(@"Readable\.DS_Store");
        this.CreateFile(@"Locked\.DS_Store");
        var lockedDirectory = new DirectoryInfo(Path.Combine(this.testDirectory, "Locked"));
        var denyRule = DenyReading(lockedDirectory);

        try
        {
            var deletedFiles = new List<string>();
            var deleter = new UnixFileDeleter(deletedFiles.Add);

            var result = deleter.DeleteUnixFiles(this.testDirectory);

            Assert.AreEqual(1L, result.DeletedFilesCount, "The readable directory has to be scanned anyway.");
            Assert.AreEqual(1L, result.SkippedDirectoriesCount);
            Assert.AreEqual(1, deletedFiles.Count);
            StringAssert.Contains(deletedFiles[0], "Readable");
        }
        finally
        {
            AllowReading(lockedDirectory, denyRule);
        }
    }

    /// <summary>
    /// Checks whether a single file that can't be deleted, because it is locked or gone in the meantime, neither
    /// stops the scan nor lands in the counter.
    /// </summary>
    [TestMethod]
    public void DeleteUnixFilesContinuesWhenOneFileCantBeDeleted()
    {
        var lockedFile = this.CreateFile(".DS_Store");
        this.CreateFile("._Icon");
        var deletedFiles = new List<string>();

        var deleter = new UnixFileDeleter(file =>
        {
            if (file == lockedFile)
            {
                throw new IOException("The file is in use.");
            }

            deletedFiles.Add(file);
        });

        var result = deleter.DeleteUnixFiles(this.testDirectory);

        Assert.AreEqual(1L, result.DeletedFilesCount);
        Assert.AreEqual(1, deletedFiles.Count);
        StringAssert.EndsWith(deletedFiles[0], "._Icon");
    }

    /// <summary>
    /// Checks whether a missing start directory is reported instead of being counted as a skipped directory. The
    /// form turns that exception into the error message box, everything below the start directory is counted.
    /// </summary>
    [TestMethod]
    public void DeleteUnixFilesThrowsIfTheGivenDirectoryDoesNotExist()
    {
        var missingDirectory = Path.Combine(this.testDirectory, "DoesNotExist");
        var deleter = new UnixFileDeleter(_ => { });

        Assert.ThrowsExactly<DirectoryNotFoundException>(() => deleter.DeleteUnixFiles(missingDirectory));
    }

    /// <summary>
    /// Takes the right to read a directory away from the current user.
    /// </summary>
    /// <param name="directory">The directory.</param>
    /// <returns>The added <see cref="FileSystemAccessRule"/>, needed to remove it again.</returns>
    private static FileSystemAccessRule DenyReading(DirectoryInfo directory)
    {
        var user = WindowsIdentity.GetCurrent().User ?? throw new InvalidOperationException("The current user has no SID.");
        var rule = new FileSystemAccessRule(user, FileSystemRights.ListDirectory, AccessControlType.Deny);
        var security = directory.GetAccessControl();
        security.AddAccessRule(rule);
        directory.SetAccessControl(security);
        return rule;
    }

    /// <summary>
    /// Gives the right to read a directory back to the current user, so that the test cleanup can delete it.
    /// </summary>
    /// <param name="directory">The directory.</param>
    /// <param name="rule">The <see cref="FileSystemAccessRule"/> to remove.</param>
    private static void AllowReading(DirectoryInfo directory, FileSystemAccessRule rule)
    {
        var security = directory.GetAccessControl();
        security.RemoveAccessRule(rule);
        directory.SetAccessControl(security);
    }

    /// <summary>
    /// Creates an empty file below the directory of the running test, including the directories of its path.
    /// </summary>
    /// <param name="relativePath">The path of the file, relative to the directory of the running test.</param>
    /// <returns>The full path of the created file.</returns>
    private string CreateFile(string relativePath)
    {
        var file = Path.Combine(this.testDirectory, relativePath);
        var directory = Path.GetDirectoryName(file) ?? throw new InvalidOperationException("The path has no directory.");
        Directory.CreateDirectory(directory);
        File.WriteAllText(file, string.Empty);
        return file;
    }
}
