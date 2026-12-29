"""Exports the trained network to Unity, with the control values the Unity tests compare against."""
import csv
import json

import numpy as np
import onnx
import onnxruntime
import torch
from torch import nn

from features import DIM, LABELS, featurize, normalize
from train import HERE, build_model

PROJECT = HERE.parents[1] / "Assets" / "_Project"
MODEL = PROJECT / "Models" / "intent_classifier.onnx"
CONTROL = PROJECT / "Tests" / "EditMode" / "IntentClassifierControl.json"

# Accents, ñ, digits, punctuation and symbols: where Python and C# could disagree.
HASHED = ["¡Te dóy DOS ovejas, señor!", "te doy 2 trigo por 1 mineral", "¿Qué necesitas?", "ni de coña…", "  hola :) "]


def main() -> None:
    network = build_model()
    network.load_state_dict(torch.load(HERE / "data" / "model.pt"))
    model = nn.Sequential(network, nn.Softmax(dim=1)).eval()

    MODEL.parent.mkdir(exist_ok=True)
    torch.onnx.export(model, torch.zeros(1, DIM), str(MODEL), input_names=["features"], output_names=["probs"], opset_version=15)
    onnx.checker.check_model(onnx.load(MODEL))

    session = onnxruntime.InferenceSession(str(MODEL), providers=["CPUExecutionProvider"])
    with open(HERE / "eval" / "test.csv", encoding="utf-8") as f:
        rows = list(csv.DictReader(f))
    predictions = []
    for row in rows:
        features = np.array([featurize(row["text"])], dtype=np.float32)
        probs = session.run(None, {"features": features})[0][0]
        with torch.no_grad():
            assert np.allclose(probs, model(torch.from_numpy(features)).numpy()[0], atol=1e-5), row["text"]
        best = int(probs.argmax())
        predictions.append({"text": row["text"], "expected": row["label"], "predicted": LABELS[best],
                            "confidence": round(float(probs[best]), 4)})

    vectors = []
    for text in HASHED:
        vector = featurize(text)
        indices = [i for i, v in enumerate(vector) if v > 0]
        vectors.append({"text": text, "normalized": normalize(text), "indices": indices,
                        "values": [round(vector[i], 4) for i in indices]})

    CONTROL.write_text(json.dumps({"vectors": vectors, "predictions": predictions}, ensure_ascii=False, indent=1) + "\n",
                       encoding="utf-8")
    print(f"{MODEL.name}: {MODEL.stat().st_size // 1024} KB, {len(predictions)} predictions for the Unity test")


if __name__ == "__main__":
    main()
