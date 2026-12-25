open System.Collections.Concurrent
open System.Threading
open System.Threading.Tasks

exception Offline of string

/// A load that ends only when the test says so.
let controlled () =
    let started = ConcurrentQueue<string>()
    let answers = ConcurrentDictionary<string * int, TaskCompletionSource<string>>()
    let answer key number = answers.GetOrAdd((key, number), fun _ -> TaskCompletionSource<string>(TaskCreationOptions.RunContinuationsAsynchronously))

    let load key =
        async {
            let number = lock started (fun () -> started.Enqueue key; started |> Seq.filter ((=) key) |> Seq.length)
            let! value = Async.AwaitTask (answer key number).Task
            do! Async.Sleep 1
            return value
        }

    load, answer, fun () -> List.ofSeq started

let start work = Async.StartAsTask work
let finish (work: Task<'a>) = if work.Wait 3000 then work.Result else failwith "The call does not end"

let failure (work: Task<'a>) =
    try
        if work.Wait 3000 then failwith "Expected an exception" else failwith "The call does not end"
    with :? AggregateException as error -> error.GetBaseException()

let eventually condition = if not (SpinWait.SpinUntil((fun () -> condition ()), 3000)) then failwith "Nothing happens"

equal 5 (Contract.sum ["ab"; "abc"] |> start |> finish)

// One load for many calls, running or finished.
do
    let load, answer, started = controlled ()
    let loader = Loader.create load
    let work = Loader.get "a" loader
    Thread.Sleep 30
    equal [] (started ())
    let calls = List.init 5 (fun _ -> start work)
    eventually (fun () -> not (started ()).IsEmpty)
    let other = start (Loader.get "b" loader)
    (answer "b" 1).SetResult "B"
    equal "B" (finish other)
    equal true (calls |> List.forall (fun call -> not call.IsCompleted))
    (answer "a" 1).SetResult "A"
    equal ["A"; "A"; "A"; "A"; "A"] (List.map finish calls)
    equal "A" (finish (start work))
    equal ["a"; "b"] (started ())

// The LLM does not see the checks from here on.

// A failure reaches all callers and is not kept.
do
    let load, answer, started = controlled ()
    let loader = Loader.create load
    let first, second = start (Loader.get "a" loader), start (Loader.get "a" loader)
    eventually (fun () -> not (started ()).IsEmpty)
    (answer "a" 1).SetException(Offline "a")
    equal (Offline "a", Offline "a") (failure first, failure second)
    (answer "a" 2).SetResult "again"
    equal "again" (finish (start (Loader.get "a" loader)))
    equal ["a"; "a"] (started ())

// load may also throw before it returns an Async.
do
    let calls = ref 0
    let loader = Loader.create (fun key -> calls.Value <- calls.Value + 1; if calls.Value = 1 then raise (Offline key) else async { return key })
    equal (Offline "k") (failure (start (Loader.get "k" loader)))
    equal "k" (finish (start (Loader.get "k" loader)))

// Cancelling one call ends only this call.
do
    let load, answer, started = controlled ()
    let loader = Loader.create load
    use source = new CancellationTokenSource()
    let cancelled = Async.StartAsTask(Loader.get "a" loader, cancellationToken = source.Token)
    eventually (fun () -> not (started ()).IsEmpty)
    let waiting = start (Loader.get "a" loader)
    source.Cancel()
    eventually (fun () -> cancelled.IsCompleted)
    equal false (cancelled.Status = TaskStatus.RanToCompletion)
    equal false waiting.IsCompleted
    (answer "a" 1).SetResult "A"
    equal ("A", "A") (finish waiting, finish (start (Loader.get "a" loader)))
    equal ["a"] (started ())

// Many threads, few keys. null is a value like any other.
do
    let count = ref 0
    let loader = Loader.create (fun (_: int) -> async { do! Async.Sleep 5
                                                        Interlocked.Increment count |> ignore
                                                        return (null: string) })
    let answers = List.init 400 (fun index -> async { do! Async.SwitchToThreadPool()
                                                      return! Loader.get (index % 4) loader }) |> Async.Parallel |> start |> finish
    equal (400, 4) (answers |> Array.filter isNull |> Array.length, count.Value)

// The caller sees the exception itself, and the same Async asks again after a failure.
do
    let calls = ref 0
    let loader = Loader.create (fun key -> async { return if Interlocked.Increment calls = 1 then raise (Offline key) else key })
    let work = Loader.get "k" loader

    match Async.RunSynchronously(Async.Catch work, 5000) with
    | Choice2Of2 error -> equal (Offline "k") error
    | Choice1Of2 value -> failwithf "Expected an exception, got %s" value

    equal ("k", 2) (finish (start work), calls.Value)
