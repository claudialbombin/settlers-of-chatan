# Intent classifier

A small neural network that says what a chat message is: `propose`, `accept`, `reject`, `counter`,
`ask_needs`, `smalltalk` or `unknown`. It is trained here with PyTorch, exported to ONNX and run in
Unity without internet or Ollama. Amounts and resources still come from `RuleBasedIntentParser`.

## How it works

1. `features.py` turns the text into 512 numbers: it hashes every group of three letters. `TextHasher.cs`
   does the same in Unity, so **change both or neither**.
2. A network of 512 → 64 → 7 gives a probability to each intent.
3. In the game, `HybridIntentParser` only trusts it from 0.85 up. Otherwise, or if it says `unknown`, the message
   goes to the LLM.

## Run it

PyTorch has no version for Intel Macs with Python 3.13, so there it needs Python 3.12.

```bash
cd Training/intent_classifier
python3.12 -m venv .venv
source .venv/bin/activate        # Windows: .venv\Scripts\activate
pip install -r requirements.txt

python generate_dataset.py       # data/dataset.csv, about 10,800 sentences
python train.py                  # trains and evaluates with eval/dev.csv
python train.py --final          # also with the test files
python export_onnx.py            # the model and the control values of the Unity tests
```

Run the Unity tests after exporting. `OnnxIntentClassifierTests` checks that Unity and Python agree.

## Data

- `data/dataset.csv`: generated from templates, with typos. Not in git, `generate_dataset.py` always makes the same one.
- `eval/dev.csv` and `eval/test.csv`: 77 sentences each, written one by one and never used for training.
  The templates were improved once after looking at the mistakes in `dev`; `test` was only used at the end.
  They are **not** messages from real players.
- `eval/real_dev.csv` and `eval/real_test.csv`: 494 and 471 different messages written by people as if they were trading in Catan (1,000 collected).
  Only for evaluating, never for training. `category` is the one they came with and `label` is our intent:
  - Requests ("necesito trigo") and doubts ("déjame pensarlo") have no label, because none of our intents fits.
  - Questions were split by hand, before seeing any result: `ask_needs` if they ask what the other wants or
    needs, `unknown` if they ask what the other has. Some are debatable.
  - Four messages that name both sides of a trade are `propose`, whatever their category.
  - `real_dev` was used to see the mistakes and write more templates, once. `real_test` was only used to measure.
    Twelve of its messages, short ones like "trato hecho", are also in the generated sentences.
- To add more, run `python add_real.py` and then `python train.py --final`.

## Results

"Answered" are the messages the game would not send to the LLM: sure, and not `unknown`.

| Sentences | Accuracy | Answered | Right when answered |
|---|---|---|---|
| Generated, not seen (validation) | 96.9 % | | |
| `eval/dev.csv` (77) | 92 % | 51 % | 100 % |
| `eval/test.csv` (77) | 82 % | 58 % | 98 % |
| `eval/real_dev.csv` (397 with label) | 78 % | 57 % | 92 % |
| `eval/real_test.csv` (367 with label) | **76 %** | 56 % | 94 % (192 of 204) |

`real_test` is the one that counts. The first version only had short, polite templates. The second one added jokes,
questions, requests, doubts, and more ways of refusing and haggling:

| `real_test` | First version | Second version |
|---|---|---|
| Accuracy | 60 % | **76 %** |
| Answered | 43 % | 56 % |
| Right when answered | 89 % | 94 % |
| Recall: propose | 0.96 | 0.96 |
| Recall: accept | 0.83 | 0.88 |
| Recall: reject | 0.62 | 0.80 |
| Recall: counter | 0.53 | 0.57 |
| Recall: ask_needs | 0.64 | 0.96 |
| Recall: smalltalk | 0.16 | 0.43 |
| Recall: unknown | 0.11 | 0.81 |

- Taking a counter-offer for an offer does no harm: the game decides which one it is by looking at whether there
  is a deal waiting. Without counting those, it is right in 98 % of what it answers.
- Jokes are still its weak point.
- Of the 104 messages without label in `real_test`, it wrongly answers 9 (also 9 in the first version).
- The two halves were written in the same style, so other players could get worse results.

The drop from 96.9 % to 76 % is the price of training with generated sentences: people write in ways the
templates do not cover.

## In the game, with Ollama

Measured with the first version. Four messages in `Sandbox_LLM` ("Parse híbrido") with `useOnnxClassifier` on and `qwen3.5:4b` on a laptop
without GPU:

| Message | Result | Answered by | Time |
|---|---|---|---|
| te doy 2 trigo por 1 mineral | propose, 2 grain for 1 ore | network | 0.0 s |
| de que vas corto? | ask_needs | network | 0.0 s |
| me abro una coca cola | smalltalk | LLM | 29.6 s |
| acepto, pero dame 2 trigos | smalltalk | LLM | 24.9 s |

The last one should be a counter-offer. The network was right not to take it as a yes, but the LLM missed it.
