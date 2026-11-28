using System.ComponentModel;
using System.Runtime.InteropServices;

namespace Transfontor.Input;

/// <summary>
/// マウス/キーボードの低レベルフックを、専用スレッド (独自のメッセージループ) で動かす。
/// UI スレッドが重い処理で塞がっていても、フックの応答が遅れて Windows に
/// 無視・解除される (LowLevelHooksTimeout) ことがない。
/// イベントはフックスレッド上で発火するので、受け側で UI スレッドへ渡すこと。
/// </summary>
public sealed class InputHook : IDisposable
{
    private const int WH_KEYBOARD_LL = 13;
    private const int WH_MOUSE_LL = 14;
    private const int WM_KEYDOWN = 0x0100;
    private const int WM_KEYUP = 0x0101;
    private const int WM_SYSKEYDOWN = 0x0104;
    private const int WM_SYSKEYUP = 0x0105;
    private const int WM_LBUTTONDOWN = 0x0201;
    private const int WM_RBUTTONDOWN = 0x0204;
    private const int WM_RBUTTONUP = 0x0205;
    private const int WM_MBUTTONDOWN = 0x0207;
    private const int WM_MBUTTONUP = 0x0208;
    private const uint WM_QUIT = 0x0012;
    private const int LLKHF_INJECTED = 0x10;
    private const uint KEYEVENTF_KEYUP = 2;
    private const byte VK_DUMMY = 0xE8; // 未割り当てキー

    private const int VK_SHIFT = 0x10, VK_CONTROL = 0x11, VK_MENU = 0x12;
    private const int VK_LSHIFT = 0xA0, VK_RSHIFT = 0xA1;
    private const int VK_LCONTROL = 0xA2, VK_RCONTROL = 0xA3;
    private const int VK_LMENU = 0xA4, VK_RMENU = 0xA5;

    private delegate IntPtr LowLevelProc(int nCode, IntPtr wParam, IntPtr lParam);

    [StructLayout(LayoutKind.Sequential)]
    private struct MSG
    {
        public IntPtr hwnd;
        public uint message;
        public UIntPtr wParam;
        public IntPtr lParam;
        public uint time;
        public int ptX;
        public int ptY;
    }

    [DllImport("user32.dll", SetLastError = true)]
    private static extern IntPtr SetWindowsHookEx(int idHook, LowLevelProc lpfn, nint hMod, uint dwThreadId);

    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool UnhookWindowsHookEx(IntPtr hhk);

    [DllImport("user32.dll")]
    private static extern IntPtr CallNextHookEx(IntPtr hhk, int nCode, IntPtr wParam, IntPtr lParam);

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
    private static extern nint GetModuleHandle(string? name);

    [DllImport("kernel32.dll")]
    private static extern uint GetCurrentThreadId();

    [DllImport("user32.dll")]
    private static extern short GetAsyncKeyState(int key);

    [DllImport("user32.dll")]
    private static extern int GetMessage(out MSG msg, IntPtr hWnd, uint min, uint max);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool PeekMessage(out MSG msg, IntPtr hWnd, uint min, uint max, uint remove);

    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool PostThreadMessage(uint threadId, uint msg, UIntPtr wParam, IntPtr lParam);

    [DllImport("user32.dll")]
    private static extern void keybd_event(byte bVk, byte bScan, uint dwFlags, nuint dwExtraInfo);

    private readonly LowLevelProc _mouseProc;
    private readonly LowLevelProc _keyboardProc;
    private readonly ManualResetEventSlim _ready = new(false);
    private readonly bool[] _down = new bool[256]; // フックスレッドからのみ触る
    private long _lastKeyTick;
    private Thread? _thread;
    private uint _threadId;
    private IntPtr _mouseHandle;
    private IntPtr _keyboardHandle;
    private Win32Exception? _startError;
    private bool _swallowUp;
    private int _swallowUpMessage;
    private volatile TriggerDefinition _trigger = TriggerDefinition.Default;

    public bool Enabled { get; set; } = true;

    public TriggerDefinition Trigger
    {
        get => _trigger;
        set => _trigger = value;
    }

    /// <summary>トリガー操作を検知した (フックスレッド上で発火)。</summary>
    public event Action<Point>? TriggerFired;

    /// <summary>トリガー以外のボタン押下 (フックスレッド上で発火)。</summary>
    public event Action<Point>? ButtonDown;

    public InputHook()
    {
        _mouseProc = MouseProc;
        _keyboardProc = KeyboardProc;
    }

    public void Start()
    {
        if (_thread is not null)
        {
            return;
        }

        _thread = new Thread(Run) { IsBackground = true, Name = "Transfontor.InputHook" };
        _thread.Start();
        _ready.Wait();
        if (_startError is not null)
        {
            throw _startError;
        }
    }

    public void Dispose()
    {
        if (_thread is not null)
        {
            PostThreadMessage(_threadId, WM_QUIT, UIntPtr.Zero, IntPtr.Zero);
            _thread.Join(1000);
            _thread = null;
        }
        GC.SuppressFinalize(this);
    }

    private void Run()
    {
        _threadId = GetCurrentThreadId();
        PeekMessage(out _, IntPtr.Zero, 0, 0, 0); // メッセージキューを先に作る

        var module = GetModuleHandle(null);
        // キーボードフックが失敗しても、GetAsyncKeyState で代替できるので致命的ではない。
        _keyboardHandle = SetWindowsHookEx(WH_KEYBOARD_LL, _keyboardProc, module, 0);
        _mouseHandle = SetWindowsHookEx(WH_MOUSE_LL, _mouseProc, module, 0);
        if (_mouseHandle == IntPtr.Zero)
        {
            _startError = new Win32Exception(Marshal.GetLastWin32Error());
        }
        _ready.Set();

        if (_mouseHandle != IntPtr.Zero)
        {
            while (GetMessage(out _, IntPtr.Zero, 0, 0) > 0)
            {
            }
        }

        if (_mouseHandle != IntPtr.Zero)
        {
            UnhookWindowsHookEx(_mouseHandle);
        }
        if (_keyboardHandle != IntPtr.Zero)
        {
            UnhookWindowsHookEx(_keyboardHandle);
        }
    }

    private IntPtr KeyboardProc(int nCode, IntPtr wParam, IntPtr lParam)
    {
        if (nCode >= 0)
        {
            var vk = Marshal.ReadInt32(lParam, 0);
            var flags = Marshal.ReadInt32(lParam, 8);
            // 自分で送った疑似キー入力は状態追跡に混ぜない。
            if ((flags & LLKHF_INJECTED) == 0 && vk is >= 0 and < 256)
            {
                var message = (int)wParam;
                if (message is WM_KEYDOWN or WM_SYSKEYDOWN)
                {
                    _down[vk] = true;
                    _lastKeyTick = Environment.TickCount64;
                }
                else if (message is WM_KEYUP or WM_SYSKEYUP)
                {
                    _down[vk] = false;
                    _lastKeyTick = Environment.TickCount64;
                }
            }
        }
        return CallNextHookEx(_keyboardHandle, nCode, wParam, lParam);
    }

    private IntPtr MouseProc(int nCode, IntPtr wParam, IntPtr lParam)
    {
        if (nCode >= 0)
        {
            var message = (int)wParam;
            switch (message)
            {
                case WM_LBUTTONDOWN:
                case WM_RBUTTONDOWN:
                case WM_MBUTTONDOWN:
                {
                    var point = new Point(Marshal.ReadInt32(lParam, 0), Marshal.ReadInt32(lParam, 4));
                    var button = message switch
                    {
                        WM_RBUTTONDOWN => MouseButtons.Right,
                        WM_MBUTTONDOWN => MouseButtons.Middle,
                        _ => MouseButtons.Left
                    };
                    var trigger = _trigger;

                    if (Enabled && button == trigger.Button && CurrentModifiers() == trigger.Modifiers)
                    {
                        // DOWN を握りつぶしたら、対になる UP も握りつぶす。
                        _swallowUp = true;
                        _swallowUpMessage = button == MouseButtons.Right ? WM_RBUTTONUP : WM_MBUTTONUP;

                        // クリックを握りつぶすと、OS には「Alt だけ押して離した」ように見え、
                        // 対象アプリのメニューバーが起動してフォーカスを奪う。ダミーキーで防ぐ。
                        if ((trigger.Modifiers & Modifier.Alt) != 0)
                        {
                            keybd_event(VK_DUMMY, 0, 0, 0);
                            keybd_event(VK_DUMMY, 0, KEYEVENTF_KEYUP, 0);
                        }

                        RaiseSafe(TriggerFired, point);
                        return (IntPtr)1;
                    }

                    _swallowUp = false;
                    RaiseSafe(ButtonDown, point);
                    break;
                }
                case WM_RBUTTONUP or WM_MBUTTONUP when _swallowUp && message == _swallowUpMessage:
                    _swallowUp = false;
                    return (IntPtr)1;
            }
        }

        return CallNextHookEx(_mouseHandle, nCode, wParam, lParam);
    }

    private static void RaiseSafe(Action<Point>? handler, Point point)
    {
        try
        {
            handler?.Invoke(point);
        }
        catch
        {
            // フックスレッドで例外を出さない。
        }
    }

    private Modifier CurrentModifiers()
    {
        var result = Modifier.None;
        if (IsDown(VK_LCONTROL, VK_RCONTROL, VK_CONTROL)) result |= Modifier.Ctrl;
        if (IsDown(VK_LMENU, VK_RMENU, VK_MENU)) result |= Modifier.Alt;
        if (IsDown(VK_LSHIFT, VK_RSHIFT, VK_SHIFT)) result |= Modifier.Shift;
        return result;
    }

    /// <summary>
    /// キーボードフックの追跡状態と GetAsyncKeyState の両方を見る。
    /// 追跡側が「押下中」のまま OS 側が「離した」なら (Alt+Tab 等でキーアップを見逃した場合)、
    /// 追跡状態を破棄して押しっぱなし扱いになるのを防ぐ。
    /// </summary>
    private bool IsDown(int left, int right, int generic)
    {
        var tracked = _down[left] || _down[right];
        var asyncDown = (GetAsyncKeyState(generic) & 0x8000) != 0;
        if (tracked && !asyncDown && Environment.TickCount64 - _lastKeyTick > 150)
        {
            _down[left] = false;
            _down[right] = false;
            tracked = false;
        }
        return asyncDown || tracked;
    }
}
