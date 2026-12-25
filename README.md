# F# LLM-Mark

How well do LLMs know F#? This benchmark gives seven LLMs with open weights 24 programming tasks. A test program checks every answer. The website shows all tasks, answers and results: **https://fsharp-bench.pure-state.de/en/**

This repository contains what is needed to retrace the results: the tasks and test programs, the prompts, all 336 answers with their results, and the program that runs the benchmark.

## Results

| LLM | Knowledge, solved | Knowledge, code | Practice, solved | Practice, code |
|---|---:|---:|---:|---:|
| Mistral 5 Flash | 15 of 24 | 3.0 | 23 of 24 | 3.4 |
| DeepSeek V4.1 Flash 1214 | 11 of 24 | 2.9 | 24 of 24 | 3.2 |
| Hy4.1 flash | 12 of 24 | 2.4 | 21 of 24 | 2.8 |
| Mistral 5 Nano | 9 of 24 | 2.6 | 21 of 24 | 3.0 |
| GLM 5.3 Flash | 7 of 24 | 3.3 | 22 of 24 | 3.7 |
| Muse Glimmer 1.5 | 6 of 24 | 2.7 | 23 of 24 | 2.7 |
| Qwen4 35B A3B | 4 of 24 | 2.7 | 20 of 24 | 3.1 |

*Solved* means that the program compiles and passes all tests. *Code* is the average score for the structure of the code, from 0 to 5 points, over all answers that contain code. An LLM that does not take part in the comparison assigned these scores, and no person has checked them.

Every LLM answered every task once per mode. Differences of one or two tasks can be chance.

## The two modes

- **Knowledge**: the LLM gets the task and writes one file. It has no documentation, no compiler and only one attempt.
- **Practice**: the LLM also gets the documentation and some of the tests. It can write, build and test until it hands in its file.

Both modes are judged by the same tests. In Knowledge the LLM sees none of them, in Practice only some.

In Practice, the LLM has exactly five tools, and all of them work on the same file:

| Tool | Function |
|---|---|
| `write` | replaces the whole content of `Solution.fs` |
| `edit` | replaces one passage, which has to occur exactly once |
| `build` | compiles the file and returns the messages of the F# compiler |
| `test` | runs the visible tests and reports the first failure |
| `finish` | hands in the file and ends the task |

[RAgents](https://github.com/SchlenkR/RAgents) only sends the requests and runs these tools. Its other tools, such as shell and web search, are not available.

The tasks form four disciplines with six tasks each. The difficulty depends on the concepts a task requires.

| Discipline | Easy | Medium | Hard |
|---|---|---|---|
| Writing F# | 51, 52 | 53, 54 | 55, 56 |
| Using libraries | 57, 58 | 59, 60 | 61, 62 |
| Building computation expressions | 63, 64 | 65, 66 | 67, 68 |
| Designing programs | 69, 70 | 71, 72 | 73, 74 |

## The files

| Folder | Content |
|---|---|
| [cases](cases) | One folder per task: `prompt.md`, `Contract.fs` (code that has to compile against the answer), `tests.fs`, `reference.fs` (a correct solution). `Given.fs` holds code the LLM gets. `variants` holds other correct solutions and deliberately wrong ones that check the tests themselves |
| [docs](docs) | The documentation that is part of the prompt in Practice |
| [compiler](compiler) | The container that compiles and tests an answer, without network access |
| [results](results) | `results.csv`, all answers as F# files, and the scores with reasons |
| [grading](grading) | The criteria for the scores |

`probes` and `extended` exist in a few tasks. A probe is code that breaks a rule and must not compile. A file in `extended` adds a case to a type, and the compiler has to report every place that does not handle it.

Task numbers start at 51.

## Retracing the results

Docker and Node 22.19 or newer are required. The container brings the F# compiler.

```shell
git clone https://github.com/SchlenkR/fsharp-llm-mark
cd fsharp-llm-mark
npm install
docker build -t fsharp-llm-mark compiler
```

Check the published answers again and compare them with the published results:

```shell
node bench.mjs check --cases 61
node bench.mjs check --jobs 4
```

The first command checks one task, the second one all 336 answers. `node bench.mjs prompts --cases 61` prints exactly what an LLM gets, and `node bench.mjs test` checks the reference solutions and the deliberately wrong ones.

## Testing another LLM

The benchmark works with any server that has an OpenAI-compatible interface. Practice requires tool calls.

```shell
node bench.mjs run --url http://127.0.0.1:1234/v1 --model my-model
```

At the end, the command prints the call that shows the report. `--cases 51,61` limits the run to some tasks, `--modes knowledge` to one mode. If the server needs a key, put it into the environment variable `LLM_API_KEY`. New answers get no score for their code.

`--max-tokens` limits each reply of the LLM. In Practice, a task also ends after 2,000,000 tokens in total.

The published answers were generated on 25 December 2026 with temperature 0 and `--max-tokens 393216`. Each LLM ran at the highest thinking level it offers: `--effort max` for Mistral 5 Flash, Mistral 5 Nano, DeepSeek V4.1 Flash 1214 and GLM 5.3 Flash, `--effort high` for Hy4.1 flash, `--effort xhigh` for Muse Glimmer 1.5 and Qwen4 35B A3B. For Hy4.1 flash, at most 131,072 tokens per reply were available. Without these options, the server decides about the effort and a reply is limited to 65,536 tokens. The website also compares these results with a second run at a low level. Those answers are not part of this repository. [RAgents](https://www.npmjs.com/package/@schlenkr/ragents) 0.1.132 sends the requests and runs the tools the LLM calls. The `overrides` in `package.json` replace a dependency with a version without known vulnerabilities.

## How to read this benchmark

The benchmark is a side project with no scientific claim and no peer review. It was made by one person alone. LLMs were heavily involved: in designing the tasks and tests, in scoring the code and in analyzing the results. The benchmark should therefore be read as a guide.

## Limits

- Even at temperature 0, an LLM can answer differently in a second run.
- The published answers do not come from the quantized builds that the website lists for home computers. Such a build can do worse. Which build gave the published answers is not known.
- Some tasks, for example 55, 56, 65 and 68, depend on timing. On a heavily loaded computer, correct code can fail there.
- LLMs can learn from published tasks. Results of LLMs that were trained after December 2026 are less meaningful.
- The author of the benchmark also develops RAgents, FsHttp (task 57) and the [F# rules](grading/README.md#f-rules) used for the scores.

## License

[MIT](LICENSE) for the benchmark. The texts in `docs` keep the licenses of their projects, and the FParsec documentation excludes commercial use. See [NOTICE.md](NOTICE.md).
