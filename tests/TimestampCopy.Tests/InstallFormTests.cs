using System.Runtime.CompilerServices;

namespace TimestampCopy.Tests;

/// <summary>
/// The parts of the install form that don't need a window: its choices, which follow the console
/// menu, the footer's text and icon, and the layout of the structs handed to Windows. The dialog
/// itself is tested by hand.
/// </summary>
public class InstallFormTests
{
	private static readonly string Here = Path.Combine(Path.GetTempPath(), "Timestamp Copy");
	private static readonly string Elsewhere = Path.Combine(Path.GetTempPath(), "Old");

	[Fact]
	public void The_four_choices_keep_their_ids_labels_notes_and_flags()
	{
		Assert.Equal(
		[
			(101, "&Install", "Context menu actions show their output in a console window", "-i"),
			(102, "Install (&Background Mode)", "Context menu actions run without a console window", "-b"),
			(103, "&Uninstall", "Removes the context menu and the copied timestamps", "-u"),
			(104, "&Help", "Opens the documentation in the browser", (string?)null),
		], InstallForm.Buttons);
	}

	[Theory]
	[InlineData(101, "Install", 'i')]
	[InlineData(102, "Install (Background Mode)", 'b')]
	[InlineData(103, "Uninstall", 'u')]
	[InlineData(104, "Help", 'h')]
	public void Each_choice_is_an_item_of_the_console_menu_with_its_key(int id, string item, char key)
	{
		// The menu's "[i] Install" is the form's "&Install", Alt+I
		(int _, string text, string _, string? _) = Assert.Single(InstallForm.Buttons, b => b.Id == id);

		Assert.Equal(item, text.Replace("&", ""));
		Assert.Equal(key, char.ToLowerInvariant(text[text.IndexOf('&') + 1]));
	}

	[Fact]
	public void Each_note_is_one_line()
	{
		// The first line break separates the link's label from its note
		foreach ((int _, string text, string note, string? _) in InstallForm.Buttons)
		{
			Assert.False(string.IsNullOrWhiteSpace(note));
			Assert.DoesNotContain('\n', note);
			Assert.DoesNotContain('\n', text);
		}
	}

	[Fact]
	public void Not_installed()
	{
		Assert.Equal("Not installed", InstallForm.StateText(null, Here));
		Assert.Equal(InstallForm.TdInformationIcon, InstallForm.StateIcon(null, Here));
	}

	[Fact]
	public void Installed_by_an_earlier_version_with_a_warning()
	{
		Assert.Equal("Installed by an earlier version. Installing again updates it.",
			InstallForm.StateText(Installation.Earlier, Here));
		Assert.Equal(InstallForm.TdWarningIcon, InstallForm.StateIcon(Installation.Earlier, Here));
	}

	[Theory]
	[InlineData(ScriptMode.Standalone, "Installed")]
	[InlineData(ScriptMode.Background, "Installed (Background Mode)")]
	public void Installed_in_this_folder(ScriptMode mode, string expected)
	{
		Installation installation = new(mode, Here);

		Assert.Equal(expected, InstallForm.StateText(installation, Here + Path.DirectorySeparatorChar));
		Assert.Equal(InstallForm.TdInformationIcon, InstallForm.StateIcon(installation, Here));
	}

	[Theory]
	[InlineData(ScriptMode.Standalone, "Installed")]
	[InlineData(ScriptMode.Background, "Installed (Background Mode)")]
	public void Installed_in_another_folder_names_it_with_a_warning(ScriptMode mode, string state)
	{
		Installation installation = new(mode, Elsewhere);

		Assert.Equal($"{state} from {Elsewhere}. Installing again moves it to this folder.",
			InstallForm.StateText(installation, Here));
		Assert.Equal(InstallForm.TdWarningIcon, InstallForm.StateIcon(installation, Here));
	}

	[Fact]
	public void The_structs_have_the_sizes_of_commctrl_h_on_x64()
	{
		// Packed to one byte, as commctrl.h declares them. Without Pack = 1 the pointers would be
		// aligned to 8 bytes, every field after the first would move, and the dialog would fail
		// or show garbage.
		Assert.Equal(12, Unsafe.SizeOf<InstallForm.TaskDialogButton>());
		Assert.Equal(160, Unsafe.SizeOf<InstallForm.TaskDialogConfig>());
	}
}
