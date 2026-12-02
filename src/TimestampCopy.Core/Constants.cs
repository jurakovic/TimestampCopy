using System.Reflection;

namespace TimestampCopy.Core;

public static class Constants
{
	// Homepage is the repository, which the help names. Website is the documentation, the
	// README as a GitHub Pages site, which the install form's Help opens.
	public const string Homepage = "https://github.com/jurakovic/TimestampCopy";

	public const string Website = "https://jurakovic.github.io/TimestampCopy/";

	// The <Version> of the build: the default in src/Directory.Build.props, or the one
	// publish.sh passes with -p:Version, which the release pipeline computes from the git tags.
	public static string Version { get; } =
		typeof(Constants).Assembly
			.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion
		?? "0.0.0";

	// Compatibility contract with the 2.x PowerShell releases ($datetimeFormat, $appdataPath,
	// $clipPath, $undoPath in TimestampCopy.ps1). Upgrading from 2.x keeps whatever was already
	// copied only while these match, so they must not drift.
	public const string DateTimeFormat = "yyyy-MM-dd HH:mm:ss";

	public static string AppDataPath { get; } = Path.Combine(
		Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
		"TimestampCopy");

	public static string ClipPath { get; } = Path.Combine(AppDataPath, "clip");

	public static string UndoPath { get; } = Path.Combine(AppDataPath, "clip-undo");

	// The two executables ship side by side, and the installer registers both (Background Mode
	// runs tscpw.exe), so it works from wherever the zip was unzipped.
	public static string ExePath { get; } = Path.Combine(AppContext.BaseDirectory, "tscp.exe");

	public static string ExePathBackground { get; } =
		Path.Combine(AppContext.BaseDirectory, "tscpw.exe");
}
