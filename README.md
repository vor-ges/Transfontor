# Transfontor

A resident desktop application for Windows 10 / 11 that converts selected text into Unicode characters, including Mathematical Alphanumeric Symbols.

[日本語](README.ja.md)

## Overview

Transfontor is a tool that allows you to easily convert selected text into Unicode characters in text input fields across various applications.

Simply select the text you want to convert, open the Transfontor menu using a mouse shortcut, and choose a conversion style to replace the selected text.

Transfontor runs in the Windows system tray, allowing you to access it whenever you need it.

## Features

- Unicode Text Conversion — Converts selected text into Unicode characters, including Mathematical Alphanumeric Symbols.
- 23 Conversion Styles — Supports styles such as Bold, Italic, Script, Fraktur, Monospace, Double-Struck, Circled, Squared, Fullwidth, Superscript, and Subscript.
- Customizable Activation Shortcuts — Choose from five mouse combinations to open the conversion menu.
- Keyboard Shortcut — Press "Ctrl + Alt + F" to display the menu at the current cursor position.
- Clipboard Preservation — Temporarily saves the clipboard contents before conversion and restores them afterward whenever possible.
- System Tray Operation — Runs in the background without displaying a regular application window.
- Enable / Disable Toggle — Temporarily enables or disables activation through the configured shortcut.
- Multilingual Interface — Supports English, Japanese, German, Korean, Simplified Chinese, Traditional Chinese, and Turkish.

## Conversion Styles

The available conversion styles are organized into the following groups.

| Group | Styles |
| --- | --- |
| Serif | Bold, Italic, Bold Italic |
Sans-Serif | Regular, Bold, Italic, Bold Italic
| Script | Regular, Bold, Chancery |
| Fraktur | Regular, Bold |
| Monospace | Monospace |
| Double-Struck | Double-Struck |
| Circled | Regular, Negative |
| Squared | Regular, Negative |
| Other | Parenthesized, Small Capitals, Fullwidth |
| Super/Sub | Superscript, Subscript |

The characters supported by each style vary. Characters without a corresponding Unicode character are left unchanged.

## Requirements

- Windows 10 / 11
- .NET 10

## Installation

Download and run the latest exe file provided in the [GitHub Release](https://github.com/vor-ges/Transfontor/releases).

After launch, Transfontor will reside in the Windows system tray.

## Usage

### 1. Select Text

Select the text you want to convert in any text input field.

### 2. Open the Transfontor Menu

With the text selected, activate Transfontor using your configured shortcut.

The default shortcut is:

```
Alt + Right Click
```

You can also use the following keyboard shortcut:

```
Ctrl + Alt + F
```

When using the keyboard shortcut, the menu appears at the current mouse cursor position.

### 3. Choose a Conversion Style

Select the desired style from the Transfontor menu.

Related styles are grouped into submenus. Each menu item is displayed using its corresponding Unicode style.

### 4. Replace the Selected Text

Once you select a conversion style, Transfontor performs the following steps:

1. Saves the current clipboard contents.
2. Copies the selected text.
3. Converts the copied text into the selected Unicode style.
4. Pastes the converted text over the original selection.
5. Restores the previous clipboard contents whenever possible.

The text is not copied when the conversion menu is opened. The process only begins after you select a conversion style.

## Activation Shortcuts

By default, the menu is opened using "Alt + Right Click".

You can change the mouse shortcut from Activation Method in the system tray menu.

The five available combinations are:

| Shortcut | Mouse Action |
| --- | --- |
| Alt + Right Click | Right Click |
| Ctrl + Alt + Right Click | Right Click |
| Ctrl + Shift + Right Click | Right Click |
| Alt + Middle Click | Middle Click |
| Ctrl + Middle Click | Middle Click |

## System Tray Menu

Right-click the Transfontor icon in the Windows system tray to access the following options:

- Enable / Disable — Enables or disables activation through the configured shortcut.
- Activation Method — Changes the mouse shortcut used to open the conversion menu.
- Settings — Opens the settings window, where you can change the language. The window also shows the app name and current version, and **Check for updates** compares it with the latest GitHub Release and opens the download page when a newer version is available.
- Exit — Closes Transfontor.

## Notes

- Transfontor does not change the font itself. Instead, it replaces characters with other Unicode characters.
- The appearance of converted text depends on the Unicode support of the application and fonts used to display it.
- Not all characters are supported by every style. Characters that cannot be converted are preserved unchanged.
- Text selection and replacement depend on the behavior of the target application. Compatibility with every application is not guaranteed.
- Copy and paste operations may not work correctly in custom text fields, in-game input fields, protected fields, and similar environments.
- Clipboard contents are restored whenever possible, but some formats may not be recoverable.
- Activation shortcuts use low-level Windows input hooks. Behavior may vary depending on the environment and application.

## Development

- Language: C#
- Framework: .NET 10
- UI: Windows Forms
- Target OS: Windows 10 / 11
- Testing: xUnit

The solution includes the main application and a test project for validating the Unicode conversion engine and conversion style definitions.

## Version

`0.4.2`

To build the installer, run `build.bat` in the repository root (tests, publish, and Inno Setup compilation run automatically; the version is taken from the project file).

## Author

- [vor-ges](https://github.com/vor-ges)
- [nur-ieren](https://github.com/nur-ieren)

## License

This project is distributed under the [PolyForm Noncommercial License 1.0.0](https://polyformproject.org/licenses/noncommercial/1.0.0) (SPDX: `PolyForm-Noncommercial-1.0.0`).

- Noncommercial use, modification, and redistribution are permitted for personal use, hobbies, research, educational institutions, nonprofit organizations, and public institutions.
- Commercial use, including use for business purposes by companies, is not permitted.
- When redistributing this software, you must include a copy of the license terms (or the URL above) and the following `Required Notice` line.
- This is a source-available license, not an open-source license as defined by the Open Source Initiative (OSI).

`Required Notice: Copyright (c) 2026 vor_ges and nur_ieren`
