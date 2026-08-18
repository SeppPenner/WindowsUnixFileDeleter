// --------------------------------------------------------------------------------------------------------------------
// <copyright file="Main.cs" company="Hämmer Electronics">
//   Copyright (c) All rights reserved.
// </copyright>
// <summary>
//   The main form.
// </summary>
// --------------------------------------------------------------------------------------------------------------------

namespace WindowsUnixFileDeleter;

/// <summary>
/// The main form.
/// </summary>
public partial class Main : Form
{
    /// <summary>
    /// The language manager.
    /// </summary>
    private readonly ILanguageManager languageManager = new LanguageManager();

    /// <summary>
    /// The background worker.
    /// </summary>
    private readonly BackgroundWorker worker = new();

    /// <summary>
    /// The file deleter.
    /// </summary>
    private readonly UnixFileDeleter fileDeleter = new();

    /// <summary>
    /// The language.
    /// </summary>
    private ILanguage? language;

    /// <summary>
    /// Initializes a new instance of the <see cref="Main"/> class.
    /// </summary>
    public Main()
    {
        this.Initialize();
    }

    /// <summary>
    /// Initializes the language manager.
    /// </summary>
    private void InitializeLanguageManager()
    {
        this.languageManager.SetCurrentLanguage("de-DE");
        this.languageManager.OnLanguageChanged += this.OnLanguageChanged!;
    }

    /// <summary>
    /// Loads the languages to a combo box.
    /// </summary>
    private void LoadLanguagesToCombo()
    {
        foreach (var lang in this.languageManager.GetLanguages())
        {
            this.comboBoxLanguage.Items.Add(lang.Name);
        }

        this.comboBoxLanguage.SelectedIndex = 0;
    }

    /// <summary>
    /// Handles the language changed event.
    /// </summary>
    /// <param name="sender">The sender.</param>
    /// <param name="e">The event args.</param>
    private void ComboBoxLanguageSelectedIndexChanged(object sender, EventArgs e)
    {
        var selectedItem = this.comboBoxLanguage.SelectedItem?.ToString();

        if (string.IsNullOrWhiteSpace(selectedItem))
        {
            return;
        }

        this.languageManager.SetCurrentLanguageFromName(selectedItem);
    }

    /// <summary>
    /// Handles the language changed event.
    /// </summary>
    /// <param name="sender">The sender.</param>
    /// <param name="e">The event args.</param>
    private void OnLanguageChanged(object sender, EventArgs e)
    {
        this.language = this.languageManager.GetCurrentLanguage();
        this.buttonChooseDirectory.Text = this.language.GetWord(LanguageKeys.ChooseDirectory);
        this.buttonStart.Text = this.language.GetWord(LanguageKeys.Start);
        this.labelDirectory.Text = this.language.GetWord(LanguageKeys.Directory);
    }

    /// <summary>
    /// Initializes the data.
    /// </summary>
    private void Initialize()
    {
        this.InitializeComponent();
        this.InitializeCaption();
        this.InitializeLanguageManager();
        this.LoadLanguagesToCombo();
        this.InitializeBackgroundWorker();
    }

    /// <summary>
    /// Initializes the caption.
    /// </summary>
    private void InitializeCaption()
    {
        this.Text = Application.ProductName + @" " + Application.ProductVersion;
    }

    /// <summary>
    /// Initializes the background worker.
    /// </summary>
    private void InitializeBackgroundWorker()
    {
        this.worker.DoWork += this.SearchDirectoryBackground!;
        this.worker.RunWorkerCompleted += this.EvaluateResult!;
    }

    /// <summary>
    /// Searches the directory in the background.
    /// </summary>
    /// <param name="sender">The sender.</param>
    /// <param name="e">The event args.</param>
    private void SearchDirectoryBackground(object sender, DoWorkEventArgs e)
    {
        var directory = string.Empty;
        this.UiThreadInvoke(() => { directory = this.richTextBoxDirectory.Text; });
        e.Result = this.fileDeleter.DeleteUnixFiles(directory);
    }

    /// <summary>
    /// Evaluates the result. An exception of the worker arrives here as well, which is why the message boxes of a
    /// scan are all shown from this method: it runs on the UI thread, the scan itself doesn't.
    /// </summary>
    /// <param name="sender">The sender.</param>
    /// <param name="e">The event args.</param>
    private void EvaluateResult(object sender, RunWorkerCompletedEventArgs e)
    {
        this.LockGui(false);

        if (e.Error is not null)
        {
            this.ShowError(e.Error);
            return;
        }

        if (this.language is null)
        {
            throw new ArgumentNullException(nameof(this.language), "The language wasn't properly set.");
        }

        if (e.Result is not DeletionResult result)
        {
            throw new InvalidOperationException("The background worker didn't return a result.");
        }

        var text = $"{result.DeletedFilesCount} {this.language.GetWord(LanguageKeys.FilesDeletedText)}";

        if (result.SkippedDirectoriesCount > 0)
        {
            text += $"{Environment.NewLine}{result.SkippedDirectoriesCount} {this.language.GetWord(LanguageKeys.DirectoriesSkippedText)}";
        }

        MessageBox.Show(text, this.language.GetWord(LanguageKeys.FilesDeletedCaption), MessageBoxButtons.OK, MessageBoxIcon.Information);
    }

    /// <summary>
    /// Shows an exception to the user.
    /// </summary>
    /// <param name="ex">The exception.</param>
    private void ShowError(Exception ex)
    {
        var text = $"{ex.Message}{Environment.NewLine}{Environment.NewLine}{ex.StackTrace}";
        MessageBox.Show(text, this.language?.GetWord(LanguageKeys.ErrorCaption), MessageBoxButtons.OK, MessageBoxIcon.Error);
    }

    /// <summary>
    /// Starts a background scan.
    /// </summary>
    private void StartBackgroundScan()
    {
        if (!this.CheckFolderSelected())
        {
            return;
        }

        this.LockGui(true);
        this.worker.RunWorkerAsync();
    }

    /// <summary>
    /// Checks whether a folder is selected or not.
    /// </summary>
    /// <returns><c>true</c> if a folder is selected, <c>false</c> else.</returns>
    private bool CheckFolderSelected()
    {
        if (!string.IsNullOrWhiteSpace(this.richTextBoxDirectory.Text))
        {
            return true;
        }

        if (this.language is null)
        {
            throw new ArgumentNullException(nameof(this.language), "The language wasn't properly set.");
        }

        var noFolderSelectedCaption = this.language.GetWord(LanguageKeys.NoFolderCaption);
        var noFolderSelectedText = this.language.GetWord(LanguageKeys.NoFolderText);
        MessageBox.Show(noFolderSelectedText, noFolderSelectedCaption, MessageBoxButtons.OK, MessageBoxIcon.Error);
        return false;
    }

    /// <summary>
    /// Locks or unlocks the GUI.
    /// </summary>
    /// <param name="locked">A value indicating whether the GUI should be locked or not.</param>
    private void LockGui(bool locked)
    {
        this.buttonChooseDirectory.Enabled = !locked;
        this.buttonStart.Enabled = !locked;
    }

    /// <summary>
    /// Handles the button click to choose the directory.
    /// </summary>
    /// <param name="sender">The sender.</param>
    /// <param name="e">The event args.</param>
    private void ButtonChooseDirectoryClick(object sender, EventArgs e)
    {
        var dialog = new FolderBrowserDialog();
        var result = dialog.ShowDialog();

        if (result == DialogResult.OK)
        {
            this.richTextBoxDirectory.Text = dialog.SelectedPath;
        }
    }

    /// <summary>
    /// Handles the button click to start the scan process.
    /// </summary>
    /// <param name="sender">The sender.</param>
    /// <param name="e">The event args.</param>
    private void ButtonStartClick(object sender, EventArgs e)
    {
        try
        {
            this.StartBackgroundScan();
        }
        catch (Exception ex)
        {
            this.ShowError(ex);
        }
    }
}
