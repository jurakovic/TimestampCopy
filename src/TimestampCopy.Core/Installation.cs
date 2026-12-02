namespace TimestampCopy.Core;

/// <summary>
/// Where the installed context menu points: its mode, and the folder of the executable its
/// commands run (see <see cref="ContextMenu.Installed"/>).
/// </summary>
public readonly record struct Installation(ScriptMode Mode, string Folder)
{
	/// <summary>
	/// Whether the menu runs from <paramref name="folder"/>. Windows paths ignore case, and a
	/// trailing separator doesn't make it another folder.
	/// </summary>
	public bool IsIn(string folder) =>
		string.Equals(Normalize(Folder), Normalize(folder), StringComparison.OrdinalIgnoreCase);

	private static string Normalize(string folder) =>
		Path.TrimEndingDirectorySeparator(Path.GetFullPath(folder));
}
