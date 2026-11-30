namespace Transfontor.Localization;

/// <summary>画面表示用の文字列。英語 (en) が基準で、他言語に無いキーは英語で表示される。</summary>
public static class Strings
{
    public static readonly IReadOnlyDictionary<string, IReadOnlyDictionary<string, string>> Table =
        new Dictionary<string, IReadOnlyDictionary<string, string>>
    {
        ["en"] = new Dictionary<string, string>
        {
            ["tray.enabled"] = "Enabled",
            ["tray.disabled"] = "Disabled",
            ["tray.trigger"] = "Trigger",
            ["tray.settings"] = "Settings",
            ["tray.about"] = "About",
            ["tray.exit"] = "Exit",
            ["tray.hotkey"] = "Hotkey: Ctrl + Alt + F (always on)",
            ["balloon.running"] = "Running in the system tray. Press {0} or Ctrl + Alt + F to open the menu.",
            ["settings.title"] = "Transfontor Settings",
            ["settings.language"] = "Language",
            ["settings.close"] = "Close",
            ["trigger.alt-right"] = "Alt + Right-click",
            ["trigger.ctrl-alt-right"] = "Ctrl + Alt + Right-click",
            ["trigger.ctrl-shift-right"] = "Ctrl + Shift + Right-click",
            ["trigger.alt-middle"] = "Alt + Middle-click",
            ["trigger.ctrl-middle"] = "Ctrl + Middle-click"
        },
        ["ja"] = new Dictionary<string, string>
        {
            ["tray.enabled"] = "有効",
            ["tray.disabled"] = "無効",
            ["tray.trigger"] = "起動方法",
            ["tray.settings"] = "設定",
            ["tray.about"] = "バージョン情報",
            ["tray.exit"] = "終了",
            ["tray.hotkey"] = "ホットキー: Ctrl + Alt + F (常時有効)",
            ["balloon.running"] = "タスクトレイに常駐しました。{0} または Ctrl + Alt + F でメニューを表示します。",
            ["settings.title"] = "Transfontor 設定",
            ["settings.language"] = "言語",
            ["settings.close"] = "閉じる",
            ["trigger.alt-right"] = "Alt + 右クリック",
            ["trigger.ctrl-alt-right"] = "Ctrl + Alt + 右クリック",
            ["trigger.ctrl-shift-right"] = "Ctrl + Shift + 右クリック",
            ["trigger.alt-middle"] = "Alt + 中クリック",
            ["trigger.ctrl-middle"] = "Ctrl + 中クリック"
        },
        ["de"] = new Dictionary<string, string>
        {
            ["tray.enabled"] = "Aktiviert",
            ["tray.disabled"] = "Deaktiviert",
            ["tray.trigger"] = "Auslöser",
            ["tray.settings"] = "Einstellungen",
            ["tray.about"] = "Info",
            ["tray.exit"] = "Beenden",
            ["tray.hotkey"] = "Tastenkombination: Strg + Alt + F (immer aktiv)",
            ["balloon.running"] = "Läuft im Infobereich der Taskleiste. Mit {0} oder Strg + Alt + F öffnen Sie das Menü.",
            ["settings.title"] = "Transfontor-Einstellungen",
            ["settings.language"] = "Sprache",
            ["settings.close"] = "Schließen",
            ["trigger.alt-right"] = "Alt + Rechtsklick",
            ["trigger.ctrl-alt-right"] = "Strg + Alt + Rechtsklick",
            ["trigger.ctrl-shift-right"] = "Strg + Umschalt + Rechtsklick",
            ["trigger.alt-middle"] = "Alt + Mittelklick",
            ["trigger.ctrl-middle"] = "Strg + Mittelklick"
        },
        ["ko"] = new Dictionary<string, string>
        {
            ["tray.enabled"] = "사용",
            ["tray.disabled"] = "사용 안 함",
            ["tray.trigger"] = "호출 방법",
            ["tray.settings"] = "설정",
            ["tray.about"] = "정보",
            ["tray.exit"] = "종료",
            ["tray.hotkey"] = "단축키: Ctrl + Alt + F (항상 사용)",
            ["balloon.running"] = "시스템 트레이에서 실행 중입니다. {0} 또는 Ctrl + Alt + F로 메뉴를 표시합니다.",
            ["settings.title"] = "Transfontor 설정",
            ["settings.language"] = "언어",
            ["settings.close"] = "닫기",
            ["trigger.alt-right"] = "Alt + 오른쪽 클릭",
            ["trigger.ctrl-alt-right"] = "Ctrl + Alt + 오른쪽 클릭",
            ["trigger.ctrl-shift-right"] = "Ctrl + Shift + 오른쪽 클릭",
            ["trigger.alt-middle"] = "Alt + 가운데 클릭",
            ["trigger.ctrl-middle"] = "Ctrl + 가운데 클릭"
        },
        ["zh-Hans"] = new Dictionary<string, string>
        {
            ["tray.enabled"] = "已启用",
            ["tray.disabled"] = "已禁用",
            ["tray.trigger"] = "触发方式",
            ["tray.settings"] = "设置",
            ["tray.about"] = "关于",
            ["tray.exit"] = "退出",
            ["tray.hotkey"] = "快捷键：Ctrl + Alt + F（始终有效）",
            ["balloon.running"] = "已在系统托盘中运行。按 {0} 或 Ctrl + Alt + F 显示菜单。",
            ["settings.title"] = "Transfontor 设置",
            ["settings.language"] = "语言",
            ["settings.close"] = "关闭",
            ["trigger.alt-right"] = "Alt + 右键单击",
            ["trigger.ctrl-alt-right"] = "Ctrl + Alt + 右键单击",
            ["trigger.ctrl-shift-right"] = "Ctrl + Shift + 右键单击",
            ["trigger.alt-middle"] = "Alt + 中键单击",
            ["trigger.ctrl-middle"] = "Ctrl + 中键单击"
        },
        ["zh-Hant"] = new Dictionary<string, string>
        {
            ["tray.enabled"] = "已啟用",
            ["tray.disabled"] = "已停用",
            ["tray.trigger"] = "觸發方式",
            ["tray.settings"] = "設定",
            ["tray.about"] = "關於",
            ["tray.exit"] = "結束",
            ["tray.hotkey"] = "快速鍵：Ctrl + Alt + F（永遠有效）",
            ["balloon.running"] = "已常駐於系統匣。按 {0} 或 Ctrl + Alt + F 顯示選單。",
            ["settings.title"] = "Transfontor 設定",
            ["settings.language"] = "語言",
            ["settings.close"] = "關閉",
            ["trigger.alt-right"] = "Alt + 按右鍵",
            ["trigger.ctrl-alt-right"] = "Ctrl + Alt + 按右鍵",
            ["trigger.ctrl-shift-right"] = "Ctrl + Shift + 按右鍵",
            ["trigger.alt-middle"] = "Alt + 按中鍵",
            ["trigger.ctrl-middle"] = "Ctrl + 按中鍵"
        },
        ["tr"] = new Dictionary<string, string>
        {
            ["tray.enabled"] = "Etkin",
            ["tray.disabled"] = "Devre dışı",
            ["tray.trigger"] = "Tetikleyici",
            ["tray.settings"] = "Ayarlar",
            ["tray.about"] = "Hakkında",
            ["tray.exit"] = "Çıkış",
            ["tray.hotkey"] = "Kısayol: Ctrl + Alt + F (her zaman açık)",
            ["balloon.running"] = "Sistem tepsisinde çalışıyor. Menüyü açmak için {0} veya Ctrl + Alt + F kullanın.",
            ["settings.title"] = "Transfontor Ayarları",
            ["settings.language"] = "Dil",
            ["settings.close"] = "Kapat",
            ["trigger.alt-right"] = "Alt + Sağ tık",
            ["trigger.ctrl-alt-right"] = "Ctrl + Alt + Sağ tık",
            ["trigger.ctrl-shift-right"] = "Ctrl + Shift + Sağ tık",
            ["trigger.alt-middle"] = "Alt + Orta tık",
            ["trigger.ctrl-middle"] = "Ctrl + Orta tık"
        }
    };
}
