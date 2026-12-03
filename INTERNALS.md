# Timestamp Copy internals

How Timestamp Copy is built and how it works: the structure of the code, the two executables, the command line and the modes, the operations, the clipboard files, the context menu entries in the registry, testing, making changes and releasing.

## Contents

- [Overview](#overview)
- [Building](#building)
- [Source layout](#source-layout)
- [Two executables](#two-executables)
- [Command line](#command-line)
- [Modes and output](#modes-and-output)
- [Install form](#install-form)
- [Operations](#operations)
- [Clipboard](#clipboard)
- [Context menu](#context-menu)
- [Tests](#tests)
- [Making changes](#making-changes)
- [Releasing](#releasing)
- [References](#references)
- [Known limitations](#known-limitations)

## Overview

- A Windows command line program in **C#** on **.NET 10**: `net10.0-windows` for `win-x64`, with the latest language version, nullable reference types, implicit usings and `TreatWarningsAsErrors`, all set in `src/Directory.Build.props`.
- Both executables are compiled with **Native AOT** (`PublishAot` in their projects) into a single native file each, with no .NET runtime next to them. `IsAotCompatible` in `src/Directory.Build.props` runs the AOT analyzers on every build, not only when publishing, and with `TreatWarningsAsErrors` anything AOT can't compile fails the build. `InvariantGlobalization` is on, and WPF and Windows Forms are off (`UseWPF`, `UseWindowsForms`): the two dialogs, the message box of Background Mode and the install form, call `user32.dll` and `comctl32.dll` directly, see [Modes and output](#modes-and-output) and [Install form](#install-form).
- It uses no packages besides .NET's own; the tests use xUnit, see [Tests](#tests).
- Timestamp Copy makes no network connections. The help only prints its home page, `Constants.Homepage`, and the install form's *Help* opens the documentation, `Constants.Website`, in the browser.
- It is a port of `TimestampCopy.ps1`, the PowerShell script of the 2.x releases. It keeps the script's parameters, its clipboard files and the registry keys of its context menu, so an upgrade from 2.x keeps what was copied, see [Clipboard](#clipboard) and [Context menu](#context-menu). The comments in the code name the script's functions where the code follows them, e.g. `Show-Guard-Message` and `Guard-Clipboard`.

## Building

Timestamp Copy is built on Windows, since Native AOT compiles for the OS it runs on, with:

- the [.NET 10 SDK](https://dotnet.microsoft.com/download);
- the Visual Studio *Desktop development with C++* workload, whose tools Native AOT links with;
- Git Bash, for `publish.sh`.

Two ways to build it:

- **IDE**: open `TimestampCopy.slnx` in Visual Studio, pick a launch profile of `tscp` or `tscpw` and press F5. The profiles, in `src/tscp/Properties/launchSettings.json` and `src/tscpw/Properties/launchSettings.json`, run from the repository root against `scratch/sample.txt` and the `scratch` folder: for `tscp` the menu, the version, the help, each action and *Copy* as Explorer runs it in Standalone Mode; for `tscpw` the install form, *Copy*, a paste, which applies without asking, *Undo*, an install, which shows a message box unless Visual Studio runs as administrator, and two guards that show a message box. Git tracks content, not timestamps, so pasting onto `scratch/sample.txt` never shows up as a change.
- **Command line**:

	```bash
	./publish.sh publish
	```

	This runs the tests, then publishes both executables with Native AOT into `publish/win-x64`, without the `.pdb` files. `./publish.sh package` then zips them into `release/`, which needs `zip` on the `PATH`. `-s true` skips the tests; `./publish.sh -h` lists all options. It shows the version and the other settings it will use and waits for a key, or with `-u true` counts down from 3 instead.

**The version.** A local build has the `<Version>` of `src/Directory.Build.props`, 3.0.0. `publish.sh` passes the version it computes, or the one given with `-v`, as `-p:Version`, see [Releasing](#releasing). `IncludeSourceRevisionInInformationalVersion` is false, so the informational version is the plain version, without the `+` and the commit hash .NET would add. `Constants.Version` reads it from the assembly; `-v` prints it, and the help, the menu and the install form show it.

**The icon.** `tscp.ico` at the root of the repository is embedded in both executables (`ApplicationIcon`). The context menu shows the one of `tscp.exe`, see [Context menu](#context-menu), and the install form the one of `tscpw.exe`.

The "Build" workflow, `.github/workflows/build.yml`, runs the tests, publishes both executables, measures and smoke-tests them, and uploads them. It runs for pushes to any branch and for pull requests that change `src/`, `tests/`, a `.slnx` at the root, `tscp.ico`, `publish.sh` or the workflow itself, and when run from the *Actions* tab (*Build* → *Run workflow*, for any branch). Changes to the docs alone don't run it. A new run for the same branch or pull request cancels one still in progress.

- It runs on `windows-latest` and fetches the tags, since the version is computed from them: `<next release>-build.<run number>`, e.g. `3.0.0-build.42`, where the next release is what `publish.sh version -p false` gives, the version the Publish workflow would release from `master` next.
- It publishes with `./publish.sh publish -v <version> -u true`, the way releases are published, so the tests run first.
- **Measure**: the size of `publish/win-x64` and how long `tscp.exe -v` takes to start and exit, the median of 21 runs after one that warms the file cache, in the run's summary.
- **Smoke test**: runs the published executables the way the context menu does, against files in the runner's temporary folder. With `tscp.exe`: the help; *Copy*, then, each with `-y`, *Paste*, *Undo*, *Paste "Date Created"*, *Undo* and *Paste "Date Modified"*, checking the timestamps after each but the second *Undo*; a missing path, which must exit with 1. With `tscpw.exe`: *Copy*, which must exit with 0 and copy. Then `tscp.exe -i` and `-b`, checking the `Icon` and the *Copy* command under `HKEY_CLASSES_ROOT\*\shell\TimestampCopy`, and `-u`, checking that the key and the clipboard folder are gone; then the same with `tscpw.exe -i` and `-u`, which must exit with 0. GitHub's Windows runners run as administrator, which `-i` and `-u` need. The step has a time-out of 5 minutes, since a failing `tscpw.exe` would show a message box nobody closes.
- It uploads `publish/win-x64` as the artifact `TimestampCopy_v<version>_win-x64`.

Both workflows pin their actions by commit hash.

## Source layout

| Area | Files |
|---|---|
| Entry points | `src/tscp/Program.cs`, `src/tscpw/Program.cs` |
| Dispatch | `Host` |
| Command line | `Args`, `Options`, `ScriptMode`, `Help`, `Menu` |
| Operations | `Actions`, `Fs` |
| Clipboard | `Clip` |
| Context menu | `ContextMenu`, `Installation` |
| Install form | `InstallForm` |
| Output | `Ui`, `MessageBox`, `GuardException` |
| Shared values | `Constants` |

- Everything but the two `Program.cs` is in the `TimestampCopy.Core` library, `src/TimestampCopy.Core/`, one type per file. Its `InternalsVisibleTo` gives the tests its internal members, see [Tests](#tests).
- `src/Directory.Build.props` holds the settings of the three projects in `src/`: the target, the language, AOT, the version and the product information. `src/tscpw/app.manifest` is the manifest of `tscpw.exe`, see [Install form](#install-form).
- The tests are in `tests/TimestampCopy.Tests/`, outside `src/`, so `src/Directory.Build.props` doesn't apply to them, as the comment in their project says; the project sets `net10.0-windows` itself, which it must share with the library.
- `scratch/sample.txt` is the throwaway target of the launch profiles, see [Building](#building).
- `img/` holds the icon and the screenshots of the README.
- `publish.sh` and the two workflows in `.github/workflows/` build and release, see [Building](#building) and [Releasing](#releasing).
- `README.md` and `INTERNALS.md` are also the project's GitHub Pages site, <https://jurakovic.github.io/TimestampCopy/>, with the settings of `_config.yml`: the `jurakovic/cayman-blue` theme, and `show_header: false`, since the README has its own header. GitHub Pages runs every markdown file through Jekyll and its Liquid templates, which asks three things of every edit: no Liquid markup, i.e. no two opening curly braces and no opening curly brace followed by a percent sign, even in code; no relative links into `.github/` or another folder starting with a dot, which Jekyll leaves out of the site, so link those absolutely; and placeholders in angle brackets, like `<version>`, only in code spans, since elsewhere GitHub and kramdown take them for HTML tags and drop them.

## Two executables

- **`tscp.exe`** (`src/tscp`, `OutputType` `Exe`): a console program. It installs and uninstalls the context menu entries, shows the help, the version and the menu, and runs the five actions from a terminal and in Standalone Mode.
- **`tscpw.exe`** (`src/tscpw`, `OutputType` `WinExe`): the same five actions with no console at all, for Background Mode. It installs and uninstalls as well, and without parameters, as when it is double-clicked, it shows the install form.

Whether a program gets a console is a bit in its PE header, fixed when it is linked, not chosen when it runs. A console program started from Explorer has its console window created before `Main` runs, so no code of its own can keep the window from flashing up; a `WinExe` has no console at all, as the comment in `tscpw.csproj` says. So it takes two executables to have both, for the same reason Windows ships both `python.exe` and `pythonw.exe`. It also does away with the `conhost.exe --headless` prefix the 2.x script needed for Background Mode.

Both `Main`s are one line, `Host.Run(argv, background)`, with `background` false in `tscp` and true in `tscpw`; everything else is shared. With `background` true:

- The mode is `Background`, whatever `-m` says: `Host.Run` builds the `Options` with `Quiet` set and `ScriptMode.Background`. So nothing is printed, and a paste never asks (`Options.AutoConfirm`).
- Help and the version are refused: `Host.NotSupported` reports `-Help (-h) is not available in background mode. Use tscp.exe.`, or the same for `-Version (-v)`, and the exit code is 2.
- Without any action it shows the install form instead of the menu, see [Install form](#install-form).
- Installing and uninstalling work as in `tscp`, but print nothing, since there is no console, and report a guard, e.g. missing administrator rights, in a message box.
- Every message is a message box (`Host.Report`), also with `-q`.

## Command line

`Args.Parse` reads the parameters the 2.x script took, by hand:

- A parameter is `-` or `/` and its short or long name, in any case (`-c`, `/Copy`, `-COPY`); `-?` is help as well. A bare word or a lone `-` is an `Unexpected argument`, any other name an `Unknown parameter`.
- `-c`, `-p`, `-pc`, `-pm` and `-m` take the next argument as their value, verbatim, even when it looks like a parameter (`-c -p` copies a path named `-p`), as PowerShell's parameter binder did. A parameter at the end of the line is missing its value, an error.
- The first error wins, and parsing stops there (`Fail` keeps the first message). The error isn't thrown: `Args.Error` holds it, and `Host.Execute` reports it like any guard, so a `-q` or `-m` parsed before it still decides how it is shown.
- `Validate` refuses two of `-i`, `-b` and `-u` together, and two of the five actions (`-c`, `-p`, `-pc`, `-pm`, `-z`). Other combinations aren't errors: the first in the order below wins.
- `-m` (`-ScriptMode`) takes `Terminal`, `Standalone` or `Background`, in any case. The help leaves it out: it is for the commands the installer writes, see [Context menu](#context-menu).

**The order.** `Host.Execute` does the first of these that applies: report a parse error; in `tscp` only, show the help or print the version; install, install in Background Mode or uninstall; run *Copy*, *Paste*, *Paste "Date Created"*, *Paste "Date Modified"* or *Undo*; with none of them, show the menu in `tscp`; in `tscpw`, refuse the help and the version (`NotSupported`), or otherwise show the install form.

**Exit codes**, the constants in `Host`:

- `ExitSuccess`, 0: done, also when a paste was canceled at the question and when the menu was left or the install form closed.
- `ExitGuard`, 1: a `GuardException`, i.e. a refused operation or a parse error, or any other exception, e.g. from writing the timestamps or the registry. Each is reported by its message alone, with no stack trace.
- `ExitNotSupported`, 2: a request `tscpw` doesn't handle.

After an action, `tscp` calls `Ui.Pause` (`Host.Act`), which waits for a key in Standalone Mode only; install and uninstall don't pause, as in the script.

## Modes and output

`ScriptMode` mirrors the script's `-ScriptMode`:

| Mode | Used by | Output | Asks before a paste | Waits for a key at the end | Errors |
|---|---|---|---|---|---|
| `Terminal` | `tscp.exe` by default | the terminal, unless `-q` | unless `-y` | no | red text, unless `-q` |
| `Standalone` | the commands installed with `-i` (`-m Standalone`) | the window Explorer opened for it | yes | yes | red text |
| `Background` | `tscpw.exe`, installed with `-b` | none | no | no | a message box |

- `Options` (`Quiet`, `SkipConfirm`, `Mode`) is what an operation gets; `AutoConfirm`, which skips the question, is `SkipConfirm` or Background.
- `Ui.Confirm` writes `Apply changes? (y/N): ` and applies only on `y` or `Y`, with nothing trimmed: anything else, and the end of the input, cancels. A UTF-8 BOM at the start of the answer is stripped first, since Windows PowerShell 5.1 puts one in front of what it pipes into a native program, which would turn a piped `y` into a cancel.
- `Ui.Pause` waits for a key, with `Press any key to exit...`, only in Standalone and only when the input isn't redirected, where `Console.ReadKey` would throw.
- `Ui.Write` and `Ui.WriteLine` restore the console's color after each colored write, as `Write-Host` does.
- `Ui.HighlightDiff` prints the old value, then the new one, split at `-`, space and `:`, with each part that differs in green, and `(new)` in green when any part differs. It joins the parts again from a fixed list of separators, which assumes `Constants.DateTimeFormat`.
- `Host.Report` shows an error: in `tscp` as red text and then the pause, and with `-q` not at all; in `tscpw` always as a message box, also with `-q`, since a silent failure there would go unnoticed.
- `MessageBox.Show` calls `MessageBoxW` from `user32.dll` through `LibraryImport` (which needs `AllowUnsafeBlocks`), with the caption Timestamp Copy, an exclamation icon and `MB_SETFOREGROUND` (`MbSetForeground`), since the message box of a process Explorer has just started can otherwise open behind the active window. WPF's message box, which the script used, is neither trimmable nor AOT-compatible.
- `Menu.Show`, the menu of `tscp` without parameters, clears the console unless the output is redirected, reads an option (trimmed, in any case), installs, installs in Background Mode, uninstalls or shows the help, and pauses after each with `Press any key to continue...`, whatever the mode, until `q` or the end of the input.

## Install form

`tscpw.exe` without parameters, as a double-click in File Explorer runs it, shows `InstallForm.Show`: the choices of the console menu in a Windows task dialog, `TaskDialogIndirect` from `comctl32.dll`.

- **Why a task dialog.** Native AOT supports neither Windows Forms nor WPF. A task dialog is Windows' own small form for a handful of choices: Windows does its layout, DPI scaling and keyboard handling and draws the UAC shield, where a window of its own would need all of them written by hand.
- **The dialog.** Its title and main instruction are Timestamp Copy and its content the version (`Constants.Version`). Its main icon is the icon of `tscpw.exe`, the icon group 32512 the SDK makes of `ApplicationIcon`. `InstallForm.Buttons` are its command links, *Install*, *Install (Background Mode)*, *Uninstall* and *Help*: the console menu's labels, its keys as access keys (Alt+I, B, U and H), and a second line saying what each does, which Windows shows smaller under the label. *Install* is the default. The menu's *Quit* is the dialog's standard *Close* button, under the links; *Close*, the X and Esc close the form, and `Show` returns 0.
- **The footer** says where the context menu points, `ContextMenu.Installed` as seen from the folder of the running `tscpw.exe` (`StateText`, `StateIcon`): `Not installed`, `Installed` or `Installed (Background Mode)`, and when the menu runs from another folder, that folder, `Installing again moves it to this folder.` and a warning icon. A menu an earlier version installed, such as 2.x, is `Installed by an earlier version. Installing again updates it.`, with a warning icon too. Installing rewrites every value of the entries, so installing again does move or update them.
- **Install, Install (Background Mode) and Uninstall** start `tscpw.exe` again (`Constants.ExePathBackground`) with `-i`, `-b` or `-u` and the verb `runas`, so Windows asks for administrator rights; the links show the UAC shield for that. When the form runs as administrator already (`ContextMenu.IsAdministrator`), they have no shield, and it starts `tscpw.exe` without `runas`. While it runs, the three are disabled and the footer says e.g. `Installing…`. The form checks about every 200 ms (`TDN_TIMER`) whether it has exited, then shows the new state, or for an exit code other than 0 `Install failed` or `Uninstall failed`: the elevated `tscpw.exe` has shown the reason in its message box. A declined UAC prompt (`ERROR_CANCELLED`, 1223) shows `Canceled`, any other error its message. Closing the form doesn't stop a `tscpw.exe` it started.
- **Help** opens the documentation, `Constants.Website`, i.e. the README on GitHub Pages, in the browser. Every choice but *Close* keeps the form open.
- **The callback**, `OnNotification`, is an `[UnmanagedCallersOnly]` method passed as a function pointer, as Native AOT needs, so the form's state is in static fields: one form per process. It catches every exception and shows its message in the footer, since one escaping it would end the process. Every string the dialog gets is allocated with `Marshal.StringToHGlobalUni` and kept until the process ends, since the dialog keeps the pointers. `TaskDialogConfig` and `TaskDialogButton` follow `TASKDIALOGCONFIG` and `TASKDIALOG_BUTTON` of `commctrl.h`, packed to one byte as it declares them; `InstallFormTests` checks their sizes.
- **The manifest.** `TaskDialogIndirect` exists only in version 6 of the common controls, which a program gets by asking for it in its manifest. `src/tscpw/app.manifest` (`ApplicationManifest` in `tscpw.csproj`) replaces the SDK's default manifest of `tscpw.exe`. It depends on `Microsoft.Windows.Common-Controls` 6.0.0.0, which also gives the message boxes the current look; declares `asInvoker`, as the default did; declares per-monitor v2 DPI awareness (`PerMonitorV2`, and `true/pm` for builds of Windows 10 before 1703), so the form is sharp when scaled; and names Windows 10 and 11 as supported. Native AOT copies it into the executable with the other Win32 resources, as it does the icon. Without it, `TaskDialogIndirect` isn't found, and `Host` reports that in a message box. `tscp.exe` keeps the default manifest.

## Operations

`Actions` has the five operations. Each gets the `Options`, and all but *Undo* the path.

- **Copy** checks that the path exists (`Fs.GuardPathExists`), formats its `CreationTime` and `LastWriteTime`, writes them to the clipboard (`Clip.WriteTimestamps`) and prints them, unless quiet.
- **Paste**, **Paste "Date Created"** and **Paste "Date Modified"** (`Prepare`) check the path first and then read the clipboard (`Clip.ReadTimestamps`), so a missing path is reported before an empty clipboard. Then `Apply` gets the old and the new value of both timestamps. A paste of one timestamp passes the other's current value as its new one: both are always written, which makes Explorer see a change and refresh.
- **Undo** reads the undo file (`Clip.ReadUndo`), takes the path from it and checks that it still exists (the script left that to `Get-Item`, which fails less clearly), then calls `Apply` with the item's current timestamps as the old values and the saved ones as the new.
- **`Apply`** prints the path and the `HighlightDiff` of both timestamps, unless quiet, and asks, unless `AutoConfirm`; a cancel prints `Canceled` and changes nothing. Then it sets `CreationTime` and `LastWriteTime` on a fresh `FileSystemInfo`. A failure there, e.g. access denied, prints `Error` and becomes a `GuardException` with its message. Only once both are written does it save the path and the old values to the undo file (`Clip.WriteUndo`), so *Undo* never points at something that wasn't changed. *Undo* goes through `Apply` too, so it saves what it replaced, and a second *Undo* restores that.
- `Fs.GetInfo` is one code path for files and folders, as `Get-Item` was in the script: a `DirectoryInfo` when a folder exists at the path, otherwise a `FileInfo`. A shortcut, a `.lnk` file, takes the file branch, so its own timestamps are read and written, not its target's. `Fs.Exists` accepts both files and folders.
- The timestamps are local times, formatted and parsed with `Constants.DateTimeFormat`, `yyyy-MM-dd HH:mm:ss`, in the invariant culture (`Fs.Format`, `Fs.Parse`, `Fs.TryParse`), so the fractions of a second are dropped.

## Clipboard

`Clip` keeps the copied timestamps and the data of *Undo* in two files, not on the Windows clipboard:

| File | Path in `Constants` | Fields, separated by LF |
|---|---|---|
| `clip` | `ClipPath` | Date Created, Date Modified |
| `clip-undo` | `UndoPath` | the path of the item last pasted to, its Date Created and Date Modified before the paste |

- Both are in `Constants.AppDataPath`, `TimestampCopy` in the local application data folder. `Environment.GetFolderPath` reads that known folder from Windows and ignores the `%LOCALAPPDATA%` variable, so setting the variable doesn't move the files. Installing creates the folder; uninstalling deletes it with both files.
- `Clip.Write` writes the Base64 of the UTF-8 bytes of the fields, then a newline, `Environment.NewLine`, which is CRLF on Windows, as PowerShell's `Set-Content` did, and no BOM. The fields themselves are separated by LF. Base64, as in the script, keeps the files from being edited by hand and their content in one consistent format. `Clip.Read` trims the file's text, decodes it and splits it at LF.
- `ReadTimestamps` and `ReadUndo` check the file (`ReadGuarded`): a missing file is empty, and text that isn't Base64, the wrong number of fields or a timestamp that `Fs.TryParse` rejects is corrupted; field 0 of the undo file is the path and isn't parsed. Their messages are the script's, e.g. `Timestamps clipboard empty. Copy new timestamps.` and `Timestamps undo clipboard corrupted. Paste new timestamps.`. The two empty messages end in spaces, which keep the message box of Background Mode as wide as the script's.
- `DateTimeFormat`, `AppDataPath`, `ClipPath`, `UndoPath` and the format of the files are what the 2.x script used (`$datetimeFormat`, `$appdataPath`, `$clipPath`, `$undoPath`, `Set-Clipboard-Content`), so the timestamps copied with 2.x are still read after an upgrade, see [The 2.x compatibility contract](#the-2x-compatibility-contract).
- The internal `WriteTimestampsTo`, `WriteUndoTo`, `ReadTimestampsFrom` and `ReadUndoFrom` take the file's path, so the tests can use a temporary folder. They are deliberately not overloads of the public methods: `WriteUndo` and `WriteUndoTo` would differ only in the number of their arguments, and a test that left one out would silently write to the real clipboard, as the comment in `Clip` says.

## Context menu

`ContextMenu.Install` and `ContextMenu.Uninstall` write and delete the context menu entries under `HKEY_CLASSES_ROOT`. Both need administrator rights and check them first (`GuardAdministrator`, with `IsAdministrator`, which the install form uses too), with `Administrator privileges required. Run as Administrator.` when they're missing.

The same entries go under three keys, `RootKeys`:

| Key | For |
|---|---|
| `*\shell\TimestampCopy` | files of every type |
| `Directory\shell\TimestampCopy` | folders |
| `lnkfile\shell\TimestampCopy` | shortcuts, which need their own key |

Each of them has three values: `MUIVerb`, `Timestamp Copy`, the name in the menu; `SubCommands`, empty, which makes it a submenu of the keys under its own `shell` key; and `Icon`, the path of `tscp.exe`, whose embedded icon the menu shows. The submenu's items, `ContextMenu.Items`, are keys under it:

| Key | Label | Parameter | Takes the path |
|---|---|---|---|
| `shell\010-Copy` | Copy | `-c` | yes |
| `shell\020-Paste` | Paste | `-p` | yes |
| `shell\030-PasteDateCreated` | Paste "Date Created" | `-pc` | yes |
| `shell\040-PasteDateModified` | Paste "Date Modified" | `-pm` | yes |
| `shell\050-Undo` | Undo | `-z` | no |

The number in each key orders the submenu, since Explorer sorts the items by their key names. The label is the key's default value, and the default value of its `command` subkey is the command Explorer runs (`ContextMenu.Command`):

- Standalone, installed with `-i`: `"<folder>\tscp.exe" -m Standalone -c "%1"`
- Background, installed with `-b`: `"<folder>\tscpw.exe" -c "%1"`, with no `-m`, since `tscpw` is always Background.
- *Undo* has no `"%1"`: its path comes from the undo file.

More on them:

- `<folder>` is the folder of the running executable, `tscp.exe` or `tscpw.exe` (`AppContext.BaseDirectory`, in `Constants.ExePath` and `Constants.ExePathBackground`). The installer registers wherever the zip was unzipped, hence the README's advice to unzip it somewhere permanent, and Background Mode needs `tscpw.exe` next to `tscp.exe`.
- The executable's path is quoted, so a folder with spaces, e.g. in `C:\Program Files`, works, and so is `%1`: unquoted, every path with a space in it would break.
- Installing again overwrites the values, which is how `-b` after `-i`, or `-i` after `-b`, switches the mode. Installing also creates the clipboard folder.
- Uninstalling deletes the three keys with everything under them, and the clipboard folder (`Constants.AppDataPath`).
- `ContextMenu.Installed` reads where the entries point, for the install form: the command of *Copy* under `*\shell\TimestampCopy`, which every user can read. `InstallationOf` takes the quoted executable at its start apart: its folder, and the mode, Background for `tscpw.exe` and Standalone otherwise. No command is no installation, and any other command is `Installation.Earlier`, a menu an earlier version installed: 2.x's commands run `powershell` with the script. `Installation.IsIn` compares that folder with another, ignoring case and a trailing separator; an earlier version's menu is in none.
- The keys, the labels and the value names are the ones the 2.x script wrote, and so is the data of `MUIVerb` and `SubCommands`, so installing 3.x overwrites the entries of a 2.x installation in place, and uninstalling either removes the other's. `Icon` now points at `tscp.exe` instead of the script's `tscp.ico`, and the commands are new: 2.x ran `powershell` with the script, in Background Mode behind `conhost.exe --headless`. `ContextMenuTests` pins the commands, the items and the keys, since a misplaced quote in a command is a menu item that silently does nothing.

## Tests

The tests are an xUnit project, `tests/TimestampCopy.Tests/TimestampCopy.Tests.csproj`, with `Microsoft.NET.Test.Sdk`, `xunit` and `xunit.runner.visualstudio`. Like the library, it targets `net10.0-windows`, so it runs on Windows:

```bash
dotnet test tests/TimestampCopy.Tests/TimestampCopy.Tests.csproj
```

`publish.sh publish` runs them before it publishes, unless `-s true`, so the Build and Publish workflows fail on a failing test. The tests reach the library's internal members (`InternalsVisibleTo`) and never touch the real registry or the real clipboard files: the clipboard and file system tests use a temporary folder, and the context menu tests check the commands and the tables without writing them. `UiTests` replaces the console's input and output, and xUnit runs the tests of one class one after another, so they are all in that one class.

| Class | Covers |
|---|---|
| `ArgsTests` | Every spelling of the parameters: short and long, in any case, with `/`, and `-?`; each switch setting its flag; `-m` in any case, and the default mode; combined parameters; each error and its message: an unknown parameter, a bare word, a lone `-`, a missing value, two actions, *Undo* counting as an action, two install parameters, an invalid mode; the first error winning; `-q` before an error still applying; a value that looks like a parameter; paths with spaces and non-ASCII characters |
| `ClipTests` | The file format: Base64 and a trailing newline, no BOM, the folder created, a round trip, a file without the trailing newline or with CRLF, LF between the fields, the order of the undo file's fields, a path with non-ASCII characters; the checks of both files: missing, not Base64, an empty file, the wrong number of fields, a timestamp that doesn't parse, and the undo file's path not parsed as one |
| `ContextMenuTests` | The commands in Standalone, Terminal and Background Mode; only *Undo* without `"%1"`; `"%1"` in double quotes; the executable's path quoted; the five items with their keys, labels and parameters; the three root keys; no double spaces in any command; the installation read back from the commands of each mode, a folder with spaces, no command, and 2.x's commands and any others as an earlier version's |
| `FsTests` | The timestamp format, its padding, dropping the fractions of a second, a round trip, which values parse and which don't; a folder read as a `DirectoryInfo`, a file, a shortcut and a missing path as a `FileInfo`; `Exists`; the message of the path guard; timestamps written and read back |
| `InstallationTests` | `IsIn`: the same folder with and without a trailing separator and in another case; another folder, a subfolder and the parent; an earlier version's menu in no folder |
| `InstallFormTests` | The four choices with their ids, labels, notes and flags, each a console menu item with its key as access key, the notes on one line; the footer's text and icon when not installed, installed by an earlier version, and installed in this folder and in another, in either mode; the sizes of the structs handed to `TaskDialogIndirect` |
| `OptionsTests` | `AutoConfirm`: only with `-y`, always in Background Mode, not with `-q` alone |
| `UiTests` | The question: only `y` or `Y` applies, anything else and the end of the input cancel, a BOM is stripped, its wording; `HighlightDiff`'s two lines, its separators, an unchanged value, the label; color not changing the text; a blank line; no pause in Terminal and Background Mode |

The tests leave out `Host` (the dispatch, the exit codes, reporting), `Actions`, `Menu`, `Help`, reading and writing the registry, the message box and the install form's dialog. The Build workflow's smoke test covers part of that on the runner, see [Building](#building): each action on real files, a guard's exit code, `tscpw.exe -c`, and installing and uninstalling in its registry, with `tscp.exe` and with `tscpw.exe`. The rest is tested by hand.

### Manual tests

What neither covers, worth checking on a real computer before a release:

- Install from an elevated terminal with `tscp.exe -i`, then each item of the menu on a file, a folder and a shortcut: the window, the highlighted parts, `y` applies, anything else cancels, a key closes the window.
- The same in Background Mode, installed with `tscp.exe -b`: no window flashes up, and pastes apply without asking.
- *Undo* twice on the same file flips between the old and the new timestamps; *Undo* from the menu of another file restores the one pasted to.
- The errors, in the console and in Background Mode's message box: a paste before any *Copy*, *Undo* before any paste, *Undo* after the file pasted to was deleted; and `tscp.exe -i` without administrator rights.
- `tscpw.exe -v` and `tscpw.exe -h`: a message box, and exit code 2.
- `tscpw.exe -i` without administrator rights: a message box, and exit code 1; from an elevated terminal, `tscpw.exe -i`, `-b` and `-u` install and uninstall as `tscp.exe` does, with nothing shown.
- The menu, `tscp.exe` without parameters: each option, an unknown one, and `q`.
- The install form, double-clicking `tscpw.exe` next to `tscp.exe`, signed in as an administrator with UAC on: the version, the four links with their second lines, the shields on the first three, *Close* under them and the state in the footer. *Install* asks for administrator rights, then shows `Installed`, and the menu runs `tscp.exe` in a console; *Install (Background Mode)* shows `Installed (Background Mode)`, and the menu runs without a window; declining the prompt shows `Canceled`; *Uninstall* shows `Not installed` and removes `%LOCALAPPDATA%\TimestampCopy`; *Help* opens the website, and the form stays; Alt+I, B, U and H pick their links; *Close*, the X and Esc close it.
- The form in a second folder with copies of both executables, with the menu installed from the first: the footer names the first folder with a warning; *Install* shows `Installed`, and the menu now runs from the second folder.
- The form run as administrator: no shields and no prompt. At 150% scaling it is sharp.
- A zip downloaded from a release: SmartScreen's warning, and the menu after unzipping it to a folder with a space in its path.
- An upgrade from 2.1.0: the install form says `Installed by an earlier version` with a warning; timestamps copied with it can be pasted after `tscp.exe -i`, and the menu runs `tscp.exe`.

## Making changes

### Adding a command line parameter

1. A property in `Args` and its `case` in `ParseCore`, with the short and the long name in lowercase; a parameter with a value gets it through `Value`.
2. If it can't be combined with others, its group in `Validate`.
3. What it does in `Host.Execute`. If `tscpw` must not run it, it goes in the block that only `tscp` runs, and in the condition under which `tscpw` refuses the help and the version instead of showing the install form, with its name in `NotSupported`.
4. Its line in `Help.Show`, and the same line in the README's Command line, which repeats the help.
5. Tests in `ArgsTests`.

### Adding a context menu item

1. Its parameter, as above, and its operation in `Actions`.
2. An entry in `ContextMenu.Items`: the key, whose number places it in the submenu (`shell\060-<Name>` to come after *Undo*), the label, the parameter and whether it takes the path.
3. The five-items test in `ContextMenuTests`, the smoke test in `.github/workflows/build.yml`, the README's Features and Command line, and the tables in [Context menu](#context-menu).

### The 2.x compatibility contract

What an installation of 2.x left on disk and in the registry, and so what must not change:

- `Constants.DateTimeFormat`, `AppDataPath`, `ClipPath` and `UndoPath`, as the comment in `Constants` says, and the format of the clipboard files in `Clip`: Base64 of UTF-8, LF between the fields. A change loses what was copied with an earlier version, with no other error than the file reported as empty or corrupted. `FsTests` pins `DateTimeFormat` and `ClipTests` the format of the files; no test pins the paths.
- The keys in `ContextMenu.RootKeys` and `ContextMenu.Items`: with a new key, an upgraded installation would keep the old item in the menu next to the new one, and uninstalling wouldn't remove it.

## Releasing

Releases are made with the "Publish" workflow, `.github/workflows/publish.yml`, from the *Actions* tab (*Publish* → *Run workflow*). The work is done by `publish.sh`, which runs locally as well, in Git Bash on Windows, see `./publish.sh -h`.

1. **Publish** (`publish.sh publish`): runs the tests and publishes both executables with the version, see [Building](#building).
2. **Package** (`publish.sh package`): checks that `tscp.exe -v` prints the version, which also checks that the native executable starts; zips the contents of `publish/win-x64`, not the folder itself, so unzipping it gives the layout the installer expects, as `release/TimestampCopy_v<version>_win-x64.zip`; and writes its SHA-256 to `release/checksums.txt`. The workflow installs `zip` with Chocolatey.
3. **Release**, in a second job on Ubuntu, the only one with write access: tags the built commit `v<version>` and pushes the tag (`publish.sh release`; the tag may already be on that commit when a failed release is run again, while on another commit it is an error), then creates the GitHub release `v<version>` with the zip, `checksums.txt` and generated notes, as a pre-release if the version has a `-`. Run locally, `publish.sh release` asks before it tags and pushes, unless `-u true`, and creates no GitHub release.

**The version** (`publish.sh version`) is computed from the tags of one major version stream, by default the major of the latest release or preview tag (`v3.0.0` or `v3.0.1-preview.1`), but at least `FIRST_MAJOR`, 3: the 1.x and 2.x tags are the releases before the native rewrite. *Base Ver* picks another stream, e.g. `3` for a fix of 3.x after 4.0.0. Run from `master`, the version is the next release; from another branch, or with *Preview*, the next preview, e.g. `3.1.0-preview.1`, then `3.1.0-preview.2`. *Bump Type* (major, minor or patch, by default minor) picks the part that is increased. While a preview is open, ahead of the latest release, a bump it doesn't pass continues it, and one that passes it starts a new version from the latest release: after `3.0.0` and `3.0.1-preview.2`, minor gives `3.1.0` (or `3.1.0-preview.1` from another branch), patch gives `3.0.1` (or `3.0.1-preview.3`). With no tag in the stream it is `<stream>.0.0`, or `<stream>.0.0-preview.1` for a preview, so the first native release is 3.0.0. *Version* sets the version directly; it must be a semantic version. An existing tag is an error, except for the release step.

- The *Step* inputs turn off publishing, packaging or releasing, e.g. to build a zip for testing without a release; packaging needs publishing, and releasing needs both.
- *Source branch* builds another branch, with the `publish.sh` of the branch the workflow runs from.
- Runs don't overlap (`concurrency`), so two runs can't pick the same version.
- The run summary shows the version, the commit and the SHA-256 of the zip, and the run keeps `release/` as an artifact.

## References

On adding entries to the File Explorer context menu in the registry, as `ContextMenu` does:

- [How add context menu item to Windows Explorer for folders](https://stackoverflow.com/questions/20449316/how-add-context-menu-item-to-windows-explorer-for-folders), a question on Stack Overflow.
- [How to Add Custom Shortcuts to the Windows 11 or 10 Context Menu](https://www.tomshardware.com/software/windows/how-to-add-custom-shortcuts-to-the-windows-11-or-10-context-menu), Tom's Hardware.
- [Creating Cascading Menu Items in Windows Explorer 7, 8, 8.1 & 10](https://blog.sverrirs.com/2014/05/creating-cascading-menu-items-in.html), Sverrir Sigmundarson's blog: a submenu from a key with `MUIVerb` and an empty `SubCommands` value, its items as keys under its `shell` key, ordered by their names, each with a `command` key that takes `%1`.
- [Creating Shortcut Menu Handlers](https://learn.microsoft.com/en-us/windows/win32/shell/context-menu-handlers), Microsoft Learn: Microsoft's reference on verbs under the `shell` key and on cascading menus, with `SubCommands`, `ExtendedSubCommandsKey` or `IExplorerCommand`.
- [Windows Explorer context menu](https://mrlixm.github.io/blog/windows-explorer-context-menu/), a blog post.

## Known limitations

- The timestamps are stored as local times without their offset from UTC. A paste after a change of the time zone writes the same clock time, which is another moment, and a time in the hour that repeats when daylight saving time ends is ambiguous, so its paste can be an hour off.
- With several items selected, Explorer runs the command once for each, in processes of their own that read and write the same clipboard files, with nothing to coordinate them; the README advises one item at a time.
- The messages are in English only.
