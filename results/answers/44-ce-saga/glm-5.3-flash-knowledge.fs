module Solution

open System

type private Ctx() =
    let undos = ResizeArray<Async<unit>>()
    member _.Mark() : int = undos.Count
    member _.Push(undo: Async<unit>) : unit = undos.Add undo
    member _.UnwindTo(mark: int) : Async<unit> =
        async {
            for i = undos.Count - 1 downto mark do
                do! undos[i]
            if undos.Count > mark then
                undos.RemoveRange(mark, undos.Count - mark)
        }

type Saga<'a,'e> = private Saga of (Ctx -> Async<Result<'a,'e>>)

let private runWith (ctx: Ctx) (saga: Saga<'a,'e>) : Async<Result<'a,'e>> =
    match saga with
    | Saga body -> body ctx

type SagaBuilder() =

    member _.Return(x: 'a) : Saga<'a,'e> =
        Saga fun _ -> async { return Ok x }

    member _.ReturnFrom(s: Saga<'a,'e>) : Saga<'a,'e> = s

    member _.Zero() : Saga<unit,'e> =
        Saga fun _ -> async { return Ok () }

    member _.Delay(f: unit -> Saga<'a,'e>) : Saga<'a,'e> =
        Saga fun ctx -> runWith ctx (f ())

    member _.Run(s: Saga<'a,'e>) : Saga<'a,'e> = s

    member _.Bind(s: Saga<'x,'e>, f: 'x -> Saga<'a,'e>) : Saga<'a,'e> =
        Saga fun ctx ->
            async {
                let! r = runWith ctx s
                match r with
                | Ok x -> return! runWith ctx (f x)
                | Error e -> return Error e
            }

    member _.For(xs: seq<'x>, f: 'x -> Saga<unit,'e>) : Saga<unit,'e> =
        Saga fun ctx ->
            async {
                use en = xs.GetEnumerator()
                let mutable result = Ok ()
                let mutable stop = false
                while not stop && en.MoveNext() do
                    let! r = runWith ctx (f en.Current)
                    match r with
                    | Ok () -> ()
                    | Error e ->
                        result <- Error e
                        stop <- true
                return result
            }

    member _.While(cond: unit -> bool, body: Saga<unit,'e>) : Saga<unit,'e> =
        Saga fun ctx ->
            async {
                let mutable result = Ok ()
                let mutable go = true
                while go do
                    if cond() then
                        let! r = runWith ctx body
                        match r with
                        | Ok () -> ()
                        | Error e ->
                            result <- Error e
                            go <- false
                    else
                        go <- false
                return result
            }

    member _.TryWith(body: Saga<'a,'e>, handler: exn -> Saga<'a,'e>) : Saga<'a,'e> =
        Saga fun ctx ->
            async {
                let mark = ctx.Mark()
                try
                    return! runWith ctx body
                with ex ->
                    do! ctx.UnwindTo mark
                    return! runWith ctx (handler ex)
            }

    member _.TryFinally(body: Saga<'a,'e>, compensation: unit -> unit) : Saga<'a,'e> =
        Saga fun ctx ->
            async {
                try
                    return! runWith ctx body
                finally
                    compensation ()
            }

    member _.IfThenElse(cond: bool, thenS: Saga<'a,'e>, elseS: Saga<'a,'e>) : Saga<'a,'e> =
        Saga fun ctx -> if cond then runWith ctx thenS else runWith ctx elseS

let saga = SagaBuilder()

let step (action: Async<Result<'a,'e>>) (undo: 'a -> Async<unit>) : Saga<'a,'e> =
    Saga fun ctx ->
        async {
            let! r = action
            match r with
            | Ok v ->
                ctx.Push(undo v)
                return Ok v
            | Error e -> return Error e
        }

let run (sagaValue: Saga<'a,'e>) : Async<Result<'a,'e>> =
    async {
        let ctx = Ctx()
        try
            let! r = runWith ctx sagaValue
            match r with
            | Ok _ -> return r
            | Error e ->
                do! ctx.UnwindTo 0
                return Error e
        with ex ->
            do! ctx.UnwindTo 0
            return raise ex
    }
