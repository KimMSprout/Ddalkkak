"""Domain 레이어에 Unity 참조를 쓰는 편집을 막는 PreToolUse 훅 (Edit, Write)."""
import json
import re
import sys

DOMAIN_DIR = "/assets/_project/scripts/domain/"
UNITY_REFERENCE = re.compile(r"\bUnity(Engine|Editor)\b")

payload = json.loads(sys.stdin.buffer.read().decode("utf-8"))
tool_input = payload.get("tool_input", {})
path = tool_input.get("file_path", "").replace("\\", "/").lower()
text = tool_input.get("content") or tool_input.get("new_string") or ""

if DOMAIN_DIR in path and path.endswith(".cs") and UNITY_REFERENCE.search(text):
    message = (
        "Domain 레이어는 UnityEngine/UnityEditor를 참조할 수 없습니다. "
        "순수 C#으로 작성하거나 Presentation으로 옮기세요. (CLAUDE.md의 레이어 규칙)\n"
    )
    sys.stderr.buffer.write(message.encode("utf-8"))
    sys.exit(2)
