using System.Runtime.InteropServices;

namespace TodoApp;

public static partial class ScreenState
{
    private const int FullScreen = 2;
    private const int Presentation = 4;

    public static bool IsBusy() =>
        SHQueryUserNotificationState(out var state) == 0 && state is >= FullScreen and <= Presentation;

    [LibraryImport("shell32.dll")]
    private static partial int SHQueryUserNotificationState(out int state);
}
