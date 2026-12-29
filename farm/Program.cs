using System;
using System.Runtime.InteropServices;
using System.Text;

// Specify the target window title
string targetWindowTitle = "Pocket D";
Random r = new Random();
//IntPtr hWnd = WindowsLib.FindWindow("CrypticWindow", targetWindowTitle);
var windows = WindowsLib.FindWindowsWithTitle(targetWindowTitle);

int[] timers = { 5, 5, 5, 30 };
int[] waits = { 0, 0, 0, 0};
const int numKeys = 2;

for (; ; )
{
    for(int k = 0; k < numKeys; k++)
    {
        int key = k + 49;
        if ( waits[k] >= timers[k] ) waits[k] = 0;

        for (int i = 0; i < windows.Count; i++)
        {
            IntPtr hWnd = windows[i];
            Console.WriteLine(((int)hWnd).ToString("X"));

            if (waits[k] == 0)
            {
                WindowsLib.SendKey(hWnd, key);
            }
        }
        System.Threading.Thread.Sleep(1500);
        for(int j = 0; j < k; j++)
        {
            waits[j]++;
        }
    }

    System.Threading.Thread.Sleep(3000);
    for(int i = 0; i < numKeys; i++)
    {
        waits[i]++;
    }
}

class WindowsLib
{
    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool EnumWindows(EnumWindowsProc lpEnumFunc, IntPtr lParam);

    [DllImport("user32.dll", CharSet = CharSet.Auto, SetLastError = true)]
    private static extern int GetWindowText(IntPtr hWnd, StringBuilder lpString, int nMaxCount);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool IsWindowVisible(IntPtr hWnd);

    private delegate bool EnumWindowsProc(IntPtr hWnd, IntPtr lParam);

    [DllImport("user32.dll", CharSet = CharSet.Auto)]
    private static extern IntPtr SendMessage(IntPtr hWnd, uint Msg, IntPtr wParam, IntPtr lParam);


    // Constants for WM_KEYDOWN and WM_KEYUP messages
    private const uint WM_KEYDOWN = 0x0100;
    private const uint WM_KEYUP = 0x0101;

    // Import FindWindow function from user32.dll
    [DllImport("user32.dll", SetLastError = true)]
    public static extern IntPtr FindWindow(string lpClassName, string lpWindowName);

    public static void SendKey(IntPtr hWnd, int key)
    {
        // Send WM_KEYDOWN message
        SendMessage(hWnd, WM_KEYDOWN, (IntPtr)key, IntPtr.Zero);

        // Send WM_KEYUP message
        SendMessage(hWnd, WM_KEYUP, (IntPtr)key, IntPtr.Zero);
    }
    public static List<IntPtr> FindWindowsWithTitle(string title)
    {
        List<IntPtr> windows = new List<IntPtr>();

        EnumWindows((hWnd, lParam) =>
        {
            if (IsWindowVisible(hWnd))
            {
                StringBuilder windowTitle = new StringBuilder(256);
                GetWindowText(hWnd, windowTitle, windowTitle.Capacity);

                if (windowTitle.ToString() == title)
                {
                    windows.Add(hWnd);
                }
            }
            return true; // Continue enumeration
        }, IntPtr.Zero);

        return windows;
    }

}