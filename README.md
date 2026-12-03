<div align="center" markdown="1">

<img src="img/icon.png" width="64" alt="Timestamp Copy icon">

# Timestamp Copy

**Copy and paste the Date Created and Date Modified of files and folders from the File Explorer context menu**

[![Release](https://img.shields.io/github/v/release/jurakovic/TimestampCopy?include_prereleases)](https://github.com/jurakovic/TimestampCopy/releases/latest)
[![Build](https://img.shields.io/github/actions/workflow/status/jurakovic/TimestampCopy/build.yml?branch=master)](https://github.com/jurakovic/TimestampCopy/actions/workflows/build.yml)
[![Windows 10 or 11 x64](https://img.shields.io/badge/Windows-10%20%7C%2011%20x64-0078D4)](#requirements)
[![License: MIT](https://img.shields.io/github/license/jurakovic/TimestampCopy)](LICENCE)

[<img src="https://img.shields.io/badge/Download-ZIP-0078D4?style=for-the-badge" height="40" alt="Download ZIP">](https://github.com/jurakovic/TimestampCopy/releases/latest)

</div>

Timestamp Copy integrates into the context menu of Windows File Explorer and lets you **copy** the Date Created and Date Modified of a file or folder and **paste** them onto another. That preserves or replicates them across files and folders, e.g. when organizing backups, restoring files or syncing metadata. It is two native executables, with no .NET runtime or anything else to install.

## Highlights

- **Copy and paste from the context menu.** Both timestamps, or only the Date Created or the Date Modified, on files, folders and shortcuts.
- **Check before you apply.** A paste shows the old and the new values, with the parts that change highlighted, and asks before it applies them.
- **Undo** puts back what the last paste replaced, and Undo again puts the pasted values back.
- **Background Mode** runs without a window: no output, no question, only a message box when something goes wrong.
- **Native and fast.** It starts in about 60 ms, with no .NET runtime and no PowerShell execution policy to change.
- **A command line** for scripts, with a quiet mode, a switch that skips the question, and exit codes.

## Screenshots

The context menu

![Context menu](img/contextmenu.png)

Copy

![Copy](img/copy.png)

Paste

![Paste](img/paste.png)

## Features

### Copy and paste

Right-click a file, a folder or a shortcut and open *Timestamp Copy*:

- **Copy** copies its Date Created and Date Modified. The window shows its path and the two timestamps.
- **Paste** applies both copied timestamps to it.
- **Paste "Date Created"** applies only the copied Date Created; its Date Modified stays as it is.
- **Paste "Date Modified"** applies only the copied Date Modified; its Date Created stays as it is.
- **Undo** restores the timestamps the last paste replaced, see [Undo](#undo).

A paste shows the path, then for each timestamp its current value (old) and the value it gets (new), with the parts that change in green, and asks `Apply changes? (y/N)`. Only `y` applies them; anything else cancels, and nothing changes.

- The copied timestamps stay until the next *Copy*, so they can be pasted onto several files or folders, one after another.
- A shortcut is a file of its own: *Copy* and *Paste* on a shortcut use the timestamps of the shortcut, not of the file or folder it points to.

### Undo

- *Undo* is in the menu of every file and folder, but it always restores the one that was last pasted to (or undone), whichever one you right-click.
- It shows the old and new values and asks, as a paste does, and puts back the timestamps that file or folder had before the paste.
- *Undo* again puts the pasted values back, so choosing *Undo* repeatedly flips the same file or folder between its old and new timestamps.
- Only an applied paste can be undone: a canceled paste leaves *Undo* as it was.
- If the file or folder was moved or deleted since, *Undo* says that its path does not exist.

### Standalone and Background Mode

The mode is chosen when the context menu entries are installed, see [Installation](#installation), and installing again in the other mode switches to it.

- **Standalone**, the default: each click opens a terminal window that shows the output, asks before it applies a paste, and stays open until you press a key.
- **Background**: no window at all. Pastes are applied without asking, and an error, e.g. a path that doesn't exist or nothing copied yet, is shown in a message box.

### Copied timestamps

- The copied timestamps are kept in the folder `%LOCALAPPDATA%\TimestampCopy`, not on the Windows clipboard: copying text or files in the meantime doesn't replace them, and they are still there after a restart. So is what *Undo* restores.
- Uninstalling the context menu entries removes them.
- When they are missing or damaged, a paste stops with a message to copy new timestamps, and *Undo* with one to paste again.
- Timestamps copied with the 2.x releases are still there after upgrading to 3.x.

## Requirements

- Windows 10/11 (x64)
- Administrator privileges (required for installation only)

There is nothing else to install. The executables are native – no .NET runtime, and no PowerShell execution policy to change.

## Installation

1. Download `TimestampCopy_v<version>_win-x64.zip` from the [latest release](https://github.com/jurakovic/TimestampCopy/releases/latest).
2. Unzip it somewhere permanent. The installer registers the path you unzipped it to, so pick a location you will not move afterwards. Keep `tscp.exe` and `tscpw.exe` together – Background Mode runs `tscpw.exe` from the same folder.
3. Double-click `tscpw.exe` and choose *Install*, or *Install (Background Mode)* for no terminal window at all. Windows asks for administrator rights first.

	Or open an elevated terminal ('Run as Administrator') in that folder and install the context menu entries

	```text
	tscp.exe -i
	```

	or install them in Background Mode

	```text
	tscp.exe -b
	```

The window of `tscpw.exe` says whether the context menu entries are installed, and in which mode or by an earlier version. To remove them and the stored clipboard data, choose *Uninstall* there, or run:

```text
tscp.exe -u
```

> Because the release is downloaded from the internet and not code-signed, Windows SmartScreen may warn the first time you run it. Choose *More info* → *Run anyway*.

To move the installation elsewhere, move the folder, then double-click `tscpw.exe` in the new location and choose *Install* (until then, its window says that the context menu still runs from the old one), or run `tscp.exe -i` there. Installing again moves the entries; uninstalling first isn't needed, and would also delete the copied timestamps.

- Releases marked as pre-release are previews of the next version.
- `checksums.txt` in each release has the SHA-256 checksum of the zip.
- Every run of the [Build](https://github.com/jurakovic/TimestampCopy/actions/workflows/build.yml) workflow has both executables of that commit under *Artifacts*, as `TimestampCopy_v<version>_win-x64`. Its version is the next release with the run number, e.g. `3.0.0-build.42`.

## Command line

Timestamp Copy is made to be run from the context menu, but it can also be run directly from the command line.

Parameters:
```text
-Help (-h)                       Print help.
-Version (-v)                    Print the current version.
-Install (-i)                    Install the context menu entries in Standalone Mode.
-InstallBackgroundMode (-b)      Install the context menu entries in Background Mode (runs without a terminal window).
-Uninstall (-u)                  Uninstall the context menu entries and remove related data.
-Copy (-c) <path>                Copy timestamps of the specified file or folder to the clipboard.
-Paste (-p) <path>               Paste the copied timestamps to the specified file or folder.
-PasteDateCreated (-pc) <path>   Paste only the copied Date Created timestamp to the specified file or folder.
-PasteDateModified (-pm) <path>  Paste only the copied Date Modified timestamp to the specified file or folder.
-Undo (-z)                       Restore the previous timestamps of the last modified file or folder.
-Quiet (-q)                      Suppress output messages. After run check the exit code.
-SkipConfirm (-y)                Skip confirmation prompts when applying changes.
*none*                           Show the install/uninstall menu.
```

Parameters are case-insensitive and also accept their long form (`-Copy` as well as `-c`). They can start with `/` as well (`/c`), and `-?` also prints the help.

Some examples:
```text
# Copy timestamps
tscp.exe -c "C:\Foo.txt"

# Paste timestamps
tscp.exe -p "D:\Bar.txt"

# Paste timestamps without output messages (confirm prompt still shown)
tscp.exe -p "D:\Bar.txt" -q

# Paste timestamps without output messages and confirm prompt
tscp.exe -p "D:\Bar.txt" -q -y

# Paste Date Created
tscp.exe -pc "D:\Bar.txt"

# Paste Date Modified
tscp.exe -pm "D:\Bar.txt"

# Undo
tscp.exe -z
```

Run from a terminal, it prints to that terminal and doesn't wait for a key at the end:

- `-q` suppresses all output messages, but a paste still asks for confirmation.
- `-y` shows the output messages, but applies a paste without asking, as if you had answered `y`.
- `-q -y` together show nothing and ask nothing; check the exit code.

Exit codes are `0` on success, also when a paste is canceled at the question, `1` when an operation was refused (path missing, clipboard empty or corrupted, not running as Administrator), failed (e.g. the timestamps could not be written) or the parameters were invalid, and `2` for a request the executable does not handle.

`tscpw.exe`, the executable of Background Mode, takes the same parameters, but runs only the five actions (`-c`, `-p`, `-pc`, `-pm` and `-z`) and installs and uninstalls (`-i`, `-b` and `-u`): it prints nothing, applies without asking and shows errors in a message box. Asked for help or the version, it shows a message box that this is not available in Background Mode and exits with `2`.

`tscp.exe` can also be run without any argument, which will show the install/uninstall menu:

```text
Timestamp Copy (3.0.0)

[i] Install
[b] Install (Background Mode)
[u] Uninstall
[h] Help

[q] Quit

Choose option:
```

`tscpw.exe` without any argument, e.g. double-clicked in File Explorer, shows the same choices in a small window, see [Installation](#installation), with Alt and the same letters as shortcuts. Its *Help* opens the documentation in the browser, and *Close* or Esc take the place of *Quit*.

## Limitations

- This tool is designed to work with **only one selected file or folder at a time**. While it does appear in the context menu when multiple items are selected, it will be executed **independently for each item**. This can lead to unexpected behavior. For accurate and predictable results, always use it with a single selection.
- Timestamps are copied to the second, so a pasted timestamp can be up to a second earlier than the one it was copied from.

## Old versions

| Release | Source | Description |
| --- | --- | --- |
| [1.0.0](https://github.com/jurakovic/TimestampCopy/releases/tag/v1.0.0) | [1.0.0](https://github.com/jurakovic/TimestampCopy/tree/v1.0.0) | Initial [`tscp.sh`](https://github.com/jurakovic/TimestampCopy/blob/v1.0.0/tscp.sh) written in Bash. It was created solely for educational and experimental use. |
| [2.0.0-preview.1](https://github.com/jurakovic/TimestampCopy/releases/tag/v2.0.0-preview.1) | [2.0.0-preview.1](https://github.com/jurakovic/TimestampCopy/tree/v2.0.0-preview.1) | Direct port of the original Bash script into PowerShell, with only the minimal necessary changes made to ensure proper execution in a PowerShell environment. |
| [2.0.0](https://github.com/jurakovic/TimestampCopy/releases/tag/v2.0.0) | [2.0.0](https://github.com/jurakovic/TimestampCopy/tree/v2.0.0) | Complete rewrite of the original Bash script in native PowerShell syntax. |
| [2.1.0](https://github.com/jurakovic/TimestampCopy/releases/tag/v2.1.0) | [2.1.0](https://github.com/jurakovic/TimestampCopy/tree/v2.1.0) | Final PowerShell release. [`TimestampCopy.ps1`](https://github.com/jurakovic/TimestampCopy/blob/v2.1.0/TimestampCopy.ps1) added CLI parameters for all actions and the three script modes. Superseded by 3.0.0, which does the same work as a native executable and starts in about 60 ms instead of about 1300 ms. |

## Documentation

[INTERNALS.md](INTERNALS.md): building Timestamp Copy from source, how it works, the context menu entries in the registry, the clipboard files, the tests and releasing.

## License

Timestamp Copy is released under the MIT License, see [LICENCE](LICENCE).

This tool is provided **as-is**, without any warranties or guarantees of fitness for a particular purpose. While it should work reliably in most cases, use it at your own risk.
