using System.Security.Principal;
using Microsoft.Win32;

namespace TimestampCopy.Core;

/// <summary>
/// Installs and removes the Explorer context menu entries under HKEY_CLASSES_ROOT, which is
/// what <c>reg.exe add</c> / <c>reg.exe delete</c> did in TimestampCopy.ps1.
/// </summary>
public static class ContextMenu
{
	internal static readonly string[] RootKeys =
	[
		@"*\shell\TimestampCopy",
		@"Directory\shell\TimestampCopy",
		@"lnkfile\shell\TimestampCopy",
	];

	internal static readonly (string Key, string Label, string Flag, bool Path)[] Items =
	[
		(@"shell\010-Copy", "Copy", "-c", true),
		(@"shell\020-Paste", "Paste", "-p", true),
		(@"shell\030-PasteDateCreated", "Paste \"Date Created\"", "-pc", true),
		(@"shell\040-PasteDateModified", "Paste \"Date Modified\"", "-pm", true),
		(@"shell\050-Undo", "Undo", "-z", false),
	];

	public static void Install(ScriptMode mode)
	{
		GuardAdministrator();

		string suffix = mode == ScriptMode.Background ? " (Background Mode)" : "";
		Ui.WriteLine($"Installing{suffix}...");

		Directory.CreateDirectory(Constants.AppDataPath);

		foreach (string rootKey in RootKeys)
			AddContextMenu(rootKey, mode);

		Ui.WriteLine("Done", ConsoleColor.Green);
	}

	public static void Uninstall()
	{
		GuardAdministrator();

		Ui.WriteLine("Uninstalling...");

		foreach (string rootKey in RootKeys)
			Registry.ClassesRoot.DeleteSubKeyTree(rootKey, throwOnMissingSubKey: false);

		if (Directory.Exists(Constants.AppDataPath))
			Directory.Delete(Constants.AppDataPath, recursive: true);

		Ui.WriteLine("Done", ConsoleColor.Green);
	}

	private static void AddContextMenu(string rootKey, ScriptMode mode)
	{
		using (RegistryKey root = Registry.ClassesRoot.CreateSubKey(rootKey))
		{
			root.SetValue("MUIVerb", "Timestamp Copy");
			root.SetValue("SubCommands", "");
			// The icon is embedded in the executable, so nothing has to sit next to it
			root.SetValue("Icon", Constants.ExePath);
		}

		foreach ((string key, string label, string flag, bool path) in Items)
		{
			using (RegistryKey item = Registry.ClassesRoot.CreateSubKey($@"{rootKey}\{key}"))
				item.SetValue(null, label);

			using RegistryKey command = Registry.ClassesRoot.CreateSubKey($@"{rootKey}\{key}\command");
			command.SetValue(null, Command(mode, flag, path));
		}
	}

	/// <summary>
	/// The exact string written to the <c>command</c> key. Internal rather than private so the
	/// tests can pin it without writing to the real registry - these strings have to keep matching
	/// what the 2.x PowerShell installer produced, and a wrong quote here is a menu item that
	/// silently does nothing when clicked.
	/// </summary>
	internal static string Command(ScriptMode mode, string flag, bool path)
	{
		// Background mode runs tscpw.exe, which has no console and therefore needs neither a
		// headless conhost prefix nor -ScriptMode. Undo is the one item that takes no path.
		string argument = path ? " \"%1\"" : "";

		return mode == ScriptMode.Background
			? $"\"{Constants.ExePathBackground}\" {flag}{argument}"
			: $"\"{Constants.ExePath}\" -m {mode} {flag}{argument}";
	}

	/// <summary>
	/// Where the installed context menu points, read from the command of its Copy item for files,
	/// which every user can read; null when it isn't installed, and
	/// <see cref="Installation.Earlier"/> when an earlier version installed it.
	/// </summary>
	public static Installation? Installed()
	{
		using RegistryKey? command =
			Registry.ClassesRoot.OpenSubKey($@"{RootKeys[0]}\{Items[0].Key}\command");

		return InstallationOf(command?.GetValue(null) as string);
	}

	/// <summary>
	/// Reads a command <see cref="Command"/> wrote: the quoted path of the executable comes first,
	/// tscpw.exe in Background Mode and tscp.exe otherwise. Null for no command, and
	/// <see cref="Installation.Earlier"/> for any other, such as 2.x's, which run powershell.
	/// </summary>
	internal static Installation? InstallationOf(string? command)
	{
		if (command is null)
			return null;

		if (!command.StartsWith('"'))
			return Installation.Earlier;

		int end = command.IndexOf('"', 1);
		if (end < 0)
			return Installation.Earlier;

		string exe = command[1..end];
		string? folder = Path.GetDirectoryName(exe);
		if (string.IsNullOrEmpty(folder))
			return Installation.Earlier;

		ScriptMode mode = string.Equals(Path.GetFileName(exe), "tscpw.exe",
			StringComparison.OrdinalIgnoreCase)
			? ScriptMode.Background
			: ScriptMode.Standalone;

		return new Installation(mode, folder);
	}

	internal static bool IsAdministrator()
	{
		using WindowsIdentity identity = WindowsIdentity.GetCurrent();

		return new WindowsPrincipal(identity).IsInRole(WindowsBuiltInRole.Administrator);
	}

	private static void GuardAdministrator()
	{
		if (!IsAdministrator())
			throw new GuardException("Administrator privileges required. Run as Administrator.");
	}
}
