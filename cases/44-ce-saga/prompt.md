Write a computation expression called saga for work in several steps that can be taken back. If a later step fails, everything that has been done before is undone.

- step takes an action of type Async<Result<'a, 'e>> and a function undo of type 'a -> Async<unit> as curried arguments and returns a step. undo gets the value of the action.
- let! and do! run a step or another saga. A saga supports let!, do!, return, return!, if without else, for over any sequence, while and try ... with.
- Saga.run takes a saga and returns an Async<Result<'a, 'e>>. The Error of the first failing action ends the saga and becomes its result. Nothing after it runs.
- Before the result comes back, the completed steps are undone, one after the other, the last one first. The failing step itself is not undone. If all steps succeed, nothing is undone.
- If an action or the code in the block throws, all completed steps are undone too, and then the exception reaches the caller of the Async, with its own type.
- A saga inside another one belongs to it. If the outer one fails later, the steps of the inner one are undone as well, in the same reverse order.
- try ... with catches exceptions, not Errors. Before the handler runs, the steps completed inside the try are undone. The steps before the try stay, and the saga goes on with the result of the handler.
- Building a saga runs nothing. Everything runs when the Async is started, and again with each start. A loop with 100000 rounds works.

undo never fails. Success and error can have any type. How a saga is represented is up to you, the module Saga needs only run.
