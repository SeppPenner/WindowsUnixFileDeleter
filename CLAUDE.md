# Project rules for Claude

## What this is

WindowsUnixFileDeleter is a small Windows Forms application. The user picks a directory, presses
start, and the program walks that directory recursively and moves every file whose name begins with
a dot into the recycle bin. The typical target are the files a macOS or Linux machine leaves on a
Windows share (`.DS_Store`, `._resourceforks`, `.Trashes`). At the end a message box reports how
many files were removed. Nothing is written to disk, nothing is logged, there is no configuration
file.

One solution `src/WindowsUnixFileDeleter.sln` with exactly one project:

- `src/WindowsUnixFileDeleter/WindowsUnixFileDeleter.csproj`, `OutputType` `WinExe`,
  `UseWindowsForms`, `ApplicationIcon` `DeleteFile.ico`, `RuntimeIdentifiers` `win-x64`.

Layout inside `src/WindowsUnixFileDeleter`:

- `Program.cs`: `[STAThread] Main`, `EnableVisualStyles`, `Application.Run(new Main())`.
- `Main.cs`: everything else. The form owns the `LanguageManager`, a `BackgroundWorker`, the files
  counter and the currently selected `ILanguage`. The scan runs in the worker, the recursion is
  `SearchDirectory` -> `SearchFilesAndDirectories` -> `DeleteFiles` plus `SearchDirectories`, the
  decision per file is `CheckFileForDelete`, the deletion itself is `MoveFileToRecycleBin`.
- `Main.Designer.cs` and `Main.resx`: designer generated, a `TableLayoutPanel` with the directory
  button, the language combo box, the label, the read only `RichTextBox` for the path and the start
  button.
- `UiThreadInvoke/UiThreadInvokeClass.cs`: one extension method `UiThreadInvoke` on `Control`, used
  once to read the path text box from the worker thread.
- `GlobalUsings.cs`: all usings of the project.
- `languages/de-DE.xml` and `languages/en-US.xml`: the translations, copied to the output directory
  with `CopyToOutputDirectory=Always`.
- `License.txt`: a copy of the license in the repository root, copied to the output directory
  because the installer shows it as the license page.
- `DeleteFile.ico`: the application and setup icon.

`Setup` holds the installer: `WindowsUnixFileDeleter-Setup.iss` (Inno Setup 6),
`build-setup-files.bat` (cleans `bin` and `obj`, publishes, deletes the `*.pdb`) and the built
`WindowsUnixFileDeleter-Setup.exe`, which is tracked in git.

Repository root: `README.md` (the only user documentation, badges and the two screenshots),
`Changelog.md`, `License.txt` (MIT), `Screenshot_DE.PNG`, `Screenshot_EN.PNG`, `.gitattributes` and
`.gitignore`. There is no `.github` folder and no pipeline file.

## Build

```powershell
dotnet build src/WindowsUnixFileDeleter.sln -c Release
```

- Single target framework `net9.0-windows`, no multi-targeting. `RuntimeIdentifiers` is `win-x64`.
- All build properties live directly in the `.csproj`. There is **no** `Directory.Build.props` in
  this repository.
- `TreatWarningsAsErrors` is enabled, so every warning breaks the build, NuGet warnings (`NU****`)
  from restore included. A clean build reports zero warnings, keep it that way.
- `NU1803` (HTTP source usage during restore) is the one warning suppressed via `NoWarn`. Fix
  warnings instead of extending that list. `NuGetAudit` and `NuGetAuditMode=all` are on, so a
  vulnerable transitive package fails the build too.
- Versions come from GitVersion.MsBuild out of the git tags, for example `1.0.8-1` for the first
  commit after tag `1.0.7`. Never edit a version property or an assembly version by hand.
- Restore needs nuget.org. Several private feeds are configured globally on this machine; if one of
  them answers 404 for a public package, restore fails with `NU1301`. Then build with an explicit
  source: `dotnet build src/WindowsUnixFileDeleter.sln --source https://api.nuget.org/v3/index.json`.
- There is no test project. A behaviour change is verified by starting the built executable and by
  pointing it at a throwaway directory tree. **Never** point it at a real directory during a test,
  it deletes without asking.

## Code conventions

Follow the surrounding code, it is consistent throughout every hand written file:

- File header comment block with `<copyright file="..." company="Hämmer Electronics">` and a
  `<summary>`, then the file-scoped namespace.
- XML doc comments on every type and every member, private members included, no exceptions.
- `Nullable`, `ImplicitUsings` and `LangVersion latest` are enabled.
- New `using` directives go into `GlobalUsings.cs`, inside the existing `#pragma warning disable
  IDE0065` block, never at the top of a file. The editorconfig requires usings inside the namespace
  (`csharp_using_directive_placement=inside_namespace:warning`), which global usings cannot satisfy,
  that is what the pragma is for. Do not add other pragmas. The comment text in that block is
  German because Visual Studio generated it, leave it alone.
- Fields, properties, methods and events are always accessed with `this.` qualification
  (`dotnet_style_qualification_for_*` at severity `warning`).
- `src/.editorconfig` also enforces braces everywhere, no multiple blank lines, four spaces, CRLF,
  UTF-8, file scoped namespaces, `System` usings sorted first and `IDE0005` as warning. Analyzer
  warnings are fixed, not silenced.
- Event handler methods are named after the control and the event without an `On` prefix
  (`ButtonStartClick`, `ComboBoxLanguageSelectedIndexChanged`), the designer wires them up.

## Known quirks

Do not silently "clean up" these, they are existing behaviour:

- **The only criterion is the leading dot.** `CheckFileForDelete` deletes a file when
  `Path.GetFileName(file)` starts with `"."`, nothing else is looked at. That includes
  `.gitignore`, `.editorconfig`, `.env` and every other dot file, not just the macOS leftovers the
  `README.md` names as an example. Directories starting with a dot are walked into but never
  deleted, only files are.
- **Recycle bin, not permanent deletion.** `MoveFileToRecycleBin` calls
  `Microsoft.VisualBasic.FileIO.FileSystem.DeleteFile` with `RecycleOption.SendToRecycleBin`, which
  is why the project references `Microsoft.VisualBasic`. `UIOption.OnlyErrorDialogs` means Windows
  itself may open a dialog while the worker thread is running. Files on a network share have no
  recycle bin, there they are gone for good.
- **The language files decide whether a text appears at all.** `GetWord` returns `null` for an
  unknown key and does not fall back to another language, so a typo in a key produces an empty
  message box instead of an error. Every key used in `Main.cs` has to exist in **both**
  `languages/de-DE.xml` and `languages/en-US.xml`.
- **The startup order in `Initialize` matters.** `InitializeLanguageManager` calls
  `SetCurrentLanguage("de-DE")` **before** it subscribes to `OnLanguageChanged`, so that call sets
  no control text. What actually fills the buttons and the label is
  `LoadLanguagesToCombo`, whose `SelectedIndex = 0` raises `SelectedIndexChanged` and through it
  `OnLanguageChanged`. Reordering the four calls in `Initialize` leaves the form untranslated, and
  with no language file at all the `SelectedIndex = 0` throws.
- **`this.language` can be null, and the code says so loudly.** `EvaluateResult` and
  `CheckFolderSelected` throw an `ArgumentNullException` instead of silently skipping the message
  box, because a null language means the language files were not deployed next to the executable.
- **The window title is the GitVersion informational version.** `InitializeCaption` writes
  `Application.ProductName` plus `Application.ProductVersion`, which on an untagged commit reads
  like `1.0.8-1+Branch.master.Sha...`. That is expected, not a bug.
- **The files counter is a `double`.** `filesCounter` counts whole files, the type is historical.
  It is only ever incremented by one and concatenated into the result message.
- **The path text box is read only.** The path can only be set through the `FolderBrowserDialog`,
  which is deliberate for a program that deletes files.
- **The tracked setup executable.** `.gitignore` contains `*.exe`, so
  `Setup/WindowsUnixFileDeleter-Setup.exe` was added with `git add -f` and needs `-f` again for
  every update. `git check-ignore` stays quiet about it because the file is tracked, only
  `git check-ignore --no-index` shows the rule.
- **`Main.Designer.cs` breaks the conventions on purpose.** It uses a block scoped namespace, no
  file header and German doc comments. It is designer generated, the compiler treats `*.Designer.cs`
  as generated code and does not apply the editorconfig severities to it. Do not reformat it by
  hand, the designer would undo it.
- **AppVeyor badge without CI in the repository.** `README.md` links an AppVeyor build that is
  configured outside of this repository.
- **`src/WindowsUnixFileDeleter.sln.DotSettings`** is tracked and holds nothing but one ReSharper
  user dictionary entry (`H_00E4mmer`). Leave it alone.
- **`.gitattributes` sets `* text=auto`**, every rule of the Visual Studio template below it is
  commented out. Any binary file that must not be normalized needs its own rule.

## Releasing

1. Make the change.
2. Add an entry at the top of `Changelog.md` in the existing format:
   `* **Version 1.0.8.0 (2026-08-18)** : Short description.`
3. Set `MyAppVersion` in `Setup/WindowsUnixFileDeleter-Setup.iss` to the same four part version.
4. Commit that.
5. Tag the commit with the plain version number, no `v` prefix (`1.0.7`, `1.0.6`, ...). The existing
   tags are lightweight tags, create new ones the same way.
6. **Only now** build the installer: run `Setup/build-setup-files.bat`, then compile
   `Setup/WindowsUnixFileDeleter-Setup.iss` with `ISCC.exe`. The order matters, GitVersion reads the
   tag, so publishing before the tag burns a prerelease version like `1.0.8-1+Branch...` into the
   shipped executable.
7. `git add -f Setup/WindowsUnixFileDeleter-Setup.exe` and commit it.
8. Push the commits and the tag.

The version in the `Changelog.md` has four parts (`1.0.8.0`), the tag has three (`1.0.8`).

The batch file expects to be started from the `Setup` folder, its first line is a relative
`cd ..\src`. In this environment `NoDefaultCurrentDirectoryInExePath` is set, so it has to be
called as `call .\build-setup-files.bat` from that folder. By double click or in a normal console
that is not an issue.

## Git

- **Never amend a commit.** No `git commit --amend`, not for a typo in the message, not to add a
  forgotten file, not even when the commit is still local. Write a follow-up commit instead. The
  release versions come from tags on exact commits, an amended commit leaves its tag pointing at a
  commit that no longer exists in the branch.

## Writing style

- Commit messages are written **in English only**: short, precise subject line, explanatory body
  when needed.
- Code comments and comments in project files such as `.csproj` are **always English**, regardless
  of the language used in the conversation.
- **No em dashes or en dashes** (`—`, `–`), neither in prose, commit messages, code comments nor
  documentation. Use a regular hyphen, comma, colon, parentheses or a separate sentence.
- German texts (documentation, chat replies, the language files) always use real umlauts and ß,
  never ASCII transliterations such as `ae`, `oe`, `ue` or `ss`.
