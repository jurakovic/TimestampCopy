namespace TimestampCopy.Core;

/// <summary>
/// Where the installed context menu points: its mode, and the folder of the executable its
/// commands run (see <see cref="ContextMenu.Installed"/>). For a menu an earlier version
/// installed, <see cref="Earlier"/>, neither is known.
/// </summary>
public readonly record struct Installation(ScriptMode Mode, string Folder)
{
	/// <summary>
	/// A context menu an earlier version installed, whose commands this version doesn't read:
	/// those of 2.x run powershell with the script. Its <see cref="Mode"/> is the default and its
	/// <see cref="Folder"/> empty.
	/// </summary>
	public static Installation Earlier { get; } = new(default, "") { IsEarlier = true };

	/// <summary>Whether this is <see cref="Earlier"/>.</summary>
	public bool IsEarlier { get; private init; }

	/// <summary>
	/// Whether the menu runs from <paramref name="folder"/>. Windows paths ignore case, and a
	/// trailing separator doesn't make it another folder. An earlier version's menu runs from no
	/// folder of this version.
	/// </summary>
	public bool IsIn(string folder) =>
		!IsEarlier
		&& string.Equals(Normalize(Folder), Normalize(folder), StringComparison.OrdinalIgnoreCase);

	private static string Normalize(string folder) =>
		Path.TrimEndingDirectorySeparator(Path.GetFullPath(folder));
}
