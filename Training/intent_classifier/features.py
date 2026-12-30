"""Turns a sentence into the vector the network reads.

TextHasher.cs does exactly the same in Unity: change both or neither.
"""
import unicodedata

DIM = 512
LABELS = ["propose", "accept", "reject", "counter", "ask_needs", "smalltalk", "unknown"]


def normalize(text: str) -> str:
    """Lower case, no accents, punctuation as single spaces. Same as ResourceLexicon.Normalize."""
    decomposed = unicodedata.normalize("NFD", text.lower())
    letters = "".join(c for c in decomposed if unicodedata.category(c) != "Mn")
    return " ".join("".join(c if c.isalpha() or c.isdecimal() else " " for c in letters).split())


def fnv1a_32(data: bytes) -> int:
    h = 0x811C9DC5
    for b in data:
        h ^= b
        h = (h * 0x01000193) & 0xFFFFFFFF
    return h


def featurize(text: str) -> list[float]:
    """Counts of the hashed letter trigrams, scaled to length 1. All zeros if there is no text."""
    padded = f" {normalize(text)} "
    vector = [0.0] * DIM
    for i in range(len(padded) - 2):
        vector[fnv1a_32(padded[i:i + 3].encode("utf-8")) % DIM] += 1.0
    norm = sum(v * v for v in vector) ** 0.5
    return [v / norm for v in vector] if norm > 0 else vector
