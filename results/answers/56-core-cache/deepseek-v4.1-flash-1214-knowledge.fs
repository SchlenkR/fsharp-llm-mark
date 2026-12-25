module Solution

open System
open System.Collections.Generic
open System.Threading

type internal Waiter<'value>(onCancel: Waiter<'value> -> unit) =
    let gate = obj()
    let mutable cont : ('value -> unit) = Unchecked.defaultof<_>
    let mutable exnCont : (exn -> unit) = Unchecked.defaultof<_>
    let mutable cancelCont : (OperationCanceledException -> unit) = Unchecked.defaultof<_>
    let mutable hasContinuations = false
    let mutable completed = false
    let mutable resultKind = 0
    let mutable result : 'value = Unchecked.defaultof<'value>
    let mutable failure : exn = null
    let mutable registration : CancellationTokenRegistration = default

    member this.RegisterCancellation(ct: CancellationToken) =
        if ct.CanBeCanceled then
            let r = ct.Register(fun () -> this.Cancel())
            let mutable dispose = false
            lock gate (fun () ->
                if completed then
                    dispose <- true
                else
                    registration <- r
            )
            if dispose then
                r.Dispose()

    member this.Cancel() =
        let mutable shouldInvoke = false
        let mutable shouldRemove = false
        lock gate (fun () ->
            if not completed then
                completed <- true
                resultKind <- 3
                shouldInvoke <- hasContinuations
                shouldRemove <- true
                registration <- default
        )
        if shouldRemove then
            onCancel this
            if shouldInvoke then
                cancelCont (OperationCanceledException())

    member this.Complete(value: 'value) =
        let mutable shouldInvoke = false
        let mutable didComplete = false
        let mutable reg = default
        lock gate (fun () ->
            if not completed then
                completed <- true
                didComplete <- true
                resultKind <- 1
                result <- value
                shouldInvoke <- hasContinuations
                reg <- registration
                registration <- default
        )
        if didComplete then
            reg.Dispose()
            if shouldInvoke then
                cont value

    member this.Fail(exn: exn) =
        let mutable shouldInvoke = false
        let mutable didComplete = false
        let mutable reg = default
        lock gate (fun () ->
            if not completed then
                completed <- true
                didComplete <- true
                resultKind <- 2
                failure <- exn
                shouldInvoke <- hasContinuations
                reg <- registration
                registration <- default
        )
        if didComplete then
            reg.Dispose()
            if shouldInvoke then
                exnCont exn

    member this.SetContinuations(
        contFunc: 'value -> unit,
        exnFunc: exn -> unit,
        cancelFunc: OperationCanceledException -> unit
    ) =
        let mutable invokeKind = 0
        let mutable value = Unchecked.defaultof<'value>
        let mutable exn = null
        lock gate (fun () ->
            if not hasContinuations then
                cont <- contFunc
                exnCont <- exnFunc
                cancelCont <- cancelFunc
                hasContinuations <- true
                if completed then
                    invokeKind <- resultKind
                    value <- result
                    exn <- failure
        )
        if invokeKind = 1 then
            contFunc value
        elif invokeKind = 2 then
            exnFunc exn
        elif invokeKind = 3 then
            cancelFunc (OperationCanceledException())

type private Entry<'value> =
    | Running of ResizeArray<Waiter<'value>>
    | Done of 'value

type internal AddResult<'value> =
    | AlreadyDone of 'value
    | Waiting
    | StartLoad

type Loader<'key, 'value> when 'key : equality and 'key : notnull =
    private
    val private load : 'key -> Async<'value>
    val private gate : obj
    val private entries : Dictionary<'key, Entry<'value>>

    private new(load: 'key -> Async<'value>) =
        { load = load
          gate = obj()
          entries = Dictionary<'key, Entry<'value>>() }

    static member internal Create(load: 'key -> Async<'value>) : Loader<'key, 'value> =
        Loader<'key, 'value>(load)

    member internal this.AddWaiter(key: 'key, waiter: Waiter<'value>) : AddResult<'value> =
        lock this.gate (fun () ->
            match this.entries.TryGetValue(key) with
            | true, Done value -> AlreadyDone value
            | true, Running waiters ->
                waiters.Add(waiter)
                Waiting
            | _ ->
                let waiters = ResizeArray<Waiter<'value>>()
                waiters.Add(waiter)
                this.entries.[key] <- Running waiters
                StartLoad
        )

    member internal this.RemoveWaiter(key: 'key, waiter: Waiter<'value>) =
        lock this.gate (fun () ->
            match this.entries.TryGetValue(key) with
            | true, Running waiters ->
                waiters.Remove(waiter) |> ignore
            | _ -> ()
        )

    member internal this.StartLoad(key: 'key) =
        let loadAsync =
            try
                Some (this.load key)
            with exn ->
                this.CompleteFailure(key, exn)
                None
        match loadAsync with
        | None -> ()
        | Some loadAsync ->
            try
                Async.StartWithContinuations(
                    loadAsync,
                    (fun value -> this.CompleteSuccess(key, value)),
                    (fun exn -> this.CompleteFailure(key, exn)),
                    (fun oce -> this.CompleteFailure(key, oce))
                )
            with exn ->
                this.CompleteFailure(key, exn)

    member private this.CompleteSuccess(key: 'key, value: 'value) =
        let waiters =
            lock this.gate (fun () ->
                match this.entries.TryGetValue(key) with
                | true, Running waiters ->
                    this.entries.[key] <- Done value
                    waiters
                | _ -> ResizeArray<Waiter<'value>>()
            )
        for waiter in waiters do
            waiter.Complete(value)

    member private this.CompleteFailure(key: 'key, exn: exn) =
        let waiters =
            lock this.gate (fun () ->
                match this.entries.TryGetValue(key) with
                | true, Running waiters ->
                    this.entries.Remove(key) |> ignore
                    waiters
                | _ -> ResizeArray<Waiter<'value>>()
            )
        for waiter in waiters do
            waiter.Fail(exn)

module Loader =
    let create (load: 'key -> Async<'value>) : Loader<'key, 'value> =
        Loader<'key, 'value>.Create(load)

    let get (key: 'key) (loader: Loader<'key, 'value>) : Async<'value> =
        async {
            let! ct = Async.CancellationToken
            let waiter = Waiter<'value>(fun w -> loader.RemoveWaiter(key, w))
            match loader.AddWaiter(key, waiter) with
            | AlreadyDone value -> return value
            | Waiting ->
                waiter.RegisterCancellation(ct)
                return! Async.FromContinuations(fun (cont, exn, cancel) ->
                    waiter.SetContinuations(cont, exn, cancel))
            | StartLoad ->
                waiter.RegisterCancellation(ct)
                loader.StartLoad(key)
                return! Async.FromContinuations(fun (cont, exn, cancel) ->
                    waiter.SetContinuations(cont, exn, cancel))
        }
