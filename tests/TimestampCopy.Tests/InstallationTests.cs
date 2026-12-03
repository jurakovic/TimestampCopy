namespace TimestampCopy.Tests;

/// <summary>
/// Whether the context menu runs from the folder of this tscpw, which decides what the install
/// form's footer says. The folders are built with <see cref="Path"/>, as on Windows they come
/// from the registry and from <see cref="AppContext.BaseDirectory"/>, with or without a trailing
/// separator.
/// </summary>
public class InstallationTests
{
	private static readonly string Folder = Path.Combine(Path.GetTempPath(), "Timestamp Copy");

	[Fact]
	public void The_same_folder_is_the_same_with_or_without_a_trailing_separator()
	{
		Installation installation = new(ScriptMode.Standalone, Folder);

		Assert.True(installation.IsIn(Folder));
		Assert.True(installation.IsIn(Folder + Path.DirectorySeparatorChar));
		Assert.True(new Installation(ScriptMode.Standalone, Folder + Path.DirectorySeparatorChar)
			.IsIn(Folder));
	}

	[Fact]
	public void The_case_of_the_folder_does_not_matter()
	{
		// As on Windows, where AppContext.BaseDirectory can differ in case from the registry
		Assert.True(new Installation(ScriptMode.Background, Folder).IsIn(Folder.ToUpperInvariant()));
	}

	[Fact]
	public void Another_folder_or_its_parent_is_not_the_same()
	{
		Installation installation = new(ScriptMode.Standalone, Folder);

		Assert.False(installation.IsIn(Path.Combine(Path.GetTempPath(), "Other")));
		Assert.False(installation.IsIn(Path.Combine(Folder, "Sub")));
		Assert.False(installation.IsIn(Path.GetTempPath()));
	}

	[Fact]
	public void An_earlier_version_runs_from_no_folder()
	{
		Assert.True(Installation.Earlier.IsEarlier);
		Assert.False(Installation.Earlier.IsIn(Folder));
		Assert.False(new Installation(ScriptMode.Standalone, Folder).IsEarlier);
	}
}
