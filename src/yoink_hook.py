"""Claude Code Stop hook: turn code blocks and quote blocks in the last reply into
clickable yoink links.

Reads the hook JSON on stdin, finds the assistant text written since the last real
user prompt, extracts fenced code blocks and > blockquotes, writes each to
%LOCALAPPDATA%\\yoink\\<id>.yoink, and prints a systemMessage with file:/// links.
Ctrl+click a link -> Windows opens it in yoink.exe (registered for .yoink).
Never blocks or fails the session: any error just exits 0 quietly.
"""
import json
import os
import re
import secrets
import sys
import time

STORE = os.path.join(os.environ.get("LOCALAPPDATA", os.path.expanduser("~")), "yoink")
PRUNE_AFTER_S = 3 * 24 * 3600   # unclicked blocks older than this are deleted
MIN_CHARS = 1                    # skip empty blocks only


def assistant_text_since_last_prompt(transcript_path):
    """Join text parts of assistant entries after the last genuine user prompt."""
    entries = []
    with open(transcript_path, "r", encoding="utf-8-sig") as f:
        for line in f:
            line = line.strip()
            if not line:
                continue
            try:
                entries.append(json.loads(line))
            except ValueError:
                continue

    texts = []
    for e in reversed(entries):
        etype = e.get("type")
        msg = e.get("message") or {}
        content = msg.get("content")
        if etype == "user":
            # tool results are "user" entries too; only a real prompt ends the turn
            if isinstance(content, str):
                break
            if isinstance(content, list) and any(
                isinstance(c, dict) and c.get("type") == "text" for c in content
            ):
                break
            continue
        if etype == "assistant" and isinstance(content, list):
            parts = [c.get("text", "") for c in content
                     if isinstance(c, dict) and c.get("type") == "text"]
            if parts:
                texts.append("\n".join(parts))
    return "\n\n".join(reversed(texts))


FENCE_RE = re.compile(r"^(\s*)(`{3,}|~{3,})(.*)$")
QUOTE_RE = re.compile(r"^\s{0,3}>")


def extract_blocks(md):
    """Return a list of (kind, text) for fenced code blocks and blockquotes, in order."""
    lines = md.splitlines()
    blocks = []
    i = 0
    while i < len(lines):
        m = FENCE_RE.match(lines[i])
        if m:
            indent, fence = len(m.group(1)), m.group(2)
            body = []
            i += 1
            while i < len(lines):
                close = FENCE_RE.match(lines[i])
                if close and close.group(2)[0] == fence[0] and len(close.group(2)) >= len(fence) \
                        and not close.group(3).strip():
                    break
                ln = lines[i]
                # strip the fence's own indentation (e.g. code inside a list item)
                strip = min(indent, len(ln) - len(ln.lstrip(" ")))
                body.append(ln[strip:])
                i += 1
            blocks.append(("code", "\n".join(body)))
            i += 1
            continue
        if QUOTE_RE.match(lines[i]):
            body = []
            while i < len(lines) and QUOTE_RE.match(lines[i]):
                ln = re.sub(r"^\s{0,3}> ?", "", lines[i], count=1)
                body.append(ln)
                i += 1
            blocks.append(("quote", "\n".join(body)))
            continue
        i += 1
    return [(k, t.strip("\n")) for k, t in blocks if len(t.strip()) >= MIN_CHARS]


def prune():
    now = time.time()
    try:
        for name in os.listdir(STORE):
            if name.endswith(".yoink"):
                p = os.path.join(STORE, name)
                try:
                    if now - os.path.getmtime(p) > PRUNE_AFTER_S:
                        os.remove(p)
                except OSError:
                    pass
    except OSError:
        pass


def preview(text, width=48):
    first = next((l.strip() for l in text.splitlines() if l.strip()), "")
    return first if len(first) <= width else first[: width - 1] + "…"


def main():
    try:
        data = json.loads(sys.stdin.buffer.read().decode("utf-8-sig"))
    except ValueError:
        return
    if data.get("stop_hook_active"):
        return

    md = data.get("last_assistant_message")
    if not isinstance(md, str) or not md.strip():
        tp = data.get("transcript_path")
        if not tp or not os.path.exists(tp):
            return
        md = assistant_text_since_last_prompt(tp)

    blocks = extract_blocks(md)
    if not blocks:
        return

    os.makedirs(STORE, exist_ok=True)
    prune()

    lines = []
    for n, (kind, text) in enumerate(blocks, 1):
        fid = secrets.token_hex(4)
        path = os.path.join(STORE, fid + ".yoink")
        with open(path, "w", encoding="utf-8", newline="\n") as f:
            f.write(text)
        url = "file:///" + path.replace("\\", "/")
        lines.append(f"  [{n}] {url}   {preview(text)}")

    head = "yoink: ctrl+click to open a copy window"
    print(json.dumps({"systemMessage": head + "\n" + "\n".join(lines)}))


if __name__ == "__main__":
    try:
        main()
    except Exception:
        pass
    sys.exit(0)
