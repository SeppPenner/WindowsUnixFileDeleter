// --------------------------------------------------------------------------------------------------------------------
// <copyright file="LanguageKeys.cs" company="Hämmer Electronics">
//   Copyright (c) All rights reserved.
// </copyright>
// <summary>
//   The keys of all words that are read from the language files.
// </summary>
// --------------------------------------------------------------------------------------------------------------------

namespace WindowsUnixFileDeleter;

/// <summary>
/// The keys of all words that are read from the language files. Every key listed here has to exist in every file
/// below <c>languages</c>, an unknown key makes <c>GetWord</c> return <c>null</c> without any hint. The test project
/// walks these constants by reflection and checks the language files against them, so a new word belongs here and
/// nowhere else.
/// </summary>
public static class LanguageKeys
{
    /// <summary>
    /// The key of the caption of the button that opens the directory dialog.
    /// </summary>
    public const string ChooseDirectory = "ChooseDirectory";

    /// <summary>
    /// The key of the label in front of the selected directory.
    /// </summary>
    public const string Directory = "Directory";

    /// <summary>
    /// The key of the caption of the button that starts the scan.
    /// </summary>
    public const string Start = "Start";

    /// <summary>
    /// The key of the title of the message box that reports the result of a scan.
    /// </summary>
    public const string FilesDeletedCaption = "FilesDeletedCaption";

    /// <summary>
    /// The key of the text of the message box that reports the result of a scan.
    /// </summary>
    public const string FilesDeletedText = "FilesDeletedText";

    /// <summary>
    /// The key of the line that reports the directories that couldn't be read.
    /// </summary>
    public const string DirectoriesSkippedText = "DirectoriesSkippedText";

    /// <summary>
    /// The key of the title of the message box that is shown when no directory is selected.
    /// </summary>
    public const string NoFolderCaption = "NoFolderCaption";

    /// <summary>
    /// The key of the text of the message box that is shown when no directory is selected.
    /// </summary>
    public const string NoFolderText = "NoFolderText";

    /// <summary>
    /// The key of the title of the message box that reports an exception.
    /// </summary>
    public const string ErrorCaption = "ErrorCaption";
}
