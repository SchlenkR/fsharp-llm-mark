module Solution

open System.Collections.Generic

type Ctx =
    { mutable Input : obj
      Mem : Dictionary<int list, obj>
      mutable Counter : int
      Path : int list }

type Flow<'T> =
    { Run : Ctx -> 'T }

let input : Flow<'T> = { Run = fun ctx -> ctx.Input :?> 'T }

let previous (start : 'a) (value : 'a) : Flow<'a> =
    { Run = fun ctx ->
        let key = List.rev ctx.Path @ [ ctx.Counter ]
        ctx.Counter <- ctx.Counter + 1
        let out =
            match ctx.Mem.TryGetValue key with
            | true, v -> v :?> 'a
            | _ -> start
        ctx.Mem.[key] <- value
        out }

let scan (folder : 's -> 'a -> 's) (start : 's) (value : 'a) : Flow<'s> =
    { Run = fun ctx ->
        let key = List.rev ctx.Path @ [ ctx.Counter ]
        ctx.Counter <- ctx.Counter + 1
        let acc =
            match ctx.Mem.TryGetValue key with
            | true, v -> v :?> 's
            | _ -> start
        let acc' = folder acc value
        ctx.Mem.[key] <- acc'
        acc' }

type FlowBuilder() =
    member _.Bind(f : Flow<'a>, g : 'a -> Flow<'b>) : Flow<'b> =
        { Run = fun ctx ->
            let k = ctx.Counter
            ctx.Counter <- k + 1
            let inner = { ctx with Path = k :: ctx.Path; Counter = 0 }
            let v = f.Run inner
            (g v).Run ctx }
    member _.Return(v : 'b) : Flow<'b> = { Run = fun _ -> v }
    member _.ReturnFrom(f : Flow<'b>) : Flow<'b> = f

let flow = FlowBuilder()

let run (f : Flow<'T>) (inputs : 'i list) : 'T list =
    let ctx =
        { Input = Unchecked.defaultof<obj>
          Mem = Dictionary<int list, obj>()
          Counter = 0
          Path = [] }
    inputs
    |> List.map (fun i ->
        ctx.Input <- box i
        ctx.Counter <- 0
        f.Run ctx)
