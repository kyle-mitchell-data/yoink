"""Add or remove the yoink Stop hook in a Claude Code settings.json.
Usage: python edit_settings.py <settings.json> <hook.py> add|remove
"""
import json
import sys

settings_path, hook_py, action = sys.argv[1], sys.argv[2], sys.argv[3]

with open(settings_path, "r", encoding="utf-8") as f:
    data = json.load(f)

hooks = data.setdefault("hooks", {})
stop = [g for g in hooks.get("Stop", []) if "yoink_hook" not in json.dumps(g)]
if action == "add":
    stop.append({"hooks": [{
        "type": "command",
        "command": "python",
        "args": ["-I", hook_py],
        "timeout": 10,
    }]})
if stop:
    hooks["Stop"] = stop
else:
    hooks.pop("Stop", None)

with open(settings_path, "w", encoding="utf-8", newline="\n") as f:
    json.dump(data, f, indent=2, ensure_ascii=False)
    f.write("\n")
print(f"yoink hook: {action} ok")
