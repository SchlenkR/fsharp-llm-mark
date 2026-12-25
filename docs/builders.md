# Building F# computation expressions

Source: https://github.com/dotnet/docs at 614ef6a1052b01e4e81a1b110b114eba76548fc4. License: MIT (guide for this benchmark), CC BY 4.0, Microsoft and contributors (other chapters).

## Guide

# Writing F# computation expression builders

Source: https://github.com/dotnet/fsharp at 7587a559a95d5bb04e9e6344f8a229591c5fc246 (tag v15.2.403). License: MIT, .NET Foundation and contributors.

This guide was written for this benchmark. It describes F# 10 as compiled by the .NET SDK 10.0.403. Later versions differ in some points.

How the statements were checked:

- Every F# block was compiled and run with this SDK, in a Debug build. Later blocks use the definitions of earlier ones. `// =>` shows the value of the expression on its line. `// prints` shows what it prints, one item per line. `// error` and `// warning` mark a line for which the compiler reports this code. `// ->` shows the calls the compiler makes from the block above, compared by quotation.
- The table in chapter 3 was checked by leaving out each method once. Other statements, such as error codes in the text, were checked with separate samples.
- Statements that were read in the source name the function in square brackets. Without a file name it is in [CheckComputationExpressions.fs](https://github.com/dotnet/fsharp/blob/7587a559a95d5bb04e9e6344f8a229591c5fc246/src/Compiler/Checking/Expressions/CheckComputationExpressions.fs).

Background: the F# language specification, section Computation Expressions, and the RFCs [FS-1063](https://github.com/fsharp/fslang-design/blob/main/FSharp-5.0/FS-1063-support-letbang-andbang-for-applicative-functors.md) (`and!`), [FS-1056](https://github.com/fsharp/fslang-design/blob/main/FSharp-6.0/FS-1056-allow-custom-operation-overloads.md) (overloaded operations), [FS-1069](https://github.com/fsharp/fslang-design/blob/main/FSharp-4.7/FS-1069-implicit-yields.md) (implicit yield), [FS-1098](https://github.com/fsharp/fslang-design/blob/main/FSharp-6.0/FS-1098-inline-if-lambda.md) (`InlineIfLambda`) and [FS-1330](https://github.com/fsharp/fslang-design/blob/main/FSharp-10.0/FS-1330-support-tailcalls-in-computation-expressions.md) (tail calls).

## 1. What a builder is

A builder is an ordinary object. For `builder { ... }` the compiler rewrites the block into calls of methods of this object. It looks for the methods by name. There is no interface to implement, and no method is required in general. A block may use exactly the syntax for which the methods exist.

This builder works with estimates of working time. An estimate is a value together with the days it takes to get it.

```fsharp
type Estimate<'a> = { Value: 'a; Days: int }

type EstimateBuilder() =
    member _.Return(value: 'a) = { Value = value; Days = 0 }

    member _.Bind(first: Estimate<'a>, next: 'a -> Estimate<'b>) =
        let second = next first.Value
        { second with Days = first.Days + second.Days }

let estimate = EstimateBuilder()
let takes days value = { Value = value; Days = days }

let house = estimate {
    let! walls = takes 20 "walls"
    let! roof = takes 5 "roof"
    return $"{walls} and {roof}"
}

house // => { Value = "walls and roof"; Days = 25 }
```

The block is the same as this expression. Each `let!` turns the rest of the block into a function. That function is the second argument of `Bind`.

```fsharp
let sameHouse =
    estimate.Bind(takes 20 "walls", fun walls ->
        estimate.Bind(takes 5 "roof", fun roof ->
            estimate.Return $"{walls} and {roof}"))

sameHouse // => house
```

Three consequences:

- The calls are checked like calls you have written yourself. Overloads, generic methods, optional parameters and extension members all work.
- `Bind` decides what `let!` means. It may call `next` once, never, several times or later.
- The methods take a tuple, not curried arguments. The names and their order in the tuple are fixed: the source first, the function second.

## 2. Choose the type first

Write down the type of a block before you write a method. All methods follow from it. Ask what a finished block is:

| A block is | Type, for example | Consequence |
|---|---|---|
| a value with something added | `{ Value: 'a; Days: int }` | It is computed at once. `Bind` calls `next` directly. |
| work to be done later | `Job of (Machine -> 'a)` | Building it must run nothing. Every method returns a new function and does its work inside of it. |
| a collection or a sum of parts | `{ Sum: float; Count: int }` | There is no `Bind`. `Yield` makes one part, `Combine` joins two, `Zero` is no part. |
| a description that can be read before it runs | `{ Keys: string list; Read: ... }` | There is no `Bind`, because a function cannot be looked into. Use `BindReturn` and `MergeSources`. |
| settings that are changed step by step | `int`, a record | Custom operations take the state and return the new one. |

Then answer these questions:

- **Is the type inside the block the type of the result?** If not, use an internal type and convert it in `Run`. The mean of numbers is a single number, but two means cannot be combined. A sum and a count can.
- **Does the block need an input when it runs?** Then the type is a function of this input. A wrapper such as `Job of (Machine -> 'a)` gives clearer errors than a bare function type.
- **Can a step stop the block?** Then every method that runs several steps must look at the result of each one: `Bind`, `Combine`, `While` and `For`.
- **Does something have to be remembered from step to step, or collected on the way?** Then it is part of the type: the function takes the old state and returns the new one with the value. `Bind` passes on what the source and the rest of the block have left.

Write the signatures with `M<'a>` replaced by your type:

```text
Return      'a -> M<'a>
ReturnFrom  M<'a> -> M<'a>
Bind        M<'a> * ('a -> M<'b>) -> M<'b>
BindReturn  M<'a> * ('a -> 'b) -> M<'b>
MergeSources  M<'a> * M<'b> -> M<'a * 'b>
Zero        unit -> M<unit>
Delay       (unit -> M<'a>) -> D<'a>          D is your choice, see chapter 5
Run         D<'a> -> anything
Combine     M<unit> * D<'a> -> M<'a>
While       (unit -> bool) * D<unit> -> M<unit>
For         seq<'a> * ('a -> M<unit>) -> M<unit>
TryWith     D<'a> * (exn -> M<'a>) -> M<'a>
TryFinally  D<'a> * (unit -> unit) -> M<'a>
Using       'r * ('r -> M<'a>) -> M<'a>       with 'r :> IDisposable
```

For a type without a result value, such as a sum of parts, all of these are just `M`: `Yield: 'a -> M`, `Zero: unit -> M`, `Combine: M * D -> M`, `For: seq<'a> * ('a -> M) -> M`.

These signatures are conventions. The compiler only checks that the calls type check.

## 3. Which methods the syntax needs

The first column is a complete block, "then" stands for a new line. The methods in the second column are enough to compile it, and each of them is needed.

| Block | Methods | Remark |
|---|---|---|
| `return 1` | `Return` | |
| `return! m` | `ReturnFrom` | `ReturnFromFinal` is preferred at the end of a block, see chapter 6 |
| `yield 1` | `Yield` | |
| `yield! m` | `YieldFrom` | |
| `let! x = m in return x` | `Bind`, `Return` | |
| `let! x = m in return x` | `BindReturn` | Replaces both when only a `return` follows, see chapter 7 |
| `do! done'` then `return 1` | `Bind`, `Return` | The same as `let! () = done'` |
| `do! done'` | `Bind`, `Return` | A final `do!` ends with `return ()` |
| `do! done'` | `Bind`, `Zero` | Without `Return` it ends with `Zero()` |
| `match! m with _ -> return 1` | `Bind`, `Return` | Never uses `BindReturn` |
| `use x = resource in return 1` | `Using`, `Return` | |
| `use! x = opened in return 1` | `Bind`, `Using`, `Return` | |
| `if ready then return 1` | `Return`, `Zero` | Both must have the same type, see chapter 5 |
| `if ready then return 1 else return 2` | `Return` | |
| `work ()` then `return 1` | `Return` | `work ()` stays an ordinary call |
| `work ()` | `Zero` | |
| `return 1` then `return 2` | `Return`, `Combine`, `Delay` | |
| `if ready then return 1` then `return 2` | `Return`, `Combine`, `Delay`, `Zero` | |
| `for x in xs do yield x` | `For`, `Yield` | Also `for x = 1 to 3 do`, which passes a sequence |
| `while more () do work ()` | `While`, `Delay`, `Zero` | |
| `while! flag do work ()` | `Bind`, `While`, `Delay`, `Zero` | |
| `try return 1 with _ -> return 2` | `TryWith`, `Delay`, `Return` | |
| `try return 1 finally work ()` | `TryFinally`, `Delay`, `Return` | |
| `1` then `2` | `Yield`, `Combine`, `Delay` | Values without `yield`, see chapter 9 |

`let! ... and! ...` needs `MergeSources` and one of `Bind` or `BindReturn`. Chapter 7 has the details. An empty block `b { }` needs `Zero`.

`let`, `match`, `if ... else` and ordinary statements need no method of their own.

If a method is missing, the error is FS0708 at the keyword: "This control construct may only be used if the computation expression builder defines a 'Combine' method". For `and!` it is FS3343. The check looks for the name only, including inherited and accessible extension members [`hasBuilderMethod`]. A wrong signature is reported later as a type error in the block.

```fsharp
type Tiny() =
    member _.Return(value: 'a) = Some value

let twice = Tiny() {
    return 1
    return 2 // error FS0708
}
```

## 4. The translation

In these blocks `b` has the methods of the table except `BindReturn` and `MergeSources`. `m`, `n` and `k` are of type `M<int>`. The compiler wraps the whole block once: `b.Run(b.Delay(fun () -> ...))`. It leaves out `Run` or `Delay` if the builder does not have the method. The calls to `Run` are left out below.

```fsharp
b { let! x = m
    let y = x + 1
    return f y }
// -> b.Delay(fun () -> b.Bind(m, fun x -> let y = x + 1 in b.Return(f y)))

b { if ready then return 1
    return 2 }
// -> b.Delay(fun () -> b.Combine((if ready then b.Return 1 else b.Zero()), b.Delay(fun () -> b.Return 2)))

b { work ()
    for x in xs do
        yield x
    yield 7 }
// -> b.Delay(fun () -> (work (); b.Combine(b.For(xs, fun x -> b.Yield x), b.Delay(fun () -> b.Yield 7))))

b { while more () do
        do! done' }
// -> b.Delay(fun () -> b.While((fun () -> more ()), b.Delay(fun () -> b.Bind(done', fun () -> b.Return()))))

b { try
        return! m
    finally
        work () }
// -> b.Delay(fun () -> b.TryFinally(b.Delay(fun () -> b.ReturnFrom m), fun () -> work ()))

b { use! x = opened
    return 1 }
// -> b.Delay(fun () -> b.Bind(opened, fun x -> b.Using(x, fun x -> b.Return 1)))
```

Points that are easy to miss:

- `Combine` gets the first part as it is, but the second part through `Delay`. So do the bodies of `While`, `TryWith` and `TryFinally`. The bodies of `Bind`, `For` and `Using` are functions already and get no `Delay`.
- `Combine` nests to the right: the second part contains the whole rest, with its own calls of `Combine`.
- `Combine` is only used after `if`, `match`, `for`, `while`, `try`, `return` or `yield`. After `let!`, `do!` and `use` the rest is inside the function, and after an ordinary statement there is only a `;`.
- In `try ... with`, exceptions that match no pattern are thrown again with their original stack trace. The compiler adds this [`PatternMatchCompilation.fs`, `Throw`]. `TryWith` need not do it.
- `match` keeps its form. Each branch is translated on its own.

To see the translation of your own builder, give it `member _.Quote() = ()` and a `Run` that takes an `Expr<...>`. The compiler then passes the calls as a quotation. It never calls `Quote`, only its existence counts [`TcComputationExpression`].

## 5. When the code runs: Delay, Run, Zero, Combine

`Delay` is the most important decision after the type. It receives a function with a part of the block. Its result type can be anything. Whatever it returns is what `Run`, `Combine`, `While`, `TryWith` and `TryFinally` receive. There are three usual designs.

**A. Run at once.** `Delay(body) = body ()`. A part is already evaluated when `Combine` or `TryWith` gets it. This is fine for collections and other values without side effects. It is wrong for everything that has to control the body: `TryWith` comes too late, `While` sees one result instead of a body, and `Combine` cannot skip the second part.

```fsharp
type AtOnce() =
    member _.Return(value: 'a) = value
    member _.Delay(body: unit -> 'a) = body ()
    member _.TryWith(body: 'a, handler: exn -> 'a) =
        try body with error -> handler error

let atOnce = AtOnce()

let escapes () = atOnce {
    try
        return failwith "broken"
    with _ ->
        return 0
}

(try escapes () with error -> error.Message.Length) // => 6
```

The handler of the block never ran. The exception was thrown while the argument `body` was computed.

**B. Keep the function, run the block once.** `Delay(body) = body` and `Run(body) = body ()`. The parts are functions of type `unit -> M<'a>`. The block runs immediately, once, and all control flow works. Choose this if `M<'a>` is a plain value.

```fsharp
type Once() =
    member _.Return(value: 'a) = value
    member _.Zero() = ()
    member _.Delay(body: unit -> 'a) = body
    member _.Run(body: unit -> 'a) = body ()
    member _.Combine((), rest: unit -> 'a) = rest ()
    member _.TryWith(body: unit -> 'a, handler: exn -> 'a) =
        try body () with error -> handler error

let once = Once()

let handled = once { try return failwith "broken" with _ -> return 0 }
handled // => 0
```

With design B, `Combine`, `While`, `TryWith` and `TryFinally` must accept `unit -> M<'a>`, not `M<'a>`. If `Run` is forgotten, the value of the block is a function.

**C. Build a description, run it later.** `Delay` wraps the function in your type, so that `D<'a>` is `M<'a>`: `Delay(body) = Job(fun machine -> Job.run machine (body ()))`. Nothing runs until somebody runs the value, and everything runs again each time. `body ()` must be called inside of the new function. If it is called outside, building the block already runs its first statements. Without `Delay` the same happens, because then the block is not wrapped at all.

```fsharp
type Machine = { Name: string }
type Job<'a> = Job of (Machine -> 'a)

module Job =
    let run machine (Job work) = work machine

type JobBuilder() =
    member _.Return(value: 'a) = Job(fun _ -> value)
    member _.ReturnFrom(job: Job<'a>) = job
    member _.Zero() = Job(fun _ -> ())

    member _.Bind(job: Job<'a>, next: 'a -> Job<'b>) =
        Job(fun machine -> Job.run machine (next (Job.run machine job)))

    member _.Delay(body: unit -> Job<'a>) =
        Job(fun machine -> Job.run machine (body ()))

    member _.Combine(first: Job<unit>, rest: Job<'a>) =
        Job(fun machine ->
            Job.run machine first
            Job.run machine rest)

let job = JobBuilder()
let say text = Job(fun machine -> printfn "%s %s" machine.Name text)
let lathe = { Name = "lathe" }

let greeting excited = job {
    printfn "start"
    do! say "hello"
    if excited then
        do! say "again"
    printfn "end"
    return 1
}

greeting true // prints nothing
Job.run lathe (greeting false) // prints start, lathe hello, end
Job.run lathe (greeting true) // prints start, lathe hello, lathe again, end
```

**Zero** is the value of "nothing here": the missing `else`, a block that ends with a statement, an empty block. For blocks with a result it should be `M<unit>`. This is why `if ready then return 1` without `else` is a type error in most builders: one branch is `M<int>`, the other is `M<unit>`. That is correct.

**Combine** joins a finished part and the rest. The first part has no result of interest, so its type is `M<unit>`. A frequent misunderstanding is that `return` leaves the block. It does not. It makes a value, and what follows is still combined with it:

```fsharp
let early = job {
    if true then
        return 1 // error FS0001
    return 2
}
```

Write `if ... then return 1 else return 2`. The rest of the block goes into the `else` branch.

**Mutable variables.** `let mutable` is allowed in a block, also across `let!`. The compiler moves the variable to the heap if a function captures it. In design C the variable is created anew in every run, because it is inside of `Delay`. State that belongs to one run must never be a field of the builder or be created while the block is built. The builder object is shared by all blocks.

```fsharp
let counted = job {
    let mutable steps = 0
    steps <- steps + 1
    do! say "works"
    steps <- steps + 1
    return steps
}

Job.run lathe counted + Job.run lathe counted // => 4
```

## 6. Loops, exceptions and resources

These members complete the job builder. Each one builds a new `Job` and does everything inside of it. Normally they belong into the type. They are an extension here only to continue the example.

```fsharp
type JobBuilder with
    member _.While(condition: unit -> bool, body: Job<unit>) =
        Job(fun machine ->
            while condition () do
                Job.run machine body)

    member _.For(items: seq<'a>, body: 'a -> Job<unit>) =
        Job(fun machine ->
            for item in items do
                Job.run machine (body item))

    member _.TryWith(body: Job<'a>, handler: exn -> Job<'a>) =
        Job(fun machine ->
            try Job.run machine body
            with error -> Job.run machine (handler error))

    member _.TryFinally(body: Job<'a>, cleanup: unit -> unit) =
        Job(fun machine ->
            try Job.run machine body
            finally cleanup ())

    member _.Using(resource: 'r, body: 'r -> Job<'a>) =
        Job(fun machine ->
            use _ = resource :> System.IDisposable
            Job.run machine (body resource))

let tool name =
    { new System.IDisposable with
        member _.Dispose() = printfn "close %s" name }

let shift = job {
    try
        use drill = tool "drill"
        use saw = tool "saw"
        for piece in 1..2 do
            do! say $"piece {piece}"
        failwith "jammed"
    with error ->
        do! say error.Message
    do! say "done"
}

Job.run lathe shift // prints lathe piece 1, lathe piece 2, close saw, close drill, lathe jammed, lathe done
```

**Order of disposal.** The last resource is closed first. All resources of the `try` body are closed before the handler runs. This follows from the nesting of the `Using` calls, if `Using` disposes after the body has run.

**The most frequent mistake in `Using`** is to dispose when the block is built instead of when it has run. If the type stands for work to be done later, `body resource` only returns the work. This version closes the tool too early:

```fsharp
type HastyBuilder() =
    inherit JobBuilder()
    member _.Using(resource: 'r, body: 'r -> Job<'a>) =
        use _ = resource :> System.IDisposable
        body resource

let hasty = HastyBuilder()

Job.run lathe (hasty { use drill = tool "drill" in do! say "drills" }) // prints close drill, lathe drills
```

The same mistake exists for `TryWith` and `TryFinally`. The `try` must surround the call that runs the work.

A second mistake is to call `body resource` before the `try` begins. Then an exception in the first statement of the body leaves the resource open. Put the call of `body` inside, as above. The same is true for `body item` in `For` and for `handler error`.

**Loops and the stack.** Use a real `while` or `for` loop if your type allows it. The textbook version of `While` calls itself through `Bind`:

```text
member b.While(condition, body) =
    if condition () then b.Bind(body, fun () -> b.While(condition, body)) else b.Zero()
```

For a function type such as `Job` every round then adds stack frames. In a separate test this version ran 100,000 rounds in an optimized build. In a Debug build, where the compiler makes no tail calls, the stack overflowed. `async` has its own protection against this, so there the recursive form is safe. If a round can stop the loop, keep a mutable flag inside of the function and test it in the loop condition.

**For** receives a sequence. Your method has to dispose the enumerator, and `for ... in` does. Accept `seq<'a>`, then lists, arrays and ranges all work.

**Types that wrap `async`.** Build each method from the method of `async` with the same name: `async.Delay`, `async.Combine`, `async.While`, `async.For`, `async.TryWith`, `async.TryFinally`, `async.Using`. They run nothing when called, dispose at the right time, and keep cancellation working. What to know about them:

```fsharp
open System

let door name = { new IDisposable with member _.Dispose() = printfn "close %s" name }

let visit = async {
    try
        use front = door "front"
        use! back = async.Return(door "back")
        failwith "alarm"
    with error ->
        printfn "%s" error.Message
}

Async.RunSynchronously visit // prints close back, close front, alarm
```

- Cancellation runs `use` and `finally`, but not `with`.
- The cleanup of `TryFinally` is a plain `unit -> unit`. Cleanup that is itself asynchronous does not fit into it. It needs a function of your own that catches the exception, runs the cleanup, and throws the exception again.
- `async` accepts only `IDisposable` in `use`. `task` also accepts a type that has only `IAsyncDisposable`, and waits for the cleanup.
- In a handler, `reraise ()` is error FS0413, because the handler is a function. `raise error` loses the original stack trace in `task` and in your own builders, but not in `async`. `System.Runtime.ExceptionServices.ExceptionDispatchInfo.Throw error` keeps it everywhere. It returns `unit`, so a value of the right type must follow.

**`use!`** needs a single name or `_` on the left. A pattern such as a tuple is error FS1228. It cannot be combined with `and!` (FS3345).

**`ReturnFromFinal` and `YieldFromFinal`** are optional. In F# 10 the compiler prefers them to `ReturnFrom` and `YieldFrom` when `return!` or `yield!` is the last step of a block. It also uses them for a final `do!`, instead of `Bind`. A builder can use this to replace the running work instead of nesting it. Most builders do not need them. According to the documentation of Microsoft, F# 11 changes the rule for `do!`.

## 7. Independent steps: and!, MergeSources, BindReturn

`let! a = x` followed by `let! b = y` says that `y` may depend on `a`. `let! a = x and! b = y` says that the two are independent. Only the second form lets a builder see both sources before it continues. It can then run them at the same time, or report the problems of both.

```fsharp
type EstimateBuilder with
    member _.MergeSources(left: Estimate<'a>, right: Estimate<'b>) =
        { Value = left.Value, right.Value
          Days = max left.Days right.Days }

let kitchen = estimate {
    let! cupboards = takes 6 "cupboards"
    and! tiles = takes 4 "tiles"
    and! lamp = takes 1 "lamp"
    let! cleaning = takes 2 "cleaning"
    return [cupboards; tiles; lamp; cleaning]
}

kitchen.Days // => 8
```

`MergeSources` for two sources is enough for any number of `and!`. The compiler nests the calls to the right and takes the nested tuple apart. In the next blocks `p` has all methods of `b` and also `BindReturn` and `MergeSources`. `q` has `Bind2` and `Bind2Return` in addition.

```fsharp
p { let! x = m
    and! y = n
    and! z = k
    return x + y + z }
// -> p.Delay(fun () -> p.BindReturn(p.MergeSources(m, p.MergeSources(n, k)), fun (x, (y, z)) -> x + y + z))

q { let! x = m
    and! y = n
    return x + y }
// -> q.Delay(fun () -> q.Bind2Return(m, n, fun (x, y) -> x + y))
```

The compiler tries these in turn for N sources [`TryTranslateComputationExpression`, case `ExprAsLetBang`]:

1. `Bind{N}Return`, for example `Bind2Return`, if only a simple `return` follows.
2. `Bind{N}`.
3. `MergeSources`, and `MergeSources3`, `MergeSources4` and so on up to the first missing number, together with `Bind` or `BindReturn`.

`Bind{N}` helps only for exactly N sources. The numbered methods only save tuples. A missing `MergeSources` is error FS3343. The built-in `async` has no `MergeSources`, so `and!` does not work in `async`. It works in `task`.

**`BindReturn`** is `map`: it gets the plain function without `return`. The compiler uses it when nothing but a result follows the `let!` [`convertSimpleReturnToExpr`]:

- `return`, also after `let` and ordinary statements,
- `if ... else` or `match` in which every branch is such a `return`,
- a final `do!`.

An `if` without `else`, a `match!`, a `return!` or any other step leads to `Bind`.

```fsharp
p { let! x = m
    let y = x + 1
    if y > 3 then return y else return 0 }
// -> p.Delay(fun () -> p.BindReturn(m, fun x -> let y = x + 1 in if y > 3 then y else 0))
```

`BindReturn(m, f)` must therefore mean the same as `Bind(m, fun x -> Return(f x))`. Otherwise a block changes its meaning when somebody adds an `else`.

**Without `Bind`.** A builder with only `BindReturn` and `MergeSources` allows one group of independent sources and a `return`. The block can be inspected before it runs, because no source depends on a value. This one knows which settings a program needs before it reads any:

```fsharp
type Needs<'a> = { Keys: string list; Read: Map<string, string> -> 'a }

type NeedsBuilder() =
    member _.BindReturn(source: Needs<'a>, convert: 'a -> 'b) =
        { Keys = source.Keys; Read = source.Read >> convert }

    member _.MergeSources(left: Needs<'a>, right: Needs<'b>) =
        { Keys = left.Keys @ right.Keys
          Read = fun settings -> left.Read settings, right.Read settings }

let needs = NeedsBuilder()
let key name = { Keys = [name]; Read = Map.find name }

let address = needs {
    let! host = key "host"
    and! port = key "port"
    return $"{host}:{port}"
}

address.Keys // => ["host"; "port"]
address.Read(Map ["host", "db"; "port", "5432"]) // => "db:5432"
```

A second `let!` after the first is error FS0708 here.

**Collecting errors.** `Bind` cannot collect the errors of two steps. If the first step fails, there is no value for `next`, so the second step does not even exist yet. `MergeSources` has both. Four cases have to be handled: both succeeded, only the left failed, only the right failed, both failed. Only in the last case are errors joined, left before right. Then the order is also correct for three and more sources, because the calls nest to the right. The error type must be something that can be joined, such as a list, not a single error.

Keep `Bind` as it is, so that it stops at the first failure. The author of a block then chooses with `let!` or `and!`. If sources are work to be done later, `MergeSources` must run both of them in every case, also after the left one has failed.

## 8. Several source types: Source

A builder often has to accept more than its own type after `let!`. You could overload `Bind`. It is simpler to add `Source`. The compiler then passes every source through it, and all other methods see one type only.

`Source` is called for the right side of `let!`, `and!`, `do!`, `use!`, `match!` and `while!`, for `return!` and `yield!`, and for the sequence of `for` [`mkSourceExprConditional`]. It is not called for `use` and `return`.

```fsharp
type LookupBuilder() =
    member _.Source(lookup: Lazy<'a option>) = lookup
    member _.Return(value: 'a) = lazy Some value
    member _.Bind(lookup: Lazy<'a option>, next: 'a -> Lazy<'b option>) =
        lazy (lookup.Value |> Option.bind (fun value -> (next value).Value))

[<AutoOpen>]
module LookupSources =
    type LookupBuilder with
        member _.Source(always: Lazy<'a>) = lazy Some always.Value
        member _.Source(known: 'a option) = lazy known

let lookup = LookupBuilder()

let total = lookup {
    let! price = lazy (Some 20)
    let! amount = lazy 3
    let! discount = Some 5
    return price * amount - discount
}

total.Value // => Some 55
```

**Why two of them are extension members.** `Lazy<'a option>` also fits `Lazy<'a>`, with `'a` being an option. If both are ordinary members, the compiler does not choose the more special one:

```fsharp
type Ambiguous() =
    member _.Source(lookup: Lazy<'a option>) = lookup
    member _.Source(always: Lazy<'a>) = lazy Some always.Value
    member _.Return(value: 'a) = lazy Some value
    member _.Bind(lookup: Lazy<'a option>, next: 'a -> Lazy<'b option>) = next lookup.Value.Value

let unclear = Ambiguous() {
    let! price = lazy (Some 20) // error FS0041
    return price
}
```

An ordinary member wins against an extension member if both fit. Among extension members the one from the module opened last wins. So make the special case an ordinary member and the general case an extension member. For more than two levels use several modules, opened from the least to the most special one.

The module with the extensions must be open where the block is written. `[<AutoOpen>]` does this for users of the enclosing module or namespace.

**`Source` also applies to `for`.** If you add `Source` to a builder with `For`, you must add an overload for sequences. The overload can return the sequence unchanged: `member _.Source(items: seq<'a>) = items`. Otherwise every `for` in existing blocks stops compiling (FS0001).

## 9. Blocks that collect: Yield, Combine, implicit yield

In builders for lists, texts, trees and sums every line contributes a part. They have `Yield` instead of `Return` and no `Bind`. If a builder has `Yield`, `Combine` and `Delay`, the word `yield` can be left out.

```fsharp
type Total = { Sum: float; Count: int }

type MeanBuilder(digits: int) =
    member _.Yield(value: float) = { Sum = value; Count = 1 }
    member _.Yield(value: int) = { Sum = float value; Count = 1 }
    member _.YieldFrom(values: seq<float>) =
        let values = List.ofSeq values
        { Sum = List.sum values; Count = values.Length }
    member _.Zero() = { Sum = 0.0; Count = 0 }
    member _.Combine(first, rest) = { Sum = first.Sum + rest.Sum; Count = first.Count + rest.Count }
    member _.Delay(body: unit -> Total) = body ()
    member mean.For(items: seq<'a>, body: 'a -> Total) =
        items |> Seq.fold (fun total item -> mean.Combine(total, body item)) (mean.Zero())
    member _.Run(total) = System.Math.Round(total.Sum / float total.Count, digits)

let mean digits = MeanBuilder digits

let grade bonus = mean 1 {
    2
    3.5
    if bonus then
        1
    for test in 1..2 do
        printfn "test %i" test
        float test + 0.5
    yield! [4.0; 4.0]
}

grade false // => 2.9
grade true // => 2.6
```

What this shows:

- **Overloads of `Yield`** accept different types and convert them to the one internal type. Do the same if a block should accept both single parts and finished blocks of another builder. A type without a matching overload is error FS0041.
- **`Run`** turns the internal type into the result. Without the internal type an empty part and the number 0 could not be told apart. A finished block has the result type. To put it into another block of the same kind, `Yield` or `YieldFrom` must accept the result type.
- **`Delay`** may use design A here, because the parts have no side effects that need control.
- **A builder can have parameters.** `mean 1 { ... }` calls a function that returns a builder. Any expression may stand before the brace.
- `Combine` should be cheap for a small first part and a large rest, because it nests to the right. `first @ rest` on lists is fine there. The `For` above does the opposite, it adds small parts to a growing total. For lists use `List.collect` or build a mutable collection.

**The rule for implicit yield** [`TcComputationExpression`, `TcExprSequentialOrImplicitYield` in `CheckExpressions.fs`]. An expression that stands alone on a line is checked first. If its type is `unit`, it is a statement. Otherwise it is passed to `Yield`. This is why `printfn` above is not a part. It also means that a part cannot be of type `unit`.

Implicit yield is switched off for the whole block as soon as one `yield` or `->` appears anywhere in it. `yield!` does not switch it off. Mixed blocks compile, but lose values, with only a warning:

```fsharp
let mixed = mean 1 {
    2 // warning FS0020
    yield 4
}

mixed // => 4.0
```

**`if` in such a block** still needs `Zero`. `match` does not, but every branch must give a part. An empty branch is written `()`. That is a statement, so it becomes `Zero()`.

**Lines that look like commands.** For a block such as `mean`, you can define ordinary functions that return parts, `let twice value = { Sum = 2.0 * value; Count = 2 }`, and give `Yield` an overload for them. Lines like `twice 3.0` then work in every position: in `if`, `for`, `match`, and before or after `let`. Custom operations look the same but do not have this freedom, as the next chapter shows.

## 10. Custom operations

`[<CustomOperation "name">]` on a method makes `name` a keyword of the block. The method gets the state so far as its first argument, then the arguments written after the keyword. It returns the new state.

```fsharp
type CalcBuilder() =
    member _.Yield(_: 'a) = 0
    member _.Zero() = 0

    [<CustomOperation "plus">]
    member _.Plus(state: int, value: int) = state + value

    [<CustomOperation "times">]
    member _.Times(state: int, value: int) = state * value

    [<CustomOperation "negate">]
    member _.Negate(state: int) = -state

let calc = CalcBuilder()

let result = calc {
    plus 2
    times 5
    negate
}

result // => -10
result // => calc.Negate(calc.Times(calc.Plus(calc.Yield(), 2), 5))
```

The first operation gets the result of `Yield(())`. So `Yield` provides the start value. It should ignore its argument and take any type, because the argument changes when there are `let` lines (see below). Arguments are separated by spaces, although the method takes a tuple. An operation with only the state is written as a bare word. A wrong number of arguments is error FS3099. An infix expression needs parentheses: `plus (1 + 2)`.

Inside the block the name is reserved. A value of the same name cannot be used there (FS3095).

### Operations are applied to the block, not to the line

Look at the calls again: the state is passed from the outside. Therefore the rest of the syntax behaves differently around operations. In the next blocks, `o` has `Yield`, `Return`, `Bind`, `Zero`, `For` and some operations. `op` is a plain one.

```fsharp
o { op 1
    op 2 }
// -> o.Op(o.Op(o.Yield(), 1), 2)

o { for x in m do
    op 1 }
// -> o.Op(o.For(m, fun x -> o.Yield x), 1)

o { let! x = m
    op 1 }
// -> o.Op(o.Bind(m, fun x -> o.Yield x), 1)

o { let x = 5
    op 1 }
// -> o.Op((let x = 5 in o.Yield x), 1)

o { op 1
    return 3 }
// -> o.For(o.Op(o.Yield(), 1), fun () -> o.Return 3)

o { if ready then op 1 }
// -> o.Op((if ready then o.Yield() else o.Zero()), 1)
```

- **After `for` and `let!`** the operation is not inside the loop. The loop is finished first, its body being `Yield` of the variables. Then the operation is applied to the whole.
- **After `let`** the variable is not in scope for the argument, because the argument stands outside of the `let`. This gives FS0039. The remedy is `ProjectionParameter`.
- **Something else after an operation**, such as `let`, `return` or `for`, needs a `For` that takes the state: `For(state, fun () -> rest)`.
- **After `if`** the operation is applied always, whether the condition holds or not. This is only accepted without `else` and as the last step of a block. There is no warning:

```fsharp
calc { if false then plus 5 } // => 5
```

Everywhere else an operation inside `if`, `match`, `use`, `try`, or before `;` in a nested part is error FS3086.

```fsharp
let conditional = calc {
    if true then plus 5 // error FS3086
    times 2
}
```

```fsharp
let scoped = calc {
    let n = 3
    plus n // error FS0039
}
```

So decide early. If users need `if`, `match` or `for` around the lines, use functions and implicit yield (chapter 9). Custom operations are good for flat sequences of steps and for query-like blocks.

### The variable space

The compiler keeps a list of all names bound so far by `for`, `let!`, `and!` and `let`, the variable space. Before the first operation it calls `Yield` with these names: `Yield(())` for none, `Yield x` for one, `Yield((x, y))` for two. Two attributes work with it.

- `[<ProjectionParameter>]` on a parameter turns the written argument into a function of the variable space. The user writes `x + y`, the method gets `fun (x, y) -> x + y`.
- `MaintainsVariableSpace = true` says that the names are still valid after the operation. The operation must then return a state with the same type of element as before. Without it, the names are gone after the operation.

The next type is a list of outcomes with weights.

```fsharp
type Odds<'a> = ('a * float) list

type OddsBuilder() =
    member _.Yield(value: 'a) : Odds<'a> = [value, 1.0]

    member _.For(odds: Odds<'a>, next: 'a -> Odds<'b>) : Odds<'b> =
        [ for value, weight in odds do
              for result, factor in next value do
                  result, weight * factor ]

    [<CustomOperation("weigh", MaintainsVariableSpace = true)>]
    member _.Weigh(odds: Odds<'a>, [<ProjectionParameter>] factor: 'a -> float) : Odds<'a> =
        [ for value, weight in odds -> value, weight * factor value ]

    [<CustomOperation "expect">]
    member _.Expect(odds: Odds<'a>, [<ProjectionParameter>] score: 'a -> float) =
        odds |> List.sumBy (fun (value, weight) -> weight * score value)

let odds = OddsBuilder()
let coin = [0, 0.5; 1, 0.5]

let average = odds {
    for a in coin do
    for b in coin do
    let sum = a + b
    weigh (if a = b then 1.5 else 0.5)
    expect (float sum)
}

average // => 1.0
```

Without `MaintainsVariableSpace`, `sum` would be unknown in `expect`. `Expect` ends the block with a `float`. An operation may change the type of the state in this way.

Below, `keep` maintains the names and `pick` does not. `into` names the result of an operation and starts a new variable space with it.

```fsharp
o { let! x = m
    let y = x + 1
    keep (x > y)
    pick (x + y) }
// -> o.Pick(o.Keep(o.Bind(m, fun x -> let y = x + 1 in o.Yield((x, y))), fun (x, y) -> x > y), fun (x, y) -> x + y)

o { for x in m do
    pick (x + 1) into y
    return y }
// -> o.For(o.Pick(o.For(m, fun x -> o.Yield x), fun x -> x + 1), fun y -> o.Return y)
```

### All options of the attribute

| Option | Meaning | Call |
|---|---|---|
| `MaintainsVariableSpace` | names stay valid, the block continues with `For` | `Op(state, arguments)` |
| `MaintainsVariableSpaceUsingBind` | the same, but starts with `Return` instead of `Yield` and continues with `Bind` | `Op(state, arguments)` |
| `AllowIntoPattern` | `op ... into name` is allowed, otherwise it is an error (FS3130) | `Op(state, arguments)` |
| `IsLikeZip` | `op y in other`, only after `for x in source do` | `Op(source, other, fun x y -> ...)` |
| `IsLikeJoin` | `op y in other on (key1 = key2)` | `Op(source, other, fun x -> key1, fun y -> key2, fun x y -> ...)` |
| `IsLikeGroupJoin` | `op y in other on (key1 = key2) into group` | `Op(source, other, fun x -> key1, fun y -> key2, fun x group -> ...)` |
| `JoinConditionWord` | the word instead of `on` | |

```fsharp
o { let! x = m
    note "seen"
    let! y = n
    return x + y }
// -> o.Bind(o.Note(o.Bind(m, fun x -> o.Return x), "seen"), fun x -> o.Bind(n, fun y -> o.Return(x + y)))

o { for x in m do
    meet y in n at (x = y)
    return x + y }
// -> o.For(o.Meet(m, n, (fun x -> x), (fun y -> y), fun x y -> (x, y)), fun (x, y) -> o.Return(x + y))
```

- `MaintainsVariableSpaceUsingBind` is for builders with `Bind` and `Return`, in which an operation stands between `let!` lines and changes the computation so far.
- In a join the compiler makes the functions. The parentheses after `on` are required, and the relation must be `=` or one of the nullable operators such as `=?`. The last function builds the variable space, so `Join` must return `M<'c>` for a function `'a -> 'b -> 'c`. For a group join the second argument of this function is the group. A join that directly follows the first `for` receives the source of this `for` itself, not the result of `For`.
- Setting `MaintainsVariableSpace` together with `MaintainsVariableSpaceUsingBind`, or two of the three `IsLike` options, is error FS3131.

### Overloads and optional arguments

An operation may be overloaded, and may have optional and `ParamArray` parameters. All overloads must have the same method name. Put the attribute with the same options on each of them. Without it on all, the compiler counts the arguments by the marked ones only.

## 11. Types, inference and extension members

- **Annotate the parameters of the builder**, for example `next: 'a -> M<'b>`. Errors then name your type.
- **Keep the order source, function.** The compiler checks the source first and then knows the type of the parameter of the function. This is why `x.Length` works after `let! x = ...` without annotation.
- **Prefer `Source` to overloads of `Bind`.** Overloads of `Bind` work if the type of the source is known. In a function with an unannotated parameter it is not, and the call is ambiguous (FS0041). With a single `Bind` the parameter type is inferred.
- **Annotations in blocks.** F# 10 accepts `let! x: int = source`, also for `and!` and `use!`, without parentheses.
- **Patterns.** `let!`, `and!` and `for` accept any pattern, for example `let! (x, _) = source`. An incomplete pattern gives warning FS0025 and an exception at run time. It does not call `Zero`.
- **Generic values.** A block without a function around it is a computed value. If its type stays generic, the compiler reports FS0030. Make it a function or add a type.
- **Extending a builder.** `type SomeBuilder with member ...` can add any method, also custom operations, to a builder from a library. They work wherever the module is open.
- **Speed.** Every `Bind` creates a function object. `inline` on the method and `[<InlineIfLambda>]` on its function parameters let the compiler remove it. The meaning stays the same. Do it only after measuring.

## 12. Errors and their causes

| Code | Typical cause | What to do |
|---|---|---|
| FS0708, FS3343 | The builder lacks a method for the syntax. Often `Combine` or `Delay` after an `if` or a loop, or `Zero` for an `if` without `else`. FS3343: `MergeSources` for `and!`. | Add the method, or open the module with the extension. |
| FS0001 at `return` in an `if` | More lines follow, and `Combine` expects `M<unit>`. | Put the rest into `else`. |
| FS0193 at an `if` without `else` | `Zero` is `M<unit>`, the branch is not. | Add `else`. |
| FS0193 at a part of the block | `Combine`, `While`, `TryWith` or `TryFinally` does not accept what `Delay` returns. | Use the type of `Delay` in all of them. |
| FS0041 | No overload fits, or two fit equally well. | Annotate the source, or move the general overload to an extension. |
| FS0020 (warning) | A value on its own line is dropped, because the block also has an explicit `yield`, or `Yield`, `Combine` or `Delay` is missing. | Use `yield` everywhere or nowhere. |
| FS0039 in the argument of an operation | The name was bound by `let` or `for` in the block. | `ProjectionParameter`, and `MaintainsVariableSpace` on the operations before. |
| FS3086 | A custom operation inside `if`, `match`, `use` or `try`. | Use functions and implicit yield instead. |
| FS3099 | Wrong number of arguments for an operation. | Separate them by spaces, put expressions in parentheses. |
| FS0792 | A line in the block starts with a parenthesis. | `let _ = (...)`, or remove the parentheses. |
| FS0748, FS0750 | `return` or `let!` inside a lambda or a nested expression. The block does not reach into functions. | Use `for` instead of `List.iter`, or a nested block. |

## 13. When not to write a builder

Readers of a block have to learn what `let!` means in it. Prefer functions if

- the steps need no names in between: `|>` with functions such as `Option.map` is shorter,
- a list expression does the job: it already has `if`, `for`, `match` and `yield!`, and the result can be passed to a function,
- the block only sets fields: `{ defaults with Port = 80 }` does that,
- the standard library has it: `seq`, `task`, `async`.

A builder pays off if several bound names are needed later in the block, if control flow must work inside of the effect, or if nested functions would hide the order of steps.

Write the functions first, `map`, `bind`, `combine`, `run`, in a module next to the type. The builder is then a thin layer over them, and other code can use them as well.

## 14. Checklist

1. Write down the type of a block, and the internal type if they differ.
2. Write three blocks as users should write them. Read the methods from the table in chapter 3.
3. Decide on `Delay`: at once, once, or on each run. Give `Combine`, `While`, `TryWith` and `TryFinally` its result type.
4. If the type stands for later work, building the block must run nothing. Test it with a `printfn` in the first line.
5. Run the same block twice. The second run must not see the first.
6. Let a step fail in the middle: at the first line, in a loop, after `use`. Count the calls of `Dispose`.
7. Test a loop with 100,000 rounds in a Debug build, an empty loop, and lines after a loop.
8. Test `if` without `else`.
9. Compare `BindReturn` with `Bind` and `Return`. The results must be equal.

## 15. Corrections to the documentation from Microsoft

The chapters from Microsoft are often read together with this guide. Some statements in them do not hold for F# 10. This guide is right where the two differ.

- The example for `and!` uses `async`. `async` has no `MergeSources`, so the example does not compile (FS3343). Use `task` or a builder of your own.
- `BindNReturn` is described with a function that returns `M<'U>`. The function returns a plain `'U`, as for `BindReturn`.
- `Quote` is described like a method that is called. It is never called, only its existence counts.
- Custom operations are said to need `Yield` and `For`. `For` is needed only if something other than an operation follows. With `MaintainsVariableSpaceUsingBind` they are `Return` and `Bind`.
- `match!` is called the only keyword that comes without a method of its own. `while!` is another one.
- In the `Eventually` example, `using` calls the body before the protection begins. If the first statement of the body throws, the resource stays open. Chapter 6 shows the safe order.
- `use` in `async` is said to dispose asynchronously. It calls `Dispose` and accepts only `IDisposable`.
- The rule that a final `do!` calls `Bind` and `Return` belongs to F# 11. In F# 10 it uses `ReturnFromFinal` if the builder has it. `reraise ()` in a handler belongs to a later version, too.

# Computation Expressions

Computation expressions in F# provide a convenient syntax for writing computations that can be sequenced and combined using control flow constructs and bindings. Depending on the kind of computation expression, they can be thought of as a way to express monads, monoids, monad transformers, and applicative functors. However, unlike other languages (such as *do-notation* in Haskell), they are not tied to a single abstraction, and do not rely on macros or other forms of metaprogramming to accomplish a convenient and context-sensitive syntax.

## Overview

Computations can take many forms. The most common form of computation is single-threaded execution, which is easy to understand and modify. However, not all forms of computation are as straightforward as single-threaded execution. Some examples include:

- Non-deterministic computations
- Asynchronous computations
- Effectful computations
- Generative computations

More generally, there are *context-sensitive* computations that you must perform in certain parts of an application. Writing context-sensitive code can be challenging, as it is easy to "leak" computations outside of a given context without abstractions to prevent you from doing so. These abstractions are often challenging to write by yourself, which is why F# has a generalized way to do so called **computation expressions**.

Computation expressions offer a uniform syntax and abstraction model for encoding context-sensitive computations.

Every computation expression is backed by a *builder* type. The builder type defines the operations that are available for the computation expression. See Creating a New Type of Computation Expression, which shows how to create a custom computation expression.

### Syntax overview

All computation expressions have the following form:

```fsharp
builder-expr { cexper }
```

In this form, `builder-expr` is the name of a builder type that defines the computation expression, and `cexper` is the expression body of the computation expression. For example, `async` computation expression code can look like this:

```fsharp
let fetchAndDownload url =
    async {
        let! data = downloadData url

        let processedData = processData data

        return processedData
    }
```

There is a special, additional syntax available within a computation expression, as shown in the previous example. The following expression forms are possible with computation expressions:

```fsharp
expr { let! ... }
expr { and! ... }
expr { do! ... }
expr { yield ... }
expr { yield! ... }
expr { return ... }
expr { return! ... }
expr { match! ... }
```

Each of these keywords, and other standard F# keywords are only available in a computation expression if they have been defined in the backing builder type. The only exception to this is `match!`, which is itself syntactic sugar for the use of `let!` followed by a pattern match on the result.

The builder type is an object that defines special methods that govern the way the fragments of the computation expression are combined; that is, its methods control how the computation expression behaves. Another way to describe a builder class is to say that it enables you to customize the operation of many F# constructs, such as loops and bindings.

### `let!`

The `let!` keyword binds the result of a call to another computation expression to a name:

```fsharp
let doThingsAsync url =
    async {
        let! data = getDataAsync url
        ...
    }
```

If you bind the call to a computation expression with `let`, you will not get the result of the computation expression. Instead, you will have bound the value of the *unrealized* call to that computation expression. Use `let!` to bind to the result.

`let!` is defined by the `Bind(x, f)` member on the builder type.

### `and!`

The `and!` keyword allows you to bind the results of multiple computation expression calls more efficiently. This keyword enables *applicative computation expressions*, which provide a different computational model from the standard monadic approach.

```fsharp
let doThingsAsync url =
    async {
        let! data = getDataAsync url
        and! moreData = getMoreDataAsync anotherUrl
        and! evenMoreData = getEvenMoreDataAsync someUrl
        ...
    }
```

Using a series of `let! ... let! ...` executes the computations sequentially, even if they are independent. In contrast, `let! ... and! ...` indicates that the computations are independent, allowing applicative combination. This independence allows computation expression authors to:

- Execute computations more efficiently.
- Can run computations in parallel.
- Accumulate results without unnecessary sequential dependencies.

The restriction is that computations combined with `and!` cannot depend on the results of previously bound values within the same `let!`/`and!` chain. This trade-off enables the performance benefits.

`and!` is defined primarily by the `MergeSources(x1, x2)` member on the builder type.

Optionally, `MergeSourcesN(x1, x2 ..., xN)` can be defined to reduce the number of tupling nodes, and `BindN(x1, x2 ..., xN, f)`, or `BindNReturn(x1, x2, ..., xN, f)` can be defined to bind computation expression results efficiently without tupling nodes.

For more information on applicative computation expressions, see Applicative Computation Expressions in F# 5 and [F# RFC FS-1063](https://github.com/fsharp/fslang-design/blob/main/FSharp-5.0/FS-1063-support-letbang-andbang-for-applicative-functors.md).

### `do!`

The `do!` keyword is for calling a computation expression that returns a `unit`-like type (defined by the `Zero` member on the builder):

```fsharp
let doThingsAsync data url =
    async {
        do! submitData data url
        ...
    }
```

For the async workflow, this type is `Async<unit>`. For other computation expressions, the type is likely to be `CExpType<unit>`.

`do!` is defined by the `Bind(x, f)` member on the builder type, where `f` produces a `unit`.

### `yield`

The `yield` keyword is for returning a value from the computation expression so that it can be consumed as an `System.Collections.Generic.IEnumerable`1`:

```fsharp
let squares =
    seq {
        for i in 1..10 do
            yield i * i
    }

for sq in squares do
    printfn $"%d{sq}"
```

In most cases, it can be omitted by callers. The most common way to omit `yield` is with the `->` operator:

```fsharp
let squares =
    seq {
        for i in 1..10 -> i * i
    }

for sq in squares do
    printfn $"%d{sq}"
```

For more complex expressions that might yield many different values, and perhaps conditionally, simply omitting the keyword can do:

```fsharp
let weekdays includeWeekend =
    seq {
        "Monday"
        "Tuesday"
        "Wednesday"
        "Thursday"
        "Friday"
        if includeWeekend then
            "Saturday"
            "Sunday"
    }
```

As with the yield keyword in C#, each element in the computation expression is yielded back as it is iterated.

`yield` is defined by the `Yield(x)` member on the builder type, where `x` is the item to yield back.

### `yield!`

The `yield!` keyword is for flattening a collection of values from a computation expression:

```fsharp
let squares =
    seq {
        for i in 1..3 -> i * i
    }

let cubes =
    seq {
        for i in 1..3 -> i * i * i
    }

let squaresAndCubes =
    seq {
        yield! squares
        yield! cubes
    }

printfn $"{squaresAndCubes}"  // Prints - 1; 4; 9; 1; 8; 27
```

When evaluated, the computation expression called by `yield!` will have its items yielded back one-by-one, flattening the result.

`yield!` is defined by the `YieldFrom(x)` member on the builder type, where `x` is a collection of values.

Unlike `yield`, `yield!` must be explicitly specified. Its behavior isn't implicit in computation expressions.

### `return`

The `return` keyword wraps a value in the type corresponding to the computation expression. Aside from computation expressions using `yield`, it is used to "complete" a computation expression:

```fsharp
let req = // 'req' is of type 'Async<data>'
    async {
        let! data = fetch url
        return data
    }

// 'result' is of type 'data'
let result = Async.RunSynchronously req
```

`return` is defined by the `Return(x)` member on the builder type, where `x` is the item to wrap. For `let! ... return` usage, `BindReturn(x, f)` can be used for improved performance.

### `return!`

The `return!` keyword realizes the value of a computation expression and wraps that result in the type corresponding to the computation expression:

```fsharp
let req = // 'req' is of type 'Async<data>'
    async {
        return! fetch url
    }

// 'result' is of type 'data'
let result = Async.RunSynchronously req
```

`return!` is defined by the `ReturnFrom(x)` member on the builder type, where `x` is another computation expression.

### `match!`

The `match!` keyword allows you to inline a call to another computation expression and pattern match on its result:

```fsharp
let doThingsAsync url =
    async {
        match! callService url with
        | Some data -> ...
        | None -> ...
    }
```

When calling a computation expression with `match!`, it will realize the result of the call like `let!`. This is often used when calling a computation expression where the result is an optional.

## Built-in computation expressions

The F# core library defines four built-in computation expressions: Sequence Expressions, Async expressions, Task expressions, and Query Expressions.

## Creating a New Type of Computation Expression

You can define the characteristics of your own computation expressions by creating a builder class and defining certain special methods on the class. The builder class can optionally define the methods as listed in the following table.

The following table describes methods that can be used in a workflow builder class.

| **Method** | **Typical signature(s)**         | **Description**                                         |
|------------|----------------------------------|---------------------------------------------------------|
| `Bind`     | `M<'T> * ('T -> M<'U>) -> M<'U>` | Called for `let!` and `do!` in computation expressions. |
|`BindN`|`(M<'T1> * M<'T2> * ... * M<'TN> * ('T1 * 'T2 ... * 'TN -> M<'U>)) -> M<'U>`|Called for efficient `let!` and `and!` in computation expressions without merging inputs.<br /><br />for example, `Bind3`, `Bind4`.|
|`Delay`|`(unit -> M<'T>) -> Delayed<'T>`|Wraps a computation expression as a function. `Delayed<'T>` can be any type, commonly `M<'T>` or `unit -> M<'T>` are used. The default implementation returns a `M<'T>`.|
|`Return`|`'T -> M<'T>`|Called for `return` in computation expressions.|
|`ReturnFrom`|`M<'T> -> M<'T>`|Called for `return!` in computation expressions.|
|`ReturnFromFinal`|`M<'T> -> M<'T>`|If present, called for `return!` and `do!` when in tail-call position.|
|`BindReturn`|`(M<'T1> * ('T1 -> 'T2)) -> M<'T2>`|Called for an efficient `let! ... return` in computation expressions.|
|`BindNReturn`|`(M<'T1> * M<'T2> * ... * M<'TN> * ('T1 * 'T2 ... * 'TN -> M<'U>)) -> M<'U>`|Called for efficient `let! ... and! ... return` in computation expressions without merging inputs.<br /><br />for example, `Bind3Return`, `Bind4Return`.|
|`MergeSources`|`(M<'T1> * M<'T2>) -> M<'T1 * 'T2>`|Called for `and!` in computation expressions.|
|`MergeSourcesN`|`(M<'T1> * M<'T2> * ... * M<'TN>) -> M<'T1 * 'T2 * ... * 'TN>`|Called for `and!` in computation expressions, but improves efficiency by reducing the number of tupling nodes.<br /><br />for example, `MergeSources3`, `MergeSources4`.|
|`Run`|`Delayed<'T> -> M<'T>` or<br /><br />`M<'T> -> 'T`|Executes a computation expression.|
|`Combine`|`M<'T> * Delayed<'T> -> M<'T>` or<br /><br />`M<unit> * M<'T> -> M<'T>`|Called for sequencing in computation expressions.|
|`For`|`seq<'T> * ('T -> M<'U>) -> M<'U>` or<br /><br />`seq<'T> * ('T -> M<'U>) -> seq<M<'U>>`|Called for `for...do` expressions in computation expressions.|
|`TryFinally`|`Delayed<'T> * (unit -> unit) -> M<'T>`|Called for `try...finally` expressions in computation expressions.|
|`TryWith`|`Delayed<'T> * (exn -> M<'T>) -> M<'T>`|Called for `try...with` expressions in computation expressions.|
|`Using`|`'T * ('T -> M<'U>) -> M<'U> when 'T :> IDisposable`|Called for `use` bindings in computation expressions.|
|`While`|`(unit -> bool) * Delayed<'T> -> M<'T>`or<br /><br />`(unit -> bool) * Delayed<unit> -> M<unit>`|Called for `while...do` expressions in computation expressions.|
|`Yield`|`'T -> M<'T>`|Called for `yield` expressions in computation expressions.|
|`YieldFrom`|`M<'T> -> M<'T>`|Called for `yield!` expressions in computation expressions.|
|`YieldFromFinal`|`M<'T> -> M<'T>`|If present, called for `yield!` when in tail-call position and in case of `do!` in tail-call position as a fallback for `ReturnFromFinal`|
|`Zero`|`unit -> M<'T>`|Called for empty `else` branches of `if...then` expressions in computation expressions.|
|`Quote`|`Quotations.Expr<'T> -> Quotations.Expr<'T>`|Indicates that the computation expression is passed to the `Run` member as a quotation. It translates all instances of a computation into a quotation.|

Many of the methods in a builder class use and return an `M<'T>` construct, which is typically a separately defined type that characterizes the kind of computations being combined, for example, `Async<'T>` for async expressions and `Seq<'T>` for sequence workflows. The signatures of these methods enable them to be combined and nested with each other, so that the workflow object returned from one construct can be passed to the next.

Many functions use the result of `Delay` as an argument: `Run`, `While`, `TryWith`, `TryFinally`, and `Combine`. The `Delayed<'T>` type is the return type of `Delay` and consequently the parameter to these functions. `Delayed<'T>` can be an arbitrary type that does not need to be related to `M<'T>`; commonly `M<'T>` or `(unit -> M<'T>)` are used. The default implementation is `M<'T>`. For a more in-depth look, see [Understanding the type constraints](https://fsharpforfunandprofit.com/posts/computation-expressions-builder-part3/#understanding-the-type-constraints).

The compiler, when it parses a computation expression, translates the expression into a series of nested function calls by using the methods in the preceding table and the code in the computation expression. The nested expression is of the following form:

```fsharp
builder.Run(builder.Delay(fun () -> {{ cexpr }}))
```

In the above code, the calls to `Run` and `Delay` are omitted if they are not defined in the computation expression builder class. The body of the computation expression, here denoted as `{{ cexpr }}`, is translated into further calls to the methods of the builder class. This process is defined recursively according to the translations in the following table. Code within double brackets `{{ ... }}` remains to be translated, `expr` represents an F# expression and `cexpr` represents a computation expression.

|Expression|Translation|
|----------|-----------|
|<code>{{ let binding in cexpr }}</code>|<code>let binding in {{ cexpr }}</code>|
|<code>{{ let! pattern = expr in cexpr }}</code>|<code>builder.Bind(expr, (fun pattern -> {{ cexpr }}))</code>|
|<code>{{ do! expr in cexpr }}</code>|<code>builder.Bind(expr, (fun () -> {{ cexpr }}))</code>|
|<code>{{ yield expr }}</code>|`builder.Yield(expr)`|
|<code>{{ yield! expr }}</code>|`builder.YieldFrom(expr)`|
|<code>{{ return expr }}</code>|`builder.Return(expr)`|
|<code>{{ return! expr }}</code>|`builder.ReturnFrom(expr)`|
|<code>{{ use pattern = expr in cexpr }}</code>|<code>builder.Using(expr, (fun pattern -> {{ cexpr }}))</code>|
|<code>{{ use! value = expr in cexpr }}</code>|<code>builder.Bind(expr, (fun value -> builder.Using(value, (fun value -> {{ cexpr }}))))</code>|
|<code>{{ if expr then cexpr0 }}</code>|<code>if expr then {{ cexpr0 }} else builder.Zero()</code>|
|<code>{{ if expr then cexpr0 else cexpr1 }}</code>|<code>if expr then {{ cexpr0 }} else {{ cexpr1 }}</code>|
|<code>{{ match expr with &#124; pattern_i -> cexpr_i }}</code>|<code>match expr with &#124; pattern_i -> {{ cexpr_i }}</code>|
|<code>{{ for pattern in enumerable-expr do cexpr }}</code>|<code>builder.For(enumerable-expr, (fun pattern -> {{ cexpr }}))</code>|
|<code>{{ for identifier = expr1 to expr2 do cexpr }}</code>|<code>builder.For([expr1..expr2], (fun identifier -> {{ cexpr }}))</code>|
|<code>{{ while expr do cexpr }}</code>|<code>builder.While(fun () -> expr, builder.Delay({{ cexpr }}))</code>|
|<code>{{ try cexpr with &#124; pattern_i -> expr_i }}</code>|<code>builder.TryWith(builder.Delay({{ cexpr }}), (fun value -> match value with &#124; pattern_i -> expr_i &#124; exn -> System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(exn).Throw()))</code>|
|<code>{{ try cexpr finally expr }}</code>|<code>builder.TryFinally(builder.Delay({{ cexpr }}), (fun () -> expr))</code>|
|<code>{{ cexpr1; cexpr2 }}</code>|<code>builder.Combine({{ cexpr1 }}, {{ cexpr2 }})</code>|
|<code>{{ other-expr; cexpr }}</code>|<code>expr; {{ cexpr }}</code>|
|<code>{{ other-expr }}</code>|`expr; builder.Zero()`|

In the previous table, `other-expr` describes an expression that is not otherwise listed in the table. A builder class does not need to implement all of the methods and support all of the translations listed in the previous table. Those constructs that are not implemented are not available in computation expressions of that type. For example, if you do not want to support the `use` keyword in your computation expressions, you can omit the definition of `Use` in your builder class.

The following code example shows a computation expression that encapsulates a computation as a series of steps that can be evaluated one step at a time. A discriminated union type, `OkOrException`, encodes the error state of the expression as evaluated so far. This code demonstrates several typical patterns that you can use in your computation expressions, such as boilerplate implementations of some of the builder methods.

```fsharp
/// Represents computations that can be run step by step
type Eventually<'T> =
    | Done of 'T
    | NotYetDone of (unit -> Eventually<'T>)

module Eventually =

    /// Bind a computation using 'func'.
    let rec bind func expr =
        match expr with
        | Done value -> func value
        | NotYetDone work -> NotYetDone (fun () -> bind func (work()))

    /// Return the final value
    let result value = Done value

    /// The catch for the computations. Stitch try/with throughout
    /// the computation, and return the overall result as an OkOrException.
    let rec catch expr =
        match expr with
        | Done value -> result (Ok value)
        | NotYetDone work ->
            NotYetDone (fun () ->
                let res = try Ok(work()) with | exn -> Error exn
                match res with
                | Ok cont -> catch cont // note, a tailcall
                | Error exn -> result (Error exn))

    /// The delay operator.
    let delay func = NotYetDone (fun () -> func())

    /// The stepping action for the computations.
    let step expr =
        match expr with
        | Done _ -> expr
        | NotYetDone func -> func ()

    /// The tryFinally operator.
    /// This is boilerplate in terms of "result", "catch", and "bind".
    let tryFinally expr compensation =
        catch (expr)
        |> bind (fun res ->
            compensation();
            match res with
            | Ok value -> result value
            | Error exn -> raise exn)

    /// The tryWith operator.
    /// This is boilerplate in terms of "result", "catch", and "bind".
    let tryWith exn handler =
        catch exn
        |> bind (function Ok value -> result value | Error exn -> handler exn)

    /// The whileLoop operator.
    /// This is boilerplate in terms of "result" and "bind".
    let rec whileLoop pred body =
        if pred() then body |> bind (fun _ -> whileLoop pred body)
        else result ()

    /// The sequential composition operator.
    /// This is boilerplate in terms of "result" and "bind".
    let combine expr1 expr2 =
        expr1 |> bind (fun () -> expr2)

    /// The using operator.
    /// This is boilerplate in terms of "tryFinally" and "Dispose".
    let using (resource: #System.IDisposable) func =
        tryFinally (func resource) (fun () -> resource.Dispose())

    /// The forLoop operator.
    /// This is boilerplate in terms of "catch", "result", and "bind".
    let forLoop (collection:seq<_>) func =
        let ie = collection.GetEnumerator()
        tryFinally
            (whileLoop
                (fun () -> ie.MoveNext())
                (delay (fun () -> let value = ie.Current in func value)))
            (fun () -> ie.Dispose())

/// The builder class.
type EventuallyBuilder() =
    member x.Bind(comp, func) = Eventually.bind func comp
    member x.Return(value) = Eventually.result value
    member x.ReturnFrom(value) = value
    member x.Combine(expr1, expr2) = Eventually.combine expr1 expr2
    member x.Delay(func) = Eventually.delay func
    member x.Zero() = Eventually.result ()
    member x.TryWith(expr, handler) = Eventually.tryWith expr handler
    member x.TryFinally(expr, compensation) = Eventually.tryFinally expr compensation
    member x.For(coll:seq<_>, func) = Eventually.forLoop coll func
    member x.Using(resource, expr) = Eventually.using resource expr

let eventually = new EventuallyBuilder()

let comp =
    eventually {
        for x in 1..2 do
            printfn $" x = %d{x}"
        return 3 + 4
    }

/// Try the remaining lines in F# interactive to see how this
/// computation expression works in practice.
let step x = Eventually.step x

// returns "NotYetDone <closure>"
comp |> step

// prints "x = 1"
// returns "NotYetDone <closure>"
comp |> step |> step

// prints "x = 1"
// prints "x = 2"
// returns "Done 7"
comp |> step |> step |> step |> step
```

A computation expression has an underlying type, which the expression returns. The underlying type may represent a computed result or a delayed computation that can be performed, or it may provide a way to iterate through some type of collection. In the previous example, the underlying type was `Eventually<_>`. For a sequence expression, the underlying type is `System.Collections.Generic.IEnumerable`1`. For a query expression, the underlying type is `System.Linq.IQueryable`. For an async expression, the underlying type is [`Async`](https://fsharp.github.io/fsharp-core-docs/reference/fsharp-control-fsharpasync-1.html). The `Async` object represents the work to be performed to compute the result. For example, you call [`Async.RunSynchronously`](https://fsharp.github.io/fsharp-core-docs/reference/fsharp-control-fsharpasync.html#RunSynchronously) to execute a computation and return the result.

## Custom Operations

You can define a custom operation on a computation expression and use a custom operation as an operator in a computation expression. For example, you can include a query operator in a query expression. When you define a custom operation, you must define the Yield and For methods in the computation expression. To define a custom operation, put it in a builder class for the computation expression, and then apply the [`CustomOperationAttribute`](https://fsharp.github.io/fsharp-core-docs/reference/fsharp-core-customoperationattribute.html). This attribute takes a string as an argument, which is the name to be used in a custom operation. This name comes into scope at the start of the opening curly brace of the computation expression. Therefore, you shouldn't use identifiers that have the same name as a custom operation in this block. For example, avoid the use of identifiers such as `all` or `last` in query expressions.

### Extending existing Builders with new Custom Operations

If you already have a builder class, its custom operations can be extended from outside of this builder class. Extensions must be declared in modules. Namespaces cannot contain extension members except in the same file and the same namespace declaration group where the type is defined.

The following example shows the extensions of the existing `FSharp.Linq.QueryBuilder` class.

```fsharp
open System
open FSharp.Linq

type QueryBuilder with

    [<CustomOperation>]
    member _.any (source: QuerySource<'T, 'Q>, predicate) =
        System.Linq.Enumerable.Any (source.Source, Func<_,_>(predicate))

    [<CustomOperation("singleSafe")>] // you can specify your own operation name in the constructor
    member _.singleOrDefault (source: QuerySource<'T, 'Q>, predicate) =
        System.Linq.Enumerable.SingleOrDefault (source.Source, Func<_,_>(predicate))
```

Custom operations can be overloaded. For more information, see [F# RFC FS-1056 - Allow overloads of custom keywords in computation expressions](https://github.com/fsharp/fslang-design/blob/main/FSharp-6.0/FS-1056-allow-custom-operation-overloads.md).

## Compiling computation expressions efficiently

F# computation expressions that suspend execution can be compiled to highly efficient state machines through careful use of a low-level feature called *resumable code*. Resumable code is documented in [F# RFC FS-1087](https://github.com/fsharp/fslang-design/blob/main/FSharp-6.0/FS-1087-resumable-code.md) and used for Task Expressions.

F# computation expressions that are synchronous (that is, they don't suspend execution) can alternatively be compiled to efficient state machines by using inline functions including the `InlineIfLambda` attribute. Examples are given in [F# RFC FS-1098](https://github.com/fsharp/fslang-design/blob/main/FSharp-6.0/FS-1098-inline-if-lambda.md).

List expressions, array expressions, and sequence expressions are given special treatment by the F# compiler to ensure generation of high-performance code.

## Tail operations in custom builders

For a custom builder, an explicit tail `return!` can use `ReturnFromFinal` and an explicit tail `yield!` can use `YieldFromFinal`, when the corresponding optional member exists. The ordinary `ReturnFrom` or `YieldFrom` remains the fallback.

Starting with F# 11, a final `do!` binds the operation and completes with unit instead of selecting a final-forwarding member. Normally it calls `Bind` then `Return(())`, or `Zero()` without `Return`. A `Zero` marked with `DefaultValue` takes precedence over `Return`. Binding optimizations such as `BindReturn` can still apply.

If your builder relied on the earlier behavior, supply binding and unit-completion methods. Use explicit `return!` or `yield!` only when you intend to forward the computation.

The distinction is observable in this builder:

```fsharp
type TraceBuilder() =
    member _.Return(value) =
        System.Console.WriteLine("Return")
        value
    member _.Zero() = ()
    member _.Bind(value, continuation) =
        System.Console.WriteLine("Bind")
        continuation value
    member _.ReturnFrom(value) =
        System.Console.WriteLine("ReturnFrom")
        value
    member _.ReturnFromFinal(value) =
        System.Console.WriteLine("ReturnFromFinal")
        value

let trace = TraceBuilder()
let forwarded = trace { return! 42 }
let completed = trace { do! () }
```

The output is:

```console
ReturnFromFinal
Bind
Return
```

A `let!` still requires a following body. For example, use `async { let! value = work in return value }`, not the incomplete `async { let! value = work }`.

## Rethrow from a computation expression

To log an error and preserve its original exception identity and stack, use `reraise ()` in a computation-expression `with` handler:

> Note:
> This is an F# 11.2 feature. In the .NET 11.0.100 SDK, enable `<LangVersion>preview</LangVersion>`.

```fsharp
open System
open System.IO
open System.Threading.Tasks

let readReport (logFailure: exn -> Task) path =
    task {
        try
            return! File.ReadAllTextAsync(path)
        with :? IOException as error ->
            do! logFailure error
            return reraise ()
    }
```

After the logger completes, `reraise` propagates the caught exception with its original throw-site information. If logging fails, its failure can replace the original. The nearest enclosing handler selects the exception; `raise error` doesn't preserve the stack in the same way.

Custom builders must infer the handler input as `exn`. The compiler uses `ExceptionDispatchInfo`, so dispatch frames can appear in the preserved stack.

## See also

- F# Language Reference
- Sequences
- Async expressions
- Task expressions
- Query Expressions
- [Series on Computation Expressions from F# for Fun and Profit](https://fsharpforfunandprofit.com/posts/computation-expressions-intro/)

# Async expressions

This article describes support in F# for async expressions. Async expressions provide one way of performing computations asynchronously, that is, without blocking execution of other work. For example, asynchronous computations can be used to write apps that have UIs that remain responsive to users as the application performs other work. The [F# Asynchronous Workflows programming model](https://www.microsoft.com/research/publication/the-f-asynchronous-programming-model) allows you to write functional programs while hiding the details of thread transition within a library.

Asynchronous code can also be authored using task expressions, which create .NET tasks directly. Using task expressions is preferred when interoperating extensively with .NET libraries that create or consume .NET tasks. When writing most asynchronous code in F#, F# async expressions are preferred because they are more succinct, more compositional, and avoid certain caveats associated with .NET tasks.

## Syntax

```fsharp
async { expression }
```

## Remarks

In the previous syntax, the computation represented by `expression` is set up to run asynchronously, that is, without blocking the current computation thread when asynchronous sleep operations, I/O, and other asynchronous operations are performed. The type of the expression is `Async<'T>`, where `'T` is the type returned by the expression when the `return` keyword is used.

The [`Async`](https://fsharp.github.io/fsharp-core-docs/reference/fsharp-control-fsharpasync.html) class provides methods that support several scenarios. The general approach is to create `Async` objects that represent the computation or computations that you want to run asynchronously, and then start these computations by using one of the triggering functions. The triggering you use depends on whether you want to use the current thread, a background thread, or a .NET task object. For example, to start an async computation on the current thread, you can use [`Async.StartImmediate`](https://fsharp.github.io/fsharp-core-docs/reference/fsharp-control-fsharpasync.html#StartImmediate). When you start an async computation from the UI thread, you do not block the main event loop that processes user actions such as keystrokes and mouse activity, so your application remains responsive.

## Asynchronous Binding by Using let!

In an async expression, some expressions and operations are synchronous, and some are asynchronous. When you call a method asynchronously, instead of an ordinary `let` binding, you use `let!`. The effect of `let!` is to enable execution to continue on other computations or threads as the computation is being performed. After the right side of the `let!` binding returns, the rest of the async expression resumes execution.

The following code shows the difference between `let` and `let!`. The line of code that uses `let` just creates an asynchronous computation as an object that you can run later by using, for example, `Async.StartImmediate` or [`Async.RunSynchronously`](https://fsharp.github.io/fsharp-core-docs/reference/fsharp-control-fsharpasync.html#RunSynchronously). The line of code that uses `let!` starts the computation and performs an asynchronous wait: the thread is suspended until the result is available, at which point execution continues.

```fsharp
// let just stores the result as an asynchronous operation.
let (result1 : Async<byte[]>) = stream.AsyncRead(bufferSize)
// let! completes the asynchronous operation and returns the data.
let! (result2 : byte[])  = stream.AsyncRead(bufferSize)
```

`let!` can only be used to await F# async computations [`Async<T>`](https://fsharp.github.io/fsharp-core-docs/reference/fsharp-control-fsharpasync.html) directly. You can await other kinds of asynchronous operations indirectly:

* .NET tasks, `System.Threading.Tasks.Task`1` and the non-generic `System.Threading.Tasks.Task`, by combining with `Async.AwaitTask`
* .NET value tasks, `System.Threading.Tasks.ValueTask`1` and the non-generic `System.Threading.Tasks.ValueTask`, by combining with `.AsTask()` and `Async.AwaitTask`
* Any object following the "GetAwaiter" pattern specified in [F# RFC FS-1097](https://github.com/fsharp/fslang-design/blob/main/FSharp-6.0/FS-1097-task-builder.md), by combining with `task { return! expr } |> Async.AwaitTask`.

## Control Flow

Async expressions can include control-flow constructs, such as `for .. in .. do`, `while .. do`, `try .. with ..`, `try .. finally ..`, `if .. then .. else`, and `if .. then ..`. These may, in turn, include further async constructs, with the exception of the `with` and `finally` handlers, which execute synchronously.

F# async expressions don't support asynchronous `try .. finally ..`. You can use a task expression for this case.

## `use` and `use!` bindings

Within async expressions, `use` bindings can bind to values of type `System.IDisposable`. For the latter, the disposal cleanup operation is executed asynchronously.

In addition to `let!`, you can use `use!` to perform asynchronous bindings. The difference between `let!` and `use!` is the same as the difference between `let` and `use`. For `use!`, the object is disposed of at the close of the current scope. Note that in the current release of F#, `use!` does not allow a value to be initialized to null, even though `use` does.

## Asynchronous Primitives

A method that performs a single asynchronous task and returns the result is called an *asynchronous primitive*, and these are designed specifically for use with `let!`. Several asynchronous primitives are defined in the F# core library. Two such methods for Web applications are defined in the module [`FSharp.Control.WebExtensions`](https://fsharp.github.io/fsharp-core-docs/reference/fsharp-control-webextensions.html): [`WebRequest.AsyncGetResponse`](https://fsharp.github.io/fsharp-core-docs/reference/fsharp-control-webextensions.html#AsyncGetResponse) and `System.Net.Http.HttpClient.GetStringAsync` (wrapped with `Async.AwaitTask` for compatibility with F#'s asynchronous model). Both primitives download data from a Web page, given a URL. `AsyncGetResponse` produces a `System.Net.WebResponse` object, and `GetStringAsync` produces a string that represents the HTML for a Web page.

Several primitives for asynchronous I/O operations are included in the [`FSharp.Control.CommonExtensions`](https://fsharp.github.io/fsharp-core-docs/reference/fsharp-control-commonextensions.html) module. These extension methods of the `System.IO.Stream` class are [`Stream.AsyncRead`](https://fsharp.github.io/fsharp-core-docs/reference/fsharp-control-commonextensions.html#AsyncRead) and [`Stream.AsyncWrite`](https://fsharp.github.io/fsharp-core-docs/reference/fsharp-control-commonextensions.html#AsyncWrite).

You can also write your own asynchronous primitives by defining a function or method whose body is an async expression.

To use asynchronous methods in the .NET Framework that are designed for other asynchronous models with the F# asynchronous programming model, you create a function that returns an F# `Async` object. The F# library has functions that make this easy to do.

One example of using async expressions is included here; there are many others in the documentation for the methods of the [Async class](https://fsharp.github.io/fsharp-core-docs/reference/fsharp-control-fsharpasync.html).

This example shows how to use async expressions to execute code in parallel.

In the following code example, a function `fetchAsync` gets the HTML text returned from a Web request. The `fetchAsync` function contains an asynchronous block of code. When a binding is made to the result of an asynchronous primitive, in this case [`AsyncDownloadString`](https://fsharp.github.io/fsharp-core-docs/reference/fsharp-control-webextensions.html#AsyncDownloadString), `let!` is used instead of `let`.

You use the function [`Async.RunSynchronously`](https://fsharp.github.io/fsharp-core-docs/reference/fsharp-control-fsharpasync.html#RunSynchronously) to execute an asynchronous operation and wait for its result. As an example, you can execute multiple asynchronous operations in parallel by using the [`Async.Parallel`](https://fsharp.github.io/fsharp-core-docs/reference/fsharp-control-fsharpasync.html#Parallel) function together with the `Async.RunSynchronously` function. The `Async.Parallel` function takes a list of the `Async` objects, sets up the code for each `Async` task object to run in parallel, and returns an `Async` object that represents the parallel computation. Just as for a single operation, you call `Async.RunSynchronously` to start the execution.

The `runAll` function launches three async expressions in parallel and waits until they have all completed.

```fsharp
open System.Net
open Microsoft.FSharp.Control.WebExtensions
open System.Net.Http

let urlList = [ "Microsoft.com", "http://www.microsoft.com/"
                "MSDN", "http://msdn.microsoft.com/"
                "Bing", "http://www.bing.com"
              ]

let fetchAsync(name, url:string) =
    async {
        try
            let uri = new System.Uri(url)
            let httpClient = new HttpClient()
            let! html = httpClient.GetStringAsync(uri) |> Async.AwaitTask
            printfn "Read %d characters for %s" html.Length name
        with
            | ex -> printfn "%s" (ex.Message);
    }

let runAll() =
    urlList
    |> Seq.map fetchAsync
    |> Async.Parallel
    |> Async.RunSynchronously
    |> ignore

runAll()
```

## See also

- Async programming in F#
- F# Language Reference
- Computation Expressions
- Task expressions
- [Control.Async Class](https://fsharp.github.io/fsharp-core-docs/reference/fsharp-control-fsharpasync.html)

# Task expressions

This article describes support in F# for task expressions, which are similar to async expressions but allow you to author .NET tasks directly. Like async expressions, task expressions execute code asynchronously, that is, without blocking execution of other work.

Asynchronous code is normally authored using async expressions. Using task expressions is preferred when interoperating extensively with .NET libraries that create or consume .NET tasks. Task expressions can also improve performance and the debugging experience. However, task expressions come with some limitations, which are described later in the article.

## Syntax

```fsharp
task { expression }
```

In the previous syntax, the computation represented by `expression` is set up to run as a .NET task. The task is started immediately after this code is executed and runs on the current thread until its first asynchronous operation is performed (for example, an asynchronous sleep, asynchronous I/O, or other primitive asynchronous operation). The type of the expression is `Task<'T>`, where `'T` is the type returned by the expression when the `return` keyword is used.

## Binding by using let!

In a task expression, some expressions and operations are synchronous, and some are asynchronous. When you await the result of an asynchronous operation, instead of an ordinary `let` binding, you use `let!`. The effect of `let!` is to enable execution to continue on other computations or threads as the computation is being performed. After the right side of the `let!` binding returns, the rest of the task resumes execution.

The following code shows the difference between `let` and `let!`. The line of code that uses `let` just creates a task as an object that you can await later by using, for example, `task.Wait()` or `task.Result`. The line of code that uses `let!` starts the task and awaits its result.

```fsharp
// let just stores the result as a task.
let (result1 : Task<int>) = stream.ReadAsync(buffer, offset, count, cancellationToken)
// let! completes the asynchronous operation and returns the data.
let! (result2 : int)  = stream.ReadAsync(buffer, offset, count, cancellationToken)
```

F# `task { }` expressions can await the following kinds of asynchronous operations:

* .NET tasks, `System.Threading.Tasks.Task`1` and the non-generic `System.Threading.Tasks.Task`.
* .NET value tasks, `System.Threading.Tasks.ValueTask`1` and the non-generic `System.Threading.Tasks.ValueTask`.
* F# async computations [`Async<T>`](https://fsharp.github.io/fsharp-core-docs/reference/fsharp-control-fsharpasync.html).
* Any object following the "GetAwaiter" pattern specified in [F# RFC FS-1097](https://github.com/fsharp/fslang-design/blob/main/FSharp-6.0/FS-1097-task-builder.md).

## `return` expressions

Within task expressions, `return expr` is used to return the result of a task.

## `return!` expressions

Within task expressions, `return! expr` is used to return the result of another task. It is equivalent to using `let!` and then immediately returning the result.

## Control flow

Task expressions can include the control-flow constructs `for .. in .. do`, `while .. do`, `try .. with ..`, `try .. finally ..`, `if .. then .. else`, and `if .. then ..`. These may in turn include further task constructs, except for the `with` and `finally` handlers, which execute synchronously. If you need an asynchronous `try .. finally ..`, use a `use` binding in combination with an object of type `IAsyncDisposable`.

## `use` and `use!` bindings

Within task expressions, `use` bindings can bind to values of type `System.IDisposable` or `System.IAsyncDisposable`. For the latter, the disposal cleanup operation is executed asynchronously.

In addition to `let!`, you can use `use!` to perform asynchronous bindings. The difference between `let!` and `use!` is the same as the difference between `let` and `use`. For `use!`, the object is disposed of at the close of the current scope. Note that in F# 6, `use!` does not allow a value to be initialized to null, even though `use` does.

```fsharp
open System
open System.IO
open System.Security.Cryptography
task {
    // use IDisposable
    use httpClient = new Net.Http.HttpClient()
    // use! Task<IDisposable>
    use! exampleDomain = httpClient.GetAsync "https://example.com/data.enc"

    // use IDisposable
    use aes = Aes.Create()
    aes.KeySize <- 256
    aes.GenerateIV()
    aes.GenerateKey()
    // do! Task
    do! File.WriteAllTextAsync("key.iv.txt", $"Key: {Convert.ToBase64String aes.Key}\nIV: {Convert.ToBase64String aes.IV}")

    // use IAsyncDisposable
    use outputStream = File.Create "secret.enc"
    // use IDisposable
    use encryptor = aes.CreateEncryptor()
    // use IAsyncDisposable
    use cryptoStream = new CryptoStream(outputStream, encryptor, CryptoStreamMode.Write)
    // do! Task
    do! exampleDomain.Content.CopyToAsync cryptoStream
}
```

## Value Tasks

Value tasks are structs used to avoid allocations in task-based programming. A value task is an ephemeral value that's turned into a real task by using `.AsTask()`.

To create a value task from a task expression, use `|> ValueTask<ReturnType>` or `|> ValueTask`. For example:

```fsharp
let makeTask() =
    task { return 1 }

makeTask() |> ValueTask<int>
```

## `and!` bindings (starting from F# 10)

Within task expressions, it is possible to concurrently await for multiple asynchronous operations (`Task<'T>`, `ValueTask<'T>`, `Async<'T>` etc). Compare:

```fsharp
// We'll wait for x to resolve and then for y to resolve. Overall execution time is sum of two execution times.
let getResultsSequentially() =
    task {
        let! x = getX()
        let! y = getY()
        return x, y
    }

// x and y will be awaited concurrently. Overall execution time is the time of the slowest operation.
let getResultsConcurrently() =
    task {
        let! x = getX()
        and! y = getY()
        return x, y
    }
```

## Adding cancellation tokens and cancellation checks

Unlike F# async expressions, task expressions do not implicitly pass a cancellation token and don't implicitly perform cancellation checks. If your code requires a cancellation token, you should specify the cancellation token as a parameter. For example:

```fsharp
open System.Threading

let someTaskCode (cancellationToken: CancellationToken) =
    task {
        cancellationToken.ThrowIfCancellationRequested()
        printfn $"continuing..."
    }
```

If you intend to correctly make your code cancelable, carefully check that you pass the cancellation token through to all .NET library operations that support cancellation. For example, `Stream.ReadAsync` has multiple overloads, one of which accepts a cancellation token. If you do not use this overload, that specific asynchronous read operation will not be cancelable.

## Bounded concurrency and result pipelines

To limit how many operations start at once, FSharp.Core 11 provides `Task.parallelLimit`. Pass factories that accept cancellation tokens, rather than tasks that have already started:

```fsharp
open System.IO
open System.Threading

let readFiles (paths: seq<string>) (ct: CancellationToken) =
    paths
    |> Seq.map (fun path ->
        fun token -> File.ReadAllTextAsync(path, token))
    |> Task.parallelLimit 4 ct
```

The result array retains input order. A failure requests cancellation of sibling work, and each operation must observe its token. `Task.sequential` runs factories one at a time; `Task.parallelDoLimit` and `Task.sequentialDo` return `unit` instead of an array.

For `Task.map`, `Task.bind`, and `Task.catch` result pipelines and matching Async/ValueTask helpers, see Async and task functions.

## Background tasks

By default, .NET tasks are scheduled using `System.Threading.SynchronizationContext.Current` if present. This allows tasks to serve as cooperative, interleaved agents executing on a user interface thread without blocking the UI. If not present, task continuations are scheduled to the .NET thread pool.

In practice, it's often desirable that library code that generates tasks ignores the synchronization context and instead always switches to the .NET thread pool, if necessary. You can achieve this using `backgroundTask { }`:

```fsharp
backgroundTask { expression }
```

A background task ignores any `SynchronizationContext.Current` in the following sense: if started on a thread with non-null `SynchronizationContext.Current`, it switches to a background thread in the thread pool using `Task.Run`. If started on a thread with null `SynchronizationContext.Current`, it executes on that same thread.

> Note:
> In practice, this means that calls to `ConfigureAwait(false)` are not typically needed in F# task code. Instead, tasks that are intended to run in the background should be authored using `backgroundTask { ... }`. Any outer task binding to a background task will resynchronize to the `SynchronizationContext.Current` on completion of the background task.

## Limitations of tasks regarding tailcalls

Unlike F# async expressions, task expressions do not support tailcalls. That is, when `return!` is executed, the current task is registered as awaiting the task whose result is being returned. This means that recursive functions and methods implemented using task expressions may create unbounded chains of tasks, and these may use unbounded stack or heap. For example, consider the following code:

```fsharp
let rec taskLoopBad (count: int) : Task<string> =
    task {
        if count = 0 then
            return "done!"
        else
            printfn $"looping..., count = {count}"
            return! taskLoopBad (count-1)
    }

let t = taskLoopBad 10000000
t.Wait()
```

This coding style should not be used with task expressions&mdash;it will create a chain of 10000000 tasks and cause a `StackOverflowException`. If an asynchronous operation is added on each loop invocation, the code will use an essentially unbounded heap. Consider switching this code to use an explicit loop, for example:

```fsharp
let taskLoopGood (count: int) : Task<string> =
    task {
        for i in count .. 1 do
            printfn $"looping... count = {count}"
        return "done!"
    }

let t = taskLoopGood 10000000
t.Wait()
```

If asynchronous tailcalls are required, use an F# async expression, which does support tailcalls. For example:

```fsharp
let rec asyncLoopGood (count: int) =
    async {
        if count = 0 then
            return "done!"
        else
            printfn $"looping..., count = {count}"
            return! asyncLoopGood (count-1)
    }

let t = asyncLoopGood 1000000 |> Async.StartAsTask
t.Wait()
```

## Task implementation

Tasks are implemented using Resumable Code, a new feature in F# 6. Tasks are compiled into "Resumable State Machines" by the F# compiler. These are described in detail in [the Resumable code RFC](https://github.com/fsharp/fslang-design/blob/main/FSharp-6.0/FS-1087-resumable-code.md), and in an [F# compiler community session](https://www.youtube.com/watch?v=GYi3ZMF8Pm0).

## Runtime async experiments

Builder authors can experiment with .NET runtime async. A compiler-generated state machine normally stores the state needed to continue after an await. With runtime async, the runtime pauses and resumes a specially marked method instead.

> Note:
> This prototype uses an F# 11.2 feature. In the .NET 11.0.100 SDK, enable `<LangVersion>preview</LangVersion>` with a compiler containing runtime-async support. It also needs runtime and reference assemblies exposing `MethodImplOptions.Async` and `System.Runtime.CompilerServices.AsyncHelpers.Await`. Reference assemblies describe the APIs at compile time; the running .NET runtime must implement the pause/resume behavior.

The example's verified component combination is:

| Component | Version or requirement |
|---|---|
| Compiler | The F# 11 compiler supplied by FSharp.Compiler.Service `43.13.101-rc2.26473.112`. |
| FSharp.Core | Package `11.0.101`, using `lib/net10.0/FSharp.Core.dll`. This build supplies `StateMachineHelpers.__runtimeAsyncReturn`; the `netstandard2.0` and `netstandard2.1` builds don't. |
| Project target | `net11.0`. |
| Runtime and reference assemblies | .NET `11.0.0`. |

These tested components aren't a single SDK distribution. .NET 10.0.12 exposes the reference APIs, but the pause/resume check fails on its runtime with `TypeLoadException`. Use the verified runtime/reference combination above; neither preview mode nor API presence supplies runtime support.

The following call site uses an application-defined builder to read a file asynchronously:

```fsharp
let readManifest (path: string) =
    runtimeTask {
        let! text = System.IO.File.ReadAllTextAsync path
        return text.Length
    }
```

The builder connects the computation expression to the runtime-async return intrinsic and await helper. It isn't a new built-in `task` builder:

```fsharp
open System.Threading.Tasks
open System.Runtime.CompilerServices
open Microsoft.FSharp.Core.CompilerServices

type RuntimeTaskBuilder() =
    member inline _.Delay([<InlineIfLambda>] code: unit -> 'T) = code
    member inline _.Run([<InlineIfLambda>] code: unit -> 'T) : Task<'T> =
        StateMachineHelpers.__runtimeAsyncReturn (code())
    member inline _.Return(value: 'T) = value
    member inline _.Bind(work: Task<'T>, [<InlineIfLambda>] next: 'T -> 'U) =
        next (AsyncHelpers.Await work)

let runtimeTask = RuntimeTaskBuilder()
```

`__runtimeAsyncReturn` marks the enclosing method for runtime async. Inside that method, `AsyncHelpers.Await` can suspend on unfinished work and return control to the caller, then resume with the result. It isn't a blocking `.Result` call.

The compiler checks supported suspension patterns; byrefs can't remain live across a suspension. The example only defines `Delay`, `Run`, `Return`, and one `Bind` overload, not a production builder with cancellation, loops, or asynchronous disposal.

Enable the F# 11.2 feature where the inline builder is defined and expanded. Callers of an already-compiled `readManifest` API don't need it. Ordinary `task` expressions retain their implementation. Use `AsyncHelpers.Await` only inside runtime-async methods; see the [runtime async specification](https://github.com/dotnet/runtime/blob/main/docs/design/specs/runtime-async.md).

The [complete sample project](https://github.com/dotnet/docs/blob/main/docs/fsharp/language-reference/snippets/task-expressions/RuntimeAsync.fsproj) includes a console entry point. From its directory, run `dotnet run -- manifest.txt` with compatible tooling and a file to read. A file containing exactly `manifest`, without a trailing newline, produces `8`. The console entry point blocks for completion; `readManifest` itself returns `Task<int>`.

## See also

- F# Language Reference
- Computation Expressions
- Async Expressions
- [Resumable State Machines - F# Compiler Community Session](https://www.youtube.com/watch?v=GYi3ZMF8Pm0)
- [Resumable Code - RFC FS-1087](https://github.com/fsharp/fslang-design/blob/main/FSharp-6.0/FS-1087-resumable-code.md)
- `System.Threading.Tasks.Task`
- `System.Threading.Tasks.Task`1`
- `System.Threading.Tasks.ValueTask`
- `System.Threading.Tasks.ValueTask`1`

# Sequences

A *sequence* is a logical series of elements all of one type. Sequences are particularly useful when you have a large, ordered collection of data but do not necessarily expect to use all of the elements. Individual sequence elements are computed only as required, so a sequence can provide better performance than a list in situations in which not all the elements are used. Sequences are represented by the `seq<'T>` type, which is an alias for `System.Collections.Generic.IEnumerable`1`. Therefore, any .NET type that implements `System.Collections.Generic.IEnumerable`1` interface can be used as a sequence. The [Seq module](https://fsharp.github.io/fsharp-core-docs/reference/fsharp-collections-seqmodule.html) provides support for manipulations involving sequences.

## Sequence Expressions

A *sequence expression* is an expression that evaluates to a sequence. Sequence expressions can take a number of forms. The simplest form specifies a range. For example, `seq { 1 .. 5 }` creates a sequence that contains five elements, including the endpoints 1 and 5. You can also specify an increment (or decrement) between two double periods. For example, the following code creates the sequence of multiples of 10.

```fsharp
// Sequence that has an increment.
seq { 0..10..100 }
```

Sequence expressions are made up of F# expressions that produce values of the sequence. You can also generate values programmatically:

```fsharp
seq { for i in 1..10 -> i * i }
```

The previous sample uses the `->` operator, which allows you to specify an expression whose value will become a part of the sequence. You can only use `->` if every part of the code that follows it returns a value.

Alternatively, you can specify the `do` keyword, with an optional `yield` that follows:

```fsharp
seq {
    for i in 1..10 do
        yield i * i
}

// The 'yield' is implicit and doesn't need to be specified in most cases.
seq {
    for i in 1..10 do
        i * i
}
```

The following code generates a list of coordinate pairs along with an index into an array that represents the grid. Note that the first `for` expression requires a `do` to be specified.

```fsharp
let (height, width) = (10, 10)

seq {
    for row in 0 .. width - 1 do
        for col in 0 .. height - 1 -> (row, col, row * width + col)
}
```

An `if` expression used in a sequence is a filter. For example, to generate a sequence of only prime numbers, assuming that you have a function `isprime` of type `int -> bool`, construct the sequence as follows.

```fsharp
seq {
    for n in 1..100 do
        if isprime n then
            n
}
```

As mentioned previously, `do` is required here because there is no `else` branch that goes with the `if`. If you try to use `->`, you'll get an error saying that not all branches return a value.

## The `yield!` keyword

Sometimes, you may wish to include a sequence of elements into another sequence. To include a sequence within another sequence, you'll need to use the `yield!` keyword:

```fsharp
// Repeats '1 2 3 4 5' ten times
seq {
    for _ in 1..10 do
        yield! seq { 1; 2; 3; 4; 5}
}
```

Another way of thinking of `yield!` is that it flattens an inner sequence and then includes that in the containing sequence.

When `yield!` is used in an expression, all other single values must use the `yield` keyword:

```fsharp
// Combine repeated values with their values
seq {
    for x in 1..10 do
        yield x
        yield! seq { for i in 1..x -> i}
}
```

The previous example will produce the value of `x` in addition to all values from `1` to `x` for each `x`.

## Examples

The first example uses a sequence expression that contains an iteration, a filter, and a yield to generate an array. This code prints a sequence of prime numbers between 1 and 100 to the console.

```fsharp
// Recursive isprime function.
let isprime n =
    let rec check i =
        i > n / 2 || (n % i <> 0 && check (i + 1))

    check 2

let aSequence =
    seq {
        for n in 1..100 do
            if isprime n then
                n
    }

for x in aSequence do
    printfn "%d" x
```

The following example creates a multiplication table that consists of tuples of three elements, each consisting of two factors and the product:

```fsharp
let multiplicationTable =
    seq {
        for i in 1..9 do
            for j in 1..9 -> (i, j, i * j)
    }
```

The following example demonstrates the use of `yield!` to combine individual sequences into a single final sequence. In this case, the sequences for each subtree in a binary tree are concatenated in a recursive function to produce the final sequence.

```fsharp
// Yield the values of a binary tree in a sequence.
type Tree<'a> =
    | Tree of 'a * Tree<'a> * Tree<'a>
    | Leaf of 'a

// inorder : Tree<'a> -> seq<'a>
let rec inorder tree =
    seq {
        match tree with
        | Tree(x, left, right) ->
            yield! inorder left
            yield x
            yield! inorder right
        | Leaf x -> yield x
    }

let mytree = Tree(6, Tree(2, Leaf(1), Leaf(3)), Leaf(9))
let seq1 = inorder mytree
printfn "%A" seq1
```

## Using Sequences

Sequences support many of the same functions as lists. Sequences also support operations such as grouping and counting by using key-generating functions. Sequences also support more diverse functions for extracting subsequences.

Many data types, such as lists, arrays, sets, and maps are implicitly sequences because they are enumerable collections. A function that takes a sequence as an argument works with any of the common F# data types, in addition to any .NET data type that implements `System.Collections.Generic.IEnumerable<'T>`. Contrast this to a function that takes a list as an argument, which can only take lists. The type `seq<'T>` is a type abbreviation for `IEnumerable<'T>`. This means that any type that implements the generic `System.Collections.Generic.IEnumerable<'T>`, which includes arrays, lists, sets, and maps in F#, and also most .NET collection types, is compatible with the `seq` type and can be used wherever a sequence is expected.

## Module Functions

The [Seq module](https://fsharp.github.io/fsharp-core-docs/reference/fsharp-collections-seqmodule.html) in the [FSharp.Collections namespace](https://fsharp.github.io/fsharp-core-docs/reference/fsharp-collections.html) contains functions for working with sequences. These functions work with lists, arrays, maps, and sets as well, because all of those types are enumerable, and therefore can be treated as sequences.

## Creating Sequences

You can create sequences by using sequence expressions, as described previously, or by using certain functions.

You can create an empty sequence by using [Seq.empty](https://fsharp.github.io/fsharp-core-docs/reference/fsharp-collections-seqmodule.html#empty), or you can create a sequence of just one specified element by using [Seq.singleton](https://fsharp.github.io/fsharp-core-docs/reference/fsharp-collections-seqmodule.html#singleton).

```fsharp
let seqEmpty = Seq.empty
let seqOne = Seq.singleton 10
```

You can use [Seq.init](https://fsharp.github.io/fsharp-core-docs/reference/fsharp-collections-seqmodule.html#init) to create a sequence for which the elements are created by using a function that you provide. You also provide a size for the sequence. This function is just like [List.init](https://fsharp.github.io/fsharp-core-docs/reference/fsharp-collections-listmodule.html#init), except that the elements are not created until you iterate through the sequence. The following code illustrates the use of `Seq.init`.

```fsharp
let seqFirst5MultiplesOf10 = Seq.init 5 (fun n -> n * 10)
Seq.iter (fun elem -> printf "%d " elem) seqFirst5MultiplesOf10
```

The output is

```console
0 10 20 30 40
```

By using [Seq.ofArray](https://fsharp.github.io/fsharp-core-docs/reference/fsharp-collections-seqmodule.html#ofArray) and [Seq.ofList&#60;'T&#62; Function](https://fsharp.github.io/fsharp-core-docs/reference/fsharp-collections-seqmodule.html#ofList), you can create sequences from arrays and lists. However, you can also convert arrays and lists to sequences by using a cast operator. Both techniques are shown in the following code.

```fsharp
// Convert an array to a sequence by using a cast.
let seqFromArray1 = [| 1 .. 10 |] :> seq<int>

// Convert an array to a sequence by using Seq.ofArray.
let seqFromArray2 = [| 1 .. 10 |] |> Seq.ofArray
```

By using [Seq.cast](https://fsharp.github.io/fsharp-core-docs/reference/fsharp-collections-seqmodule.html#cast), you can create a sequence from a weakly typed collection, such as those defined in `System.Collections`. Such weakly typed collections have the element type `System.Object` and are enumerated by using the non-generic `System.Collections.Generic.IEnumerable&#96;1` type. The following code illustrates the use of `Seq.cast` to convert an `System.Collections.ArrayList` into a sequence.

```fsharp
open System

let arr = ResizeArray<int>(10)

for i in 1 .. 10 do
    arr.Add(10)

let seqCast = Seq.cast arr
```

You can define infinite sequences by using the [Seq.initInfinite](https://fsharp.github.io/fsharp-core-docs/reference/fsharp-collections-seqmodule.html#initInfinite) function. For such a sequence, you provide a function that generates each element from the index of the element. Infinite sequences are possible because of lazy evaluation; elements are created as needed by calling the function that you specify. The following code example produces an infinite sequence of floating point numbers, in this case the alternating series of reciprocals of squares of successive integers.

```fsharp
let seqInfinite =
    Seq.initInfinite (fun index ->
        let n = float (index + 1)
        1.0 / (n * n * (if ((index + 1) % 2 = 0) then 1.0 else -1.0)))

printfn "%A" seqInfinite
```

[Seq.unfold](https://fsharp.github.io/fsharp-core-docs/reference/fsharp-collections-seqmodule.html#unfold) generates a sequence from a computation function that takes a state and transforms it to produce each subsequent element in the sequence. The state is just a value that is used to compute each element, and can change as each element is computed. The second argument to `Seq.unfold` is the initial value that is used to start the sequence. `Seq.unfold` uses an option type for the state, which enables you to terminate the sequence by returning the `None` value. The following code shows two examples of sequences, `seq1` and `fib`, that are generated by an `unfold` operation. The first, `seq1`, is just a simple sequence with numbers up to 20. The second, `fib`, uses `unfold` to compute the Fibonacci sequence. Because each element in the Fibonacci sequence is the sum of the previous two Fibonacci numbers, the state value is a tuple that consists of the previous two numbers in the sequence. The initial value is `(0,1)`, the first two numbers in the sequence.

```fsharp
let seq1 =
    0 // Initial state
    |> Seq.unfold (fun state ->
        if (state > 20) then
            None
        else
            Some(state, state + 1))

printfn "The sequence seq1 contains numbers from 0 to 20."

for x in seq1 do
    printf "%d " x

let fib =
    (0, 1)
    |> Seq.unfold (fun state ->
        let cur, next = state
        if cur < 0 then  // overflow
            None
        else
            let next' = cur + next
            let state' = next, next'
            Some (cur, state') )

printfn "\nThe sequence fib contains Fibonacci numbers."
for x in fib do printf "%d " x
```

The output is as follows:

```console
The sequence seq1 contains numbers from 0 to 20.

0 1 2 3 4 5 6 7 8 9 10 11 12 13 14 15 16 17 18 19 20

The sequence fib contains Fibonacci numbers.

0 1 1 2 3 5 8 13 21 34 55 89 144 233 377 610 987 1597 2584 4181
```

The following code is an example that uses many of the sequence module functions described here to generate and compute the values of infinite sequences. The code might take a few minutes to run.

```fsharp
// generateInfiniteSequence generates sequences of floating point
// numbers. The sequences generated are computed from the fDenominator
// function, which has the type (int -> float) and computes the
// denominator of each term in the sequence from the index of that
// term. The isAlternating parameter is true if the sequence has
// alternating signs.
let generateInfiniteSequence fDenominator isAlternating =
    if (isAlternating) then
        Seq.initInfinite (fun index ->
            1.0 /(fDenominator index) * (if (index % 2 = 0) then -1.0 else 1.0))
    else
        Seq.initInfinite (fun index -> 1.0 /(fDenominator index))

// The harmonic alternating series is like the harmonic series
// except that it has alternating signs.
let harmonicAlternatingSeries = generateInfiniteSequence (fun index -> float index) true

// This is the series of reciprocals of the odd numbers.
let oddNumberSeries = generateInfiniteSequence (fun index -> float (2 * index - 1)) true

// This is the series of recipocals of the squares.
let squaresSeries = generateInfiniteSequence (fun index -> float (index * index)) false

// This function sums a sequence, up to the specified number of terms.
let sumSeq length sequence =
    sequence
    |> Seq.skip 1                      // skip first item (matching the original behavior)
    |> Seq.truncate length             // don't take more than length items
    |> Seq.scan (+) 0.0                // generate running sums
    |> Seq.skip 1                      // skip the initial 0.0 from sequence of running sums

// This function sums an infinite sequence up to a given value
// for the difference (epsilon) between subsequent terms,
// up to a maximum number of terms, whichever is reached first.
let infiniteSum infiniteSeq epsilon maxIteration =
    infiniteSeq
    |> sumSeq maxIteration
    |> Seq.pairwise
    |> Seq.takeWhile (fun elem -> abs (snd elem - fst elem) > epsilon)
    |> List.ofSeq
    |> List.rev
    |> List.head
    |> snd

// Compute the sums for three sequences that converge, and compare
// the sums to the expected theoretical values.
let result1 = infiniteSum harmonicAlternatingSeries 0.00001 100000
printfn "Result: %f  ln2: %f" result1 (log 2.0)

let pi = Math.PI
let result2 = infiniteSum oddNumberSeries 0.00001 10000
printfn "Result: %f pi/4: %f" result2 (pi/4.0)

// Because this is not an alternating series, a much smaller epsilon
// value and more terms are needed to obtain an accurate result.
let result3 = infiniteSum squaresSeries 0.0000001 1000000
printfn "Result: %f pi*pi/6: %f" result3 (pi*pi/6.0)
```

## Searching and Finding Elements

Sequences support functionality available with lists: [Seq.exists](https://fsharp.github.io/fsharp-core-docs/reference/fsharp-collections-seqmodule.html#exists), [Seq.exists2](https://fsharp.github.io/fsharp-core-docs/reference/fsharp-collections-seqmodule.html#exists), [Seq.find](https://fsharp.github.io/fsharp-core-docs/reference/fsharp-collections-seqmodule.html#find), [Seq.findIndex](https://fsharp.github.io/fsharp-core-docs/reference/fsharp-collections-seqmodule.html#findIndex), [Seq.pick](https://fsharp.github.io/fsharp-core-docs/reference/fsharp-collections-seqmodule.html#pick), [Seq.tryFind](https://fsharp.github.io/fsharp-core-docs/reference/fsharp-collections-seqmodule.html#tryFind), and [Seq.tryFindIndex](https://fsharp.github.io/fsharp-core-docs/reference/fsharp-collections-seqmodule.html#tryFindIndex). The versions of these functions that are available for sequences evaluate the sequence only up to the element that is being searched for. For examples, see Lists.

## Obtaining Subsequences

[Seq.filter](https://fsharp.github.io/fsharp-core-docs/reference/fsharp-collections-seqmodule.html#filter) and [Seq.choose](https://fsharp.github.io/fsharp-core-docs/reference/fsharp-collections-seqmodule.html#choose) are like the corresponding functions that are available for lists, except that the filtering and choosing does not occur until the sequence elements are evaluated.

[Seq.truncate](https://fsharp.github.io/fsharp-core-docs/reference/fsharp-collections-seqmodule.html#truncate) creates a sequence from another sequence, but limits the sequence to a specified number of elements. [Seq.take](https://fsharp.github.io/fsharp-core-docs/reference/fsharp-collections-seqmodule.html#take) creates a new sequence that contains only a specified number of elements from the start of a sequence. If there are fewer elements in the sequence than you specify to take, `Seq.take` throws a `System.InvalidOperationException`. The difference between `Seq.take` and `Seq.truncate` is that `Seq.truncate` does not produce an error if the number of elements is fewer than the number you specify.

The following code shows the behavior of and differences between `Seq.truncate` and `Seq.take`.

```fsharp
let mySeq = seq { for i in 1 .. 10 -> i*i }
let truncatedSeq = Seq.truncate 5 mySeq
let takenSeq = Seq.take 5 mySeq

let truncatedSeq2 = Seq.truncate 20 mySeq
let takenSeq2 = Seq.take 20 mySeq

let printSeq seq1 = Seq.iter (printf "%A ") seq1; printfn ""

// Up to this point, the sequences are not evaluated.
// The following code causes the sequences to be evaluated.
truncatedSeq |> printSeq
truncatedSeq2 |> printSeq
takenSeq |> printSeq
// The following line produces a run-time error (in printSeq):
takenSeq2 |> printSeq
```

The output, before the error occurs, is as follows.

```console
1 4 9 16 25
1 4 9 16 25 36 49 64 81 100
1 4 9 16 25
1 4 9 16 25 36 49 64 81 100
```

By using [Seq.takeWhile](https://fsharp.github.io/fsharp-core-docs/reference/fsharp-collections-seqmodule.html#takeWhile), you can specify a predicate function (a Boolean function) and create a sequence from another sequence made up of those elements of the original sequence for which the predicate is `true`, but stop before the first element for which the predicate returns `false`. [Seq.skip](https://fsharp.github.io/fsharp-core-docs/reference/fsharp-collections-seqmodule.html#skip) returns a sequence that skips a specified number of the first elements of another sequence and returns the remaining elements. [Seq.skipWhile](https://fsharp.github.io/fsharp-core-docs/reference/fsharp-collections-seqmodule.html#skipWhile) returns a sequence that skips the first elements of another sequence as long as the predicate returns `true`, and then returns the remaining elements, starting with the first element for which the predicate returns `false`.

The following code example illustrates the behavior of and differences between `Seq.takeWhile`, `Seq.skip`, and `Seq.skipWhile`.

```fsharp
// takeWhile
let mySeqLessThan10 = Seq.takeWhile (fun elem -> elem < 10) mySeq
mySeqLessThan10 |> printSeq

// skip
let mySeqSkipFirst5 = Seq.skip 5 mySeq
mySeqSkipFirst5 |> printSeq

// skipWhile
let mySeqSkipWhileLessThan10 = Seq.skipWhile (fun elem -> elem < 10) mySeq
mySeqSkipWhileLessThan10 |> printSeq
```

The output is as follows.

```console
1 4 9
36 49 64 81 100
16 25 36 49 64 81 100
```

## Transforming Sequences

[Seq.pairwise](https://fsharp.github.io/fsharp-core-docs/reference/fsharp-collections-seqmodule.html#pairwise) creates a new sequence in which successive elements of the input sequence are grouped into tuples.

```fsharp
let printSeq seq1 = Seq.iter (printf "%A ") seq1; printfn ""
let seqPairwise = Seq.pairwise (seq { for i in 1 .. 10 -> i*i })
printSeq seqPairwise

printfn ""
let seqDelta = Seq.map (fun elem -> snd elem - fst elem) seqPairwise
printSeq seqDelta
```

[Seq.windowed](https://fsharp.github.io/fsharp-core-docs/reference/fsharp-collections-seqmodule.html#windowed) is like `Seq.pairwise`, except that instead of producing a sequence of tuples, it produces a sequence of arrays that contain copies of adjacent elements (a *window*) from the sequence. You specify the number of adjacent elements you want in each array.

The following code example demonstrates the use of `Seq.windowed`. In this case the number of elements in the window is 3. The example uses `printSeq`, which is defined in the previous code example.

```fsharp
let seqNumbers = [ 1.0; 1.5; 2.0; 1.5; 1.0; 1.5 ] :> seq<float>
let seqWindows = Seq.windowed 3 seqNumbers
let seqMovingAverage = Seq.map Array.average seqWindows
printfn "Initial sequence: "
printSeq seqNumbers
printfn "\nWindows of length 3: "
printSeq seqWindows
printfn "\nMoving average: "
printSeq seqMovingAverage
```

The output is as follows.

Initial sequence:

```console
1.0 1.5 2.0 1.5 1.0 1.5

Windows of length 3:
[|1.0; 1.5; 2.0|] [|1.5; 2.0; 1.5|] [|2.0; 1.5; 1.0|] [|1.5; 1.0; 1.5|]

Moving average:
1.5 1.666666667 1.5 1.333333333
```

## Operations with Multiple Sequences

[Seq.zip](https://fsharp.github.io/fsharp-core-docs/reference/fsharp-collections-seqmodule.html#zip) and [Seq.zip3](https://fsharp.github.io/fsharp-core-docs/reference/fsharp-collections-seqmodule.html#zip3) take two or three sequences and produce a sequence of tuples. These functions are like the corresponding functions available for lists. There is no corresponding functionality to separate one sequence into two or more sequences. If you need this functionality for a sequence, convert the sequence to a list and use [List.unzip](https://fsharp.github.io/fsharp-core-docs/reference/fsharp-collections-listmodule.html#unzip).

## Sorting, Comparing, and Grouping

The sorting functions supported for lists also work with sequences. This includes [Seq.sort](https://fsharp.github.io/fsharp-core-docs/reference/fsharp-collections-seqmodule.html#sort) and [Seq.sortBy](https://fsharp.github.io/fsharp-core-docs/reference/fsharp-collections-seqmodule.html#sortBy). These functions iterate through the whole sequence.

You compare two sequences by using the [Seq.compareWith](https://fsharp.github.io/fsharp-core-docs/reference/fsharp-collections-seqmodule.html#compareWith) function. The function compares successive elements in turn, and stops when it encounters the first unequal pair. Any additional elements do not contribute to the comparison.

The following code shows the use of `Seq.compareWith`.

```fsharp
let sequence1 = seq { 1 .. 10 }
let sequence2 = seq { 10 .. -1 .. 1 }

// Compare two sequences element by element.
let compareSequences =
    Seq.compareWith (fun elem1 elem2 ->
        if elem1 > elem2 then 1
        elif elem1 < elem2 then -1
        else 0)

let compareResult1 = compareSequences sequence1 sequence2
match compareResult1 with
| 1 -> printfn "Sequence1 is greater than sequence2."
| -1 -> printfn "Sequence1 is less than sequence2."
| 0 -> printfn "Sequence1 is equal to sequence2."
| _ -> failwith("Invalid comparison result.")
```

In the previous code, only the first element is computed and examined, and the result is -1.

[Seq.countBy](https://fsharp.github.io/fsharp-core-docs/reference/fsharp-collections-seqmodule.html#countBy) takes a function that generates a value called a *key* for each element. A key is generated for each element by calling this function on each element. `Seq.countBy` then returns a sequence that contains the key values, and a count of the number of elements that generated each value of the key.

```fsharp
let mySeq1 = seq { 1.. 100 }

let printSeq seq1 = Seq.iter (printf "%A ") seq1

let seqResult =
    mySeq1
    |> Seq.countBy (fun elem ->
        if elem % 3 = 0 then 0
        elif elem % 3 = 1 then 1
        else 2)

printSeq seqResult
```

The output is as follows.

```console
(1, 34) (2, 33) (0, 33)
```

The previous output shows that there were 34 elements of the original sequence that produced the key 1, 33 values that produced the key 2, and 33 values that produced the key 0.

You can group elements of a sequence by calling [Seq.groupBy](https://fsharp.github.io/fsharp-core-docs/reference/fsharp-collections-seqmodule.html#groupBy). `Seq.groupBy` takes a sequence and a function that generates a key from an element. The function is executed on each element of the sequence. `Seq.groupBy` returns a sequence of tuples, where the first element of each tuple is the key and the second is a sequence of elements that produce that key.

The following code example shows the use of `Seq.groupBy` to partition the sequence of numbers from 1 to 100 into three groups that have the distinct key values 0, 1, and 2.

```fsharp
let sequence = seq { 1 .. 100 }

let printSeq seq1 = Seq.iter (printf "%A ") seq1

let sequences3 =
    sequences
    |> Seq.groupBy (fun index ->
        if (index % 3 = 0) then 0
        elif (index % 3 = 1) then 1
        else 2)

sequences3 |> printSeq
```

The output is as follows.

```console
(1, seq [1; 4; 7; 10; ...]) (2, seq [2; 5; 8; 11; ...]) (0, seq [3; 6; 9; 12; ...])
```

You can create a sequence that eliminates duplicate elements by calling [Seq.distinct](https://fsharp.github.io/fsharp-core-docs/reference/fsharp-collections-seqmodule.html#distinct). Or you can use [Seq.distinctBy](https://fsharp.github.io/fsharp-core-docs/reference/fsharp-collections-seqmodule.html#distinctBy), which takes a key-generating function to be called on each element. The resulting sequence contains elements of the original sequence that have unique keys; later elements that produce a duplicate key to an earlier element are discarded.

The following code example illustrates the use of `Seq.distinct`. `Seq.distinct` is demonstrated by generating sequences that represent binary numbers, and then showing that the only distinct elements are 0 and 1.

```fsharp
let binary n =
    let rec generateBinary n =
        if (n / 2 = 0) then [n]
        else (n % 2) :: generateBinary (n / 2)

    generateBinary n
    |> List.rev
    |> Seq.ofList

printfn "%A" (binary 1024)

let resultSequence = Seq.distinct (binary 1024)
printfn "%A" resultSequence
```

The following code demonstrates `Seq.distinctBy` by starting with a sequence that contains negative and positive numbers and using the absolute value function as the key-generating function. The resulting sequence is missing all the positive numbers that correspond to the negative numbers in the sequence, because the negative numbers appear earlier in the sequence and therefore are selected instead of the positive numbers that have the same absolute value, or key.

```fsharp
let inputSequence = { -5 .. 10 }
let printSeq seq1 = Seq.iter (printf "%A ") seq1

printfn "Original sequence: "
printSeq inputSequence

printfn "\nSequence with distinct absolute values: "
let seqDistinctAbsoluteValue = Seq.distinctBy (fun elem -> abs elem) inputSequence
printSeq seqDistinctAbsoluteValue
```

## Readonly and Cached Sequences

[Seq.readonly](https://fsharp.github.io/fsharp-core-docs/reference/fsharp-collections-seqmodule.html#readonly) creates a read-only copy of a sequence. `Seq.readonly` is useful when you have a read-write collection, such as an array, and you do not want to modify the original collection. This function can be used to preserve data encapsulation. In the following code example, a type that contains an array is created. A property exposes the array, but instead of returning an array, it returns a sequence that is created from the array by using `Seq.readonly`.

```fsharp
type ArrayContainer(start, finish) =
    let internalArray = [| start .. finish |]
    member this.RangeSeq = Seq.readonly internalArray
    member this.RangeArray = internalArray

let newArray = new ArrayContainer(1, 10)
let rangeSeq = newArray.RangeSeq
let rangeArray = newArray.RangeArray

// These lines produce an error:
//let myArray = rangeSeq :> int array
//myArray[0] <- 0

// The following line does not produce an error.
// It does not preserve encapsulation.
rangeArray[0] <- 0
```

[Seq.cache](https://fsharp.github.io/fsharp-core-docs/reference/fsharp-collections-seqmodule.html#cache) creates a stored version of a sequence. Use `Seq.cache` to avoid reevaluation of a sequence, or when you have multiple threads that use a sequence, but you must make sure that each element is acted upon only one time. When you have a sequence that is being used by multiple threads, you can have one thread that enumerates and computes the values for the original sequence, and remaining threads can use the cached sequence.

## Performing Computations on Sequences

Simple arithmetic operations are like those of lists, such as [Seq.average](https://fsharp.github.io/fsharp-core-docs/reference/fsharp-collections-seqmodule.html#average), [Seq.sum](https://fsharp.github.io/fsharp-core-docs/reference/fsharp-collections-seqmodule.html#sum), [Seq.averageBy](https://fsharp.github.io/fsharp-core-docs/reference/fsharp-collections-seqmodule.html#averageBy), [Seq.sumBy](https://fsharp.github.io/fsharp-core-docs/reference/fsharp-collections-seqmodule.html#sumBy), and so on.

[Seq.fold](https://fsharp.github.io/fsharp-core-docs/reference/fsharp-collections-seqmodule.html#fold), [Seq.reduce](https://fsharp.github.io/fsharp-core-docs/reference/fsharp-collections-seqmodule.html#reduce), and [Seq.scan](https://fsharp.github.io/fsharp-core-docs/reference/fsharp-collections-seqmodule.html#scan) are like the corresponding functions that are available for lists. Sequences support a subset of the full variations of these functions that lists support. For more information and examples, see Lists.

## See also

- F# Language Reference
- F# Types

# Resource Management: The use Keyword

This topic describes the keyword `use` and the `using` function, which can control the initialization and release of resources.

## Resources

The term *resource* is used in more than one way. Yes, resources can be data that an application uses, such as strings, graphics, and the like, but in this context, *resources* refers to software or operating system resources, such as graphics device contexts, file handles, network and database connections, concurrency objects such as wait handles, and so on. The use of these resources by applications involves the acquisition of the resource from the operating system or other resource provider, followed by the later release of the resource to the pool so that it can be provided to another application. Problems occur when applications do not release resources back to the common pool.

## Managing Resources

To efficiently and responsibly manage resources in an application, you must release resources promptly and in a predictable manner. The .NET Framework helps you do this by providing the `System.IDisposable` interface. A type that implements `System.IDisposable` has the `System.IDisposable.Dispose` method, which correctly frees resources. Well-written applications guarantee that `System.IDisposable.Dispose` is called promptly when any object that holds a limited resource is no longer needed. Fortunately, most .NET languages provide support to make this easier, and F# is no exception. There are two useful language constructs that support the dispose pattern: the `use` binding and the `using` function.

## use Binding

The `use` keyword has a form that resembles that of the `let` binding:

use *value* = *expression*

It provides the same functionality as a `let` binding but adds a call to `Dispose` on the value when the value goes out of scope. Note that the compiler inserts a null check on the value, so that if the value is `null`, the call to `Dispose` is not attempted.

The following example shows how to close a file automatically by using the `use` keyword.

```fsharp
open System.IO

let writetofile filename obj =
   use file1 = File.CreateText(filename)
   file1.WriteLine("{0}", obj.ToString() )
   // file1.Dispose() is called implicitly here.

writetofile "abc.txt" "Humpty Dumpty sat on a wall."
```

Multiple instances of `use` are disposed in the reverse order in which they are declared. That is, the first `use` will be the last one released.

> Note:
> You can use `use` in computation expressions, in which case a customized version of the `use` expression is used. For more information, see Sequences, Async expressions, Task expressions, and Computation Expressions.

## using Function

The `using` function has the following form:

`using` (*expression1*) *function-or-lambda*

In a `using` expression, *expression1* creates the object that must be disposed. The result of *expression1* (the object that must be disposed) becomes an argument, *value*, to *function-or-lambda*, which is either a function that expects a single remaining argument of a type that matches the value produced by *expression1*, or a lambda expression that expects an argument of that type. At the end of the execution of the function, the runtime calls `Dispose` and frees the resources (unless the value is `null`, in which case the call to Dispose is not attempted).

The following example demonstrates the `using` expression with a lambda expression.

```fsharp
open System.IO

let writetofile2 filename obj =
    using (System.IO.File.CreateText(filename)) ( fun file1 ->
        file1.WriteLine("{0}", obj.ToString() )
    )

writetofile2 "abc2.txt" "The quick sly fox jumps over the lazy brown dog."
```

The next example shows the `using` expression with a function.

```fsharp
let printToFile (file1 : System.IO.StreamWriter) =
    file1.WriteLine("Test output");

using (System.IO.File.CreateText("test.txt")) printToFile
```

Note that the function could be a function that has some arguments applied already. The following code example demonstrates this. It creates a file that contains the string `XYZ`.

```fsharp
let printToFile2 obj (file1 : System.IO.StreamWriter) =
    file1.WriteLine(obj.ToString())

using (System.IO.File.CreateText("test.txt")) (printToFile2 "XYZ")
```

The `using` function and the `use` binding are nearly equivalent ways to accomplish the same thing. The `using` keyword provides more control over when `Dispose` is called. When you use `using`, `Dispose` is called at the end of the function or lambda expression; when you use the `use` keyword, `Dispose` is called at the end of the containing code block. In general, you should prefer to use `use` instead of the `using` function.

## See also

- F# Language Reference

# Type extensions

Type extensions (also called _augmentations_) are a family of features that let you add new members to a previously defined object type. The three features are:

- Intrinsic type extensions
- Optional type extensions
- Extension methods

Each can be used in different scenarios and has different tradeoffs.

## Syntax

```fsharp
// Intrinsic and optional extensions
type typename with
    member self-identifier.member-name =
        body
    ...

// Extension methods
open System.Runtime.CompilerServices

[<Extension>]
type Extensions() =
    [<Extension>]
    static member extension-name (ty: typename, [args]) =
        body
    ...
```

## Intrinsic type extensions

An intrinsic type extension is a type extension that extends a user-defined type.

Intrinsic type extensions must be defined in the same file **and** in the same namespace or module as the type they're extending. Any other definition will result in them being optional type extensions.

Intrinsic type extensions are sometimes a cleaner way to separate functionality from the type declaration. The following example shows how to define an intrinsic type extension:

```fsharp
namespace Example

type Variant =
    | Num of int
    | Str of string

module Variant =
    let print v =
        match v with
        | Num n -> printf "Num %d" n
        | Str s -> printf "Str %s" s

// Add a member to Variant as an extension
type Variant with
    member x.Print() = Variant.print x
```

Using a type extension allows you to separate each of the following:

- The declaration of a `Variant` type
- Functionality to print the `Variant` class depending on its "shape"
- A way to access the printing functionality with object-style `.`-notation

This is an alternative to defining everything as a member on `Variant`. Although it is not an inherently better approach, it can be a cleaner representation of functionality in some situations.

Intrinsic type extensions are compiled as members of the type they augment, and appear on the type when the type is examined by reflection.

## Optional type extensions

An optional type extension is an extension that appears outside the original module, namespace, or assembly of the type being extended.

Optional type extensions are useful for extending a type that you have not defined yourself. For example:

```fsharp
module Extensions

type IEnumerable<'T> with
    /// Repeat each element of the sequence n times
    member xs.RepeatElements(n: int) =
        seq {
            for x in xs do
                for _ in 1 .. n -> x
        }
```

You can now access `RepeatElements` as if it's a member of `System.Collections.Generic.IEnumerable`1` as long as the `Extensions` module is opened in the scope that you are working in.

Optional extensions do not appear on the extended type when examined by reflection. Optional extensions must be in modules, and they're only in scope when the module that contains the extension is open or is otherwise in scope.

Optional extension members are compiled to static members for which the object instance is passed implicitly as the first parameter. However, they act as if they're instance members or static members according to how they're declared.

Optional extension members are also not visible to C# or Visual Basic consumers. They can only be consumed in other F# code.

## Generic limitation of intrinsic and optional type extensions

It's possible to declare a type extension on a generic type where the type variable is constrained. The requirement is that the constraint of the extension declaration matches the constraint of the declared type.

However, even when constraints are matched between a declared type and a type extension, it's possible for a constraint to be inferred by the body of an extended member that imposes a different requirement on the type parameter than the declared type. For example:

```fsharp
open System.Collections.Generic

// NOT POSSIBLE AND FAILS TO COMPILE!
//
// The member 'Sum' has a different requirement on 'T than the type IEnumerable<'T>
type IEnumerable<'T> with
    member this.Sum() = Seq.sum this
```

There is no way to get this code to work with an optional type extension:

- As is, the `Sum` member has a different constraint on `'T` (`static member get_Zero` and `static member (+)`) than what the type extension defines.
- Modifying the type extension to have the same constraint as `Sum` will no longer match the defined constraint on `IEnumerable<'T>`.
- Changing `member this.Sum` to `member inline this.Sum` will give an error that type constraints are mismatched.

What is desired are static methods that "float in space" and can be presented as if they're extending a type. This is where extension methods become necessary.

## Extension methods

Finally, extension methods (sometimes called "C# style extension members") can be declared in F# as a static member method on a class.

Extension methods are useful for when you wish to define extensions on a generic type that will constrain the type variable. For example:

```fsharp
namespace Extensions

open System.Collections.Generic
open System.Runtime.CompilerServices

[<Extension>]
type IEnumerableExtensions =
    [<Extension>]
    static member inline Sum(xs: IEnumerable<'T>) = Seq.sum xs
```

When used, this code will make it appear as if `Sum` is defined on `System.Collections.Generic.IEnumerable`1`, so long as `Extensions` has been opened or is in scope.

For the extension to be available to VB.NET code, an extra `ExtensionAttribute` is required at the assembly level:

```fsharp
module AssemblyInfo
open System.Runtime.CompilerServices
[<assembly:Extension>]
do ()
```

## Other remarks

Type extensions also have the following attributes:

- Any type that can be accessed can be extended.
- Intrinsic and optional type extensions can define _any_ member type, not just methods. So extension properties are also possible, for example.
- The `self-identifier` token in the syntax represents the instance of the type being invoked, just like ordinary members.
- Extended members can be static or instance members.
- Type variables on a type extension must match the constraints of the declared type.

The following limitations also exist for type extensions:

- Type extensions do not support virtual or abstract methods.
- Type extensions do not support override methods as augmentations.
- In F# 11.0 and earlier modes, optional extensions can't satisfy statically resolved member constraints. F# 11.2 supports extension members as constraint solutions.
- Optional Type extensions do not support constructors as augmentations.
- Type extensions cannot be defined on type abbreviations.
- Type extensions are not valid for `byref<'T>` (though they can be declared).
- Type extensions are not valid for attributes (though they can be declared).
- You can define extensions that overload other methods of the same name, but the F# compiler gives preference to non-extension methods if there is an ambiguous call.

Finally, if multiple intrinsic type extensions exist for one type, all members must be unique. For optional type extensions, members in different type extensions to the same type can have the same names. Ambiguity errors occur only if client code opens two different scopes that define the same member names.

## Extensions for generic inline code

F# 11.2 can use public, in-scope extensions to satisfy generic inline member constraints. In the .NET 11.0.100 SDK, enable `<LangVersion>preview</LangVersion>` where the compiler resolves them; ordinary extension declarations alone don't require this setting. See Extension members for SRTP constraints for adapters, language settings, and library requirements.

### Native tuple headers

To extend tuple static members and operators, use `type ('T1 * 'T2) with` or `type struct ('T1 * 'T2) with`. These F# 11.2 declarations support two through seven elements, not instance-dot calls or function-type headers. See Tuple operators and context for examples.

## See also

- F# Language Reference
- Members

# Members

This section describes members of F# object types.

## Remarks

*Members* are features that are part of a type definition and are declared with the `member` keyword. F# object types such as records, classes, discriminated unions, interfaces, and structures support members. For more information, see Records, Classes, Discriminated Unions, Interfaces, and Structs.

Members typically make up the public interface for a type, which is why they are public unless otherwise specified. Members can also be declared private or internal. For more information, see Access Control. Signatures files can also be used to expose or not expose certain members of a type. For more information, see Signatures.

Private fields and `do` bindings, which are used only with classes, are not true members, because they are never part of the public interface of a type and are not declared with the `member` keyword, but they are described in this section also.

## Related Topics

|Topic|Description|
|-----|-----------|
|`let` Bindings in Classes|Describes the definition of private fields and functions in classes.|
|`do` Bindings in Classes|Describes the specification of object initialization code.|
|Properties|Describes property members in classes and other types.|
|Indexed Properties|Describes array-like properties in classes and other types.|
|Methods|Describes functions that are members of a type.|
|Constructors|Describes special functions that initialize objects of a type.|
|Operator Overloading|Describes the definition of customized operators for types.|
|Events|Describes the definition of events and event handling support in F#.|
|Structs|Describes the definition of structs in F#.|
|Explicit Fields|Describes the definition of uninitialized fields in a type.|

# Methods

A *method* is a function that is associated with a type. In object-oriented programming, methods are used to expose and implement the functionality and behavior of objects and types.

## Syntax

```fsharp
// Instance method definition.
[ attributes ]
member [inline] self-identifier.method-name parameter-list [ : return-type ] =
    method-body

// Static method definition.
[ attributes ]
static member [inline] method-name parameter-list [ : return-type ] =
    method-body

// Abstract method declaration or virtual dispatch slot.
[ attributes ]
abstract member method-name : type-signature

// Virtual method declaration and default implementation.
[ attributes ]
abstract member method-name : type-signature
[ attributes ]
default self-identifier.method-name parameter-list [ : return-type ] =
    method-body

// Override of inherited virtual method.
[ attributes ]
override self-identifier.method-name parameter-list [ : return-type ] =
    method-body

// Optional and DefaultParameterValue attributes on input parameters
[ attributes ]
[ modifier ] member [inline] self-identifier.method-name ([<Optional; DefaultParameterValue( default-value )>] input) [ : return-type ]
```

## Remarks

In the previous syntax, you can see the various forms of method declarations and definitions. In longer method bodies, a line break follows the equal sign (=), and the whole method body is indented.

Attributes can be applied to any method declaration. They precede the syntax for a method definition and are usually listed on a separate line. For more information, see Attributes.

Methods can be marked `inline`. For information about `inline`, see Inline Functions.

Non-inline methods can be used recursively within the type; there is no need to explicitly use the `rec` keyword.

## Instance methods

Instance methods are declared with the `member` keyword and a *self-identifier*, followed by a period (.) and the method name and parameters. As is the case for `let` bindings, the *parameter-list* can be a pattern. Typically, you enclose method parameters in parentheses in a tuple form, which is the way methods appear in F# when they are created in other .NET Framework languages. However, the curried form (parameters separated by spaces) is also common, and other patterns are supported also.

The following example illustrates the definition and use of a non-abstract instance method.

```fsharp
type SomeType(factor0: int) =
    let factor = factor0
    member this.SomeMethod(a, b, c) = (a + b + c) * factor

    member this.SomeOtherMethod(a, b, c) = this.SomeMethod(a, b, c) * factor
```

Within instance methods, do not use the self identifier to access fields defined by using `let` bindings. Use the self identifier when accessing other members and properties.

## Static methods

The keyword `static` is used to specify that a method can be called without an instance and is not associated with an object instance. Otherwise, methods are instance methods.

The example in the next section shows fields declared with the `let` keyword, property members declared with the `member` keyword, and a static method declared with the `static` keyword.

The following example illustrates the definition and use of static methods. Assume that these method definitions are in the `SomeType` class in the previous section.

```fsharp
static member SomeStaticMethod(a, b, c) =
   (a + b + c)

static member SomeOtherStaticMethod(a, b, c) =
   SomeType.SomeStaticMethod(a, b, c) * 100
```

## Abstract and virtual methods

The keyword `abstract` indicates that a method has a virtual dispatch slot and might not have a definition in the class. A *virtual dispatch slot* is an entry in an internally maintained table of functions that is used at run time to look up virtual function calls in an object-oriented type. The virtual dispatch mechanism is the mechanism that implements *polymorphism*, an important feature of object-oriented programming. A class that has at least one abstract method without a definition is an *abstract class*, which means that no instances can be created of that class. For more information about abstract classes, see Abstract Classes.

Abstract method declarations do not include a method body. Instead, the name of the method is followed by a colon (:) and a type signature for the method. The type signature of a method is the same as that shown by IntelliSense when you pause the mouse pointer over a method name in the Visual Studio Code Editor, except without parameter names. Type signatures are also displayed by the interpreter, fsi.exe, when you are working interactively. The type signature of a method is formed by listing out the types of the parameters, followed by the return type, with appropriate separator symbols. Curried parameters are separated by `->` and tuple parameters are separated by `*`. The return value is always separated from the arguments by a `->` symbol. Parentheses can be used to group complex parameters, such as when a function type is a parameter, or to indicate when a tuple is treated as a single parameter rather than as two parameters.

You can also give abstract methods default definitions by adding the definition to the class and using the `default` keyword, as shown in the syntax block in this topic. An abstract method that has a definition in the same class is equivalent to a virtual method in other .NET Framework languages. Whether or not a definition exists, the `abstract` keyword creates a new dispatch slot in the virtual function table for the class.

Regardless of whether a base class implements its abstract methods, derived classes can provide implementations of abstract methods. To implement an abstract method in a derived class, define a method that has the same name and signature in the derived class, except use the `override` or `default` keyword, and provide the method body. The keywords `override` and `default` mean exactly the same thing. Use `override` if the new method overrides a base class implementation; use `default` when you create an implementation in the same class as the original abstract declaration. Do not use the `abstract` keyword on the method that implements the method that was declared abstract in the base class.

The following example illustrates an abstract method `Rotate` that has a default implementation, the equivalent of a .NET Framework virtual method.

```fsharp
type Ellipse(a0: float, b0: float, theta0: float) =
    let mutable axis1 = a0
    let mutable axis2 = b0
    let mutable rotAngle = theta0
    abstract member Rotate: float -> unit
    default this.Rotate(delta: float) = rotAngle <- rotAngle + delta
```

The following example illustrates a derived class that overrides a base class method. In this case, the override changes the behavior so that the method does nothing.

```fsharp
type Circle(radius: float) =
    inherit Ellipse(radius, radius, 0.0)
    // Circles are invariant to rotation, so do nothing.
    override this.Rotate(_) = ()
```

## Overloaded methods

Overloaded methods are methods that have identical names in a given type but that have different arguments. In F#, optional arguments are usually used instead of overloaded methods. However, overloaded methods are permitted in the language, provided that the arguments are in tuple form, not curried form. The following example demonstrates it:

```fsharp
type MyType(dataIn: int) =
    let data = dataIn
    member this.DoSomething(a: int) = a + data
    member this.DoSomething(a: string) = sprintf "Hello world, %s!" a

let m = MyType(10)
printfn "With int: %d" (m.DoSomething(2)) // With int: 12
printfn "With string: %s" (m.DoSomething("Bill")) // With string: Hello world, Bill!
```

## Optional arguments

F# supports optional arguments for methods. For detailed information about the different forms of optional arguments available in F#, see Optional parameters.

## Example: Properties and methods

The following example contains a type that has examples of fields, private functions, properties, and a static method.

```fsharp
type RectangleXY(x1: float, y1: float, x2: float, y2: float) =
    // Field definitions.
    let height = y2 - y1
    let width = x2 - x1
    let area = height * width
    // Private functions.
    static let maxFloat (x: float) (y: float) = if x >= y then x else y
    static let minFloat (x: float) (y: float) = if x <= y then x else y
    // Properties.
    // Here, "this" is used as the self identifier,
    // but it can be any identifier.
    member this.X1 = x1
    member this.Y1 = y1
    member this.X2 = x2
    member this.Y2 = y2
    // A static method.
    static member intersection(rect1: RectangleXY, rect2: RectangleXY) =
        let x1 = maxFloat rect1.X1 rect2.X1
        let y1 = maxFloat rect1.Y1 rect2.Y1
        let x2 = minFloat rect1.X2 rect2.X2
        let y2 = minFloat rect1.Y2 rect2.Y2

        let result: RectangleXY option =
            if (x2 > x1 && y2 > y1) then
                Some(RectangleXY(x1, y1, x2, y2))
            else
                None

        result

// Test code.
let testIntersection =
    let r1 = RectangleXY(10.0, 10.0, 20.0, 20.0)
    let r2 = RectangleXY(15.0, 15.0, 25.0, 25.0)
    let r3: RectangleXY option = RectangleXY.intersection (r1, r2)

    match r3 with
    | Some(r3) -> printfn "Intersection rectangle: %f %f %f %f" r3.X1 r3.Y1 r3.X2 r3.Y2
    | None -> printfn "No intersection found."

testIntersection
```

## See also

- Members

# Attributes (F#)

Attributes enable metadata to be applied to a programming construct.

## Syntax

```fsharp
[<target:attribute-name(arguments)>]
```

## Remarks

In the previous syntax, the *target* is optional and, if present, specifies the kind of program entity that the attribute applies to. Valid values for *target* are shown in the table that appears later in this document.

The *attribute-name* refers to the name (possibly qualified with namespaces) of a valid attribute type, with or without the suffix `Attribute` that is usually used in attribute type names. For example, the type `ObsoleteAttribute` can be shortened to just `Obsolete` in this context.

The *arguments* are the arguments to the constructor for the attribute type. If an attribute has a parameterless constructor, the argument list and parentheses can be omitted. Attributes support both positional arguments and named arguments. *Positional arguments* are arguments that are used in the order in which they appear. Named arguments can be used if the attribute has public properties. You can set these by using the following syntax in the argument list.

```fsharp
property-name = property-value
```

Such property initializations can be in any order, but they must follow any positional arguments. The following is an example of an attribute that uses positional arguments and property initializations:

```fsharp
open System.Runtime.InteropServices

[<DllImport("kernel32", SetLastError=true)>]
extern bool CloseHandle(nativeint handle)
```

In this example, the attribute is `DllImportAttribute`, here used in shortened form. The first argument is a positional parameter and the second is a property.

Attributes are a .NET programming construct that enables an object known as an *attribute* to be associated with a type or other program element. The program element to which an attribute is applied is known as the *attribute target*. The attribute usually contains metadata about its target. In this context, metadata could be any data about the type other than its fields and members.

Attributes in F# can be applied to the following programming constructs: functions, methods, assemblies, modules, types (classes, records, structures, interfaces, delegates, enumerations, unions, and so on), constructors, properties, fields, parameters, type parameters, and return values. Attributes are not allowed on `let` bindings inside classes, expressions, or workflow expressions.

Typically, the attribute declaration appears directly before the declaration of the attribute target. Multiple attribute declarations can be used together, as follows:

```fsharp
[<Owner("Jason Carlson")>]
[<Company("Microsoft")>]
type SomeType1 =
```

You can query attributes at run time by using .NET reflection.

You can declare multiple attributes individually, as in the previous code example, or you can declare them in one set of brackets if you use a semicolon to separate the individual attributes and constructors, as follows:

```fsharp
[<Owner("Darren Parker"); Company("Microsoft")>]
type SomeType2 =
```

Typically encountered attributes include the `Obsolete` attribute, attributes for security considerations, attributes for COM support, attributes that relate to ownership of code, and attributes indicating whether a type can be serialized. The following example demonstrates the use of the `Obsolete` attribute.

```fsharp
open System

[<Obsolete("Do not use. Use newFunction instead.")>]
let obsoleteFunction x y =
  x + y

let newFunction x y =
  x + 2 * y

// The use of the obsolete function produces a warning.
let result1 = obsoleteFunction 10 100
let result2 = newFunction 10 100
```

For the attribute targets `assembly` and `module`, you apply the attributes to a top-level `do` binding in your assembly. You can include the word `assembly` or ``` ``module`` ``` in the attribute declaration, as follows:

```fsharp
open System.Reflection
[<assembly:AssemblyVersionAttribute("1.0.0.0")>]
[<``module``:MyCustomModuleAttribute>]
do
   printfn "Executing..."
```

If you omit the attribute target for an attribute applied to a `do` binding, the F# compiler attempts to determine the attribute target that makes sense for that attribute. Many attribute classes have an attribute of type `System.AttributeUsageAttribute` that includes information about the possible targets supported for that attribute. If the `System.AttributeUsageAttribute` indicates that the attribute supports functions as targets, the attribute is taken to apply to the main entry point of the program. If the `System.AttributeUsageAttribute` indicates that the attribute supports assemblies as targets, the compiler takes the attribute to apply to the assembly. Most attributes do not apply to both functions and assemblies, but in cases where they do, the attribute is taken to apply to the program's main function. If the attribute target is specified explicitly, the attribute is applied to the specified target.

Although you do not usually need to specify the attribute target explicitly, valid values for *target* in an attribute along with examples of usage are shown in the following table:

<table>
  <tr>
    <th>Attribute target</td>
    <th>Example</td>
  </tr>
  <tr>
    <td>assembly</td>
    <td>

```fsharp
[<assembly: AssemblyVersion("1.0.0.0")>]
```

</td>
  </tr>
  <tr>
    <td>module</td>
    <td>

```fsharp
[<``module``: MyCustomAttributeThatWorksOnModules>]
```

</td>
  </tr>
  <tr>
    <td>method</td>
    <td>

```fsharp
[<MyCustomAttributeThatWorksOnMethods>]
let someFunction() = 42
```

</td>
  </tr>
  <tr>
    <td>class</td>
    <td>

```fsharp
[<MyCustomAttributeThatWorksOnClasses>]
type MyClass(myValue: int) =
    member _.MyValue = myValue
```

</td>
  </tr>
  <tr>
    <td>struct</td>
    <td>

```fsharp
[<MyCustomAttributeThatWorksOnStructs>]
[<Struct>]
type MyStruct(myValue: int) =
    member _.MyValue = myValue
```

</td>
  </tr>
  <tr>
    <td>interface</td>
    <td>

```fsharp
[<MyCustomAttributeThatWorksOnInterfaces>]
type MyInterface =
    abstract member Prop: string
```

</td>
  </tr>
  <tr>
    <td>enum</td>
    <td>

```fsharp
[<MyCustomAttributeThatWorksOnEnums>]
type Color =
    | Red = 0
    | Green = 1
    | Blue = 2
```

</td>
  </tr>
  <tr>
    <td>constructor</td>
    <td>

```fsharp
type MyClass(myValue: int) =
    member _.MyValue = myValue

    [<MyCustomAttributeThatWorksOnCtors>]
    new () = MyClass 42
```

</td>
  </tr>
  <tr>
    <td>return</td>
    <td>

```fsharp
let function1 x : [<return: MyCustomAttributeThatWorksOnReturns>] int = x + 1
```

</td>
  </tr>
  <tr>
    <td>field</td>
    <td>

```fsharp
[<DefaultValue>] val mutable x: int
```

</td>
  </tr>
  <tr>
    <td>property</td>
    <td>

```fsharp
[<Obsolete>] this.MyProperty = x
```

</td>
  </tr>
  <tr>
    <td>param</td>
    <td>

```fsharp
member this.MyMethod([<Out>] x : ref<int>) = x := 10
```

</td>
  </tr>
  <tr>
    <td>type</td>
    <td>

```fsharp
[<type: StructLayout(LayoutKind.Sequential)>]
type MyStruct =
  struct
    val x : byte
    val y : int
  end
```

</td>
  </tr>
</table>

## See also

- F# Language Reference

## API reference

All public types, functions and members, read from the published package.

### Microsoft.FSharp.Core.ResultModule

```fsharp
namespace Microsoft.FSharp.Core
/// Contains operations for working with values of type `Microsoft.FSharp.Core.FSharpResult`2`.
[<CompilationRepresentation (enum<CompilationRepresentationFlags> (4))>]
module Result =
  /// `bind f inp` evaluates to `match inp with Error e -> Error e | Ok x -> f x`
  /// binder: A function that takes the value of type T from a result and transforms it into
  /// a result containing a value of type U.
  /// result: The input result.
  /// Returns: A result of the output type of the binder.
  /// Example:
  /// let tryParse (input: string) =
  ///     match System.Int32.TryParse input with
  ///     | true, v -> Ok v
  ///     | false, _ -> Error "couldn't parse"
  /// Error "message" |> Result.bind tryParse // evaluates to Error "message"
  /// Ok "42" |> Result.bind tryParse // evaluates to Ok 42
  /// Ok "Forty-two" |> Result.bind tryParse // evaluates to Error "couldn't parse"
  val inline bind: binder: ('T -> Result<'U,'TError>) -> result: Result<'T,'TError> -> Result<'U,'TError>
  /// Evaluates to true if `result` is `Ok` and its value is equal to `value`.
  /// value: The value to test for equality.
  /// result: The input result.
  /// Returns: True if the result is `Ok` and contains a value equal to `value`, otherwise false.
  /// Example:
  /// (99, Error 99) ||> Result.contains // evaluates to false
  /// (99, Ok 99) ||> Result.contains // evaluates to true
  /// (99, Ok 100) ||> Result.contains // evaluates to false
  val inline contains: value: 'T -> result: Result<'T,'Error> -> bool when 'T: equality
  /// `count inp` evaluates to `match inp with Error _ -> 0 | Ok _ -> 1`.
  /// result: The input result.
  /// Returns: A zero if the result is Error, a one otherwise.
  /// Example:
  /// Error 99 |> Result.count // evaluates to 0
  /// Ok 99 |> Result.count // evaluates to 1
  val inline count: result: Result<'T,'Error> -> int
  /// Gets the value of the result if the result is `Ok`, otherwise returns the specified default value.
  /// value: The specified default value.
  /// result: The input result.
  /// Returns: The result if the result is Ok, else the default value.
  /// Example:
  /// Result.defaultValue 2 (Error 3) // evaluates to 2
  /// Result.defaultValue 2 (Ok 1) // evaluates to 1
  val inline defaultValue: value: 'T -> result: Result<'T,'Error> -> 'T
  /// Gets the value of the result if the result is `Ok`, otherwise evaluates `defThunk` and returns the result.
  /// defThunk: A thunk that provides a default value when evaluated.
  /// result: The input result.
  /// Returns: The result if the result is Ok, else the result of evaluating `defThunk`.
  /// `defThunk` is not evaluated unless `result` is `Error`.
  /// Example:
  /// Ok 1 |> Result.defaultWith (fun error -> 99) // evaluates to 1
  /// Error 2 |> Result.defaultWith (fun error -> 99) // evaluates to 99
  val inline defaultWith: defThunk: ('Error -> 'T) -> result: Result<'T,'Error> -> 'T
  /// `exists p inp` evaluates to `match inp with Error _ -> false | Ok x -> p x`.
  /// predicate: A function that evaluates to a boolean when given a value from the result type.
  /// result: The input result.
  /// Returns: False if the result is Error, otherwise it returns the result of applying the predicate
  /// to the result value.
  /// Example:
  /// Error 6 |> Result.exists (fun x -> x >= 5) // evaluates to false
  /// Ok 42 |> Result.exists (fun x -> x >= 5) // evaluates to true
  /// Ok 4 |> Result.exists (fun x -> x >= 5) // evaluates to false
  val inline exists: predicate: ('T -> bool) -> result: Result<'T,'Error> -> bool
  /// `fold f s inp` evaluates to `match inp with Error _ -> s | Ok x -> f s x`.
  /// folder: A function to update the state data when given a value from an result.
  /// state: The initial state.
  /// result: The input result.
  /// Returns: The original state if the result is Error, otherwise it returns the updated state with the folder
  /// and the result value.
  /// Example:
  /// (0, Error 2) ||> Result.fold (fun accum x -> accum + x * 2) // evaluates to 0
  /// (0, Ok 1) ||> Result.fold (fun accum x -> accum + x * 2) // evaluates to 2
  /// (10, Ok 1) ||> Result.fold (fun accum x -> accum + x * 2) // evaluates to 12
  val inline fold<'T,'Error,'State> : folder: ('State -> 'T -> 'State) -> state: 'State -> result: Result<'T,'Error> -> 'State
  /// `foldBack f inp s` evaluates to `match inp with Error _ -> s | Ok x -> f x s`.
  /// folder: A function to update the state data when given a value from an result.
  /// result: The input result.
  /// state: The initial state.
  /// Returns: The original state if the result is Error, otherwise it returns the updated state with the folder
  /// and the result value.
  /// Example:
  /// (Error 2, 0) ||> Result.foldBack (fun x accum -> accum + x * 2) // evaluates to 0
  /// (Ok 1, 0) ||> Result.foldBack (fun x accum -> accum + x * 2) // evaluates to 2
  /// (Ok 1, 10) ||> Result.foldBack (fun x accum -> accum + x * 2) // evaluates to 12
  val inline foldBack<'T,'Error,'State> : folder: ('T -> 'State -> 'State) -> result: Result<'T,'Error> -> state: 'State -> 'State
  /// `forall p inp` evaluates to `match inp with Error _ -> true | Ok x -> p x`.
  /// predicate: A function that evaluates to a boolean when given a value from the result type.
  /// result: The input result.
  /// Returns: True if the result is Error, otherwise it returns the result of applying the predicate
  /// to the result value.
  /// Example:
  /// Error 1 |> Result.forall (fun x -> x >= 5) // evaluates to true
  /// Ok 42 |> Result.forall (fun x -> x >= 5) // evaluates to true
  /// Ok 4 |> Result.forall (fun x -> x >= 5) // evaluates to false
  val inline forall: predicate: ('T -> bool) -> result: Result<'T,'Error> -> bool
  /// Returns true if the result is Error.
  /// result: The input result.
  /// Returns: True if the result is Error.
  /// Example:
  /// Ok 42 |> Result.isError // evaluates to false
  /// Error 42 |> Result.isError // evaluates to true
  val inline isError: result: Result<'T,'Error> -> bool
  /// Returns true if the result is Ok.
  /// result: The input result.
  /// Returns: True if the result is OK.
  /// Example:
  /// Ok 42 |> Result.isOk // evaluates to true
  /// Error 42 |> Result.isOk // evaluates to false
  val inline isOk: result: Result<'T,'Error> -> bool
  /// `iter f inp` executes `match inp with Error _ -> () | Ok x -> f x`.
  /// action: A function to apply to the result value.
  /// result: The input result.
  /// Example:
  /// Error "Hello world" |> Result.iter (printfn "%s") // does nothing
  /// Ok "Hello world" |> Result.iter (printfn "%s") // prints "Hello world"
  val inline iter: action: ('T -> unit) -> result: Result<'T,'Error> -> unit
  /// `map f inp` evaluates to `match inp with Error e -> Error e | Ok x -> Ok (f x)`.
  /// mapping: A function to apply to the OK result value.
  /// result: The input result.
  /// Returns: A result of the input value after applying the mapping function, or Error if the input is Error.
  /// Example:
  /// Ok 1 |> Result.map (fun x -> "perfect") // evaluates to Ok "perfect"
  /// Error "message" |> Result.map (fun x -> "perfect") // evaluates to Error "message"
  val inline map: mapping: ('T -> 'U) -> result: Result<'T,'TError> -> Result<'U,'TError>
  /// `map f inp` evaluates to `match inp with Error x -> Error (f x) | Ok v -> Ok v`.
  /// mapping: A function to apply to the Error result value.
  /// result: The input result.
  /// Returns: A result of the error value after applying the mapping function, or Ok if the input is Ok.
  /// Example:
  /// Ok 1 |> Result.mapError (fun x -> "bar") // evaluates to Ok 1
  /// Error "foo" |> Result.mapError (fun x -> "bar") // evaluates to Error "bar"
  val inline mapError: mapping: ('TError -> 'U) -> result: Result<'T,'TError> -> Result<'T,'U>
  /// Convert the result to an array of length 0 or 1.
  /// result: The input result.
  /// Returns: The result array.
  /// Example:
  /// Error 42 |> Result.toArray // evaluates to [||]
  /// Ok 42 |> Result.toArray // evaluates to [| 42 |]
  val inline toArray: result: Result<'T,'Error> -> 'T array
  /// Convert the result to a list of length 0 or 1.
  /// result: The input result.
  /// Returns: The result list.
  /// Example:
  /// Error 42 |> Result.toList // evaluates to []
  /// Ok 42 |> Result.toList // evaluates to [ 42 ]
  val inline toList: result: Result<'T,'Error> -> 'T list
  /// Convert the result to an Option value.
  /// result: The input result.
  /// Returns: The option value.
  /// Example:
  /// Error 42 |> Result.toOption // evaluates to None
  /// Ok 42 |> Result.toOption // evaluates to Some 42
  val inline toOption: result: Result<'T,'Error> -> 'T option
  /// Convert the result to an Option value.
  /// result: The input result.
  /// Returns: The result value.
  /// Example:
  /// Error 42 |> Result.toOption // evaluates to ValueNone
  /// Ok 42 |> Result.toOption // evaluates to ValueSome 42
  val inline toValueOption: result: Result<'T,'Error> -> 'T voption

```

### Microsoft.FSharp.Core.OptionModule

```fsharp
namespace Microsoft.FSharp.Core
/// Contains operations for working with options.
[<CompilationRepresentation (enum<CompilationRepresentationFlags> (4))>]
module Option =
  /// `bind f inp` evaluates to `match inp with None -> None | Some x -> f x`
  /// binder: A function that takes the value of type T from an option and transforms it into
  /// an option containing a value of type U.
  /// option: The input option.
  /// Returns: An option of the output type of the binder.
  /// Example:
  /// let tryParse (input: string) =
  ///     match System.Int32.TryParse input with
  ///     | true, v -> Some v
  ///     | false, _ -> None
  /// None |> Option.bind tryParse // evaluates to None
  /// Some "42" |> Option.bind tryParse // evaluates to Some 42
  /// Some "Forty-two" |> Option.bind tryParse // evaluates to None
  val inline bind: binder: ('T -> 'U option) -> option: 'T option -> 'U option
  /// Evaluates to true if `option` is `Some` and its value is equal to `value`.
  /// value: The value to test for equality.
  /// option: The input option.
  /// Returns: True if the option is `Some` and contains a value equal to `value`, otherwise false.
  /// Example:
  /// (99, None) ||> Option.contains // evaluates to false
  /// (99, Some 99) ||> Option.contains // evaluates to true
  /// (99, Some 100) ||> Option.contains // evaluates to false
  val inline contains: value: 'T -> option: 'T option -> bool when 'T: equality
  /// `count inp` evaluates to `match inp with None -> 0 | Some _ -> 1`.
  /// option: The input option.
  /// Returns: A zero if the option is None, a one otherwise.
  /// Example:
  /// None |> Option.count // evaluates to 0
  /// Some 99 |> Option.count // evaluates to 1
  val inline count: option: 'T option -> int
  /// Gets the value of the option if the option is `Some`, otherwise returns the specified default value.
  /// value: The specified default value.
  /// option: The input option.
  /// Returns: The option if the option is Some, else the default value.
  /// Identical to the built-in `defaultArg` operator, except with the arguments swapped.
  /// Example:
  /// (99, None) ||> Option.defaultValue // evaluates to 99
  /// (99, Some 42) ||> Option.defaultValue // evaluates to 42
  val inline defaultValue: value: 'T -> option: 'T option -> 'T
  /// Gets the value of the option if the option is `Some`, otherwise evaluates `defThunk` and returns the result.
  /// defThunk: A thunk that provides a default value when evaluated.
  /// option: The input option.
  /// Returns: The option if the option is Some, else the result of evaluating `defThunk`.
  /// `defThunk` is not evaluated unless `option` is `None`.
  /// Example:
  /// None |> Option.defaultWith (fun () -> 99) // evaluates to 99
  /// Some 42 |> Option.defaultWith (fun () -> 99) // evaluates to 42
  val inline defaultWith: defThunk: (unit -> 'T) -> option: 'T option -> 'T
  /// `exists p inp` evaluates to `match inp with None -> false | Some x -> p x`.
  /// predicate: A function that evaluates to a boolean when given a value from the option type.
  /// option: The input option.
  /// Returns: False if the option is None, otherwise it returns the result of applying the predicate
  /// to the option value.
  /// Example:
  /// None |> Option.exists (fun x -> x >= 5) // evaluates to false
  /// Some 42 |> Option.exists (fun x -> x >= 5) // evaluates to true
  /// Some 4 |> Option.exists (fun x -> x >= 5) // evaluates to false
  val inline exists: predicate: ('T -> bool) -> option: 'T option -> bool
  /// `filter f inp` evaluates to `match inp with None -> None | Some x -> if f x then Some x else None`.
  /// predicate: A function that evaluates whether the value contained in the option should remain, or be filtered out.
  /// option: The input option.
  /// Returns: The input if the predicate evaluates to true; otherwise, None.
  /// Example:
  /// None |> Option.filter (fun x -> x >= 5) // evaluates to None
  /// Some 42 |> Option.filter (fun x -> x >= 5) // evaluates to Some 42
  /// Some 4 |> Option.filter (fun x -> x >= 5) // evaluates to None
  val inline filter: predicate: ('T -> bool) -> option: 'T option -> 'T option
  /// `flatten inp` evaluates to `match inp with None -> None | Some x -> x`
  /// option: The input option.
  /// Returns: The input value if the value is Some; otherwise, None.
  /// `flatten` is equivalent to `bind id`.
  /// Example:
  /// (None: int option option) |> Option.flatten // evaluates to None
  /// (Some ((None: int option))) |> Option.flatten // evaluates to None
  /// (Some (Some 42)) |> Option.flatten // evaluates to Some 42
  val inline flatten: option: 'T option option -> 'T option
  /// `fold f s inp` evaluates to `match inp with None -> s | Some x -> f s x`.
  /// folder: A function to update the state data when given a value from an option.
  /// state: The initial state.
  /// option: The input option.
  /// Returns: The original state if the option is None, otherwise it returns the updated state with the folder
  /// and the option value.
  /// Example:
  /// (0, None) ||> Option.fold (fun accum x -> accum + x * 2) // evaluates to 0
  /// (0, Some 1) ||> Option.fold (fun accum x -> accum + x * 2) // evaluates to 2
  /// (10, Some 1) ||> Option.fold (fun accum x -> accum + x * 2) // evaluates to 12
  val inline fold<'T,'State> : folder: ('State -> 'T -> 'State) -> state: 'State -> option: 'T option -> 'State
  /// `fold f inp s` evaluates to `match inp with None -> s | Some x -> f x s`.
  /// folder: A function to update the state data when given a value from an option.
  /// option: The input option.
  /// state: The initial state.
  /// Returns: The original state if the option is None, otherwise it returns the updated state with the folder
  /// and the option value.
  /// Example:
  /// (None, 0) ||> Option.foldBack (fun x accum -> accum + x * 2) // evaluates to 0
  /// (Some 1, 0) ||> Option.foldBack (fun x accum -> accum + x * 2) // evaluates to 2
  /// (Some 1, 10) ||> Option.foldBack (fun x accum -> accum + x * 2) // evaluates to 12
  val inline foldBack: folder: ('T -> 'State -> 'State) -> option: 'T option -> state: 'State -> 'State
  /// `forall p inp` evaluates to `match inp with None -> true | Some x -> p x`.
  /// predicate: A function that evaluates to a boolean when given a value from the option type.
  /// option: The input option.
  /// Returns: True if the option is None, otherwise it returns the result of applying the predicate
  /// to the option value.
  /// Example:
  /// None |> Option.forall (fun x -> x >= 5) // evaluates to true
  /// Some 42 |> Option.forall (fun x -> x >= 5) // evaluates to true
  /// Some 4 |> Option.forall (fun x -> x >= 5) // evaluates to false
  val inline forall: predicate: ('T -> bool) -> option: 'T option -> bool
  /// Gets the value associated with the option.
  /// option: The input option.
  /// Returns: The value within the option.
  /// Thrown when the option is None.
  /// Example:
  /// Some 42 |> Option.get // evaluates to 42
  /// (None: int option) |> Option.get // throws exception!
  val get: option: 'T option -> 'T
  /// Returns true if the option is None.
  /// option: The input option.
  /// Returns: True if the option is None.
  /// Example:
  /// None |> Option.isNone // evaluates to true
  /// Some 42 |> Option.isNone // evaluates to false
  val inline isNone: option: 'T option -> bool
  /// Returns true if the option is not None.
  /// option: The input option.
  /// Returns: True if the option is not None.
  /// Example:
  /// None |> Option.isSome // evaluates to false
  /// Some 42 |> Option.isSome // evaluates to true
  val inline isSome: option: 'T option -> bool
  /// `iter f inp` executes `match inp with None -> () | Some x -> f x`.
  /// action: A function to apply to the option value.
  /// option: The input option.
  /// Example:
  /// None |> Option.iter (printfn "%s") // does nothing
  /// Some "Hello world" |> Option.iter (printfn "%s") // prints "Hello world"
  val inline iter: action: ('T -> unit) -> option: 'T option -> unit
  /// `map f inp` evaluates to `match inp with None -> None | Some x -> Some (f x)`.
  /// mapping: A function to apply to the option value.
  /// option: The input option.
  /// Returns: An option of the input value after applying the mapping function, or None if the input is None.
  /// Example:
  /// None |> Option.map (fun x -> x * 2) // evaluates to None
  /// Some 42 |> Option.map (fun x -> x * 2) // evaluates to Some 84
  val inline map: mapping: ('T -> 'U) -> option: 'T option -> 'U option
  /// `map f option1 option2` evaluates to `match option1, option2 with Some x, Some y -> Some (f x y) | _ -> None`.
  /// mapping: A function to apply to the option values.
  /// option1: The first option.
  /// option2: The second option.
  /// Returns: An option of the input values after applying the mapping function, or None if either input is None.
  /// Example:
  /// (None, None) ||> Option.map2 (fun x y -> x + y) // evaluates to None
  /// (Some 5, None) ||> Option.map2 (fun x y -> x + y) // evaluates to None
  /// (None, Some 10) ||> Option.map2 (fun x y -> x + y) // evaluates to None
  /// (Some 5, Some 10) ||> Option.map2 (fun x y -> x + y) // evaluates to Some 15
  val inline map2: mapping: ('T1 -> 'T2 -> 'U) -> option1: 'T1 option -> option2: 'T2 option -> 'U option
  /// `map f option1 option2 option3` evaluates to `match option1, option2, option3 with Some x, Some y, Some z -> Some (f x y z) | _ -> None`.
  /// mapping: A function to apply to the option values.
  /// option1: The first option.
  /// option2: The second option.
  /// option3: The third option.
  /// Returns: An option of the input values after applying the mapping function, or None if any input is None.
  /// Example:
  /// (None, None, None) |||> Option.map3 (fun x y z -> x + y + z) // evaluates to None
  /// (Some 100, None, None) |||> Option.map3 (fun x y z -> x + y + z) // evaluates to None
  /// (None, Some 100, None) |||> Option.map3 (fun x y z -> x + y + z) // evaluates to None
  /// (None, None, Some 100) |||> Option.map3 (fun x y z -> x + y + z) // evaluates to None
  /// (Some 5, Some 100, Some 10) |||> Option.map3 (fun x y z -> x + y + z) // evaluates to Some 115
  val inline map3: mapping: ('T1 -> 'T2 -> 'T3 -> 'U) -> option1: 'T1 option -> option2: 'T2 option -> option3: 'T3 option -> 'U option
  /// Convert a Nullable value to an option.
  /// value: The input nullable value.
  /// Returns: The result option.
  /// Example:
  /// System.Nullable<int>() |> Option.ofNullable // evaluates to None
  /// System.Nullable(42) |> Option.ofNullable // evaluates to Some 42
  val inline ofNullable: value: System.Nullable<'T> -> 'T option when 'T: (new: unit -> 'T) and 'T: struct and 'T :> System.ValueType
  /// Convert a potentially null value to an option.
  /// value: The input value.
  /// Returns: The result option.
  /// Example:
  /// (null: string) |> Option.ofObj // evaluates to None
  /// "not a null string" |> Option.ofObj // evaluates to (Some "not a null string")
  val inline ofObj: value: ('T | null) -> 'T option when 'T: not struct and 'T: not null
  /// Convert a value option to an option.
  /// voption: The input value option.
  /// Returns: The resulting option.
  /// Example:
  /// ValueSome 42 |> Option.ofValueOption // evaluates to Some 42
  /// (ValueNone: int voption) |> Option.ofValueOption // evaluates to None
  val inline ofValueOption: voption: 'T voption -> 'T option
  /// Returns `option` if it is `Some`, otherwise returns `ifNone`.
  /// ifNone: The value to use if `option` is `None`.
  /// option: The input option.
  /// Returns: The option if the option is Some, else the alternate option.
  /// Example:
  /// ((None: int Option), None) ||> Option.orElse // evaluates to None
  /// (Some 99, None) ||> Option.orElse // evaluates to Some 99
  /// (None, Some 42) ||> Option.orElse // evaluates to Some 42
  /// (Some 99, Some 42) ||> Option.orElse // evaluates to Some 42
  val inline orElse: ifNone: 'T option -> option: 'T option -> 'T option
  /// Returns `option` if it is `Some`, otherwise evaluates `ifNoneThunk` and returns the result.
  /// ifNoneThunk: A thunk that provides an alternate option when evaluated.
  /// option: The input option.
  /// Returns: The option if the option is Some, else the result of evaluating `ifNoneThunk`.
  /// `ifNoneThunk` is not evaluated unless `option` is `None`.
  /// Example:
  /// (None: int Option) |> Option.orElseWith (fun () -> None) // evaluates to None
  /// None |> Option.orElseWith (fun () -> (Some 99)) // evaluates to Some 99
  /// Some 42 |> Option.orElseWith (fun () -> None) // evaluates to Some 42
  /// Some 42 |> Option.orElseWith (fun () -> (Some 99)) // evaluates to Some 42
  val inline orElseWith: ifNoneThunk: (unit -> 'T option) -> option: 'T option -> 'T option
  /// Convert the option to an array of length 0 or 1.
  /// option: The input option.
  /// Returns: The result array.
  /// Example:
  /// (None: int option) |> Option.toArray // evaluates to [||]
  /// Some 42 |> Option.toArray // evaluates to [|42|]
  val inline toArray: option: 'T option -> 'T array
  /// Convert the option to a list of length 0 or 1.
  /// option: The input option.
  /// Returns: The result list.
  /// Example:
  /// (None: int option) |> Option.toList // evaluates to []
  /// Some 42 |> Option.toList // evaluates to [42]
  val inline toList: option: 'T option -> 'T list
  /// Convert the option to a Nullable value.
  /// option: The input option.
  /// Returns: The result value.
  /// Example:
  /// (None: int option) |> Option.toNullable // evaluates to new System.Nullable<int>()
  /// Some 42 |> Option.toNullable // evaluates to new System.Nullable(42)
  val inline toNullable: option: 'T option -> System.Nullable<'T> when 'T: (new: unit -> 'T) and 'T: struct and 'T :> System.ValueType
  /// Convert an option to a potentially null value.
  /// value: The input value.
  /// Returns: The result value, which is null if the input was None.
  /// Example:
  /// (None: string option) |> Option.toObj // evaluates to null
  /// Some "not a null string" |> Option.toObj // evaluates to "not a null string"
  val inline toObj: value: 'T option -> 'T | null when 'T: not struct
  /// Convert an option to a value option.
  /// option: The input option.
  /// Returns: The resulting value option.
  /// Example:
  /// Some 42 |> Option.toValueOption // evaluates to ValueSome 42
  /// (None: int option) |> Option.toValueOption // evaluates to ValueNone
  val inline toValueOption: option: 'T option -> 'T voption

```

### Microsoft.FSharp.Core.CustomOperationAttribute

```fsharp
namespace Microsoft.FSharp.Core
/// Indicates that a member on a computation builder type is a custom query operator,
/// and indicates the name of that operator.
[<System.AttributeUsage (enum<System.AttributeTargets> (64), AllowMultiple = false); Sealed>]
type CustomOperationAttribute =
  inherit System.Attribute
  /// Creates an instance of the attribute
  /// Returns: CustomOperationAttribute
  new: name: string -> CustomOperationAttribute
  /// Create an instance of attribute with empty name
  /// Returns: CustomOperationAttribute
  new: unit -> CustomOperationAttribute
  /// Indicates if the custom operation supports the use of 'into' immediately after the use of the operation in a query or other computation expression to consume the results of the operation
  member AllowIntoPattern: bool with get, set
  /// Indicates if the custom operation is an operation similar to a group join in a sequence computation, supporting two inputs and a correlation constraint, and generating a group
  member IsLikeGroupJoin: bool with get, set
  /// Indicates if the custom operation is an operation similar to a join in a sequence computation, supporting two inputs and a correlation constraint
  member IsLikeJoin: bool with get, set
  /// Indicates if the custom operation is an operation similar to a zip in a sequence computation, supporting two inputs
  member IsLikeZip: bool with get, set
  /// Indicates the name used for the 'on' part of the custom query operator for join-like operators
  member JoinConditionWord: string with get, set
  /// Indicates if the custom operation maintains the variable space of the query of computation expression
  member MaintainsVariableSpace: bool with get, set
  /// Indicates if the custom operation maintains the variable space of the query of computation expression through the use of a bind operation
  member MaintainsVariableSpaceUsingBind: bool with get, set
  /// Get the name of the custom operation when used in a query or other computation expression
  member Name: string

```

### Microsoft.FSharp.Core.ProjectionParameterAttribute

```fsharp
namespace Microsoft.FSharp.Core
/// Indicates that, when a custom operator is used in a computation expression,
/// a parameter is automatically parameterized by the variable space of the computation expression
[<System.AttributeUsage (enum<System.AttributeTargets> (2048), AllowMultiple = false); Sealed>]
type ProjectionParameterAttribute =
  inherit System.Attribute
  /// Creates an instance of the attribute
  /// Returns: ProjectionParameterAttribute
  new: unit -> ProjectionParameterAttribute

```

### Microsoft.FSharp.Control.FSharpAsync

```fsharp
namespace Microsoft.FSharp.Control
/// Holds static members for creating and manipulating asynchronous computations.
/// See also F# Language Guide - Async Workflows.
[<Sealed; CompiledName ("FSharpAsync")>]
type Async =
  /// Creates three functions that can be used to implement the .NET 1.0 Asynchronous
  /// Programming Model (APM) for a given asynchronous computation.
  /// computation: A function generating the asynchronous computation to split into the traditional
  /// .NET Asynchronous Programming Model.
  /// Returns: A tuple of the begin, end, and cancel members.
  /// Example: </example-tbd>
  static member AsBeginEnd: computation: ('Arg -> Async<'T>) -> ('Arg * System.AsyncCallback * objnull -> System.IAsyncResult) * (System.IAsyncResult -> 'T) * (System.IAsyncResult -> unit)
  /// Creates an asynchronous computation that waits for a single invocation of a CLI
  /// event by adding a handler to the event. Once the computation completes or is
  /// cancelled, the handler is removed from the event.
  /// The computation will respond to cancellation while waiting for the event. If a
  /// cancellation occurs, and `cancelAction` is specified, then it is executed, and
  /// the computation continues to wait for the event.
  /// If `cancelAction` is not specified, then cancellation causes the computation
  /// to cancel immediately.
  /// event: The event to handle once.
  /// cancelAction: An optional function to execute instead of cancelling when a
  /// cancellation is issued.
  /// Returns: An asynchronous computation that waits for the event to be invoked.
  /// Example: </example-tbd>
  static member AwaitEvent: event: IEvent<'Del,'T> * ?cancelAction: (unit -> unit) -> Async<'T> when 'Del: delegate<'T,unit> and 'Del :> System.Delegate and 'Del: not null
  /// Creates an asynchronous computation that will wait on the IAsyncResult.
  /// The computation returns true if the handle indicated a result within the given timeout.
  /// iar: The IAsyncResult to wait on.
  /// millisecondsTimeout: The timeout value in milliseconds.  If one is not provided
  /// then the default value of -1 corresponding to `System.Threading.Timeout.Infinite`.
  /// Returns: An asynchronous computation that waits on the given `IAsyncResult`.
  /// Example: </example-tbd>
  static member AwaitIAsyncResult: iar: System.IAsyncResult * ?millisecondsTimeout: int -> Async<bool>
  /// Return an asynchronous computation that will wait for the given task to complete and return
  /// its result.
  /// task: The task to await.
  /// If an exception occurs in the asynchronous computation then an exception is re-raised by this
  /// function.
  /// If the task is cancelled then `System.Threading.Tasks.TaskCanceledException` is raised. Note
  /// that the task may be governed by a different cancellation token to the overall async computation
  /// where the AwaitTask occurs. In practice you should normally start the task with the
  /// cancellation token returned by `let! ct = Async.CancellationToken`, and catch
  /// any `System.Threading.Tasks.TaskCanceledException` at the point where the
  /// overall async is started.
  /// Example: </example-tbd>
  static member AwaitTask: task: System.Threading.Tasks.Task<'T> -> Async<'T>
  /// Return an asynchronous computation that will wait for the given task to complete and return
  /// its result.
  /// task: The task to await.
  /// If an exception occurs in the asynchronous computation then an exception is re-raised by this
  /// function.
  /// If the task is cancelled then `System.Threading.Tasks.TaskCanceledException` is raised. Note
  /// that the task may be governed by a different cancellation token to the overall async computation
  /// where the AwaitTask occurs. In practice you should normally start the task with the
  /// cancellation token returned by `let! ct = Async.CancellationToken`, and catch
  /// any `System.Threading.Tasks.TaskCanceledException` at the point where the
  /// overall async is started.
  /// Example: </example-tbd>
  static member AwaitTask: task: System.Threading.Tasks.Task -> Async<unit>
  /// Creates an asynchronous computation that will wait on the given WaitHandle.
  /// The computation returns true if the handle indicated a result within the given timeout.
  /// waitHandle: The `WaitHandle` that can be signalled.
  /// millisecondsTimeout: The timeout value in milliseconds.  If one is not provided
  /// then the default value of -1 corresponding to `System.Threading.Timeout.Infinite`.
  /// Returns: An asynchronous computation that waits on the given `WaitHandle`.
  /// Example: </example-tbd>
  static member AwaitWaitHandle: waitHandle: System.Threading.WaitHandle * ?millisecondsTimeout: int -> Async<bool>
  /// Raises the cancellation condition for the most recent set of asynchronous computations started
  /// without any specific CancellationToken. Replaces the global CancellationTokenSource with a new
  /// global token source for any asynchronous computations created after this point without any
  /// specific CancellationToken.
  /// Example:
  /// let primes = [ 2; 3; 5; 7; 11 ]
  /// let computations =
  ///     [ for i in primes do
  ///             async {
  ///                 do! Async.Sleep(i * 1000)
  ///                 printfn $"{i}"
  ///             }
  ///     ]
  /// try
  ///     let t =
  ///         Async.Parallel(computations, 3) |> Async.StartAsTask
  ///     Thread.Sleep(6000)
  ///     Async.CancelDefaultToken()
  ///     printfn $"Tasks Finished: %A{t.Result}"
  /// with
  /// | :? System.AggregateException as ae -> printfn $"Tasks Not Finished: {ae.Message}"
  /// This will print "2" 2 seconds from start, "3" 3 seconds from start, "5" 5 seconds from start, cease computation and
  /// then print "Tasks Not Finished: One or more errors occurred. (A task was canceled.)".
  static member CancelDefaultToken: unit -> unit
  /// Creates an asynchronous computation that executes `computation`.
  /// If this computation completes successfully then return `Choice1Of2` with the returned
  /// value. If this computation raises an exception before it completes then return `Choice2Of2`
  /// with the raised exception.
  /// computation: The input computation that returns the type T.
  /// Returns: A computation that returns a choice of type T or exception.
  /// Example:
  /// let someRiskyBusiness() =
  /// match DateTime.Today with
  /// | dt when dt.DayOfWeek = DayOfWeek.Monday -> failwith "Not compatible with Mondays"
  /// | dt -> dt
  /// async { return someRiskyBusiness() }
  /// |> Async.Catch
  /// |> Async.RunSynchronously
  /// |> function
  ///     | Choice1Of2 result -> printfn $"Result: {result}"
  ///     | Choice2Of2 e -> printfn $"Exception: {e}"
  /// Prints the returned value of someRiskyBusiness() or the exception if there is one.
  static member Catch: computation: Async<'T> -> Async<Choice<'T,exn>>
  /// Creates an asynchronous computation that executes all given asynchronous computations in parallel,
  /// returning the result of the first succeeding computation (one whose result is 'Some x').
  /// If all child computations complete with None, the parent computation also returns None.
  /// If any child computation raises an exception, then the overall computation will trigger an
  /// exception, and cancel the others.
  /// The overall computation will respond to cancellation while executing the child computations.
  /// If cancelled, the computation will cancel any remaining child computations but will still wait
  /// for the other child computations to complete.
  /// computations: A sequence of computations to be parallelized.
  /// Returns: A computation that returns the first succeeding computation.
  /// Example:
  /// printfn "Starting"
  /// let primes = [ 2; 3; 5; 7 ]
  /// let computations =
  ///     [ for i in primes do
  ///         async {
  ///             do! Async.Sleep(System.Random().Next(1000, 2000))
  ///             return if i % 2 > 0 then Some(i) else None
  ///         }
  ///     ]
  /// computations
  /// |> Async.Choice
  /// |> Async.RunSynchronously
  /// |> function
  ///     | Some (i) -> printfn $"{i}"
  ///     | None -> printfn "No Result"
  /// Prints one randomly selected odd number in 1-2 seconds. If the list is changed to all even numbers, it will
  /// instead print "No Result".
  /// Example:
  /// let primes = [ 2; 3; 5; 7 ]
  /// let computations =
  ///     [ for i in primes do
  ///         async {
  ///             do! Async.Sleep(System.Random().Next(1000, 2000))
  ///             return
  ///                 if i % 2 > 0 then
  ///                     Some(i)
  ///                 else
  ///                     failwith $"Even numbers not supported: {i}"
  ///         }
  ///     ]
  /// computations
  /// |> Async.Choice
  /// |> Async.RunSynchronously
  /// |> function
  ///     | Some (i) -> printfn $"{i}"
  ///     | None -> printfn "No Result"
  /// Will sometimes print one randomly selected odd number, sometimes throw System.Exception("Even numbers not supported: 2").
  static member Choice: computations: Async<'T option> seq -> Async<'T option>
  /// Creates an asynchronous computation in terms of a Begin/End pair of actions in
  /// the style used in CLI APIs.
  /// The computation will respond to cancellation while waiting for the completion
  /// of the operation. If a cancellation occurs, and `cancelAction` is specified, then it is
  /// executed, and the computation continues to wait for the completion of the operation.
  /// If `cancelAction` is not specified, then cancellation causes the computation
  /// to stop immediately, and subsequent invocations of the callback are ignored.
  /// beginAction: The function initiating a traditional CLI asynchronous operation.
  /// endAction: The function completing a traditional CLI asynchronous operation.
  /// cancelAction: An optional function to be executed when a cancellation is requested.
  /// Returns: An asynchronous computation wrapping the given Begin/End functions.
  /// Example: </example-tbd>
  static member FromBeginEnd: beginAction: (System.AsyncCallback * objnull -> System.IAsyncResult) * endAction: (System.IAsyncResult -> 'T) * ?cancelAction: (unit -> unit) -> Async<'T>
  /// Creates an asynchronous computation in terms of a Begin/End pair of actions in
  /// the style used in .NET 2.0 APIs.
  /// The computation will respond to cancellation while waiting for the completion
  /// of the operation. If a cancellation occurs, and `cancelAction` is specified, then it is
  /// executed, and the computation continues to wait for the completion of the operation.
  /// If `cancelAction` is not specified, then cancellation causes the computation
  /// to stop immediately, and subsequent invocations of the callback are ignored.
  /// arg: The argument for the operation.
  /// beginAction: The function initiating a traditional CLI asynchronous operation.
  /// endAction: The function completing a traditional CLI asynchronous operation.
  /// cancelAction: An optional function to be executed when a cancellation is requested.
  /// Returns: An asynchronous computation wrapping the given Begin/End functions.
  /// Example: </example-tbd>
  static member FromBeginEnd: arg: 'Arg1 * beginAction: ('Arg1 * System.AsyncCallback * objnull -> System.IAsyncResult) * endAction: (System.IAsyncResult -> 'T) * ?cancelAction: (unit -> unit) -> Async<'T>
  /// Creates an asynchronous computation in terms of a Begin/End pair of actions in
  /// the style used in .NET 2.0 APIs.
  /// The computation will respond to cancellation while waiting for the completion
  /// of the operation. If a cancellation occurs, and `cancelAction` is specified, then it is
  /// executed, and the computation continues to wait for the completion of the operation.
  /// If `cancelAction` is not specified, then cancellation causes the computation
  /// to stop immediately, and subsequent invocations of the callback are ignored.
  /// arg1: The first argument for the operation.
  /// arg2: The second argument for the operation.
  /// beginAction: The function initiating a traditional CLI asynchronous operation.
  /// endAction: The function completing a traditional CLI asynchronous operation.
  /// cancelAction: An optional function to be executed when a cancellation is requested.
  /// Returns: An asynchronous computation wrapping the given Begin/End functions.
  /// Example: </example-tbd>
  static member FromBeginEnd: arg1: 'Arg1 * arg2: 'Arg2 * beginAction: ('Arg1 * 'Arg2 * System.AsyncCallback * objnull -> System.IAsyncResult) * endAction: (System.IAsyncResult -> 'T) * ?cancelAction: (unit -> unit) -> Async<'T>
  /// Creates an asynchronous computation in terms of a Begin/End pair of actions in
  /// the style used in .NET 2.0 APIs.
  /// The computation will respond to cancellation while waiting for the completion
  /// of the operation. If a cancellation occurs, and `cancelAction` is specified, then it is
  /// executed, and the computation continues to wait for the completion of the operation.
  /// If `cancelAction` is not specified, then cancellation causes the computation
  /// to stop immediately, and subsequent invocations of the callback are ignored.
  /// arg1: The first argument for the operation.
  /// arg2: The second argument for the operation.
  /// arg3: The third argument for the operation.
  /// beginAction: The function initiating a traditional CLI asynchronous operation.
  /// endAction: The function completing a traditional CLI asynchronous operation.
  /// cancelAction: An optional function to be executed when a cancellation is requested.
  /// Returns: An asynchronous computation wrapping the given Begin/End functions.
  /// Example: </example-tbd>
  static member FromBeginEnd: arg1: 'Arg1 * arg2: 'Arg2 * arg3: 'Arg3 * beginAction: ('Arg1 * 'Arg2 * 'Arg3 * System.AsyncCallback * objnull -> System.IAsyncResult) * endAction: (System.IAsyncResult -> 'T) * ?cancelAction: (unit -> unit) -> Async<'T>
  /// Creates an asynchronous computation that captures the current
  /// success, exception and cancellation continuations. The callback must
  /// eventually call exactly one of the given continuations.
  /// callback: The function that accepts the current success, exception, and cancellation
  /// continuations.
  /// Returns: An asynchronous computation that provides the callback with the current continuations.
  /// Example:
  /// let someRiskyBusiness() =
  /// match DateTime.Today with
  /// | dt when dt.DayOfWeek = DayOfWeek.Monday -> failwith "Not compatible with Mondays"
  /// | dt -> dt
  /// let computation =
  ///     (fun (successCont, exceptionCont, cancellationCont) ->
  ///         try
  ///             someRiskyBusiness () |> successCont
  ///         with
  ///         | :? OperationCanceledException as oce -> cancellationCont oce
  ///         | e -> exceptionCont e)
  ///     |> Async.FromContinuations
  /// Async.StartWithContinuations(
  ///     computation,
  ///     (fun result -> printfn $"Result: {result}"),
  ///     (fun e -> printfn $"Exception: {e}"),
  ///     (fun oce -> printfn $"Cancelled: {oce}")
  ///  )
  /// This anonymous function will call someRiskyBusiness() and properly use the provided continuations
  /// defined to report the outcome.
  static member FromContinuations: callback: (('T -> unit) * (exn -> unit) * (System.OperationCanceledException -> unit) -> unit) -> Async<'T>
  /// Creates an asynchronous computation that runs the given computation and ignores
  /// its result.
  /// computation: The input computation.
  /// Returns: A computation that is equivalent to the input computation, but disregards the result.
  /// Example:
  /// let readFile filename numBytes =
  ///     async {
  ///         use file = System.IO.File.OpenRead(filename)
  ///         printfn "Reading from file %s." filename
  ///         // Throw away the data being read.
  ///         do! file.AsyncRead(numBytes) |> Async.Ignore
  ///     }
  /// readFile "example.txt" 42 |> Async.Start
  /// Reads bytes from a given file asynchronously and then ignores the result, allowing the do! to be used with functions
  /// that return an unwanted value.
  static member Ignore: computation: Async<'T> -> Async<unit>
  /// Generates a scoped, cooperative cancellation handler for use within an asynchronous workflow.
  /// For example,
  ///     `async { use! holder = Async.OnCancel interruption ... }`
  /// generates an asynchronous computation where, if a cancellation happens any time during
  /// the execution of the asynchronous computation in the scope of `holder`, then action
  /// `interruption` is executed on the thread that is performing the cancellation. This can
  /// be used to arrange for a computation to be asynchronously notified that a cancellation
  /// has occurred, e.g. by setting a flag, or deregistering a pending I/O action.
  /// interruption: The function that is executed on the thread performing the
  /// cancellation.
  /// Returns: An asynchronous computation that triggers the interruption if it is cancelled
  /// before being disposed.
  /// Example:
  /// let primes = [ 2; 3; 5; 7; 11 ]
  /// for i in primes do
  ///     async {
  ///         use! holder = Async.OnCancel(fun () -> printfn $"Computation Cancelled: {i}")
  ///         do! Async.Sleep(i * 1000)
  ///         printfn $"{i}"
  ///     }
  ///     |> Async.Start
  /// Thread.Sleep(6000)
  /// Async.CancelDefaultToken()
  /// printfn "Tasks Finished"
  /// This will print "2" 2 seconds from start, "3" 3 seconds from start, "5" 5 seconds from start, cease computation
  /// and then print "Computation Cancelled: 7", "Computation Cancelled: 11" and "Tasks Finished" in any order.
  static member OnCancel: interruption: (unit -> unit) -> Async<System.IDisposable>
  /// Creates an asynchronous computation that executes all the given asynchronous computations,
  /// initially queueing each as work items and using a fork/join pattern.
  /// If all child computations succeed, an array of results is passed to the success continuation.
  /// If any child computation raises an exception, then the overall computation will trigger an
  /// exception, and cancel the others.
  /// The overall computation will respond to cancellation while executing the child computations.
  /// If cancelled, the computation will cancel any remaining child computations but will still wait
  /// for the other child computations to complete.
  /// computations: A sequence of distinct computations to be parallelized.
  /// Returns: A computation that returns an array of values from the sequence of input computations.
  /// Example:
  /// let primes = [ 2; 3; 5; 7; 10; 11 ]
  /// let t =
  ///     [ for i in primes do
  ///         async {
  ///             do! Async.Sleep(System.Random().Next(1000, 2000))
  ///             if i % 2 > 0 then
  ///                 printfn $"{i}"
  ///                 return true
  ///             else
  ///                 return false
  ///         }
  ///     ]
  ///     |> Async.Parallel
  ///     |> Async.StartAsTask
  /// t.Wait()
  /// printfn $"%A{t.Result}"
  /// This will print "3", "5", "7", "11" (in any order) in 1-2 seconds and then [| false; true; true; true; false; true |].
  static member Parallel: computations: Async<'T> seq -> Async<'T array>
  /// Creates an asynchronous computation that executes all the given asynchronous computations,
  /// initially queueing each as work items and using a fork/join pattern.
  /// If all child computations succeed, an array of results is passed to the success continuation.
  /// If any child computation raises an exception, then the overall computation will trigger an
  /// exception, and cancel the others.
  /// The overall computation will respond to cancellation while executing the child computations.
  /// If cancelled, the computation will cancel any remaining child computations but will still wait
  /// for the other child computations to complete.
  /// computations: A sequence of distinct computations to be parallelized.
  /// maxDegreeOfParallelism: The maximum degree of parallelism in the parallel execution.
  /// Returns: A computation that returns an array of values from the sequence of input computations.
  /// Example:
  /// let primes = [ 2; 3; 5; 7; 10; 11 ]
  /// let computations =
  ///     [ for i in primes do
  ///         async {
  ///             do! Async.Sleep(System.Random().Next(1000, 2000))
  ///             return
  ///                 if i % 2 > 0 then
  ///                     printfn $"{i}"
  ///                     true
  ///                 else
  ///                     false
  ///         } ]
  /// let t =
  ///     Async.Parallel(computations, maxDegreeOfParallelism=3)
  ///     |> Async.StartAsTask
  /// t.Wait()
  /// printfn $"%A{t.Result}"
  /// This will print "3", "5" (in any order) in 1-2 seconds, and then "7", "11" (in any order) in 1-2 more seconds and then
  /// [| false; true; true; true; false; true |].
  static member Parallel: computations: Async<'T> seq * ?maxDegreeOfParallelism: int -> Async<'T array>
  /// Runs the asynchronous computation and await its result.
  /// If an exception occurs in the asynchronous computation then an exception is re-raised by this
  /// function.
  /// If no cancellation token is provided then the default cancellation token is used.
  /// The computation is started on the current thread if `System.Threading.SynchronizationContext.Current` is null,
  /// `System.Threading.Thread.CurrentThread` has  `System.Threading.Thread.IsThreadPoolThread`
  /// of `true`, and no timeout is specified. Otherwise the computation is started by queueing a new work item in the thread pool,
  /// and the current thread is blocked awaiting the completion of the computation.
  /// The timeout parameter is given in milliseconds.  A value of -1 is equivalent to
  /// `System.Threading.Timeout.Infinite`.
  /// computation: The computation to run.
  /// timeout: The amount of time in milliseconds to wait for the result of the
  /// computation before raising a `System.TimeoutException`.  If no value is provided
  /// for timeout then a default of -1 is used to correspond to `System.Threading.Timeout.Infinite`.
  /// cancellationToken: The cancellation token to be associated with the computation.
  /// If one is not supplied, the default cancellation token is used.
  /// Returns: The result of the computation.
  /// Example:
  /// printfn "A"
  /// let result = async {
  ///     printfn "B"
  ///     do! Async.Sleep(1000)
  ///     printfn "C"
  ///     17
  /// } |> Async.RunSynchronously
  /// printfn "D"
  /// Prints "A", "B" immediately, then "C", "D" in 1 second. result is set to 17.
  static member RunSynchronously: computation: Async<'T> * ?timeout: int * ?cancellationToken: System.Threading.CancellationToken -> 'T
  /// Creates an asynchronous computation that executes all the given asynchronous computations sequentially.
  /// If all child computations succeed, an array of results is passed to the success continuation.
  /// If any child computation raises an exception, then the overall computation will trigger an
  /// exception, and cancel the others.
  /// The overall computation will respond to cancellation while executing the child computations.
  /// If cancelled, the computation will cancel any remaining child computations but will still wait
  /// for the other child computations to complete.
  /// computations: A sequence of distinct computations to be run in sequence.
  /// Returns: A computation that returns an array of values from the sequence of input computations.
  /// Example:
  /// let primes = [ 2; 3; 5; 7; 10; 11 ]
  /// let computations =
  ///     [ for i in primes do
  ///             async {
  ///                 do! Async.Sleep(System.Random().Next(1000, 2000))
  ///                 if i % 2 > 0 then
  ///                     printfn $"{i}"
  ///                     return true
  ///                 else
  ///                     return false
  ///             }
  ///    ]
  /// let t =
  ///     Async.Sequential(computations)
  ///     |> Async.StartAsTask
  /// t.Wait()
  /// printfn $"%A{t.Result}"
  /// This will print "3", "5", "7", "11" with ~1-2 seconds between them except for pauses where even numbers would be and then
  /// prints [| false; true; true; true; false; true |].
  static member Sequential: computations: Async<'T> seq -> Async<'T array>
  ///  Creates an asynchronous computation that will sleep for the given time. This is scheduled
  ///  using a System.Threading.Timer object. The operation will not block operating system threads
  ///  for the duration of the wait.
  /// millisecondsDueTime: The number of milliseconds to sleep.
  /// Returns: An asynchronous computation that will sleep for the given time.
  /// Raises System.ArgumentOutOfRangeException: Thrown when the due time is negative
  /// and not infinite.
  /// Example:
  /// async {
  ///     printfn "A"
  ///     do! Async.Sleep(1000)
  ///     printfn "B"
  /// } |> Async.Start
  /// printfn "C"
  /// Prints "C" and "A" quickly in any order, and then "B" 1 second later
  static member Sleep: millisecondsDueTime: int -> Async<unit>
  ///  Creates an asynchronous computation that will sleep for the given time. This is scheduled
  ///  using a System.Threading.Timer object. The operation will not block operating system threads
  ///  for the duration of the wait.
  /// dueTime: The amount of time to sleep.
  /// Returns: An asynchronous computation that will sleep for the given time.
  /// Raises System.ArgumentOutOfRangeException: Thrown when the due time is negative.
  /// Example:
  /// async {
  ///     printfn "A"
  ///     do! Async.Sleep(TimeSpan(0, 0, 1))
  ///     printfn "B"
  /// } |> Async.Start
  /// printfn "C"
  /// Prints "C", then "A" quickly, and then "B" 1 second later.
  static member Sleep: dueTime: System.TimeSpan -> Async<unit>
  /// Starts the asynchronous computation in the thread pool. Do not await its result.
  /// If no cancellation token is provided then the default cancellation token is used.
  /// computation: The computation to run asynchronously.
  /// cancellationToken: The cancellation token to be associated with the computation.
  /// If one is not supplied, the default cancellation token is used.
  /// Example:
  /// printfn "A"
  /// async {
  ///     printfn "B"
  ///     do! Async.Sleep(1000)
  ///     printfn "C"
  /// } |> Async.Start
  /// printfn "D"
  /// Prints "A", then "D", "B" quickly in any order, and then "C" in 1 second.
  /// Example: </example-tbd>
  static member Start: computation: Async<unit> * ?cancellationToken: System.Threading.CancellationToken -> unit
  /// Executes a computation in the thread pool.
  /// If no cancellation token is provided then the default cancellation token is used.
  /// Returns: A `System.Threading.Tasks.Task`1` that will be completed
  /// in the corresponding state once the computation terminates (produces the result, throws exception or gets canceled)
  /// Example:
  /// printfn "A"
  /// let t =
  ///     async {
  ///         printfn "B"
  ///         do! Async.Sleep(1000)
  ///         printfn "C"
  ///     } |> Async.StartAsTask
  /// printfn "D"
  /// t.Wait()
  /// printfn "E"
  /// Prints "A", then "D", "B" quickly in any order, then "C", "E" in 1 second.
  static member StartAsTask: computation: Async<'T> * ?taskCreationOptions: System.Threading.Tasks.TaskCreationOptions * ?cancellationToken: System.Threading.CancellationToken -> System.Threading.Tasks.Task<'T>
  /// Starts a child computation within an asynchronous workflow.
  /// This allows multiple asynchronous computations to be executed simultaneously.
  /// This method should normally be used as the immediate
  /// right-hand-side of a `let!` binding in an F# asynchronous workflow, that is,
  ///     async { ...
  ///            let! completor1 = childComputation1 |> Async.StartChild
  ///            let! completor2 = childComputation2 |> Async.StartChild
  ///            ...
  ///            let! result1 = completor1
  ///            let! result2 = completor2
  ///            ... }
  /// When used in this way, each use of `StartChild` starts an instance of `childComputation`
  /// and returns a completor object representing a computation to wait for the completion of the operation.
  /// When executed, the completor awaits the completion of `childComputation`.
  /// computation: The child computation.
  /// millisecondsTimeout: The timeout value in milliseconds.  If one is not provided
  /// then the default value of -1 corresponding to `System.Threading.Timeout.Infinite`.
  /// Returns: A new computation that waits for the input computation to finish.
  /// Example:
  /// let computeWithTimeout timeout =
  ///     async {
  ///         let! completor1 =
  ///             Async.StartChild(
  ///                 (async {
  ///                     do! Async.Sleep(1000)
  ///                     return 1
  ///                  }),
  ///                 millisecondsTimeout = timeout)
  ///         let! completor2 =
  ///             Async.StartChild(
  ///                 (async {
  ///                     do! Async.Sleep(2000)
  ///                     return 2
  ///                  }),
  ///                 millisecondsTimeout = timeout)
  ///         let! v1 = completor1
  ///         let! v2 = completor2
  ///         printfn $"Result: {v1 + v2}"
  ///     } |> Async.RunSynchronously
  /// Will throw a System.TimeoutException if called with a timeout less than 2000, otherwise will print "Result: 3".
  static member StartChild: computation: Async<'T> * ?millisecondsTimeout: int -> Async<Async<'T>>
  /// Creates an asynchronous computation which starts the given computation as a `System.Threading.Tasks.Task`1`
  /// Example: </example-tbd>
  static member StartChildAsTask: computation: Async<'T> * ?taskCreationOptions: System.Threading.Tasks.TaskCreationOptions -> Async<System.Threading.Tasks.Task<'T>>
  /// Runs an asynchronous computation, starting immediately on the current operating system
  /// thread.
  /// If no cancellation token is provided then the default cancellation token is used.
  /// computation: The asynchronous computation to execute.
  /// cancellationToken: The `CancellationToken` to associate with the computation.
  /// The default is used if this parameter is not provided.
  /// Example:
  /// printfn "A"
  /// async {
  ///     printfn "B"
  ///     do! Async.Sleep(1000)
  ///     printfn "C"
  /// } |> Async.StartImmediate
  /// printfn "D"
  /// Prints "A", "B", "D" immediately, then "C" in 1 second
  static member StartImmediate: computation: Async<unit> * ?cancellationToken: System.Threading.CancellationToken -> unit
  /// Runs an asynchronous computation, starting immediately on the current operating system
  /// thread, but also returns the execution as `System.Threading.Tasks.Task`1`
  /// If no cancellation token is provided then the default cancellation token is used.
  /// You may prefer using this method if you want to achieve a similar behavior to async await in C# as
  /// async computation starts on the current thread with an ability to return a result.
  /// computation: The asynchronous computation to execute.
  /// cancellationToken: The `CancellationToken` to associate with the computation.
  /// The default is used if this parameter is not provided.
  /// Returns: A `System.Threading.Tasks.Task` that will be completed
  /// in the corresponding state once the computation terminates (produces the result, throws exception or gets canceled)
  /// Example:
  /// printfn "A"
  /// let t =
  ///     async {
  ///         printfn "B"
  ///         do! Async.Sleep(1000)
  ///         printfn "C"
  ///     } |> Async.StartImmediateAsTask
  /// printfn "D"
  /// t.Wait()
  /// printfn "E"
  /// Prints "A", "B", "D" immediately, then "C", "E" in 1 second.
  static member StartImmediateAsTask: computation: Async<'T> * ?cancellationToken: System.Threading.CancellationToken -> System.Threading.Tasks.Task<'T>
  /// Runs an asynchronous computation, starting immediately on the current operating system
  /// thread. Call one of the three continuations when the operation completes.
  /// If no cancellation token is provided then the default cancellation token
  /// is used.
  /// computation: The asynchronous computation to execute.
  /// continuation: The function called on success.
  /// exceptionContinuation: The function called on exception.
  /// cancellationContinuation: The function called on cancellation.
  /// cancellationToken: The `CancellationToken` to associate with the computation.
  /// The default is used if this parameter is not provided.
  /// Example: </example-tbd>
  static member StartWithContinuations: computation: Async<'T> * continuation: ('T -> unit) * exceptionContinuation: (exn -> unit) * cancellationContinuation: (System.OperationCanceledException -> unit) * ?cancellationToken: System.Threading.CancellationToken -> unit
  /// Creates an asynchronous computation that runs
  /// its continuation using syncContext.Post. If syncContext is null
  /// then the asynchronous computation is equivalent to SwitchToThreadPool().
  /// syncContext: The synchronization context to accept the posted computation.
  /// Returns: An asynchronous computation that uses the syncContext context to execute.
  /// Example: </example-tbd>
  static member SwitchToContext: syncContext: System.Threading.SynchronizationContext -> Async<unit>
  /// Creates an asynchronous computation that creates a new thread and runs
  /// its continuation in that thread.
  /// Returns: A computation that will execute on a new thread.
  /// Example:
  /// async {
  ///     do! Async.SwitchToNewThread()
  ///     do! someLongRunningComputation()
  /// } |> Async.StartImmediate
  /// This will run someLongRunningComputation() without blocking the threads in the threadpool.
  static member SwitchToNewThread: unit -> Async<unit>
  /// Creates an asynchronous computation that queues a work item that runs
  /// its continuation.
  /// Returns: A computation that generates a new work item in the thread pool.
  /// Example:
  /// async {
  ///     do! Async.SwitchToNewThread()
  ///     do! someLongRunningComputation()
  ///     do! Async.SwitchToThreadPool()
  ///     for i in 1 .. 10 do
  ///         do! someShortRunningComputation()
  /// } |> Async.StartImmediate
  /// This will run someLongRunningComputation() without blocking the threads in the threadpool, and then switch to the
  /// threadpool for shorter computations.
  static member SwitchToThreadPool: unit -> Async<unit>
  /// Creates an asynchronous computation that executes `computation`.
  /// If this computation is cancelled before it completes then the computation generated by
  /// running `compensation` is executed.
  /// computation: The input asynchronous computation.
  /// compensation: The function to be run if the computation is cancelled.
  /// Returns: An asynchronous computation that runs the compensation if the input computation
  /// is cancelled.
  /// Example:
  /// let primes = [ 2; 3; 5; 7; 11 ]
  /// for i in primes do
  ///     Async.TryCancelled(
  ///         async {
  ///             do! Async.Sleep(i * 1000)
  ///             printfn $"{i}"
  ///         },
  ///         fun oce -> printfn $"Computation Cancelled: {i}")
  ///     |> Async.Start
  /// Thread.Sleep(6000)
  /// Async.CancelDefaultToken()
  /// printfn "Tasks Finished"
  /// This will print "2" 2 seconds from start, "3" 3 seconds from start, "5" 5 seconds from start, cease computation
  /// and then print "Computation Cancelled: 7", "Computation Cancelled: 11" and "Tasks Finished" in any order.
  static member TryCancelled: computation: Async<'T> * compensation: (System.OperationCanceledException -> unit) -> Async<'T>
  /// Creates an asynchronous computation that returns the CancellationToken governing the execution
  /// of the computation.
  /// In `async { let! token = Async.CancellationToken ...}` token can be used to initiate other
  /// asynchronous operations that will cancel cooperatively with this workflow.
  /// Returns: An asynchronous computation capable of retrieving the CancellationToken from a computation
  /// expression.
  /// Example: </example-tbd>
  static member CancellationToken: Async<System.Threading.CancellationToken>
  /// Gets the default cancellation token for executing asynchronous computations.
  /// Returns: The default CancellationToken.
  /// Example:
  /// Async.DefaultCancellationToken.Register(fun () -> printfn "Computation Cancelled") |> ignore
  /// let primes = [ 2; 3; 5; 7; 11 ]
  /// for i in primes do
  ///     async {
  ///         do! Async.Sleep(i * 1000)
  ///         printfn $"{i}"
  ///     }
  ///     |> Async.Start
  /// Thread.Sleep(6000)
  /// Async.CancelDefaultToken()
  /// printfn "Tasks Finished"
  /// This will print "2" 2 seconds from start, "3" 3 seconds from start, "5" 5 seconds from start, cease computation and then
  /// print "Computation Cancelled", followed by "Tasks Finished".
  static member DefaultCancellationToken: System.Threading.CancellationToken

```

### Microsoft.FSharp.Control.FSharpAsyncBuilder

```fsharp
namespace Microsoft.FSharp.Control
/// The type of the `async` operator, used to build workflows for asynchronous computations.
type AsyncBuilder =
  /// Creates an asynchronous computation that runs `computation`, and when
  /// `computation` generates a result `T`, runs `binder res`.
  /// A cancellation check is performed when the computation is executed.
  /// The existence of this method permits the use of `let!` in the
  /// `async { ... }` computation expression syntax.
  /// computation: The computation to provide an unbound result.
  /// binder: The function to bind the result of `computation`.
  /// Returns: An asynchronous computation that performs a monadic bind on the result
  /// of `computation`.
  /// Example: </example-tbd>
  member inline Bind: computation: Async<'T> * binder: ('T -> Async<'U>) -> Async<'U>
  /// Creates an asynchronous computation that first runs `computation1`
  /// and then runs `computation2`, returning the result of `computation2`.
  /// A cancellation check is performed when the computation is executed.
  /// The existence of this method permits the use of expression sequencing in the
  /// `async { ... }` computation expression syntax.
  /// computation1: The first part of the sequenced computation.
  /// computation2: The second part of the sequenced computation.
  /// Returns: An asynchronous computation that runs both of the computations sequentially.
  /// Example: </example-tbd>
  member inline Combine: computation1: Async<unit> * computation2: Async<'T> -> Async<'T>
  /// Creates an asynchronous computation that runs `generator`.
  /// A cancellation check is performed when the computation is executed.
  /// generator: The function to run.
  /// Returns: An asynchronous computation that runs `generator`.
  /// Example: </example-tbd>
  member Delay: generator: (unit -> Async<'T>) -> Async<'T>
  /// Creates an asynchronous computation that enumerates the sequence `seq`
  /// on demand and runs `body` for each element.
  /// A cancellation check is performed on each iteration of the loop.
  /// The existence of this method permits the use of `for` in the
  /// `async { ... }` computation expression syntax.
  /// sequence: The sequence to enumerate.
  /// body: A function to take an item from the sequence and create
  /// an asynchronous computation.  Can be seen as the body of the `for` expression.
  /// Returns: An asynchronous computation that will enumerate the sequence and run `body`
  /// for each element.
  /// Example: </example-tbd>
  member For: sequence: 'T seq * body: ('T -> Async<unit>) -> Async<unit>
  /// Creates an asynchronous computation that returns the result `v`.
  /// A cancellation check is performed when the computation is executed.
  /// The existence of this method permits the use of `return` in the
  /// `async { ... }` computation expression syntax.
  /// value: The value to return from the computation.
  /// Returns: An asynchronous computation that returns `value` when executed.
  /// Example: </example-tbd>
  member inline Return: value: 'T -> Async<'T>
  /// Delegates to the input computation.
  /// The existence of this method permits the use of `return!` in the
  /// `async { ... }` computation expression syntax.
  /// computation: The input computation.
  /// Returns: The input computation.
  /// Example: </example-tbd>
  member inline ReturnFrom: computation: Async<'T> -> Async<'T>
  /// Creates an asynchronous computation that runs `computation`. The action `compensation` is executed
  /// after `computation` completes, whether `computation` exits normally or by an exception. If `compensation` raises an exception itself
  /// the original exception is discarded and the new exception becomes the overall result of the computation.
  /// A cancellation check is performed when the computation is executed.
  /// The existence of this method permits the use of `try/finally` in the
  /// `async { ... }` computation expression syntax.
  /// computation: The input computation.
  /// compensation: The action to be run after `computation` completes or raises an
  /// exception (including cancellation).
  /// Returns: An asynchronous computation that executes computation and compensation afterwards or
  /// when an exception is raised.
  /// Example: </example-tbd>
  member inline TryFinally: computation: Async<'T> * compensation: (unit -> unit) -> Async<'T>
  /// Creates an asynchronous computation that runs `computation` and returns its result.
  /// If an exception happens then `catchHandler(exn)` is called and the resulting computation executed instead.
  /// A cancellation check is performed when the computation is executed.
  /// The existence of this method permits the use of `try/with` in the
  /// `async { ... }` computation expression syntax.
  /// computation: The input computation.
  /// catchHandler: The function to run when `computation` throws an exception.
  /// Returns: An asynchronous computation that executes `computation` and calls `catchHandler` if an
  /// exception is thrown.
  /// Example: </example-tbd>
  member inline TryWith: computation: Async<'T> * catchHandler: (exn -> Async<'T>) -> Async<'T>
  /// Creates an asynchronous computation that runs `binder(resource)`.
  /// The action `resource.Dispose()` is executed as this computation yields its result
  /// or if the asynchronous computation exits by an exception or by cancellation.
  /// A cancellation check is performed when the computation is executed.
  /// The existence of this method permits the use of `use` and `use!` in the
  /// `async { ... }` computation expression syntax.
  /// resource: The resource to be used and disposed.
  /// binder: The function that takes the resource and returns an asynchronous
  /// computation.
  /// Returns: An asynchronous computation that binds and eventually disposes `resource`.
  /// Example: </example-tbd>
  member Using: resource: 'T * binder: ('T -> Async<'U>) -> Async<'U> when 'T :> System.IDisposable
  /// Creates an asynchronous computation that runs `computation` repeatedly
  /// until `guard()` becomes false.
  /// A cancellation check is performed whenever the computation is executed.
  /// The existence of this method permits the use of `while` in the
  /// `async { ... }` computation expression syntax.
  /// guard: The function to determine when to stop executing `computation`.
  /// computation: The function to be executed.  Equivalent to the body
  /// of a `while` expression.
  /// Returns: An asynchronous computation that behaves similarly to a while loop when run.
  /// Example: </example-tbd>
  member While: guard: (unit -> bool) * computation: Async<unit> -> Async<unit>
  /// Creates an asynchronous computation that just returns `()`.
  /// A cancellation check is performed when the computation is executed.
  /// The existence of this method permits the use of empty `else` branches in the
  /// `async { ... }` computation expression syntax.
  /// Returns: An asynchronous computation that returns `()`.
  /// Example: </example-tbd>
  member Zero: unit -> Async<unit>

```
