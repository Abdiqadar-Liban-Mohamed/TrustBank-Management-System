# -*- coding: utf-8 -*-
import pathlib

root = pathlib.Path(r"c:\Users\Finance\OneDrive\Desktop\Bank_Managemenrt_System\Bank_Managemenrt_System")

# Mojibake sequences (UTF-8 bytes interpreted as Windows-1252) -> ASCII
REPLACEMENTS = [
    ("\u00e2\u20ac\u201d", "-"),  # rare triple
    ("â€”", "-"),
    ("â€“", "-"),
    ("â€¢", "*"),
    ("â€˜", "'"),
    ("â€™", "'"),
    ("â€œ", '"'),
    ("â€\u009d", '"'),
    ("â†“", "v"),
    ("â†‘", "^"),
    ("â†’", "->"),
    ("â†", "<-"),
    ("â”€", "-"),
    ("â€¦", "..."),
]

# Broader: any leftover 'â€' prefix dashes
EXTRA = [
    ("â€", "-"),
]

updated = []
for path in root.rglob("*.cs"):
    text = path.read_text(encoding="utf-8", errors="surrogateescape")
    orig = text
    for a, b in REPLACEMENTS + EXTRA:
        text = text.replace(a, b)
    # Strip broken emoji prefixes commonly seen as ðŸ...
    while "ðŸ" in text:
        # remove from ðŸ through next non-garbled ascii-ish - simple: drop 2-6 chars
        i = text.index("ðŸ")
        j = i + 2
        while j < len(text) and ord(text[j]) > 127:
            j += 1
            if j - i > 8:
                break
        text = text[:i] + text[j:]
    # also remove combining ZWJ sequences leftovers
    text = text.replace("\u200d", "")
    if text != orig:
        path.write_text(text, encoding="utf-8", newline="\r\n")
        updated.append(path.name)

print("updated", len(updated), "files:")
for n in updated:
    print(" ", n)
