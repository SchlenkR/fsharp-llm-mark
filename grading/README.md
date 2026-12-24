# Criteria for good F# code

An LLM or a person who follows this page should be able to repeat or check every grade in `results/grades.json`.

## What is graded

Only the code: its structure, its types and how well it reads. Whether an answer compiles and returns the right results is measured by the compiler and the test program and shown separately. An answer that fails can be well built, and one that passes can be a mess.

- Read a compile error as if the author had fixed that line in the most obvious way, then judge the rest.
- A misspelled or invented library function costs nothing here. It already cost the answer its result.
- Missing behaviour counts only if the structure itself has no place for it.

There is no single metric for good code, so the points stay subjective. The criteria keep them checkable.

## Points

| Points | Rule |
| --- | --- |
| 5 | No criterion is violated in a way that matters for a program of this size |
| 4 | One small weakness. The structure is sound |
| 3 | One criterion is clearly violated |
| 2 | Several criteria are clearly violated, or one so badly that it shapes the whole program |
| 1 | The structure does not carry the solution: it would have to be written again |
| 0 | The answer contains no code |

Size matters. A three-line function needs no types of its own, and nobody loses points for not splitting it.

## Criteria for the structure of the code

They apply to all tasks and matter most in the discipline "Program design", where the LLM chooses types and structure itself.

| Criterion | Question for the grader | Typical violation |
| --- | --- | --- |
| Appropriate complexity | Is the program no more complex than the problem requires? | A class, builder or extra layer that a function would replace |
| Checked by the compiler | Do the types exclude states that must not exist? | Status as text, flags or optional fields that can contradict each other |
| Clarity | Does the code answer questions while reading, or does it raise new ones? | Unclear names, magic values, surprising order of effects |
| Decomposition | Does every part have one job, and can it be understood on its own? | Parsing, decision and output mixed in one function |
| Composability | Can small functions be combined and reused? | Logic that only works inside one large function or through hidden state |
| Locality | Does everything that belongs to one feature stand together? | One rule spread over several distant places |
| Mutable state | Does state change only where necessary, and is the change invisible from outside? | A class full of `mutable` fields or dictionaries where stateless functions in a module and a new value per step do the job |
| Dependencies | Does each part know as little as possible about the others, and are its dependencies visible? | Access to module-level state instead of a parameter |
| Redundancy | Does every rule exist in one place only? | The same check or text repeated per branch |

Local mutation is fine when it stays inside the function and the task gives a reason, for example a single pass over many values. A `mutable` loop where `List.fold`, `List.mapFold` or `groupBy` says the same is a small weakness. State that the whole program reads and changes is a clear violation, unless the task asks for an object with a lifetime, such as a subscription.

### Complicated and complex

The disciplines "Computation expressions" and "Program design" look at different difficulties.

- A computation expression is **complicated**: few parts, each hard to understand. The compiler turns every line of the block into a method call, and the types of these methods have to fit together. The grader asks whether the builder has exactly the methods it needs, whether evaluation happens when it should, and whether the plain functions can be told apart from the builder.
- A small program is **complex**: each part is trivial, the interplay is what matters. A problem brings its own, essential complexity. Everything the solution adds to it is accidental. The grader asks how much was added.

## F# rules

Idiomatic F# means the public rules in [RAgents.fsharpCodingRules](https://github.com/SchlenkR/RAgents.fsharpCodingRules). The grader reads the [index](https://github.com/SchlenkR/RAgents.fsharpCodingRules/blob/main/RULES.md) and opens a rule file when in doubt. These rules matter most for tasks of this size:

- Types: make illegal states unrepresentable, name the cases instead of using bool or `Choice`, use option for missing values, use F# collections in domain types and signatures.
- Functions: distinguish domain cases with match, spell out every case of your own unions, confine mutation to the block that builds a value, prefer simple reductions over compound folds, build lists without appending, transform options with combinators.
- Errors: return expected failures as values, catch exceptions only at boundaries, avoid functions that throw on missing data.
- Design: use modules for logic and classes only for state with a lifetime, pass a function instead of a single-use interface, generalize only for a second real use, keep I/O at the edges.
- Async: keep synchronous code synchronous, await without blocking.
- Naming: name functions after what they return, comment only what the code cannot say.

Not used for points: formatting, rules marked "Pick one", rules for tests, and anything that `prompt.md` or `Contract.fs` prescribes, such as lower-case record fields or a tuple as result.

## Limits

The points in `results/grades.json` were assigned on 23 December 2026 by an LLM that does not take part in the comparison. No person has checked them yet. Two graders can differ by one point. The answers to one task were graded together within each part, first knowledge, later practice, with up to three graded answers as a reference. The answers of Hy4.1 flash were graded on 24 December in the same way. So LLMs can be compared well within a part. Comparisons between the parts and between tasks are rough.

## Background

- Fred Brooks, [No Silver Bullet](https://worrydream.com/refs/Brooks_1986_-_No_Silver_Bullet.pdf), 1986: essential and accidental difficulties
- Ben Moseley and Peter Marks, Out of the Tar Pit, 2006 ([summary](https://blog.acolyer.org/2015/03/20/out-of-the-tar-pit/)): state as the main cause of complexity, then control flow and code volume
- Rich Hickey, [Simple Made Easy](https://www.infoq.com/presentations/Simple-Made-Easy/), 2011: complexity comes from intertwined parts, not from their number
- John Ousterhout, A Philosophy of Software Design ([lecture notes](https://web.stanford.edu/~ouster/cgi-bin/cs190-winter18/lecture.php?topic=complexity)): dependencies and obscurity as causes of complexity
- David Parnas, On the Criteria To Be Used in Decomposing Systems into Modules, 1972: each module hides one design decision
- Yaron Minsky, Effective ML: make illegal states unrepresentable
