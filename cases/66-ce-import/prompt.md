Build a computation expression asyncResult for steps that take time and can fail. A block has the type Async<Result<'a, 'e>>. Success and error can have any type.

- let! and do! accept three sources: Async<Result<'a, 'e>>, Async<'a> and Result<'a, 'e>. An Async that holds a Result is always treated as the first one, also if the caller ignores the value with let! _.
- use! accepts an Async<Result<'a, 'e>> with an IDisposable inside. The resource is disposed exactly once, when the rest of the block has ended: after success, after an Error and after an exception. The exception can come from a step or directly from the code of the block.
- return, return! with an Async<Result<'a, 'e>> or a Result<'a, 'e>, and if without else are supported.
- The first Error ends the block and becomes its result. Nothing after it runs.
- Building a block runs nothing. Everything happens when the Async is started, and it happens again with each start.
- Exceptions are not turned into an Error. The caller gets the original exception object.
- No thread is blocked while a step is waiting. Async.RunSynchronously, for example, would block one.

Callers do not use loops, try or and!, so leave them out.

Contract.fs shows a typical caller, the import of a price list.
