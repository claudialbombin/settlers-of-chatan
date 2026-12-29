# Intent classifier

A small neural network that says what a chat message is: `propose`, `accept`, `reject`, `counter`,
`ask_needs`, `smalltalk` or `unknown`. It is trained here with PyTorch, exported to ONNX and run in
Unity without internet or Ollama. Amounts and resources still come from `RuleBasedIntentParser`.

## How it works

1. `features.py` turns the text into 512 numbers: it hashes every group of three letters. `TextHasher.cs`
   does the same in Unity, so **change both or neither**.
2. A network of 512 → 64 → 7 gives a probability to each intent.
3. In the game, `HybridIntentParser` only trusts it from 0.85 up. Otherwise the message goes to the LLM.

## Run it

PyTorch has no version for Intel Macs with Python 3.13, so there it needs Python 3.12.

```bash
cd Training/intent_classifier
python3.12 -m venv .venv
source .venv/bin/activate        # Windows: .venv\Scripts\activate
pip install -r requirements.txt

python generate_dataset.py       # data/dataset.csv, about 5,900 sentences
python train.py                  # trains and evaluates with eval/dev.csv
python train.py --final          # also with eval/test.csv
python export_onnx.py            # the model and the control values of the Unity tests
```

Run the Unity tests after exporting. `OnnxIntentClassifierTests` checks that Unity and Python agree.

## Data

- `data/dataset.csv`: generated from templates, with typos. Not in git, `generate_dataset.py` always makes the same one.
- `eval/dev.csv` and `eval/test.csv`: 77 sentences each, written one by one and never used for training.
  The templates were improved once after looking at the mistakes in `dev`; `test` was only used at the end.
  They are **not** messages from real players.
- `eval/real.csv`: messages from real players. **Still missing**, the goal is 100 or more. Save them with
  `python add_real.py` and run `python train.py` again: it evaluates with them, but never trains with them.

## Results

| Sentences | Accuracy | Sure (≥ 0.85) | Right when sure |
|---|---|---|---|
| Generated, not seen (validation) | 98.9 % | | |
| `eval/dev.csv` | 94 % | 62 % | 100 % |
| `eval/test.csv` | 83 % | 55 % | 100 % (42 sentences) |

In `test`:

| Intent | Precision | Recall |
|---|---|---|
| propose | 0.90 | 0.82 |
| accept | 0.67 | 0.91 |
| reject | 0.91 | 0.91 |
| counter | 0.85 | 1.00 |
| ask_needs | 0.91 | 0.91 |
| smalltalk | 0.78 | 0.64 |
| unknown | 0.88 | 0.64 |

The gap between 98.9 % and 83 % is the price of training with generated sentences: people write in ways
the templates do not cover. Its mistakes come with low confidence, and those messages go to the LLM.

## In the game, with Ollama

Four messages in `Sandbox_LLM` ("Parse híbrido") with `useOnnxClassifier` on and `qwen3.5:4b` on a laptop
without GPU:

| Message | Result | Answered by | Time |
|---|---|---|---|
| te doy 2 trigo por 1 mineral | propose, 2 grain for 1 ore | network | 0.0 s |
| de que vas corto? | ask_needs | network | 0.0 s |
| me abro una coca cola | smalltalk | LLM | 29.6 s |
| acepto, pero dame 2 trigos | smalltalk | LLM | 24.9 s |

The last one should be a counter-offer. The network was right not to take it as a yes, but the LLM missed it.
