using System.Diagnostics;
using System.Runtime.InteropServices;
using Transfontor.Clipboard;

namespace Transfontor.Input;

public sealed class SelectionManager
{
    [DllImport("user32.dll")]
    private static extern void keybd_event(byte bVk, byte bScan, uint dwFlags, nuint dwExtraInfo);

    [DllImport("user32.dll")]
    private static extern short GetAsyncKeyState(int key);

    private const uint KEYUP = 2;
    private const byte VK_CONTROL = 0x11;
    private const byte VK_DUMMY = 0xE8; // 未割り当てキー
    private const byte VK_C = 0x43;
    private const byte VK_V = 0x56;

    private static readonly byte[] CtrlKeys = [0xA2, 0xA3];
    private static readonly byte[] AltKeys = [0xA4, 0xA5];
    private static readonly byte[] ShiftKeys = [0xA0, 0xA1];

    private static bool AnyDown(byte[] keys) =>
        keys.Any(key => (GetAsyncKeyState(key) & 0x8000) != 0);

    /// <summary>
    /// 修飾キーが押されたまま Ctrl+C を送ると Ctrl+Alt+C などになりコピーされない。
    /// 押下中のものだけ論理的に離す。Alt はダミーキーを挟んでメニューバー起動を防ぐ。
    /// </summary>
    private static void ReleaseHeldModifiers()
    {
        if (AnyDown(AltKeys))
        {
            keybd_event(VK_DUMMY, 0, 0, 0);
            keybd_event(VK_DUMMY, 0, KEYUP, 0);
        }

        foreach (var key in CtrlKeys.Concat(AltKeys).Concat(ShiftKeys))
        {
            if ((GetAsyncKeyState(key) & 0x8000) != 0)
            {
                keybd_event(key, 0, KEYUP, 0);
            }
        }
    }

    private static void SendCtrl(byte key)
    {
        keybd_event(VK_CONTROL, 0, 0, 0);
        keybd_event(key, 0, 0, 0);
        keybd_event(key, 0, KEYUP, 0);
        keybd_event(VK_CONTROL, 0, KEYUP, 0);
    }

    /// <summary>UI スレッドを塞がずに、選択範囲をコピーして文字列を取得する。</summary>
    public async Task<string?> CaptureCopyAsync(ClipboardManager clipboard, int timeoutMs = 700)
    {
        ReleaseHeldModifiers();

        // 空にしてからコピーするので、「同じ文字列が既に入っていた」場合も判定できる。
        clipboard.Clear();
        SendCtrl(VK_C);

        var stopwatch = Stopwatch.StartNew();
        while (stopwatch.ElapsedMilliseconds < timeoutMs)
        {
            await Task.Delay(8);
            var text = clipboard.GetText();
            if (!string.IsNullOrEmpty(text))
            {
                return text;
            }
        }

        return null;
    }

    public void Paste() => SendCtrl(VK_V);
}
