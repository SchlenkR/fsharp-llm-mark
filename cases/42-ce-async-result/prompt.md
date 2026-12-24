Build a computation expression asyncResult for the type Async<Result<'a, 'e>>.

- let! and do! accept three sources: Async<Result<'a, 'e>>, Async<'a> and Result<'a, 'e>. An Async that already holds a Result is always treated as the first one.
- use! accepts an Async<Result<'a, 'e>> with an IDisposable inside. The resource is disposed exactly once when the block ends: after success, after an Error and after an exception.
- return, return! with an Async<Result<'a, 'e>> or a Result<'a, 'e>, and if without else are supported.
- The first Error ends the block and becomes its result. Nothing after it runs.
- Building the block runs nothing. Everything happens when the Async is started, and it happens again with each start.
- Exceptions are not turned into Error. They reach the caller.
- Do not block a thread: no Async.RunSynchronously, Wait or Result on a task.

Success and error can have any type.
