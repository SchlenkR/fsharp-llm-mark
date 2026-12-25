module Solution

open System.Collections.Generic
open System.Runtime.ExceptionServices

/// A single compensable action: the result value is passed to undo.
type Step<'a, 'e> = internal Step of Async<Result<'a, 'e>> * ('a -> Async<unit>)

/// A delayed saga: given a log of pending compensations, it produces its result.
type Saga<'a, 'e> = internal Saga of (ResizeArray<unit -> Async<unit>> -> Async<Result<'a, 'e>>)

let step (action: Async<Result<'a, 'e>>) (undo: 'a -> Async<unit>) : Step<'a, 'e> =
    Step(action, undo)

module private Engine =

    type Log = ResizeArray<unit -> Async<unit>>

    /// Calls the undo of the last completed step, then waits for it to finish.
    let pop (log: Log) : Async<unit> =
        if log.Count = 0 then
            async.Return ()
        else
            let undo = log.[log.Count - 1]
            log.RemoveAt(log.Count - 1)
            undo ()

    let rec unwindTo (count: int) (log: Log) : Async<unit> =
        async {
            if log.Count > count then
                do! pop log
                return! unwindTo count log
            else
                return ()
        }

    let execute (log: Log) (Saga work) = work log

    let ofStep (Step(action, undo) : Step<'a, 'e>) : Saga<'a, 'e> =
        Saga(fun log ->
            async {
                let! result = action
                match result with
                | Error e -> return Error e
                | Ok value ->
                    // Calling `undo value` itself may already start work, so keep it
                    // inside the thunk until this step's turn to be undone.
                    log.Add(fun () -> undo value)
                    return Ok value
            })

    let run (Saga work) : Async<Result<'a, 'e>> =
        async {
            let log = Log()
            let outcome =
                async {
                    try
                        let! result = work log
                        return Choice1Of2 result
                    with e ->
                        return Choice2Of2 e
                }
            let! outcome = outcome
            match outcome with
            | Choice1Of2 (Ok value) -> return Ok value
            | Choice1Of2 (Error e) ->
                do! unwindTo 0 log
                return Error e
            | Choice2Of2 e ->
                do! unwindTo 0 log
                ExceptionDispatchInfo.Capture(e).Throw()
                return Unchecked.defaultof<Result<'a, 'e>>
        }

module Saga =
    let run (work: Saga<'a, 'e>) : Async<Result<'a, 'e>> = Engine.run work

type SagaBuilder() =
    member _.Source(source: Step<'a, 'e>) : Saga<'a, 'e> = Engine.ofStep source
    member _.Source(source: Saga<'a, 'e>) : Saga<'a, 'e> = source
    member _.Source(items: seq<'a>) : seq<'a> = items

    member _.Return(value: 'a) : Saga<'a, 'e> =
        Saga(fun _ -> async.Return(Ok value))

    member _.ReturnFrom(source: Saga<'a, 'e>) : Saga<'a, 'e> = source

    member _.Zero() : Saga<unit, 'e> =
        Saga(fun _ -> async.Return(Ok ()))

    member _.Bind(source: Saga<'a, 'e>, next: 'a -> Saga<'b, 'e>) : Saga<'b, 'e> =
        Saga(fun log ->
            async {
                let! result = Engine.execute log source
                match result with
                | Error e -> return Error e
                | Ok value -> return! Engine.execute log (next value)
            })

    member _.Combine(first: Saga<unit, 'e>, rest: Saga<'a, 'e>) : Saga<'a, 'e> =
        Saga(fun log ->
            async {
                let! result = Engine.execute log first
                match result with
                | Error e -> return Error e
                | Ok () -> return! Engine.execute log rest
            })

    member _.Delay(body: unit -> Saga<'a, 'e>) : Saga<'a, 'e> =
        Saga(fun log -> Engine.execute log (body ()))

    member _.TryWith(body: Saga<'a, 'e>, handler: exn -> Saga<'a, 'e>) : Saga<'a, 'e> =
        Saga(fun log ->
            async {
                let count = log.Count
                let protectedBody =
                    async {
                        try
                            let! result = Engine.execute log body
                            return Choice1Of2 result
                        with e ->
                            return Choice2Of2 e
                    }
                let! outcome = protectedBody
                match outcome with
                | Choice1Of2 result -> return result
                | Choice2Of2 e ->
                    do! Engine.unwindTo count log
                    return! Engine.execute log (handler e)
            })

    member _.For(items: seq<'a>, body: 'a -> Saga<unit, 'e>) : Saga<unit, 'e> =
        Saga(fun log ->
            async {
                use enumerator = items.GetEnumerator()
                let mutable stopped = None
                while stopped.IsNone && enumerator.MoveNext() do
                    let! result = Engine.execute log (body enumerator.Current)
                    match result with
                    | Ok () -> ()
                    | Error e -> stopped <- Some e
                match stopped with
                | None -> return Ok ()
                | Some e -> return Error e
            })

let saga = SagaBuilder()

// ---- temporary verification harness ----
module private SelfCheck =
    open System
    open System.Threading

    let mutable private checks = 0
    let check name cond =
        if not cond then failwithf "SelfCheck failed: %s" name
        checks <- checks + 1

    let runSync (w: Async<Result<'a, 'e>>) =
        try Choice1Of2 (Async.RunSynchronously(w, timeout = 60000))
        with e -> Choice2Of2 e

    let stepLog (log: ResizeArray<string>) name value err : Step<'a, 'e> =
        step
            (async {
                log.Add("start:" + name)
                match err with
                | Some e -> return Error e
                | None -> return Ok value
            })
            (fun v ->
                log.Add("undoCall:" + name)
                async {
                    do! Async.Sleep 1
                    log.Add("undoEnd:" + name)
                })

    let start() =
        let log = ResizeArray<string>()
        let boom = InvalidOperationException "boom"
        let s1 = stepLog log "s1" 1 None
        let s2 = stepLog log "s2" 2 None
        let s3 = stepLog log "s3" 3 None
        let u1 : Step<unit, string> = stepLog log "s1" () None
        let u2 : Step<unit, string> = stepLog log "s2" () None
        let u3 : Step<unit, string> = stepLog log "s3" () None

        // 1. return! step, do! step, do! saga, let! step, let! saga
        let sub = saga {
            let! x = s2
            return ()
        }
        let w =
            saga {
                let! a = s1
                do! u3
                do! sub
                return! s1
            }
            |> Saga.run
        check "before start" (log.Count = 0)
        check "ok result" (runSync w = Choice1Of2 (Ok 1))
        check "no undos on success" (not (log |> Seq.exists (fun s -> s.StartsWith "undoCall:")))

        // 2. run again from beginning
        check "second start" (runSync w = Choice1Of2 (Ok 1))
        check "fresh run" (log |> Seq.filter (fun s -> s = "start:s1") |> Seq.length = 4)

        // 3. Error stops, undo reverse, failing step not undone
        log.Clear()
        let failStep = stepLog log "fail" 0 (Some "err")
        let wErr =
            saga {
                let! a = s1
                let! b = s2
                let! _ = failStep
                let! _ = s3
                return a + b
            }
            |> Saga.run
        check "error result" (runSync wErr = Choice1Of2 (Error "err"))
        eprintfn "error order actual: %A" (List.ofSeq log)
        check "error order" (List.ofSeq log = [
            "start:s1"; "start:s2"; "start:fail"
            "undoCall:s2"; "undoCallEffect:s2"; "undoEnd:s2"
            "undoCall:s1"; "undoCallEffect:s1"; "undoEnd:s1" ])

        // 4. exception in action
        log.Clear()
        let throwStep : Step<int, string> =
            step (async { log.Add("start:throw"); return raise boom }) (fun x -> async { log.Add("undoThrow") })
        let wExn =
            saga {
                let! _ = s1
                let! _ = throwStep
                return 0
            }
            |> Saga.run
        match runSync wExn with
        | Choice2Of2 e -> check "original exception" (obj.ReferenceEquals(e, boom))
        | _ -> failwith "expected exception"
        check "exn order" (List.ofSeq log = [
            "start:s1"; "start:throw"
            "undoCall:s1"; "undoCallEffect:s1"; "undoEnd:s1" ])

        // 5. exception in code (not action)
        log.Clear()
        let wCode =
            saga {
                let! _ = s1
                let! _ = s2
                failwithf "code"
                return 0
            }
            |> Saga.run
        match runSync wCode with
        | Choice2Of2 e -> check "code exception" (e.Message = "code")
        | _ -> failwith "expected exception"
        check "code exn order" (List.ofSeq log = [
            "start:s1"; "start:s2"
            "undoCall:s2"; "undoCallEffect:s2"; "undoEnd:s2"
            "undoCall:s1"; "undoCallEffect:s1"; "undoEnd:s1" ])

        // 6. try ... with catches exception from action, undoes inner steps before handler
        log.Clear()
        let wTry =
            saga {
                let! _ = s1
                try
                    let! _ = s2
                    let! _ = throwStep
                    return 99
                with :? InvalidOperationException ->
                    log.Add("handler")
                    let! _ = s3
                    return 7
            }
            |> Saga.run
        check "try result" (runSync wTry = Choice1Of2 (Ok 7))
        check "try order" (List.ofSeq log = [
            "start:s1"; "start:s2"; "start:throw"
            "undoCall:s2"; "undoCallEffect:s2"; "undoEnd:s2"
            "handler"; "start:s3" ])

        // 7. try ... with catches exception from code
        log.Clear()
        let wTryCode =
            saga {
                let! _ = s1
                try
                    let! _ = s2
                    raise boom
                    return 99
                with :? InvalidOperationException ->
                    return 5
            }
            |> Saga.run
        check "try code result" (runSync wTryCode = Choice1Of2 (Ok 5))
        check "try code order" (List.ofSeq log = [
            "start:s1"; "start:s2"
            "undoCall:s2"; "undoCallEffect:s2"; "undoEnd:s2" ])

        // 8. try ... with does not catch Error; everything undone at top
        log.Clear()
        let wTryErr =
            saga {
                let! _ = s1
                try
                    let! _ = s2
                    let! _ = failStep
                    return 99
                with _ ->
                    log.Add("mustNotRun")
                    return 5
            }
            |> Saga.run
        check "try error result" (runSync wTryErr = Choice1Of2 (Error "err"))
        check "try error order" (List.ofSeq log = [
            "start:s1"; "start:s2"; "start:fail"
            "undoCall:s2"; "undoCallEffect:s2"; "undoEnd:s2"
            "undoCall:s1"; "undoCallEffect:s1"; "undoEnd:s1" ])

        // 9. unmatched exception in try rethrows original and undoes outer steps
        log.Clear()
        let wUnmatched =
            saga {
                let! _ = s1
                try
                    let! _ = s2
                    raise boom
                    return 0
                with :? ArgumentException ->
                    return 0
            }
            |> Saga.run
        match runSync wUnmatched with
        | Choice2Of2 e -> check "unmatched exception object" (obj.ReferenceEquals(e, boom))
        | _ -> failwith "expected exception"
        check "unmatched order" (List.ofSeq log = [
            "start:s1"; "start:s2"
            "undoCall:s2"; "undoCallEffect:s2"; "undoEnd:s2"
            "undoCall:s1"; "undoCallEffect:s1"; "undoEnd:s1" ])

        // 10. handler steps undoable later
        log.Clear()
        let wHandlerUndo =
            saga {
                let! _ = s1
                try
                    let! _ = s2
                    raise boom
                    return 0
                with :? InvalidOperationException ->
                    let! _ = s3
                    let! _ = failStep
                    return 0
            }
            |> Saga.run
        check "handler undo result" (runSync wHandlerUndo = Choice1Of2 (Error "err"))
        check "handler undo order" (List.ofSeq log = [
            "start:s1"; "start:s2"
            "undoCall:s2"; "undoCallEffect:s2"; "undoEnd:s2"
            "start:s3"; "start:fail"
            "undoCall:s3"; "undoCallEffect:s3"; "undoEnd:s3"
            "undoCall:s1"; "undoCallEffect:s1"; "undoEnd:s1" ])

        // 11. if without else, match, for over seq, next element only after success, dispose
        log.Clear()
        let disposed = ref 0
        let generated = seq {
            try
                for i in 1 .. 3 do
                    log.Add("yield:" + string i)
                    yield i
            finally
                disposed := !disposed + 1
        }
        let wFor =
            saga {
                if true then
                    do! u1
                match 1 with
                | 1 -> do! u2
                | _ -> ()
                for i in generated do
                    let! _ = stepLog log ("loop" + string i) i None
                    if i = 2 then
                        let! _ = failStep
                        return ()
                    else ()
                return ()
            }
            |> Saga.run
        check "for result" (runSync wFor = Choice1Of2 (Error "err"))
        check "for disposed" (!disposed = 1)
        check "for lazy next" (List.ofSeq log = [
            "start:s1"; "start:s2"
            "yield:1"; "start:loop1"
            "yield:2"; "start:loop2"; "start:fail"
            "undoCall:loop2"; "undoEnd:loop2"
            "undoCall:loop1"; "undoEnd:loop1"
            "undoCall:s2"; "undoCallEffect:s2"; "undoEnd:s2"
            "undoCall:s1"; "undoCallEffect:s1"; "undoEnd:s1" ])

        // 12. 100000 rounds all undone
        log.Clear()
        let count = ref 0
        let bigAction =
            async {
                incr count
                return Ok 1
            }
        let bigStep = step bigAction (fun _ -> async { decr count })
        let wBig =
            saga {
                for i in 1 .. 100000 do
                    let! _ = bigStep
                    ()
                let! _ = failStep
                return ()
            }
            |> Saga.run
        check "big result" (runSync wBig = Choice1Of2 (Error "err"))
        check "big count" (!count = 0)

        // 13. overlapping starts
        log.Clear()
        let overlappingAction =
            async {
                do! Async.Sleep 10
                return Ok 1
            }
        let overlappingUndo = async { do! Async.Sleep 10 }
        let overlapping =
            saga {
                let! _ = step overlappingAction (fun _ -> overlappingUndo)
                let! _ = failStep
                return 0
            }
            |> Saga.run
        let t1 = Async.StartAsTask overlapping
        let t2 = Async.StartAsTask overlapping
        t1.Wait(); t2.Wait()
        check "overlap results" (t1.Result = Error "err" && t2.Result = Error "err")

        // 14. nested saga belongs to outer
        log.Clear()
        let inner = saga {
            let! _ = s1
            let! _ = s2
            return 42
        }
        let wNested =
            saga {
                let! _ = stepLog log "outer" 0 None None None
                let! v = inner
                let! _ = s3
                let! _ = failStep
                return v
            }
            |> Saga.run
        check "nested result" (runSync wNested = Choice1Of2 (Error "err"))
        check "nested order" (List.ofSeq log = [
            "start:outer"; "start:s1"; "start:s2"; "start:s3"; "start:fail"
            "undoCall:s3"; "undoCallEffect:s3"; "undoEnd:s3"
            "undoCall:s2"; "undoCallEffect:s2"; "undoEnd:s2"
            "undoCall:s1"; "undoCallEffect:s1"; "undoEnd:s1"
            "undoCall:outer" ])

        printfn "SelfCheck passed %d checks" checks

do
    try SelfCheck.start()
    with e -> eprintfn "SELFCHECK ERROR: %O" e; raise e
