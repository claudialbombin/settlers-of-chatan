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
- `eval/real.csv`: 965 different messages written by people as if they were trading in Catan (1,000 collected).
  Only for evaluating, never for training. `category` is the one they came with and `label` is our intent:
  - Requests ("necesito trigo") and doubts ("déjame pensarlo") have no label, because none of our intents fits.
  - Questions were split by hand, before seeing any result: `ask_needs` if they ask what the other wants or
    needs, `unknown` if they ask what the other has. Some are debatable.
  - Four messages that name both sides of a trade are `propose`, whatever their category.
- To add more, run `python add_real.py` and then `python train.py`.

## Results

| Sentences | Accuracy | Sure (≥ 0.85) | Right when sure |
|---|---|---|---|
| Generated, not seen (validation) | 98.9 % | | |
| `eval/dev.csv` | 94 % | 62 % | 100 % |
| `eval/test.csv` | 83 % | 55 % | 100 % (42 sentences) |
| `eval/real.csv` (764 with label) | **61 %** | 45 % | 87 % (300 of 346) |

In `real`, the one that counts:

| Intent | Precision | Recall |
|---|---|---|
| propose | 0.68 | 0.93 |
| accept | 0.77 | 0.88 |
| reject | 0.75 | 0.65 |
| counter | 0.44 | 0.52 |
| ask_needs | 0.59 | 0.67 |
| smalltalk | 0.48 | 0.19 |
| unknown | 0.10 | 0.09 |

- When it is sure, almost half of its mistakes (22 of 46) are counter-offers taken for offers or the other way
  round. Without counting those, it is right in 93 %.
- It is weak with jokes: the templates only have greetings and short chatter.
- It is also sure about 19 of the 201 messages without label, which should go to the LLM.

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

The drop from 98.9 % to 61 % is the price of training with generated sentences: people write in ways the
templates do not cover. That is why the classifier is off by default.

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
