module Solution

open System
open System.Threading

type private TraverseMessage<'b, 'e> =
    | Begin
    | Succeeded of int * 'b
    | Failed of 'e
    | Faulted of exn
    | ChildCancelled of OperationCanceledException
    | OuterCancelled

let traverseParallel
    (limit: int)
    (check: 'a -> Async<Result<'b, 'e>>)
    (items: 'a list)
    : Async<Result<'b list, 'e>> =
    async {
        let! outerToken = Async.CancellationToken

        return! Async.FromContinuations(fun (onSuccess, onError, onCancelled) ->
            // All of the state in this callback belongs to one start of the
            // returned computation.  In particular, none of it is shared with
            // a later start of the same Async value.
            let input = List.toArray items
            let linkedSource =
                CancellationTokenSource.CreateLinkedTokenSource(
                    outerToken,
                    CancellationToken.None)

            // A child reports a failure before posting its message.  Thus the
            // launcher can observe the failure even if another child's message
            // happens to be ahead of the failure message in the mailbox.
            let terminalGate = obj ()
            let terminal: Choice<'e, exn> option ref = ref None

            let mailbox =
                MailboxProcessor<TraverseMessage<'b, 'e>>.Start(fun inbox ->
                    async {
                        let! _ = inbox.Receive() // Begin
                        use linked = linkedSource
                        use _registration =
                            outerToken.Register(fun () ->
                                try
                                    inbox.Post(OuterCancelled)
                                with _ ->
                                    ())

                        let results = Array.zeroCreate<'b> input.Length
                        let mutable nextIndex = 0
                        let mutable active = 0
                        let mutable finished = false

                        let reportTerminal message value =
                            let first =
                                lock terminalGate (fun () ->
                                    match !terminal with
                                    | None ->
                                        terminal := Some value
                                        true
                                    | Some _ -> false)

                            if first then
                                // Cancellation is deliberately done before the
                                // completion message is posted.  No new work is
                                // launched after the terminal state is visible.
                                try
                                    linked.Cancel()
                                with _ ->
                                    ()

                            inbox.Post(message)

                        let finishIfDone () =
                            if not finished && active = 0 then
                                if outerToken.IsCancellationRequested then
                                    finished <- true
                                    onCancelled (OperationCanceledException(outerToken))
                                else
                                    let current =
                                        lock terminalGate (fun () -> !terminal)

                                    match current with
                                    | Some (Choice1Of2 error) ->
                                        finished <- true
                                        onSuccess (Error error)
                                    | Some (Choice2Of2 ex) ->
                                        finished <- true
                                        onError ex
                                    | None when nextIndex >= input.Length ->
                                        finished <- true
                                        onSuccess (Ok(Array.toList results))
                                    | None ->
                                        ()

                        let launchAvailable () =
                            let mutable launching = true

                            while launching
                                  && not finished
                                  && active < limit
                                  && nextIndex < input.Length do
                                if outerToken.IsCancellationRequested then
                                    launching <- false
                                else
                                    let stopped =
                                        lock terminalGate (fun () ->
                                            (!terminal).IsSome)

                                    if stopped then
                                        launching <- false
                                    else
                                        let index = nextIndex
                                        nextIndex <- nextIndex + 1
                                        active <- active + 1

                                        try
                                            let work = check input[index]

                                            // Check once more after constructing
                                            // the child, since a different child
                                            // may have failed in the meantime.
                                            let mayStart =
                                                lock terminalGate (fun () ->
                                                    (!terminal).IsNone
                                                    && not outerToken.IsCancellationRequested)

                                            if mayStart then
                                                Async.StartWithContinuations(
                                                    work,
                                                    (fun result ->
                                                        match result with
                                                        | Ok value ->
                                                            inbox.Post(Succeeded(index, value))
                                                        | Error error ->
                                                            reportTerminal
                                                                (Failed error)
                                                                (Choice1Of2 error)),
                                                    (fun ex ->
                                                        reportTerminal
                                                            (Faulted ex)
                                                            (Choice2Of2 ex)),
                                                    (fun oce ->
                                                        if outerToken.IsCancellationRequested
                                                           || linked.IsCancellationRequested then
                                                            inbox.Post(ChildCancelled oce)
                                                        else
                                                            reportTerminal
                                                                (Faulted oce)
                                                                (Choice2Of2 oce)),
                                                    cancellationToken = linked.Token)
                                            else
                                                // The reservation is completed
                                                // without starting the child.
                                                inbox.Post(
                                                    ChildCancelled(
                                                        OperationCanceledException(linked.Token)))
                                        with ex ->
                                            reportTerminal
                                                (Faulted ex)
                                                (Choice2Of2 ex)
                                            launching <- false

                        while not finished do
                            launchAvailable ()
                            finishIfDone ()

                            if not finished then
                                let! message = inbox.Receive()

                                match message with
                                | Begin ->
                                    ()
                                | Succeeded(index, value) ->
                                    results[index] <- value
                                    active <- active - 1
                                | Failed _
                                | Faulted _
                                | ChildCancelled _ ->
                                    active <- active - 1
                                | OuterCancelled ->
                                    try
                                        linked.Cancel()
                                    with _ ->
                                        ()
                    })

            mailbox.Post(Begin)
        )
    }
