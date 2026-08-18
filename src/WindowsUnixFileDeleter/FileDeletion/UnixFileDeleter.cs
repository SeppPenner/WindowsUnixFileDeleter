// --------------------------------------------------------------------------------------------------------------------
// <copyright file="UnixFileDeleter.cs" company="Hämmer Electronics">
//   Copyright (c) All rights reserved.
// </copyright>
// <summary>
//   The class that walks a directory tree and deletes the UNIX files in it.
// </summary>
// --------------------------------------------------------------------------------------------------------------------

namespace WindowsUnixFileDeleter.FileDeletion;

/// <summary>
/// The class that walks a directory tree and deletes the UNIX files in it. One instance runs one scan at a time,
/// <see cref="DeleteUnixFiles"/> resets the counters on every call.
/// </summary>
public sealed class UnixFileDeleter
{
    /// <summary>
    /// The action that removes a single file.
    /// </summary>
    private readonly Action<string> deleteFile;

    /// <summary>
    /// The number of deleted files of the running scan.
    /// </summary>
    private long deletedFilesCount;

    /// <summary>
    /// The number of skipped directories of the running scan.
    /// </summary>
    private long skippedDirectoriesCount;

    /// <summary>
    /// Initializes a new instance of the <see cref="UnixFileDeleter"/> class that moves the files it finds to the
    /// recycle bin.
    /// </summary>
    public UnixFileDeleter() : this(MoveFileToRecycleBin)
    {
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="UnixFileDeleter"/> class with the given deletion action. The
    /// action is what the tests replace, so that no test ever touches the recycle bin.
    /// </summary>
    /// <param name="deleteFile">The action that removes a single file.</param>
    public UnixFileDeleter(Action<string> deleteFile)
    {
        this.deleteFile = deleteFile;
    }

    /// <summary>
    /// Checks whether the given file is a UNIX file, meaning that its name starts with a dot.
    /// </summary>
    /// <param name="file">The file name or the full path of the file.</param>
    /// <returns><c>true</c> if the file is a UNIX file, <c>false</c> else.</returns>
    public static bool IsUnixFile(string file)
    {
        var fileName = Path.GetFileName(file);
        return !string.IsNullOrEmpty(fileName) && fileName.StartsWith('.');
    }

    /// <summary>
    /// Deletes all UNIX files in the given directory and in all of its subdirectories.
    /// </summary>
    /// <param name="directory">The directory to start at.</param>
    /// <exception cref="Exception">Thrown if the given directory itself can't be read. Everything that happens
    /// further down the tree is counted instead of thrown.</exception>
    /// <returns>The <see cref="DeletionResult"/> of the scan.</returns>
    public DeletionResult DeleteUnixFiles(string directory)
    {
        this.deletedFilesCount = 0;
        this.skippedDirectoriesCount = 0;
        this.DeleteUnixFilesInDirectory(directory);
        return new DeletionResult(this.deletedFilesCount, this.skippedDirectoriesCount);
    }

    /// <summary>
    /// Moves a file to the recycle bin.
    /// </summary>
    /// <param name="path">The path.</param>
    private static void MoveFileToRecycleBin(string path)
    {
        FileSystem.DeleteFile(path, UIOption.OnlyErrorDialogs, RecycleOption.SendToRecycleBin);
    }

    /// <summary>
    /// Deletes the UNIX files in the given directory and walks its subdirectories.
    /// </summary>
    /// <param name="directory">The directory.</param>
    private void DeleteUnixFilesInDirectory(string directory)
    {
        this.DeleteUnixFilesIn(directory);
        this.WalkSubDirectories(directory);
    }

    /// <summary>
    /// Deletes the UNIX files directly in the given directory.
    /// </summary>
    /// <param name="directory">The directory.</param>
    private void DeleteUnixFilesIn(string directory)
    {
        foreach (var file in Directory.EnumerateFiles(directory))
        {
            if (!IsUnixFile(file))
            {
                continue;
            }

            try
            {
                this.deleteFile(file);
                this.deletedFilesCount++;
            }
            catch (Exception)
            {
                // A single file that can't be deleted, because it is locked or gone in the meantime, doesn't stop
                // the scan. The recycle bin call shows its own error dialog in that case.
            }
        }
    }

    /// <summary>
    /// Walks the subdirectories of the given directory.
    /// </summary>
    /// <param name="directory">The directory.</param>
    private void WalkSubDirectories(string directory)
    {
        foreach (var subDirectory in Directory.EnumerateDirectories(directory))
        {
            try
            {
                this.DeleteUnixFilesInDirectory(subDirectory);
            }
            catch (Exception)
            {
                // A directory that can't be read, because of missing rights, a broken junction or a path that is
                // too long, is counted and skipped. The rest of the tree is still worth walking.
                this.skippedDirectoriesCount++;
            }
        }
    }
}
