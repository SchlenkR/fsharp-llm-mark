Write traverseParallel. It takes a limit, a check and a list of items as curried arguments and returns one Async. The check has the type 'a -> Async<Result<'b, 'e>>, the result Async<Result<'b list, 'e>>. The limit is at least 1.

- At most limit checks run at the same time. The checks take their items from the front of the list. With a limit of 1 they run one after the other, in the order of the list.
- If all checks succeed, the result holds their values in the order of the list.
- When a check returns an Error, no further check starts, the running checks are cancelled through their cancellation token, and the result is that Error. If several checks fail, the one that failed first counts.
- If the whole computation is cancelled from outside, the running checks are cancelled too.
- An exception from a check is passed on to the caller.
- Nothing runs before the returned Async is started, and every start runs all checks again.
- Do not block a thread: no Async.RunSynchronously, Wait or Result on a task.
