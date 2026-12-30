"""Trains the network and shows how it does on sentences it has never seen."""
import argparse
import csv
from pathlib import Path

import numpy as np
import torch
from sklearn.metrics import classification_report
from sklearn.model_selection import train_test_split
from torch import nn

from features import DIM, LABELS, featurize

HERE = Path(__file__).parent
CONFIDENT = 0.85  # same threshold as HybridIntentParser
UNKNOWN = LABELS.index("unknown")


def build_model() -> nn.Sequential:
    return nn.Sequential(nn.Linear(DIM, 64), nn.ReLU(), nn.Dropout(0.3), nn.Linear(64, len(LABELS)))


def load(path: Path) -> tuple[np.ndarray, np.ndarray, list[str]]:
    with open(path, encoding="utf-8") as f:
        rows = [r for r in csv.DictReader(f) if r["label"]]  # without label: none of our intents fits
    x = np.array([featurize(r["text"]) for r in rows], dtype=np.float32)
    y = np.array([LABELS.index(r["label"]) for r in rows], dtype=np.int64)
    return x, y, [r["text"] for r in rows]


def answers(probs: np.ndarray) -> np.ndarray:
    """When the game uses the network's answer. If it is not sure or says "unknown", the LLM reads the message."""
    return (probs.max(1) >= CONFIDENT) & (probs.argmax(1) != UNKNOWN)


def evaluate(model: nn.Module, path: Path, name: str, show_errors: bool) -> None:
    x, y, texts = load(path)
    with torch.no_grad():
        probs = torch.softmax(model(torch.from_numpy(x)), dim=1).numpy()
    guess, sure = probs.argmax(1), answers(probs)
    print(f"\n== {name}: {len(y)} sentences ==")
    print(classification_report(y, guess, labels=range(len(LABELS)), target_names=LABELS, zero_division=0))
    right = (guess == y)[sure].mean() if sure.any() else 0
    print(f"it answers {sure.mean():.0%} of them ({sure.sum()}) without the LLM, and then it is right in {right:.0%}")
    if show_errors:
        for i in np.flatnonzero(guess != y):
            print(f"  {probs[i].max():.2f} {LABELS[y[i]]:>9} -> {LABELS[guess[i]]:<9} {texts[i]}")


def evaluate_without_intent(model: nn.Module, path: Path) -> None:
    """Messages that fit no intent should go to the LLM, so the network should not be sure about them."""
    with open(path, encoding="utf-8") as f:
        texts = [r["text"] for r in csv.DictReader(f) if not r["label"]]
    if not texts:
        return
    with torch.no_grad():
        probs = torch.softmax(model(torch.tensor([featurize(t) for t in texts])), dim=1).numpy()
    print(f"\n{len(texts)} messages fit no intent; the network wrongly answers {answers(probs).sum()} of them")


def main() -> None:
    parser = argparse.ArgumentParser()
    parser.add_argument("--final", action="store_true", help="also evaluate the test files (do not tune with them)")
    final = parser.parse_args().final

    torch.manual_seed(0)
    torch.set_num_threads(2)  # the network is tiny: more threads only make it slower
    x, y, _ = load(HERE / "data" / "dataset.csv")
    x_train, x_val, y_train, y_val = train_test_split(x, y, test_size=0.2, stratify=y, random_state=0)
    x_train, y_train, x_val = map(torch.from_numpy, (x_train, y_train, x_val))

    model = build_model()
    optimizer = torch.optim.Adam(model.parameters(), lr=1e-3, weight_decay=1e-4)
    loss_fn = nn.CrossEntropyLoss(label_smoothing=0.05)
    for epoch in range(30):
        model.train()
        order = torch.randperm(len(x_train))
        for start in range(0, len(order), 64):
            batch = order[start:start + 64]
            optimizer.zero_grad()
            loss_fn(model(x_train[batch]), y_train[batch]).backward()
            optimizer.step()
        model.eval()
        with torch.no_grad():
            accuracy = (model(x_val).argmax(1).numpy() == y_val).mean()
        if epoch % 5 == 4:
            print(f"epoch {epoch + 1:2d}: {accuracy:.1%} on generated sentences it did not see")

    evaluate(model, HERE / "eval" / "dev.csv", "written one by one, dev", show_errors=True)
    if final:
        evaluate(model, HERE / "eval" / "test.csv", "written one by one, test", show_errors=True)
    for part in ("dev", "test") if final else ("dev",):
        real = HERE / "eval" / f"real_{part}.csv"
        evaluate(model, real, f"written by people, {part}", show_errors=True)
        evaluate_without_intent(model, real)
    torch.save(model.state_dict(), HERE / "data" / "model.pt")


if __name__ == "__main__":
    main()
