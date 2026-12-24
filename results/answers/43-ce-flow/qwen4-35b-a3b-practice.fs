module Solution

open System.Collections.Generic

// A single memory slot.  It stores a boxed value together with a flag telling
// whether a value has ever been written into it (so that `None` can be a
// legitimate stored value).
type Cell() =
    let mutable value : obj = null
    let mutable hasValue = false
    member _.TryGet() = if hasValue then Some value else None
    member _.Set(v : obj) = value <- v; hasValue <- true

// The memory provider handed to a flow while it is being run.
//  * `Get key`  returns the cell for `key` in the current scope, creating it
//                on first use.
//  * `Scope k`  returns a child provider for a nested binding site.
//  * `NextKey`  allocates the next binding-site key for the current step.  The
//                counter behind it is reset at the start of every step, so the
//                same binding site receives the same key on every step while
//                the cells themselves persist across steps.
type MemProvider =
    { Get : int -> Cell
      Scope : int -> MemProvider
      NextKey : unit -> int }

// A flow is a function from an input value and a memory provider to an output.
type Flow<'In, 'Out> = 'In -> MemProvider -> 'Out

type FlowBuilder() =
    member _.Return(value : 'T) : Flow<'a, 'T> = fun _ _ -> value

    member _.ReturnFrom(f : Flow<'a, 'T>) : Flow<'a, 'T> = f

    member _.Zero() : Flow<'a, 'T> = fun _ _ -> failwith "flow: Zero"

    member _.Delay(f : unit -> Flow<'a, 'T>) : Flow<'a, 'T> = f ()

    member _.Combine(a : Flow<'a, 'T>, b : Flow<'a, 'T>) : Flow<'a, 'T> =
        fun input provider ->
            a input provider |> ignore
            b input provider

    member _.Bind(f : Flow<'a, 'T>, k : 'T -> Flow<'a, 'b>) : Flow<'a, 'b> =
        fun input provider ->
            // Allocate a fresh binding-site key for this step.  Because the
            // counter is reset every step, the same `let!` line always gets the
            // same key, hence the same memory cell, across steps.
            let key = provider.NextKey()
            let scoped = provider.Scope key
            let t = f input scoped
            let rest = k t
            rest input provider

    member _.Run(f : Flow<'a, 'T>) : Flow<'a, 'T> = f

let flow = FlowBuilder()

// The flow that yields the current input value.
let input : Flow<'T, 'T> = fun x _ -> x

// `previous start value` is a flow that yields the value this line received in
// the previous step (or `start` on the first step) and then remembers `value`.
let previous (start : 'T) (value : 'T) : Flow<'a, 'T> =
    fun _ provider ->
        let cell = provider.Get 0
        let result =
            match cell.TryGet() with
            | Some v -> unbox<'T> v
            | None -> start
        cell.Set(box value)
        result

// `scan folder start value` is a flow that folds `folder` over every value this
// line has received so far (including the current one) and yields the new state.
let scan (folder : 'T -> 'T -> 'T) (start : 'T) (value : 'T) : Flow<'a, 'T> =
    fun _ provider ->
        let cell = provider.Get 0
        let oldState =
            match cell.TryGet() with
            | Some v -> unbox<'T> v
            | None -> start
        let newState = folder oldState value
        cell.Set(box newState)
        newState

// `run flow inputs` runs `flow` over `inputs`, returning one output per input.
// Every call starts from a clean memory, so concurrent/ repeated runs never
// interfere with each other.
let run (f : Flow<'In, 'Out>) (inputs : 'In list) : 'Out list =
    let store = Dictionary<int list, Cell>()
    let counter = ref 0
    let rec makeProvider (path : int list) : MemProvider =
        { Get = fun key ->
              let full = key :: path
              match store.TryGetValue full with
              | true, c -> c
              | false, _ ->
                  let c = Cell()
                  store.[full] <- c
                  c
          Scope = fun siteKey -> makeProvider (siteKey :: path)
          NextKey = fun () ->
              let k = !counter
              counter := k + 1
              k }
    let root = makeProvider []
    [ for x in inputs do
        counter := 0
        yield f x root ]
