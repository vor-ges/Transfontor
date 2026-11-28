using System.Drawing.Imaging;
using System.Runtime.InteropServices;

namespace Transfontor.Clipboard;

public sealed class ClipboardManager
{
    private DataObject? _snapshot;
    private bool _hasSnapshot;

    private static T? Retry<T>(Func<T> action)
    {
        for (var attempt = 0; attempt < 8; attempt++)
        {
            try
            {
                return action();
            }
            catch (ExternalException)
            {
                Thread.Sleep(25);
            }
        }
        return default;
    }

    private static bool RetryAction(Action action) =>
        Retry(() => { action(); return true; });

    /// <summary>
    /// GetDataObject() は現在のクリップボードへの「参照」にすぎないため、
    /// 後で復元できるよう各フォーマットの実データを複製して退避する。
    /// </summary>
    public void Capture()
    {
        _snapshot = null;
        _hasSnapshot = false;

        var source = Retry(() => System.Windows.Forms.Clipboard.GetDataObject());
        if (source is null)
        {
            return;
        }

        var copy = new DataObject();
        var count = 0;
        foreach (var format in source.GetFormats(false))
        {
            try
            {
                var data = source.GetData(format, false);
                if (data is null)
                {
                    continue;
                }
                copy.SetData(format, CloneData(data));
                count++;
            }
            catch
            {
                // 取り出せない形式は諦める。
            }
        }

        _snapshot = count > 0 ? copy : null;
        _hasSnapshot = true;
    }

    private static object CloneData(object data) => data switch
    {
        MemoryStream stream => new MemoryStream(stream.ToArray()),
        Bitmap bitmap => new Bitmap(bitmap),
        _ => data
    };

    public string? GetText() =>
        Retry(() => System.Windows.Forms.Clipboard.ContainsText()
            ? System.Windows.Forms.Clipboard.GetText()
            : null);

    public bool SetText(string text) =>
        RetryAction(() => System.Windows.Forms.Clipboard.SetText(text));

    public void Clear() =>
        RetryAction(() => System.Windows.Forms.Clipboard.Clear());

    public void Restore()
    {
        if (!_hasSnapshot)
        {
            return;
        }

        var snapshot = _snapshot;
        _snapshot = null;
        _hasSnapshot = false;

        if (snapshot is null)
        {
            Clear(); // 元々空だった
            return;
        }

        RetryAction(() => System.Windows.Forms.Clipboard.SetDataObject(snapshot, true));
    }
}
