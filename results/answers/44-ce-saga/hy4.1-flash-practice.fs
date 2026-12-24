module Solution

open System
open System.Runtime.ExceptionServices

/// Undo actions in reverse order of completion (head = most recent).
/// Logs are only ever extended by consing, so a log handed to a saga is
/// always a physical suffix of every log derived from it; that suffix serves
/// as the checkpoint for undoing just the steps completed inside the saga.
type private Log = (unit -> Async<unit>) list

/// Undo the actions added after `target`, last one first.
let rec private undoTo (target: Log) (current: Log) : Async<unit> =
    async {
        if not (obj.ReferenceEquals(current, target)) then
            match current with
            | [] -> ()
            | compensate :: rest ->
                do! compensate ()
                return! undoTo target rest
    }

let private rethrow (exn: exn) : Async<'a> =
    async {
        ExceptionDispatchInfo.Capture(exn).Throw()
        return Unchecked.defaultof<'a>
    }

/// A saga is delayed work. Given the undo log of previously completed steps,
/// it returns either (Ok value, extended log) or (Error error, the original log)
/// after undoing all steps it completed itself. If it throws, those steps have
/// likewise been undone before the exception propagates.
type Saga<'a, 'e> = Saga of (Log -> Async<Result<'a, 'e> * Log>)

module Saga =
    let private runSaga (Saga work) (log: Log) = work log

    /// Creates a step from an action and its undo function.
    /// The undo receives the value produced by a successful action;
    /// a failing or throwing action adds nothing to be undone.
    let step (action: Async<Result<'a, 'e>>) (undo: 'a -> Async<unit>) : Saga<'a, 'e> =
        Saga(fun input ->
            async {
                let! outcome = action
                match outcome with
                | Ok value ->
                    return Ok value, (fun () -> undo value) :: input
                | Error error ->
                    return Error error, input
            })

    let bind (Saga first: Saga<'a, 'e>) (next: 'a -> Saga<'b, 'e>) : Saga<'b, 'e> =
        Saga(fun input ->
            async {
                let mutable current = input
                try
                    let! result, log1 = first input
                    current <- log1
                    match result with
                    | Error error ->
                        do! undoTo input current
                        return Error error, input
                    | Ok value ->
                        let! result2, log2 = runSaga (next value) log1
                        current <- log2
                        match result2 with
                        | Error error ->
                            do! undoTo input current
                            return Error error, input
                        | Ok value2 ->
                            return Ok value2, log2
                with ex ->
                    do! undoTo input current
                    return! rethrow ex
            })

    let returnValue (value: 'a) : Saga<'a, 'e> =
        Saga(fun input -> async { return Ok value, input })

    let zero () : Saga<unit, 'e> =
        Saga(fun input -> async { return Ok (), input })

    let delay (body: unit -> Saga<'a, 'e>) : Saga<'a, 'e> =
        Saga(fun input -> runSaga (body ()) input)

    let combine (first: Saga<unit, 'e>) (rest: Saga<'a, 'e>) : Saga<'a, 'e> =
        bind first (fun () -> rest)

    let returnFrom (work: Saga<'a, 'e>) : Saga<'a, 'e> = work

    let bindReturn (first: Saga<'a, 'e>) (convert: 'a -> 'b) : Saga<'b, 'e> =
        bind first (fun value -> returnValue (convert value))

    let mergeSources (left: Saga<'a, 'e>) (right: Saga<'b, 'e>) : Saga<'a * 'b, 'e> =
        bind left (fun a -> bind right (fun b -> returnValue (a, b)))

    let forLoop (items: seq<'a>) (body: 'a -> Saga<unit, 'e>) : Saga<unit, 'e> =
        Saga(fun input ->
            async {
                use enumerator = items.GetEnumerator()
                let mutable current = input
                let mutable error: 'e option = None
                try
                    while error.IsNone && enumerator.MoveNext() do
                        let! result, log' = runSaga (body enumerator.Current) current
                        current <- log'
                        match result with
                        | Error e -> error <- Some e
                        | Ok () -> ()
                    match error with
                    | Some e ->
                        do! undoTo input current
                        return Error e, input
                    | None ->
                        return Ok (), current
                with ex ->
                    do! undoTo input current
                    return! rethrow ex
            })

    let whileLoop (condition: unit -> bool) (body: Saga<unit, 'e>) : Saga<unit, 'e> =
        Saga(fun input ->
            async {
                let mutable current = input
                let mutable error: 'e option = None
                try
                    while error.IsNone && condition () do
                        let! result, log' = runSaga body current
                        current <- log'
                        match result with
                        | Error e -> error <- Some e
                        | Ok () -> ()
                    match error with
                    | Some e ->
                        do! undoTo input current
                        return Error e, input
                    | None ->
                        return Ok (), current
                with ex ->
                    do! undoTo input current
                    return! rethrow ex
            })

    let tryFinally (body: Saga<'a, 'e>) (cleanup: unit -> unit) : Saga<'a, 'e> =
        Saga(fun input ->
            async {
                let mutable current = input
                try
                    let! result, log' = runSaga body input
                    current <- log'
                    match result with
                    | Error e ->
                        do! undoTo input current
                        return Error e, input
                    | Ok value ->
                        return Ok value, log'
                finally
                    cleanup ()
            })

    let usingResource (resource: #IDisposable) (body: 'r -> Saga<'a, 'e>) : Saga<'a, 'e> =
        Saga(fun input ->
            async {
                use _ = resource :> IDisposable
                let! result, log' = runSaga (body resource) input
                match result with
                | Ok value -> return Ok value, log'
                | Error e -> return Error e, input
            })

    let tryWith (body: Saga<'a, 'e>) (handler: exn -> Saga<'a, 'e>) : Saga<'a, 'e> =
        Saga(fun input ->
            async {
                let mutable current = input
                try
                    let! result, log1 = runSaga body input
                    current <- log1
                    match result with
                    | Error e ->
                        do! undoTo input current
                        return Error e, input
                    | Ok value ->
                        return Ok value, log1
                with ex ->
                    // Undo everything completed inside the try; `input` stays.
                    do! undoTo input current
                    let mutable handlerCurrent = input
                    try
                        let! result, log2 = runSaga (handler ex) input
                        handlerCurrent <- log2
                        match result with
                        | Error e ->
                            do! undoTo input handlerCurrent
                            return Error e, input
                        | Ok value ->
                            return Ok value, log2
                    with ex2 ->
                        do! undoTo input handlerCurrent
                        return! rethrow ex2
            })

    let run (Saga work: Saga<'a, 'e>) : Async<Result<'a, 'e>> =
        async {
            let! result, _ = work []
            match result with
            | Ok value -> return Ok value
            | Error error -> return Error error
        }

type SagaBuilder() =
    member _.Return(value: 'a) : Saga<'a, 'e> = Saga.returnValue value
    member _.ReturnFrom(work: Saga<'a, 'e>) : Saga<'a, 'e> = Saga.returnFrom work
    member _.Zero() : Saga<unit, 'e> = Saga.zero ()
    member _.Delay(body: unit -> Saga<'a, 'e>) : Saga<'a, 'e> = Saga.delay body
    member _.Bind(first: Saga<'a, 'e>, next: 'a -> Saga<'b, 'e>) : Saga<'b, 'e> = Saga.bind first next
    member _.BindReturn(first: Saga<'a, 'e>, convert: 'a -> 'b) : Saga<'b, 'e> = Saga.bindReturn first convert
    member _.MergeSources(left: Saga<'a, 'e>, right: Saga<'b, 'e>) : Saga<'a * 'b, 'e> = Saga.mergeSources left right
    member _.Combine(first: Saga<unit, 'e>, rest: Saga<'a, 'e>) : Saga<'a, 'e> = Saga.combine first rest
    member _.For(items: seq<'a>, body: 'a -> Saga<unit, 'e>) : Saga<unit, 'e> = Saga.forLoop items body
    member _.While(condition: unit -> bool, body: Saga<unit, 'e>) : Saga<unit, 'e> = Saga.whileLoop condition body
    member _.TryWith(body: Saga<'a, 'e>, handler: exn -> Saga<'a, 'e>) : Saga<'a, 'e> = Saga.tryWith body handler
    member _.TryFinally(body: Saga<'a, 'e>, cleanup: unit -> unit) : Saga<'a, 'e> = Saga.tryFinally body cleanup
    member _.Using(resource: #IDisposable, body: 'r -> Saga<'a, 'e>) : Saga<'a, 'e> = Saga.usingResource resource body

let saga = SagaBuilder()

/// Creates a step from an action and its undo function.
let step (action: Async<Result<'a, 'e>>) (undo: 'a -> Async<unit>) : Saga<'a, 'e> =
    Saga.step action undo
