# Results

`results.csv` has one row for each answer.

| Column | Meaning |
|---|---|
| task, llm, part | The answer is in `answers/<task>/<llm>-<part>.fs` |
| result | See below |
| steps | Replies of the LLM. Always 1 in Knowledge |
| tokens_written | All tokens the LLM produced, including reasoning |
| tokens_reasoning | The part of it spent on reasoning, as reported by the server |
| seconds | Time including builds and tests, calculated for a Mac Studio M5 Ultra with 256 GB: reading the prompt and writing the tokens at the speed of the LLM in oMLX, plus the measured time of builds and tests |
| points | Grade for the structure of the code, 0 to 5, see [grading](../grading/README.md) |

| Result | Meaning |
|---|---|
| pass | Solved |
| compile | The answer or `Contract.fs` does not compile |
| contract | The answer compiles, but the tests do not compile against it |
| tests | A test failed |
| design | Code that breaks a rule of the task compiles, or permitted code does not |
| cases | The compiler does not report a missing case |
| limit | The tests ran too long or needed too much memory |

`design` and `cases` are only possible in tasks with a folder `probes` or `extended`. None of the published answers has one of these results. An answer file is empty if the LLM did not write any code before it reached the token limit.

`grades.json` holds the reason for each grade.
