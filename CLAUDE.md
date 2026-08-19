# Project rules for Claude

## What this is

WindowsUnixFileDeleter is a small Windows Forms application. The user picks a directory, presses
start, and the program walks that directory recursively and moves every file whose name begins with
a dot into the recycle bin. The typical target are the files a macOS or Linux machine leaves on a
Windows share (`.DS_Store`, `._resourceforks`, `.Trashes`). At the end a message box reports how
many files were removed and how many directories could not be read. Nothing is written to disk,
nothing is logged, there is no configuration file.

One solution `src/WindowsUnixFileDeleter.sln` with exactly two projects:

- `src/WindowsUnixFileDeleter/WindowsUnixFileDeleter.csproj`, `OutputType` `WinExe`,
  `UseWindowsForms`, `ApplicationIcon` `DeleteFile.ico`, `RuntimeIdentifiers` `win-x64`.
- `src/WindowsUnixFileDeleter.Tests/WindowsUnixFileDeleter.Tests.csproj`, MSTest, added in version
  1.0.8.0.

Layout inside `src/WindowsUnixFileDeleter`:

- `Program.cs`: `[STAThread] Main`, `EnableVisualStyles`, `Application.Run(new Main())`.
- `Main.cs`: the form. It owns the `LanguageManager`, a `BackgroundWorker`, the `UnixFileDeleter`
  and the currently selected `ILanguage`, and it does nothing but wire those together: the worker
  hands the selected path to the deleter, `EvaluateResult` turns the returned `DeletionResult` or
  the exception of the worker into a message box.
- `FileDeletion/UnixFileDeleter.cs`: the scan. `IsUnixFile` is the decision per file,
  `DeleteUnixFiles` walks the tree, the deletion itself is an injected `Action<string>` which
  defaults to `MoveFileToRecycleBin`. That injection point is what makes the tests possible, they
  hand in a collecting action instead.
- `FileDeletion/DeletionResult.cs`: the two counters of one scan, deleted files and skipped
  directories.
- `LanguageKeys.cs`: the keys of every word the code reads from the language files, as constants.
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

Layout inside `src/WindowsUnixFileDeleter.Tests`:

- `UnixFileDeleterTests.cs`: the dot detection, the tree walk, a dot directory that has to survive,
  a directory the scan may not read, a file that can't be deleted, the counter reset and a missing
  start directory. Every test builds its tree below `Path.GetTempPath()` and deletes it afterwards,
  none of them ever calls the recycle bin.
- `LanguageFileTests.cs`: the language files against the constants of `LanguageKeys`, once by
  reading the XML and once through the `LanguageManager` of the library.
- `GlobalUsings.cs`: all usings of the test project.

`Setup` holds the two files the installer is built from: `WindowsUnixFileDeleter-Setup.iss` (Inno
Setup 6) and `build-setup-files.bat` (cleans `bin` and `obj`, publishes self contained, deletes the
`*.pdb`). The built `WindowsUnixFileDeleter-Setup.exe` lands in the same folder but is untracked,
it belongs to the GitHub release of its tag.

Repository root: `README.md` (the only user documentation, badges and the two screenshots),
`Changelog.md`, `License.txt` (MIT), `Screenshot_DE.PNG`, `Screenshot_EN.PNG`, `.gitattributes` and
`.gitignore`. There is no `.github` folder and no pipeline file.

## Build

```powershell
dotnet build src/WindowsUnixFileDeleter.sln -c Release
```

```powershell
dotnet test src/WindowsUnixFileDeleter.sln -c Release
```

- Single target framework `net10.0-windows` in both projects, no multi-targeting.
  `RuntimeIdentifiers` is `win-x64` in the application project.
- All build properties live directly in the two `.csproj` files and are duplicated there. There is
  **no** `Directory.Build.props` in this repository.
- `TreatWarningsAsErrors` is enabled in both projects, so every warning breaks the build, NuGet
  warnings (`NU****`) from restore included. A clean build reports zero warnings, keep it that way.
- `NU1803` (HTTP source usage during restore) is the one warning suppressed via `NoWarn`. Fix
  warnings instead of extending that list. `NuGetAudit` and `NuGetAuditMode=all` are on, so a
  vulnerable transitive package fails the build too.
- Versions come from GitVersion.MsBuild out of the git tags, for example `1.0.9-1` for the first
  commit after tag `1.0.8`. Never edit a version property or an assembly version by hand.
- Restore needs nuget.org. Several private feeds are configured globally on this machine; if one of
  them answers 404 for a public package, restore fails with `NU1301`. Then build with an explicit
  source: `dotnet build src/WindowsUnixFileDeleter.sln --source https://api.nuget.org/v3/index.json`.
- Tests are MSTest, in the single test project `src/WindowsUnixFileDeleter.Tests`, which follows the
  same package set as the sibling repositories: `Microsoft.NET.Test.Sdk`, `MSTest.TestAdapter`,
  `MSTest.TestFramework`, `coverlet.collector` and `GitVersion.MsBuild`. `dotnet test` runs 15
  tests, they need no network and no fixture outside the repository. The test project needs
  `UseWindowsForms` and the `-windows` framework, otherwise it can't load the application assembly.
  Never claim a test run happened without running it.
- Beyond the tests, a behaviour change is verified by starting the built executable. **Never** point
  the running program at a real directory during a test, it deletes without asking. A throwaway tree
  below `Path.GetTempPath()` is the only acceptable target.

## Code conventions

Follow the surrounding code, it is consistent throughout every hand written file:

- File header comment block with `<copyright file="..." company="Hämmer Electronics">` and a
  `<summary>`, then the file-scoped namespace.
- XML doc comments on every type and every member, private members included, no exceptions.
- `Nullable`, `ImplicitUsings` and `LangVersion latest` are enabled.
- New `using` directives go into the `GlobalUsings.cs` of the respective project, inside the
  existing `#pragma warning disable IDE0065` block, never at the top of a file. The editorconfig
  requires usings inside the namespace (`csharp_using_directive_placement=inside_namespace:warning`),
  which global usings cannot satisfy, that is what the pragma is for. Do not add other pragmas. The
  comment text in that block is German because Visual Studio generated it, leave it alone.
- Fields, properties, methods and events are always accessed with `this.` qualification
  (`dotnet_style_qualification_for_*` at severity `warning`).
- `src/.editorconfig` also enforces braces everywhere, no multiple blank lines, four spaces, CRLF,
  UTF-8, file scoped namespaces, `System` usings sorted first and `IDE0005` as warning. Analyzer
  warnings are fixed, not silenced.
- Event handler methods are named after the control and the event without an `On` prefix
  (`ButtonStartClick`, `ComboBoxLanguageSelectedIndexChanged`), the designer wires them up.

## Known quirks

Do not silently "clean up" these, they are existing behaviour:

- **The only criterion is the leading dot.** `IsUnixFile` deletes a file when
  `Path.GetFileName(file)` starts with `"."`, nothing else is looked at. That includes
  `.gitignore`, `.editorconfig`, `.env` and every other dot file, not just the macOS leftovers the
  `README.md` names as an example. Directories starting with a dot are walked into but never
  deleted, only files are.
- **Recycle bin, not permanent deletion.** The default deletion action calls
  `Microsoft.VisualBasic.FileIO.FileSystem.DeleteFile` with `RecycleOption.SendToRecycleBin`, which
  is why the project references `Microsoft.VisualBasic`. `UIOption.OnlyErrorDialogs` means Windows
  itself may open a dialog while the worker thread is running. Files on a network share have no
  recycle bin, there they are gone for good.
- **Errors of the scan are reported once, from the UI thread.** The worker only computes, every
  message box of a scan is shown in `EvaluateResult`, which runs on the UI thread. A start directory
  that can't be read arrives there as `e.Error`, everything further down the tree is counted as a
  skipped directory instead, and a single file that can't be deleted is swallowed. That is why the
  program does not open one dialog per unreadable folder.
- **The language files decide whether a text appears at all.** `GetWord` returns `null` for an
  unknown key and does not fall back to another language, so a typo in a key produces an empty
  message box instead of an error. Every key belongs into `LanguageKeys` as a constant and into
  **both** `languages/de-DE.xml` and `languages/en-US.xml`, `LanguageFileTests` walks the constants
  by reflection and fails otherwise. Up to version 1.0.7.0 the code asked for
  `NoFolderSelectedCaption` and `NoFolderSelectedText`, which never existed in any language file,
  and the dialog for a missing directory was therefore empty.
- **The startup order in `Initialize` matters.** `InitializeLanguageManager` calls
  `SetCurrentLanguage("de-DE")` **before** it subscribes to `OnLanguageChanged`, so that call sets
  no control text. What actually fills the buttons and the label is
  `LoadLanguagesToCombo`, whose `SelectedIndex = 0` raises `SelectedIndexChanged` and through it
  `OnLanguageChanged`. Reordering the four calls in `Initialize` leaves the form untranslated, and
  with no language file at all the `SelectedIndex = 0` throws.
- **`this.language` can be null, and the code says so loudly.** `EvaluateResult` and
  `CheckFolderSelected` throw an `ArgumentNullException` instead of silently skipping the message
  box, because a null language means the language files were not deployed next to the executable.
  Only `ShowError` uses `this.language?`, an error dialog must not fail because of a second error.
- **The window title is the GitVersion informational version.** `InitializeCaption` writes
  `Application.ProductName` plus `Application.ProductVersion`, which on an untagged commit reads
  like `1.0.9-1+Branch.master.Sha...`. That is expected, not a bug.
- **One `UnixFileDeleter` for the whole run.** The form creates the deleter once and reuses it for
  every press of the start button, so `DeleteUnixFiles` resets its counters on every call. It is not
  thread safe, which is fine because the form runs one scan at a time and locks the buttons while it
  does.
- **The path text box is read only.** The path can only be set through the `FolderBrowserDialog`,
  which is deliberate for a program that deletes files.
- **The Inno Setup script needs its BOM.** `Setup/WindowsUnixFileDeleter-Setup.iss` is UTF-8 **with**
  BOM because Inno Setup 6 falls back to the system code page for a file without one, which turns
  `Hämmer Electronics` into `HÃ¤mmer Electronics` in the installer as soon as the file is saved as
  UTF-8 somewhere else. Up to version 1.0.7.0 the file was Windows-1252.
- **The installer is a release asset, not a file in the repository.** `Setup/`
  `WindowsUnixFileDeleter-Setup.exe` was tracked with `git add -f` until version 1.0.8.0, against
  the `*.exe` rule of the `.gitignore`. It is untracked since then and hangs on the git tag as the
  asset of the GitHub release instead, because a self contained installer adds 35 MB to the history
  per release. Never bring it back with `git add -f`. The versions up to 1.0.8 are still in the
  history, so the repository does not get smaller by this, it only stops growing.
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
   Keep the BOM and the CRLF line endings of that file.
4. Commit that.
5. Tag the commit with the plain version number, no `v` prefix (`1.0.8`, `1.0.7`, ...). The existing
   tags are lightweight tags, create new ones the same way.
6. **Only now** build the installer: run `Setup/build-setup-files.bat`, then compile
   `Setup/WindowsUnixFileDeleter-Setup.iss` with `ISCC.exe`. The order matters, GitVersion reads the
   tag, so publishing before the tag burns a prerelease version like `1.0.9-1+Branch...` into the
   shipped executable.
7. Push the commits and the tag.
8. Attach the installer to the tag as the asset of a GitHub release. It is **not** committed, the
   `*.exe` rule of the `.gitignore` covers it.

The version in the `Changelog.md` has four parts (`1.0.8.0`), the tag has three (`1.0.8`).

There is no `gh` on this machine. The release is created over the REST API with the token that
`git push` uses anyway, which sits in the Windows Credential Manager and never belongs into a file:

```powershell
$c = "protocol=https`nhost=github.com`n`n" | git credential fill
$tok = ($c | Select-String '^password=').ToString().Split('=',2)[1]
$h = @{ Authorization = "Bearer $tok"; Accept = 'application/vnd.github+json'; 'User-Agent' = 'release' }
$body = @{ tag_name = '1.0.9'; name = '1.0.9'; body = 'The changelog entry.' } | ConvertTo-Json
$rel = Invoke-RestMethod -Uri 'https://api.github.com/repos/SeppPenner/WindowsUnixFileDeleter/releases' -Headers $h -Method Post -Body $body -ContentType 'application/json'
$url = "https://uploads.github.com/repos/SeppPenner/WindowsUnixFileDeleter/releases/$($rel.id)/assets?name=WindowsUnixFileDeleter-Setup.exe"
Invoke-RestMethod -Uri $url -Headers $h -Method Post -InFile 'Setup\WindowsUnixFileDeleter-Setup.exe' -ContentType 'application/octet-stream'
```

The tag has to be pushed before the release is created, GitHub resolves `tag_name` against the
remote.

The publish is self contained for `win-x64` since version 1.0.8.0, so the installer carries the
runtime: roughly 275 files and 119 MB of publish output turn into an installer of about 35 MB. The
target machine needs no installed .NET.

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
