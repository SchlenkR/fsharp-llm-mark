Write a computation expression called saga for work in several steps that can be taken back. If a later step fails, everything that has been done before is undone.

- step takes an action of type Async<Result<'a, 'e>> and a function undo of type 'a -> Async<unit> as curried arguments and returns a step. undo gets the value of the action.
- A saga supports let!, do!, return, return!, if without else, match, for over any sequence and try ... with. let!, do! and return! accept a step or another saga.
- Saga.run takes a saga and returns an Async<Result<'a, 'e>>. Building a saga and calling Saga.run execute nothing, not even the code before the first step. Everything runs when the Async is started, and again from the beginning with each start. Starts may overlap.
- If all steps succeed, nothing is undone. The first Error ends the saga and becomes its result. Nothing after it runs, and the completed steps are undone before the result comes back. The failing step itself is not undone.
- Steps are undone one after the other, the last one first. undo is called only when it is the turn of its step, never earlier, because the call alone may already start the work. The next undo is called when the Async of the one before has finished.
- If an action or the code in the block throws, all completed steps are undone too. Then the caller of the Async gets the original exception object.
- A saga inside another one belongs to it. If the outer one fails later, the steps of the inner one are undone as well, in the same reverse order.
- try ... with catches every exception from inside the try, whether an action or the code itself throws it, but no Errors. Before the handler runs, the steps completed inside the try are undone. The steps before the try stay, and the saga goes on with the result of the handler. Steps of the handler can be undone later like all others.
- for reads the next element only after the round before it has succeeded, and it always disposes the enumerator. A loop with 100000 rounds works, also when all of them are undone.

undo never fails, and the Async is never cancelled. Success and error can have any type. How a saga is represented is up to you, the module Saga needs only run. Callers do not use while, use or try ... finally, so leave them out.

Contract.fs shows a typical caller, the setup of a workspace at a hosting provider.
