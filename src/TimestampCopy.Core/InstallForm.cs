using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.InteropServices;

namespace TimestampCopy.Core;

/// <summary>
/// What tscpw shows when it has nothing to do, as when it is double-clicked: the choices of
/// <see cref="Menu"/> in a small window. It is a Windows task dialog (<c>TaskDialogIndirect</c>),
/// called through comctl32 directly, as <see cref="MessageBox"/> calls user32: Native AOT
/// supports neither Windows Forms nor WPF, and a task dialog comes with its layout, DPI scaling,
/// keyboard handling and the UAC shield, which a window of its own would need written by hand.
/// It needs version 6 of comctl32, which tscpw's app.manifest asks for.
/// <para>
/// Install, Install (Background Mode) and Uninstall run tscpw again with -i, -b or -u, through
/// the runas verb unless this process is elevated already, so Windows asks for administrator
/// rights. The form waits for it and shows its result in the footer. There is one form per
/// process, so its state is in static fields.
/// </para>
/// </summary>
public static unsafe partial class InstallForm
{
	/// <summary>
	/// The choices: the console menu's labels, its keys as access keys, and a second line saying
	/// what each does. Help is the one without a flag; the menu's Quit is the Close button.
	/// </summary>
	internal static readonly (int Id, string Text, string Note, string? Flag)[] Buttons =
	[
		(101, "&Install", "Context menu actions show their output in a console window", "-i"),
		(102, "Install (&Background Mode)", "Context menu actions run without a console window", "-b"),
		(103, "&Uninstall", "Removes the context menu and the copied timestamps", "-u"),
		(104, "&Help", "Opens the documentation in the browser", null),
	];

	// The standard icons, TD_WARNING_ICON, TD_ERROR_ICON and TD_INFORMATION_ICON: the
	// MAKEINTRESOURCE values of -1, -2 and -3
	internal const nint TdWarningIcon = 0xFFFF;
	internal const nint TdErrorIcon = 0xFFFE;
	internal const nint TdInformationIcon = 0xFFFD;

	// The icon group the SDK makes of ApplicationIcon has the id of IDI_APPLICATION
	private const nint AppIcon = 32512;

	private const uint TdfAllowDialogCancellation = 0x0008;
	private const uint TdfUseCommandLinks = 0x0010;
	private const uint TdfCallbackTimer = 0x0800;
	private const uint TdfSizeToContent = 0x01000000;
	private const uint TdcbfCloseButton = 0x0020;

	private const uint TdnCreated = 0;
	private const uint TdnButtonClicked = 2;
	private const uint TdnTimer = 4;

	private const uint WmUser = 0x0400;
	private const uint TdmSetElementText = WmUser + 108;
	private const uint TdmEnableButton = WmUser + 111;
	private const uint TdmSetButtonElevationRequiredState = WmUser + 115;
	private const uint TdmUpdateIcon = WmUser + 116;
	private const nuint TdeFooter = 2;
	private const nuint TdieIconFooter = 1;

	private const int SOk = 0;
	private const int SFalse = 1;
	private const int ErrorCancelled = 1223;

	private static readonly Dictionary<string, nint> Strings = [];
	private static bool _administrator;
	private static Process? _running;
	private static string? _runningFlag;

	/// <returns>The exit code, 0, once the form is closed.</returns>
	public static int Show()
	{
		_administrator = ContextMenu.IsAdministrator();

		string folder = AppContext.BaseDirectory;
		Installation? installed = ContextMenu.Installed();

		TaskDialogButton* buttons = stackalloc TaskDialogButton[Buttons.Length];
		for (int i = 0; i < Buttons.Length; i++)
		{
			(int id, string text, string note, _) = Buttons[i];

			// With command links, what follows the first line break is the link's second line
			buttons[i] = new TaskDialogButton { Id = id, Text = Text($"{text}\n{note}") };
		}

		TaskDialogConfig config = new()
		{
			Size = (uint)sizeof(TaskDialogConfig),
			// This executable, whose resources MainIcon names
			Instance = GetModuleHandleW(null),
			Flags = TdfUseCommandLinks | TdfAllowDialogCancellation | TdfCallbackTimer
				| TdfSizeToContent,
			CommonButtons = TdcbfCloseButton,
			WindowTitle = Text("Timestamp Copy"),
			MainIcon = AppIcon,
			MainInstruction = Text("Timestamp Copy"),
			Content = Text($"Version {Constants.Version}"),
			ButtonCount = (uint)Buttons.Length,
			ButtonArray = buttons,
			DefaultButton = Buttons[0].Id,
			FooterIcon = StateIcon(installed, folder),
			Footer = Text(StateText(installed, folder)),
			Callback = &OnNotification,
		};

		Marshal.ThrowExceptionForHR(TaskDialogIndirect(&config, null, null, null));

		return 0;
	}

	/// <summary>
	/// The footer: where the context menu points, as seen from <paramref name="folder"/>, the
	/// folder of this tscpw.
	/// </summary>
	internal static string StateText(Installation? installed, string folder)
	{
		if (installed is not Installation installation)
			return "Not installed";

		// Its commands run 2.x's script; installing rewrites them, as below
		if (installation.IsEarlier)
			return "Installed by an earlier version. Installing again updates it.";

		string state = installation.Mode == ScriptMode.Background
			? "Installed (Background Mode)"
			: "Installed";

		// Installing rewrites every value of the menu, so installing here moves it
		return installation.IsIn(folder)
			? state
			: $"{state} from {installation.Folder}. Installing again moves it to this folder.";
	}

	/// <summary>
	/// A warning when the menu runs from another folder, which may no longer exist, or runs an
	/// earlier version.
	/// </summary>
	internal static nint StateIcon(Installation? installed, string folder) =>
		installed is Installation installation && !installation.IsIn(folder)
			? TdWarningIcon
			: TdInformationIcon;

	[UnmanagedCallersOnly]
	private static int OnNotification(nint hwnd, uint notification, nuint wParam, nint lParam,
		nint data)
	{
		// An exception escaping an UnmanagedCallersOnly method ends the process
		try
		{
			switch (notification)
			{
				case TdnCreated:
					if (!_administrator)
						SetActions(hwnd, TdmSetButtonElevationRequiredState, true);
					break;

				case TdnButtonClicked:
					return Click(hwnd, (int)wParam);

				// About every 200 ms
				case TdnTimer:
					Poll(hwnd);
					break;
			}
		}
		catch (Exception ex)
		{
			SetFooter(hwnd, ex.Message, TdErrorIcon);

			if (notification == TdnButtonClicked)
				return SFalse;
		}

		return SOk;
	}

	/// <returns>S_FALSE, which keeps the form open, for the four choices; S_OK, which closes it,
	/// for the Close button (IDCLOSE), the X and Esc (IDCANCEL).</returns>
	private static int Click(nint hwnd, int id)
	{
		foreach ((int buttonId, _, _, string? flag) in Buttons)
		{
			if (buttonId != id)
				continue;

			if (flag is null)
				Process.Start(new ProcessStartInfo(Constants.Website) { UseShellExecute = true })
					?.Dispose();
			else
				Start(hwnd, flag);

			return SFalse;
		}

		return SOk;
	}

	private static void Start(nint hwnd, string flag)
	{
		try
		{
			_running = Process.Start(new ProcessStartInfo(Constants.ExePathBackground, flag)
			{
				UseShellExecute = true,
				// Makes Windows ask for administrator rights, which -i, -b and -u need
				Verb = _administrator ? "" : "runas",
			}) ?? throw new InvalidOperationException($"{Constants.ExePathBackground} did not start.");
		}
		catch (Win32Exception ex) when (ex.NativeErrorCode == ErrorCancelled)
		{
			// The UAC prompt was declined
			SetFooter(hwnd, "Canceled", TdWarningIcon);
			return;
		}

		_runningFlag = flag;
		SetActions(hwnd, TdmEnableButton, false);
		SetFooter(hwnd, flag switch
		{
			"-i" => "Installing…",
			"-b" => "Installing (Background Mode)…",
			_ => "Uninstalling…",
		}, TdInformationIcon);
	}

	private static void Poll(nint hwnd)
	{
		if (_running is not Process process || !process.HasExited)
			return;

		_running = null;
		SetActions(hwnd, TdmEnableButton, true);

		int exitCode;
		using (process)
			exitCode = process.ExitCode;

		if (exitCode == 0)
		{
			Installation? installed = ContextMenu.Installed();
			SetFooter(hwnd, StateText(installed, AppContext.BaseDirectory),
				StateIcon(installed, AppContext.BaseDirectory));
		}
		else
		{
			// The elevated tscpw has shown the reason in its message box
			SetFooter(hwnd, _runningFlag == "-u" ? "Uninstall failed" : "Install failed",
				TdErrorIcon);
		}
	}

	/// <summary>
	/// Sends <paramref name="message"/> for Install, Install (Background Mode) and Uninstall:
	/// enables them or shows their shields.
	/// </summary>
	private static void SetActions(nint hwnd, uint message, bool on)
	{
		foreach ((int id, _, _, string? flag) in Buttons)
		{
			if (flag is not null)
				SendMessageW(hwnd, message, (nuint)id, on ? 1 : 0);
		}
	}

	// The footer exists from the start, so both only update it
	private static void SetFooter(nint hwnd, string text, nint icon)
	{
		SendMessageW(hwnd, TdmSetElementText, TdeFooter, Text(text));
		SendMessageW(hwnd, TdmUpdateIcon, TdieIconFooter, icon);
	}

	/// <summary>
	/// A string for the dialog, which keeps the pointers it gets: each one stays allocated until
	/// the process ends, so none outlives its text. There are only a handful of them.
	/// </summary>
	private static nint Text(string text)
	{
		if (!Strings.TryGetValue(text, out nint pointer))
			Strings[text] = pointer = Marshal.StringToHGlobalUni(text);

		return pointer;
	}

	[LibraryImport("comctl32.dll")]
	private static partial int TaskDialogIndirect(TaskDialogConfig* config, int* button,
		int* radioButton, int* verificationFlagChecked);

	[LibraryImport("user32.dll")]
	private static partial nint SendMessageW(nint hwnd, uint message, nuint wParam, nint lParam);

	[LibraryImport("kernel32.dll", StringMarshalling = StringMarshalling.Utf16)]
	private static partial nint GetModuleHandleW(string? moduleName);

	// TASKDIALOG_BUTTON and TASKDIALOGCONFIG of commctrl.h, which declares them packed to one
	// byte (pshpack1.h). The fields are in its order, with its names in the comments;
	// InstallFormTests checks the sizes.

	[StructLayout(LayoutKind.Sequential, Pack = 1)]
	internal struct TaskDialogButton
	{
		public int Id; // nButtonID
		public nint Text; // pszButtonText
	}

	[StructLayout(LayoutKind.Sequential, Pack = 1)]
	internal struct TaskDialogConfig
	{
		public uint Size; // cbSize
		public nint Owner; // hwndParent
		public nint Instance; // hInstance
		public uint Flags; // dwFlags
		public uint CommonButtons; // dwCommonButtons
		public nint WindowTitle; // pszWindowTitle
		public nint MainIcon; // pszMainIcon, in a union with hMainIcon
		public nint MainInstruction; // pszMainInstruction
		public nint Content; // pszContent
		public uint ButtonCount; // cButtons
		public TaskDialogButton* ButtonArray; // pButtons
		public int DefaultButton; // nDefaultButton
		public uint RadioButtonCount; // cRadioButtons
		public TaskDialogButton* RadioButtonArray; // pRadioButtons
		public int DefaultRadioButton; // nDefaultRadioButton
		public nint VerificationText; // pszVerificationText
		public nint ExpandedInformation; // pszExpandedInformation
		public nint ExpandedControlText; // pszExpandedControlText
		public nint CollapsedControlText; // pszCollapsedControlText
		public nint FooterIcon; // pszFooterIcon, in a union with hFooterIcon
		public nint Footer; // pszFooter
		public delegate* unmanaged<nint, uint, nuint, nint, nint, int> Callback; // pfCallback
		public nint CallbackData; // lpCallbackData
		public uint Width; // cxWidth
	}
}
