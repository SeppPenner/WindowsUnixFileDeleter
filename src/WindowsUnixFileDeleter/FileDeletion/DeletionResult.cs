// --------------------------------------------------------------------------------------------------------------------
// <copyright file="DeletionResult.cs" company="Hämmer Electronics">
//   Copyright (c) All rights reserved.
// </copyright>
// <summary>
//   The result of one scan.
// </summary>
// --------------------------------------------------------------------------------------------------------------------

namespace WindowsUnixFileDeleter.FileDeletion;

/// <summary>
/// The result of one scan.
/// </summary>
public sealed class DeletionResult
{
    /// <summary>
    /// Initializes a new instance of the <see cref="DeletionResult"/> class.
    /// </summary>
    /// <param name="deletedFilesCount">The number of deleted files.</param>
    /// <param name="skippedDirectoriesCount">The number of skipped directories.</param>
    public DeletionResult(long deletedFilesCount, long skippedDirectoriesCount)
    {
        this.DeletedFilesCount = deletedFilesCount;
        this.SkippedDirectoriesCount = skippedDirectoriesCount;
    }

    /// <summary>
    /// Gets the number of files that were moved to the recycle bin.
    /// </summary>
    public long DeletedFilesCount { get; }

    /// <summary>
    /// Gets the number of directories that couldn't be read and were therefore skipped.
    /// </summary>
    public long SkippedDirectoriesCount { get; }
}
