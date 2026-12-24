module Solution

open System
open System.Collections.Concurrent
open System.Collections.Generic
open System.Threading
open System.Threading.Tasks

type private Gate() =
    let mutable flag = 0
    member _.TryEnter() = Interlocked.Exchange(&flag, 1) = 0

type Loader<'key, 'value when 'key : equality> =
    internal { Load: 'key -> Async<'value>; Dict: ConcurrentDictionary<'key, Lazy<Task<'value>>> }

module Loader =

    let private awaitTaskCancellable (task: Task<'value>) : Async<'value> =
        async {
            let! ct = Async.CancellationToken
            return! Async.FromContinuations(fun (cont, econt, ccont) ->
                let gate = Gate()
                let tryComplete action =
                    if gate.TryEnter() then action()
                if task.IsCompleted then
                    if task.IsFaulted then
                        let ex =
                            if not (isNull task.Exception.InnerException) then task.Exception.InnerException
                            else task.Exception
                        tryComplete (fun () -> econt ex)
                    elif task.IsCanceled then
                        tryComplete (fun () -> ccont (OperationCanceledException()))
                    else
                        tryComplete (fun () -> cont task.Result)
                else
                    let registration =
                        ct.Register(fun () ->
                            tryComplete (fun () -> ccont (OperationCanceledException(ct))))
                    task.ContinueWith(fun (t: Task<'value>) ->
                        registration.Dispose()
                        if t.IsFaulted then
                            let ex =
                                if not (isNull t.Exception.InnerException) then t.Exception.InnerException
                                else t.Exception
                            tryComplete (fun () -> econt ex)
                        elif t.IsCanceled then
                            tryComplete (fun () -> ccont (OperationCanceledException()))
                        else
                            tryComplete (fun () -> cont t.Result)
                    ) |> ignore
            )
        }

    let private createLazy (key: 'key) (loader: Loader<'key, 'value>) : Lazy<Task<'value>> =
        let mutable lazyEntry : Lazy<Task<'value>> = null
        let lazy =
            Lazy<Task<'value>>(fun () ->
                let tcs = TaskCompletionSource<'value>(TaskCreationOptions.RunContinuationsAsynchronously)
                let loadTask = Async.StartAsTask(async { return! loader.Load key }, cancellationToken = CancellationToken.None)
                loadTask.ContinueWith(fun (t: Task<'value>) ->
                    if t.IsFaulted then
                        let kvp = KeyValuePair(key, lazyEntry)
                        (loader.Dict :> ICollection<KeyValuePair<'key, Lazy<Task<'value>>>>).Remove(kvp) |> ignore
                        let ex =
                            if not (isNull t.Exception.InnerException) then t.Exception.InnerException
                            else t.Exception
                        tcs.SetException(ex)
                    elif t.IsCanceled then
                        let kvp = KeyValuePair(key, lazyEntry)
                        (loader.Dict :> ICollection<KeyValuePair<'key, Lazy<Task<'value>>>>).Remove(kvp) |> ignore
                        tcs.SetException(OperationCanceledException())
                    else
                        tcs.SetResult(t.Result)
                ) |> ignore
                tcs.Task)
        lazyEntry <- lazy
        lazy

    let create (load: 'key -> Async<'value>) : Loader<'key, 'value> =
        { Load = load; Dict = ConcurrentDictionary<'key, Lazy<Task<'value>>>() }

    let get (key: 'key) (loader: Loader<'key, 'value>) : Async<'value> =
        async {
            let lazyEntry = loader.Dict.GetOrAdd(key, fun _ -> createLazy key loader)
            let task = lazyEntry.Value
            return! awaitTaskCancellable task
        }
