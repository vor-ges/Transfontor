using System.ComponentModel;
using System.Runtime.InteropServices;

namespace Transfontor.Input;

public sealed class MouseHook : IDisposable
{
    private const int WH_MOUSE_LL = 14;
    private const int WM_LBUTTONDOWN = 0x0201;
    private const int WM_RBUTTONDOWN = 0x0204;
    private const int WM_RBUTTONUP = 0x0205;
    private const int WM_MBUTTONDOWN = 0x0207;
    private const int VK_MENU = 0x12;
    private delegate IntPtr LowLevelMouseProc(int nCode, IntPtr wParam, IntPtr lParam);

    [StructLayout(LayoutKind.Sequential)]
    private struct MSLLHOOKSTRUCT
    {
        public int X;
        public int Y;
        public uint MouseData;
        public uint Flags;
        public uint Time;
        public nint ExtraInfo;
    }

    [DllImport("user32.dll", SetLastError = true)]
    private static extern IntPtr SetWindowsHookEx(int idHook, LowLevelMouseProc lpfn, nint hMod, uint dwThreadId);

    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool UnhookWindowsHookEx(IntPtr hhk);

    [DllImport("user32.dll")]
    private static extern IntPtr CallNextHookEx(IntPtr hhk, int nCode, IntPtr wParam, IntPtr lParam);

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
    private static extern nint GetModuleHandle(string? name);

    [DllImport("user32.dll")]
    private static extern short GetAsyncKeyState(int key);

    private readonly LowLevelMouseProc _proc;
    private IntPtr _handle;
    private bool _swallowRightUp;

    /// <summary>false の間は Alt+右クリックも通常どおりアプリへ渡す。</summary>
    public bool Enabled { get; set; } = true;

    public event EventHandler<MouseEventArgs>? AltRightClick;

    /// <summary>Alt+右クリック以外のボタン押下 (メニュー外クリックで閉じる用途)。</summary>
    public event EventHandler<Point>? ButtonDown;

    public MouseHook()
    {
        _proc = HookCallback;
    }

    public void Start()
    {
        if (_handle != IntPtr.Zero)
        {
            return;
        }

        _handle = SetWindowsHookEx(WH_MOUSE_LL, _proc, GetModuleHandle(null), 0);
        if (_handle == IntPtr.Zero)
        {
            throw new Win32Exception(Marshal.GetLastWin32Error());
        }
    }

    public void Dispose()
    {
        if (_handle != IntPtr.Zero)
        {
            UnhookWindowsHookEx(_handle);
            _handle = IntPtr.Zero;
        }
        GC.SuppressFinalize(this);
    }

    private IntPtr HookCallback(int nCode, IntPtr wParam, IntPtr lParam)
    {
        if (nCode >= 0)
        {
            var message = (int)wParam;
            switch (message)
            {
                case WM_RBUTTONDOWN:
                {
                    var info = Marshal.PtrToStructure<MSLLHOOKSTRUCT>(lParam);
                    if (Enabled && (GetAsyncKeyState(VK_MENU) & 0x8000) != 0)
                    {
                        // DOWN を握りつぶしたら、対になる UP も握りつぶす。
                        _swallowRightUp = true;
                        AltRightClick?.Invoke(this, new MouseEventArgs(MouseButtons.Right, 1, info.X, info.Y, 0));
                        return (IntPtr)1;
                    }
                    ButtonDown?.Invoke(this, new Point(info.X, info.Y));
                    break;
                }
                case WM_RBUTTONUP when _swallowRightUp:
                    _swallowRightUp = false;
                    return (IntPtr)1;
                case WM_LBUTTONDOWN:
                case WM_MBUTTONDOWN:
                {
                    var info = Marshal.PtrToStructure<MSLLHOOKSTRUCT>(lParam);
                    ButtonDown?.Invoke(this, new Point(info.X, info.Y));
                    break;
                }
            }
        }

        return CallNextHookEx(_handle, nCode, wParam, lParam);
    }
}
