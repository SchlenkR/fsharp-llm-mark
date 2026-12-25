module Solution

open System
open System.Collections.Generic
open System.Threading
open System.Threading.Tasks

[<NoEquality; NoComparison>]
type private LoadOutcome<'value> =
    | Loaded of 'value
    | Failed of exn

type Loader<'key, 'value> (load: 'key -> Async<'value>) when 'key : equality =
    let entries =
        Dictionary<'key, TaskCompletionSource<LoadOutcome<'value>>>()

    let gate = obj ()

    let remove (key: 'key) (completion: TaskCompletionSource<LoadOutcome<'value>>) =
        lock gate (fun () ->
            match entries.TryGetValue(key) with
            | true, current when obj.ReferenceEquals(box current, box completion) ->
                entries.Remove(key) |> ignore
            | _ -> ())

    let awaitValue (task: Task<LoadOutcome<'value>>) : Async<'value> =
        async {
            let! token = Async.CancellationToken
            return!
                Async.FromContinuations(fun (cont, econt, ccont) ->
                    let waitGate =
                        new TaskCompletionSource<unit>(
                            TaskCreationOptions.RunContinuationsAsynchronously)

                    let registration =
                        token.Register(
                            Action(fun () ->
                                if waitGate.TrySetResult(()) then
                                    ccont()))

                    waitGate.Task.ContinueWith(
                        Action<Task<unit>>(fun _ -> registration.Dispose()),
                        TaskContinuationOptions.ExecuteSynchronously) |> ignore

                    task.ContinueWith(
                        Action<Task<LoadOutcome<'value>>>(fun completed ->
                            if waitGate.TrySetResult(()) then
                                if completed.IsFaulted then
                                    econt(completed.Exception.GetBaseException())
                                elif completed.IsCanceled then
                                    ccont()
                                else
                                    match completed.Result with
                                    | Loaded value -> cont value
                                    | Failed error -> econt error),
                        TaskContinuationOptions.ExecuteSynchronously) |> ignore)
        }

    let start (key: 'key) (completion: TaskCompletionSource<LoadOutcome<'value>>) =
        let computation =
            async {
                try
                    let! value = load key
                    return Loaded value
                with error ->
                    return Failed error
            }

        let fail (error: exn) =
            remove key completion
            completion.TrySetResult(Failed error) |> ignore

        let completed (outcome: LoadOutcome<'value>) =
            match outcome with
            | Failed _ -> remove key completion
            | Loaded _ -> ()
            completion.TrySetResult(outcome) |> ignore

        let cancelled () =
            fail (OperationCanceledException())

        Async.StartWithContinuations(
            computation,
            completed,
            fail,
            cancelled,
            cancellationToken = CancellationToken.None)

    member _.Get(key: 'key) : Async<'value> =
        async {
            let completion, isNew =
                lock gate (fun () ->
                    match entries.TryGetValue(key) with
                    | true, existing -> existing, false
                    | false, _ ->
                        let created =
                            new TaskCompletionSource<LoadOutcome<'value>>(
                                TaskCreationOptions.RunContinuationsAsynchronously)
                        entries.Add(key, created)
                        created, true)

            if isNew then
                start key completion

            return! awaitValue (completion.Task)
        }

module Loader =
    let create (load: 'key -> Async<'value>) : Loader<'key, 'value> =
        Loader<'key, 'value>(load)

    let get (key: 'key) (loader: Loader<'key, 'value>) : Async<'value> =
        loader.Get(key)
