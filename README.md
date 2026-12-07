<p align="center"><img src="docs/banner.svg" alt="yoink" width="100%"></p>

<p align="center">
  <img alt="platform" src="https://img.shields.io/badge/platform-Windows-0078d4?style=flat-square">
  <img alt="claude code" src="https://img.shields.io/badge/Claude%20Code-Stop%20hook-d97757?style=flat-square">
  <img alt="deps" src="https://img.shields.io/badge/dependencies-none-2ea043?style=flat-square">
  <img alt="license" src="https://img.shields.io/badge/license-MIT-lightgrey?style=flat-square">
</p>

Copying out of a terminal app gets you the terminal's layout along with the text: hard
wraps, two-space indents, the `▎` quote gutter. **yoink** gives every code block and
quote block in a Claude Code reply its own link. Ctrl+click the link and a small
window opens with the clean text and a **Copy** button.

<p align="center"><img src="docs/terminal.svg" alt="yoink links under a Claude Code reply" width="100%"></p>
<p align="center"><img src="docs/window.png" alt="the yoink copy window" width="560"></p>

## Why it's nice

- **Clean text.** It's taken from the raw reply, not scraped from the screen.
- **Editable.** Tweak the text in the window, then copy.
- **Ephemeral.** Closing the window deletes the text. Links you never open are
  deleted after 3 days.
- **Outlives your session.** Windows launches the copy window, not Claude, so you
  can quit Claude Code and the window stays open.
- **Free to run.** It costs no tokens, and nothing runs in the background. The hook
  takes about 0.1 seconds per reply, and the window opens instantly.

## Install

You need Windows 10 or 11, Python 3 on `PATH`, and Claude Code. The C# compiler is
already part of Windows, so there's nothing else to install.

```powershell
git clone https://github.com/kyle-mitchell-data/yoink
cd yoink
.\install.ps1
```

The installer:

1. Compiles `src/yoink.cs` into `bin/yoink.exe`.
2. Registers the `.yoink` file type for your user. No admin needed.
3. Adds a `Stop` hook to `~/.claude/settings.json`, after saving a backup copy as
   `settings.json.bak-yoink`.

Start a new Claude Code session and it's live. To remove it, run
`.\install.ps1 -Uninstall`.

> [!TIP]
> Add this to your `CLAUDE.md` so Claude always puts copy-ready text in a block:
>
> *Put any message, snippet, or command meant to be copied out of the terminal in a
> fenced code block or a `>` quote.*

## Using the window

| Key | Action |
|---|---|
| <kbd>Ctrl</kbd>+<kbd>Enter</kbd> or <kbd>Ctrl</kbd>+<kbd>Shift</kbd>+<kbd>C</kbd> | Copy |
| <kbd>Esc</kbd> | Close and delete |
| **On top** | Pin the window above others |
| **Wrap** | Turn word wrap on or off |

## How it works

```
Claude finishes a reply
  └─ Stop hook (src/yoink_hook.py)
       ├─ reads the reply's markdown
       ├─ pulls out ``` fenced blocks and > quotes
       ├─ writes each one to %LOCALAPPDATA%\yoink\<id>.yoink
       └─ prints file:/// links under the reply
Ctrl+click a link
  └─ Windows opens the .yoink file with bin\yoink.exe
       └─ Copy → clipboard · Close → file deleted
```

Windows Terminal turns `file://` URLs into clickable links. Opening the `.yoink` file
type works through a normal Windows file association, so there's no custom link type
to register and nothing to keep running.

| File | What it does |
|---|---|
| `src/yoink.cs` | The copy window (WinForms, about 200 lines) |
| `src/yoink_hook.py` | The Claude Code `Stop` hook |
| `src/edit_settings.py` | Adds or removes the hook in `settings.json` |
| `install.ps1` | Builds, registers, and wires up the hook |

## License

MIT
