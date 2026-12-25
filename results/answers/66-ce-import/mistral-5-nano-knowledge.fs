module Solution

open System

type AsyncResultState<'a, 'e> =
    | AsyncResultContinue
    | AsyncResultDone of Result<'a, 'e>

type AsyncResultComputation<'a, 'e> =
    | ARComputation of (unit -> Async<AsyncResultState<'a, 'e>>)

let private makeComputation
    (f: unit -> Async<AsyncResultState<'a, 'e>>)
    : AsyncResultComputation<'a, 'e> =
    ARComputation f

let private runComputation
    (computation: AsyncResultComputation<'a, 'e>)
    : Async<AsyncResultState<'a, 'e>> =
    let (ARComputation f) = computation
    f ()

let private doneComputation
    (state: AsyncResultState<'a, 'e>)
    : AsyncResultComputation<'a, 'e> =
    makeComputation (fun () -> async.Return state)

let private runFinal
    (f: unit -> AsyncResultComputation<'a, 'e>)
    : Async<Result<'a, 'e>> =
    Async.Delay(fun () ->
        async {
            let! state = runComputation (f ())
            match state with
            | AsyncResultContinue -> return Ok (Unchecked.defaultof<'a>)
            | AsyncResultDone result -> return result
        })

let private runWithResource
    (resource: IDisposable)
    (f: unit -> Async<AsyncResultState<'a, 'e>>)
    : Async<AsyncResultState<'a, 'e>> =
    async {
        let mutable pendingException: exn option = None
        try
            try
                return! f ()
            with ex ->
                pendingException <- Some ex
                let faulted: Async<AsyncResultState<'a, 'e>> = Async.FromException ex
                return! faulted
        finally
            try
                if not (isNull resource) then
                    resource.Dispose()
            with disposeException ->
                match pendingException with
                | Some _ -> ()
                | None -> raise disposeException
    }

type AsyncResultBuilder() =
    member _.Return(value: 'a) : AsyncResultComputation<'a, 'e> =
        doneComputation (AsyncResultDone (Ok value))

    member _.ReturnFrom(result: Result<'a, 'e>) : AsyncResultComputation<'a, 'e> =
        doneComputation (AsyncResultDone result)

    member _.ReturnFrom(source: Async<Result<'a, 'e>>) : AsyncResultComputation<'a, 'e> =
        makeComputation(fun () ->
            async {
                let! result = source
                return AsyncResultDone result
            })

    member _.Bind(
        source: Async<'a>,
        binder: 'a -> AsyncResultComputation<'b, 'e>,
        [<ParamArray>] _args: obj[]
    ) : AsyncResultComputation<'b, 'e> =
        makeComputation(fun () ->
            async {
                let! value = source
                let! state = runComputation (binder value)
                return state
            })

    member _.Bind(
        source: Result<'a, 'e>,
        binder: 'a -> AsyncResultComputation<'b, 'e>
    ) : AsyncResultComputation<'b, 'e> =
        makeComputation(fun () ->
            async {
                match source with
                | Error error -> return AsyncResultDone (Error error)
                | Ok value ->
                    let! state = runComputation (binder value)
                    return state
            })

    member _.Bind(
        source: Async<Result<'a, 'e>>,
        binder: 'a -> AsyncResultComputation<'b, 'e>
    ) : AsyncResultComputation<'b, 'e> =
        makeComputation(fun () ->
            async {
                let! result = source
                match result with
                | Error error -> return AsyncResultDone (Error error)
                | Ok value ->
                    let! state = runComputation (binder value)
                    return state
            })

    member _.BindReturn(
        source: Async<'a>,
        binder: 'a -> 'b,
        [<ParamArray>] _args: obj[]
    ) : AsyncResultComputation<'b, 'e> =
        makeComputation(fun () ->
            async {
                let! value = source
                return AsyncResultDone (Ok (binder value))
            })

    member _.BindReturn(
        source: Result<'a, 'e>,
        binder: 'a -> 'b
    ) : AsyncResultComputation<'b, 'e> =
        makeComputation(fun () ->
            async {
                match source with
                | Error error -> return AsyncResultDone (Error error)
                | Ok value -> return AsyncResultDone (Ok (binder value))
            })

    member _.BindReturn(
        source: Async<Result<'a, 'e>>,
        binder: 'a -> 'b
    ) : AsyncResultComputation<'b, 'e> =
        makeComputation(fun () ->
            async {
                let! result = source
                match result with
                | Error error -> return AsyncResultDone (Error error)
                | Ok value -> return AsyncResultDone (Ok (binder value))
            })

    member _.Delay(
        f: unit -> AsyncResultComputation<'a, 'e>
    ) : AsyncResultComputation<'a, 'e> =
        makeComputation(fun () ->
            let next = f ()
            runComputation next)

    member _.Run(
        computation: AsyncResultComputation<'a, 'e>
    ) : Async<Result<'a, 'e>> =
        runFinal (fun () -> computation)

    member _.Run(
        f: unit -> AsyncResultComputation<'a, 'e>
    ) : Async<Result<'a, 'e>> =
        runFinal f

    member _.Zero() : AsyncResultComputation<'a, 'e> =
        makeComputation(fun () ->
            async.Return (AsyncResultContinue : AsyncResultState<'a, 'e>))

    member _.Combine(
        first: AsyncResultComputation<'a, 'e>,
        second: AsyncResultComputation<'a, 'e>
    ) : AsyncResultComputation<'a, 'e> =
        makeComputation(fun () ->
            async {
                let! state = runComputation first
                match state with
                | AsyncResultContinue ->
                    let! nextState = runComputation second
                    return nextState
                | AsyncResultDone result ->
                    return AsyncResultDone result
            })

    member _.Using<'T, 'U, 'E when 'T :> IDisposable>(
        resource: 'T,
        f: 'T -> AsyncResultComputation<'U, 'E>,
        [<ParamArray>] _args: obj[]
    ) : AsyncResultComputation<'U, 'E> =
        makeComputation(fun () ->
            runWithResource
                (resource :> IDisposable)
                (fun () -> runComputation (f resource)))

    member _.Using<'T, 'U, 'E when 'T :> IDisposable>(
        source: Async<Result<'T, 'E>>,
        f: 'T -> AsyncResultComputation<'U, 'E>
    ) : AsyncResultComputation<'U, 'E> =
        makeComputation(fun () ->
            async {
                let! result = source
                match result with
                | Error error -> return AsyncResultDone (Error error)
                | Ok resource ->
                    return!
                        runWithResource
                            (resource :> IDisposable)
                            (fun () -> runComputation (f resource))
            })

let asyncResult = AsyncResultBuilder()
