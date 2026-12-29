"""Saves messages written by real players in eval/real.csv, to evaluate the network with them.

Type a message exactly as the player wrote it, then the number of its intent (0 if none fits). An empty message
ends.
They are only for evaluating: never train with them. Do not write names or personal data, the file is public.
"""
import csv
from pathlib import Path

from features import LABELS

REAL = Path(__file__).parent / "eval" / "real.csv"
GOAL = 100


def read_texts() -> set[str]:
    if not REAL.exists():
        return set()
    with open(REAL, encoding="utf-8") as f:
        return {row["text"] for row in csv.DictReader(f)}


def ask_label() -> str:
    options = "  ".join(f"{i} {label}" for i, label in enumerate(["none", *LABELS]))
    while True:
        answer = input(f"  {options}\n  intent: ").strip()
        if answer.isdigit() and int(answer) <= len(LABELS):
            return ["", *LABELS][int(answer)]


def main() -> None:
    texts = read_texts()
    while text := input(f"[{len(texts)}/{GOAL}] message: ").strip():
        if text in texts:
            print("  already saved")
            continue
        label = ask_label()
        is_new = not REAL.exists()
        with open(REAL, "a", newline="", encoding="utf-8") as f:
            writer = csv.writer(f, lineterminator="\n")
            if is_new:
                writer.writerow(("text", "label", "category"))
            writer.writerow((text, label, ""))
        texts.add(text)


if __name__ == "__main__":
    main()
