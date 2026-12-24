# Designing F# programs

Source: https://github.com/dotnet/docs at 614ef6a1052b01e4e81a1b110b114eba76548fc4. License: CC BY 4.0, Microsoft and contributors.

## Guide

# F# style guide

The following articles describe guidelines for formatting F# code and topical guidance for features of the language and how they should be used.

This guidance has been formulated based on the use of F# in large codebases with a diverse group of programmers. This guidance generally leads to successful use of F# and minimizes frustrations when requirements for programs change over time.

## Five principles of good F# code

Keep the following principles in mind any time you write F# code, especially in systems that will change over time. Every piece of guidance in further articles stems from these five points.

1. **Good F# code is succinct, expressive, and composable**

    F# has many features that allow you to express actions in fewer lines of code and reuse generic functionality. The F# core library also contains many useful types and functions for working with common collections of data. Composition of your own functions and those in the F# core library (or other libraries) is a part of routine idiomatic F# programming. As a general rule, if you can express a solution to a problem in fewer lines of code, other developers (or your future self) will be appreciative. It's also highly recommended that you use a library such as FSharp.Core, the vast .NET libraries that F# runs on, or a third-party package on [NuGet](https://www.nuget.org/) when you need to do a nontrivial task.

2. **Good F# code is interoperable**

    Interoperation can take multiple forms, including consuming code in different languages. The boundaries of your code that other callers interoperate with are critical pieces to get right, even if the callers are also in F#. When writing F#, you should always be thinking about how other code will call into the code you're writing, including if they do so from another language like C#. The F# Component Design Guidelines describe interoperability in detail.

3. **Good F# code makes use of object programming, not object orientation**

    F# has full support for programming with objects in .NET, including classes, interfaces, access modifiers, abstract classes, and so on. For more complicated functional code, such as functions that must be context-aware, objects can easily encapsulate contextual information in ways that functions cannot. Features such as optional parameters and careful use of overloading can make consumption of this functionality easier for callers.

4. **Good F# code performs well without exposing mutation**

    It's no secret that to write high-performance code, you must use mutation. It's how computers work, after all. Such code is often error-prone and difficult to get right. Avoid exposing mutation to callers. Instead, build a functional interface that hides a mutation-based implementation when performance is critical.

5. **Good F# code is toolable**

    Tools are invaluable for working in large codebases, and you can write F# code such that it can be used more effectively with F# language tooling. One example is making sure you don't overdo it with a point-free style of programming, so that intermediate values can be inspected with a debugger. Another example is using XML documentation comments describing constructs such that tooltips in editors can display those comments at the call site. Always think about how your code will be read, navigated, debugged, and manipulated by other programmers with their tools.

## Next steps

The F# code formatting guidelines provide guidance on how to format code so that it is easy to read.

The F# coding conventions provide guidance for F# programming idioms that will help the long-term maintenance of larger F# codebases.

The F# component design guidelines provide guidance for authoring F# components, such as libraries.

# F# coding conventions

The following conventions are formulated from experience working with large F# codebases. The Five principles of good F# code are the foundation of each recommendation. They are related to the F# component design guidelines, but are applicable for any F# code, not just components such as libraries.

## Organizing code

F# features two primary ways to organize code: modules and namespaces. These are similar, but do have the following differences:

* Namespaces are compiled as .NET namespaces. Modules are compiled as static classes.
* Namespaces are always top level. Modules can be top-level and nested within other modules.
* Namespaces can span multiple files. Modules cannot.
* Modules can be decorated with `[<RequireQualifiedAccess>]` and `[<AutoOpen>]`.

The following guidelines will help you use these to organize your code.

### Prefer namespaces at the top level

For any publicly consumable code, namespaces are preferential to modules at the top level. Because they are compiled as .NET namespaces, they are consumable from C# without resorting to `using static`.

```fsharp
// Recommended.
namespace MyCode

type MyClass() =
    ...
```

Using a top-level module may not appear different when called only from F#, but for C# consumers, callers may be surprised by having to qualify `MyClass` with the `MyCode` module when not aware of the specific `using static` C# construct.

```fsharp
// Will be seen as a static class outside F#
module MyCode

type MyClass() =
    ...
```

### Carefully apply `[<AutoOpen>]`

The `[<AutoOpen>]` construct can pollute the scope of what is available to callers, and the answer to where something comes from is "magic". This is not a good thing. An exception to this rule is the F# Core Library itself (though this fact is also a bit controversial).

However, it is a convenience if you have helper functionality for a public API that you wish to organize separately from that public API.

```fsharp
module MyAPI =
    [<AutoOpen>]
    module private Helpers =
        let helper1 x y z =
            ...

    let myFunction1 x =
        let y = ...
        let z = ...

        helper1 x y z
```

This lets you cleanly separate implementation details from the public API of a function without having to fully qualify a helper each time you call it.

Additionally, exposing extension methods and expression builders at the namespace level can be neatly expressed with `[<AutoOpen>]`.

### Use `[<RequireQualifiedAccess>]` whenever names could conflict or you feel it helps with readability

Adding the `[<RequireQualifiedAccess>]` attribute to a module indicates that the module may not be opened and that references to the elements of the module require explicit qualified access. For example, the `Microsoft.FSharp.Collections.List` module has this attribute.

This is useful when functions and values in the module have names that are likely to conflict with names in other modules. Requiring qualified access can greatly increase long-term maintainability and the ability of a library to evolve.

```fsharp
[<RequireQualifiedAccess>]
module StringTokenization =
    let parse s = ...

...

let s = getAString()
let parsed = StringTokenization.parse s // Must qualify to use 'parse'
```

### Sort `open` statements topologically

In F#, the order of declarations matters, including with `open` statements (and `open type`, just referred as `open` farther down). This is unlike C#, where the effect of `using` and `using static` is independent of the ordering of those statements in a file.

In F#, elements opened into a scope can shadow others already present. This means that reordering `open` statements could alter the meaning of code. As a result, any arbitrary sorting of all `open` statements (for example, alphanumerically) is not recommended, lest you generate different behavior that you might expect.

Instead, we recommend that you sort them [topologically](https://en.wikipedia.org/wiki/Topological_sorting); that is, order your `open` statements in the order in which _layers_ of your system are defined. Doing alphanumeric sorting within different topological layers may also be considered.

As an example, here is the topological sorting for the F# compiler service public API file:

```fsharp
namespace Microsoft.FSharp.Compiler.SourceCodeServices

open System
open System.Collections.Generic
open System.Collections.Concurrent
open System.Diagnostics
open System.IO
open System.Reflection
open System.Text

open FSharp.Compiler
open FSharp.Compiler.AbstractIL
open FSharp.Compiler.AbstractIL.Diagnostics
open FSharp.Compiler.AbstractIL.IL
open FSharp.Compiler.AbstractIL.ILBinaryReader
open FSharp.Compiler.AbstractIL.Internal
open FSharp.Compiler.AbstractIL.Internal.Library

open FSharp.Compiler.AccessibilityLogic
open FSharp.Compiler.Ast
open FSharp.Compiler.CompileOps
open FSharp.Compiler.CompileOptions
open FSharp.Compiler.Driver

open Internal.Utilities
open Internal.Utilities.Collections
```

A line break separates topological layers, with each layer being sorted alphanumerically afterwards. This cleanly organizes code without accidentally shadowing values.

## Use classes to contain values that have side effects

There are many times when initializing a value can have side effects, such as instantiating a context to a database or other remote resource. It is tempting to initialize such things in a module and use it in subsequent functions:

```fsharp
// Not recommended, side-effect at static initialization
module MyApi =
    let dep1 = File.ReadAllText "/Users/<name>/config-options.txt"
    let dep2 = Environment.GetEnvironmentVariable "DEP_2"

    let private r = Random()
    let dep3() = r.Next() // Problematic if multiple threads use this

    let function1 arg = doStuffWith dep1 dep2 dep3 arg
    let function2 arg = doStuffWith dep1 dep2 dep3 arg
```

This is frequently problematic for a few reasons:

First, application configuration is pushed into the codebase with `dep1` and `dep2`. This is difficult to maintain in larger codebases.

Second, statically initialized data should not include values that are not thread safe if your component will itself use multiple threads. This is clearly violated by `dep3`.

Finally, module initialization compiles into a static constructor for the entire compilation unit. If any error occurs in let-bound value initialization in that module, it manifests as a `TypeInitializationException` that is then cached for the entire lifetime of the application. This can be difficult to diagnose. There is usually an inner exception that you can attempt to reason about, but if there is not, then there is no telling what the root cause is.

Instead, just use a simple class to hold dependencies:

```fsharp
type MyParametricApi(dep1, dep2, dep3) =
    member _.Function1 arg1 = doStuffWith dep1 dep2 dep3 arg1
    member _.Function2 arg2 = doStuffWith dep1 dep2 dep3 arg2
```

This enables the following:

1. Pushing any dependent state outside of the API itself.
2. Configuration can now be done outside of the API.
3. Errors in initialization for dependent values are not likely to manifest as a `TypeInitializationException`.
4. The API is now easier to test.

## Error management

Error management in large systems is a complex and nuanced endeavor, and there are no silver bullets in ensuring your systems are fault-tolerant and behave well. The following guidelines should offer guidance in navigating this difficult space.

### Represent error cases and illegal state in types intrinsic to your domain

With Discriminated Unions, F# gives you the ability to represent faulty program state in your type system. For example:

```fsharp
type MoneyWithdrawalResult =
    | Success of amount:decimal
    | InsufficientFunds of balance:decimal
    | CardExpired of DateTime
    | UndisclosedFailure
```

In this case, there are three known ways that withdrawing money from a bank account can fail. Each error case is represented in the type, and can thus be dealt with safely throughout the program.

```fsharp
let handleWithdrawal amount =
    let w = withdrawMoney amount
    match w with
    | Success am -> printfn $"Successfully withdrew %f{am}"
    | InsufficientFunds balance -> printfn $"Failed: balance is %f{balance}"
    | CardExpired expiredDate -> printfn $"Failed: card expired on {expiredDate}"
    | UndisclosedFailure -> printfn "Failed: unknown"
```

In general, if you can model the different ways that something can **fail** in your domain, then error handling code is no longer treated as something you must deal with in addition to regular program flow. It is simply a part of normal program flow, and not considered **exceptional**. There are two primary benefits to this:

1. It is easier to maintain as your domain changes over time.
2. Error cases are easier to unit test.

### Use exceptions when errors cannot be represented with types

Not all errors can be represented in a problem domain. These kinds of faults are *exceptional* in nature, hence the ability to raise and catch exceptions in F#.

First, it is recommended that you read the Exception Design Guidelines. These are also applicable to F#.

The main constructs available in F# for the purposes of raising exceptions should be considered in the following order of preference:

| Function | Syntax | Purpose |
|----------|--------|---------|
| `nullArg` | `nullArg "argumentName"` | Raises a `System.ArgumentNullException` with the specified argument name. |
| `invalidArg` | `invalidArg "argumentName" "message"` | Raises a `System.ArgumentException` with a specified argument name and message. |
| `invalidOp` | `invalidOp "message"` | Raises a `System.InvalidOperationException` with the specified message. |
|`raise`| `raise (ExceptionType("message"))` | General-purpose mechanism for throwing exceptions. |
| `failwith` | `failwith "message"` | Raises a `System.Exception` with the specified message. |
| `failwithf` | `failwithf "format string" argForFormatString` | Raises a `System.Exception` with a message determined by the format string and its inputs. |

Use `nullArg`, `invalidArg`, and `invalidOp` as the mechanism to throw `ArgumentNullException`, `ArgumentException`, and `InvalidOperationException` when appropriate.

The `failwith` and `failwithf` functions should generally be avoided because they raise the base `Exception` type, not a specific exception. As per the Exception Design Guidelines, you want to raise more specific exceptions when you can.

### Use exception-handling syntax

F# supports exception patterns via the `try...with` syntax:

```fsharp
try
    tryGetFileContents()
with
| :? System.IO.FileNotFoundException as e -> // Do something with it here
| :? System.Security.SecurityException as e -> // Do something with it here
```

Reconciling functionality to perform in the face of an exception with pattern matching can be a bit tricky if you wish to keep the code clean. One such way to handle this is to use active patterns as a means to group functionality surrounding an error case with an exception itself. For example, you may be consuming an API that, when it throws an exception, encloses valuable information in the exception metadata. Unwrapping a useful value in the body of the captured exception inside the Active Pattern and returning that value can be helpful in some situations.

### Do not use monadic error handling to replace exceptions

Exceptions are often seen as taboo in the pure functional paradigm. Indeed, exceptions violate purity, so it's safe to consider them not-quite functionally pure. However, this ignores the reality of where code must run, and that runtime errors can occur. In general, write code on the assumption that most things aren't pure or total, to minimize unpleasant surprises (akin to empty `catch` in C# or mismanaging the stack trace, discarding information).

It is important to consider the following core strengths/aspects of Exceptions with respect to their relevance and appropriateness in the .NET runtime and cross-language ecosystem as a whole:

- They contain detailed diagnostic information, which is helpful when debugging an issue.
- They are well understood by the runtime and other .NET languages.
- They can reduce significant boilerplate when compared with code that goes out of its way to *avoid* exceptions by implementing some subset of their semantics on an ad-hoc basis.

This third point is critical. For nontrivial complex operations, failing to use exceptions can result in dealing with structures like this:

```fsharp
Result<Result<MyType, string>, string list>
```

Which can easily lead to fragile code like pattern matching on "stringly typed" errors:

```fsharp
let result = doStuff()
match result with
| Ok r -> ...
| Error e ->
    if e.Contains "Error string 1" then ...
    elif e.Contains "Error string 2" then ...
    else ... // Who knows?
```

Additionally, it can be tempting to swallow any exception in the desire for a "simple" function that returns a "nicer" type:

```fsharp
// Can be problematic due to discarding the cause of error.
let tryReadAllText (path : string) =
    try System.IO.File.ReadAllText path |> Some
    with _ -> None
```

Unfortunately, `tryReadAllText` can throw numerous exceptions based on the myriad of things that can happen on a file system, and this code discards away any information about what might actually be going wrong in your environment. If you replace this code with a result type, then you're back to "stringly typed" error message parsing:

```fsharp
// Problematic, callers only have a string to figure the cause of error.
let tryReadAllText (path : string) =
    try System.IO.File.ReadAllText path |> Ok
    with e -> Error e.Message

let r = tryReadAllText "path-to-file"
match r with
| Ok text -> ...
| Error e ->
    if e.Contains "uh oh, here we go again..." then ...
    else ...
```

And placing the exception object itself in the `Error` constructor just forces you to properly deal with the exception type at the call site rather than in the function. Doing this effectively creates checked exceptions, which are notoriously unfun to deal with as a caller of an API.

A good alternative to the above examples is to catch *specific* exceptions and return a meaningful value in the context of that exception. If you modify the `tryReadAllText` function as follows, `None` has more meaning:

```fsharp
let tryReadAllTextIfPresent (path : string) =
    try System.IO.File.ReadAllText path |> Some
    with :? FileNotFoundException -> None
```

Instead of functioning as a catch-all, this function will now properly handle the case when a file was not found and assign that meaning to a return. This return value can map to that error case, while not discarding any contextual information or forcing callers to deal with a case that may not be relevant at that point in the code.

Types such as `Result<'Success, 'Error>` are appropriate for basic operations where they aren't nested, and F# optional types are perfect for representing when something could either return *something* or *nothing*. They are not a replacement for exceptions, though, and should not be used in an attempt to replace exceptions. Rather, they should be applied judiciously to address specific aspects of exception and error management policy in targeted ways.

## Partial application and point-free programming

F# supports partial application, and thus, various ways to program in a point-free style. This can be beneficial for code reuse within a module or the implementation of something, but it is not something to expose publicly. In general, point-free programming is not a virtue in and of itself, and can add a significant cognitive barrier for people who are not immersed in the style.

### Do not use partial application and currying in public APIs

With little exception, the use of partial application in public APIs can be confusing for consumers. Usually, `let`-bound values in F# code are **values**, not **function values**. Mixing together values and function values can result in saving a few lines of code in exchange for quite a bit of cognitive overhead, especially if combined with operators such as `>>` to compose functions.

### Consider the tooling implications for point-free programming

Curried functions do not label their arguments. This has tooling implications. Consider the following two functions:

```fsharp
let func name age =
    printfn $"My name is {name} and I am %d{age} years old!"

let funcWithApplication =
    printfn "My name is %s and I am %d years old!"
```

Both are valid functions, but `funcWithApplication` is a curried function. When you hover over their types in an editor, you see this:

```fsharp
val func : name:string -> age:int -> unit

val funcWithApplication : (string -> int -> unit)
```

At the call site, tooltips in tooling such as Visual Studio will give you the type signature, but since there are no names defined, it won't display names. Names are critical to good API design because they help callers better understanding the meaning behind the API. Using point-free code in the public API can make it harder for callers to understand.

If you encounter point-free code like `funcWithApplication` that is publicly consumable, it is recommended to do a full η-expansion so that tooling can pick up on meaningful names for arguments.

Furthermore, debugging point-free code can be challenging, if not impossible. Debugging tools rely on values bound to names (for example, `let` bindings) so that you can inspect intermediate values midway through execution. When your code has no values to inspect, there is nothing to debug. In the future, debugging tools may evolve to synthesize these values based on previously executed paths, but it's not a good idea to hedge your bets on *potential* debugging functionality.

### Consider partial application as a technique to reduce internal boilerplate

In contrast to the previous point, partial application is a wonderful tool for reducing boilerplate inside of an application or the deeper internals of an API. It can be helpful for unit testing the implementation of more complicated APIs, where boilerplate is often a pain to deal with. For example, the following code shows how you can accomplish what most mocking frameworks give you without taking an external dependency on such a framework and having to learn a related bespoke API.

For example, consider the following solution topography:

```
MySolution.sln
|_/ImplementationLogic.fsproj
|_/ImplementationLogic.Tests.fsproj
|_/API.fsproj
```

`ImplementationLogic.fsproj` might expose code such as:

```fsharp
module Transactions =
    let doTransaction txnContext txnType balance =
        ...

type Transactor(ctx, currentBalance) =
    member _.ExecuteTransaction(txnType) =
        Transactions.doTransaction ctx txnType currentBalance
        ...
```

Unit testing `Transactions.doTransaction` in `ImplementationLogic.Tests.fsproj` is easy:

```fsharp
namespace TransactionsTestingUtil

open Transactions

module TransactionsTestable =
    let getTestableTransactionRoutine mockContext = Transactions.doTransaction mockContext
```

Partially applying `doTransaction` with a mocking context object lets you call the function in all of your unit tests without needing to construct a mocked context each time:

```fsharp
module TransactionTests

open Xunit
open TransactionTypes
open TransactionsTestingUtil
open TransactionsTestingUtil.TransactionsTestable

let testableContext =
    { new ITransactionContext with
        member _.TheFirstMember() = ...
        member _.TheSecondMember() = ... }

let transactionRoutine = getTestableTransactionRoutine testableContext

[<Fact>]
let ``Test withdrawal transaction with 0.0 for balance``() =
    let expected = ...
    let actual = transactionRoutine TransactionType.Withdraw 0.0
    Assert.Equal(expected, actual)
```

Don't apply this technique universally to your entire codebase, but it is a good way to reduce boilerplate for complicated internals and unit testing those internals.

## Access control

F# has multiple options for Access control, inherited from what is available in the .NET runtime. These are not just usable for types - you can use them for functions, too.

Good practices in context of libraries that are widely consumed:

* Prefer non-`public` types and members until you need them to be publicly consumable. This also minimizes what consumers couple to.
* Strive to keep all helper functionality `private`.
* Consider the use of `[<AutoOpen>]` on a private module of helper functions if they become numerous.

## Type inference and generics

Type inference can save you from typing a lot of boilerplate. And automatic generalization in the F# compiler can help you write more generic code with almost no extra effort on your part. However, these features are not universally good.

* Consider labeling argument names with explicit types in public APIs and do not rely on type inference for this.

    The reason for this is that **you** should be in control of the shape of your API, not the compiler. Although the compiler can do a fine job at inferring types for you, it is possible to have the shape of your API change if the internals it relies on have changed types. This may be what you want, but it will almost certainly result in a breaking API change that downstream consumers will then have to deal with. Instead, if you explicitly control the shape of your public API, then you can control these breaking changes. In DDD terms, this can be thought of as an Anti-corruption layer.

* Consider giving a meaningful name to your generic arguments.

    Unless you are writing truly generic code that is not specific to a particular domain, a meaningful name can help other programmers understanding the domain they're working in. For example, a type parameter named `'Document` in the context of interacting with a document database makes it clearer that generic document types can be accepted by the function or member you are working with.

* Consider naming generic type parameters with PascalCase.

    This is the general way to do things in .NET, so it's recommended that you use PascalCase rather than snake_case or camelCase.

Finally, automatic generalization is not always a boon for people who are new to F# or a large codebase. There is cognitive overhead in using components that are generic. Furthermore, if automatically generalized functions are not used with different input types (let alone if they are intended to be used as such), then there is no real benefit to them being generic then. Always consider if the code you are writing will actually benefit from being generic.

## Performance

### Consider structs for small types with high allocation rates

Using structs (also called Value Types) can often result in higher performance for some code because it typically avoids allocating objects. However, structs are not always a "go faster" button: if the size of the data in a struct exceeds 16 bytes, copying the data can often result in more CPU time spend than using a reference type.

To determine if you should use a struct, consider the following conditions:

- If the size of your data is 16 bytes or smaller.
- If you're likely to have many instances of these types resident in memory in a running program.

If the first condition applies, you should generally use a struct. If both apply, you should almost always use a struct. There may be some cases where the previous conditions apply, but using a struct is no better or worse than using a reference type, but they are likely to be rare. It's important to always measure when making changes like this, though, and not operate on assumption or intuition.

#### Consider struct tuples when grouping small value types with high allocation rates

Consider the following two functions:

```fsharp
let rec runWithTuple t offset times =
    let offsetValues x y z offset =
        (x + offset, y + offset, z + offset)

    if times <= 0 then
        t
    else
        let (x, y, z) = t
        let r = offsetValues x y z offset
        runWithTuple r offset (times - 1)

let rec runWithStructTuple t offset times =
    let offsetValues x y z offset =
        struct(x + offset, y + offset, z + offset)

    if times <= 0 then
        t
    else
        let struct(x, y, z) = t
        let r = offsetValues x y z offset
        runWithStructTuple r offset (times - 1)
```

When you benchmark these functions with a statistical benchmarking tool like [BenchmarkDotNet](https://benchmarkdotnet.org/), you'll find that the `runWithStructTuple` function that uses struct tuples runs 40% faster and allocates no memory.

However, these results won't always be the case in your own code. If you mark a function as `inline`, code that uses reference tuples may get some additional optimizations, or code that would allocate could simply be optimized away. You should always measure results whenever performance is concerned, and never operate based on assumption or intuition.

#### Consider struct records when the type is small and has high allocation rates

The rule of thumb described earlier also holds for F# record types. Consider the following data types and functions that process them:

```fsharp
type Point = { X: float; Y: float; Z: float }

[<Struct>]
type SPoint = { X: float; Y: float; Z: float }

let rec processPoint (p: Point) offset times =
    let inline offsetValues (p: Point) offset =
        { p with X = p.X + offset; Y = p.Y + offset; Z = p.Z + offset }

    if times <= 0 then
        p
    else
        let r = offsetValues p offset
        processPoint r offset (times - 1)

let rec processStructPoint (p: SPoint) offset times =
    let inline offsetValues (p: SPoint) offset =
        { p with X = p.X + offset; Y = p.Y + offset; Z = p.Z + offset }

    if times <= 0 then
        p
    else
        let r = offsetValues p offset
        processStructPoint r offset (times - 1)
```

This is similar to the previous tuple code, but this time the example uses records and an inlined inner function.

When you benchmark these functions with a statistical benchmarking tool like [BenchmarkDotNet](https://benchmarkdotnet.org/), you'll find that `processStructPoint` runs nearly 60% faster and allocates nothing on the managed heap.

#### Consider struct discriminated unions when the data type is small with high allocation rates

The previous observations about performance with struct tuples and records also holds for F# Discriminated Unions. Consider the following code:

```fsharp
    type Name = Name of string

    [<Struct>]
    type SName = SName of string

    let reverseName (Name s) =
        s.ToCharArray()
        |> Array.rev
        |> System.String
        |> Name

    let structReverseName (SName s) =
        s.ToCharArray()
        |> Array.rev
        |> System.String
        |> SName
```

It's common to define single-case Discriminated Unions like this for domain modeling. When you benchmark these functions with a statistical benchmarking tool like [BenchmarkDotNet](https://benchmarkdotnet.org/), you'll find that `structReverseName` runs about 25% faster than `reverseName` for small strings. For large strings, both perform about the same. So, in this case, it's always preferable to use a struct. As previously mentioned, always measure and do not operate on assumptions or intuition.

Although the previous example showed that a struct Discriminated Union yielded better performance, it is common to have larger Discriminated Unions when modeling a domain. Larger data types like that may not perform as well if they are structs depending on the operations on them, since more copying could be involved.

## Immutability and mutation

F# values are immutable by default, which allows you to avoid certain classes of bugs (especially those involving concurrency and parallelism). However, in certain cases, in order to achieve optimal (or even reasonable) efficiency of execution time or memory allocations, a span of work may best be implemented by using in-place mutation of state. This is possible in an opt-in basis with F# with the `mutable` keyword.

Use of `mutable` in F# may feel at odds with functional purity. This is understandable, but functional purity everywhere can be at odds with performance goals. A compromise is to encapsulate mutation such that callers need not care about what happens when they call a function. This allows you to write a functional interface over a mutation-based implementation for performance-critical code.

Also, F# `let` binding constructs allow you to nest bindings into another one, this can be leveraged to keep the scope of `mutable` variable close or at its theoretical smallest.

```fsharp
let data =
    [
        let mutable completed = false
        while not completed do
            logic ()
            // ...
            if someCondition then
                completed <- true
    ]
```

No code can access the mutable `completed` that was used only to initialize `data` let bound value.

### Wrap mutable code in immutable interfaces

With referential transparency as a goal, it is critical to write code that does not expose the mutable underbelly of performance-critical functions. For example, the following code implements the `Array.contains` function in the F# core library:

```fsharp
[<CompiledName("Contains")>]
let inline contains value (array:'T[]) =
    checkNonNull "array" array
    let mutable state = false
    let mutable i = 0
    while not state && i < array.Length do
        state <- value = array[i]
        i <- i + 1
    state
```

Calling this function multiple times does not change the underlying array, nor does it require you to maintain any mutable state in consuming it. It is referentially transparent, even though almost every line of code within it uses mutation.

### Consider encapsulating mutable data in classes

The previous example used a single function to encapsulate operations using mutable data. This is not always sufficient for more complex sets of data. Consider the following sets of functions:

```fsharp
open System.Collections.Generic

let addToClosureTable (key, value) (t: Dictionary<_,_>) =
    if t.ContainsKey(key) then
        t[key] <- value
    else
        t.Add(key, value)

let closureTableCount (t: Dictionary<_,_>) = t.Count

let closureTableContains (key, value) (t: Dictionary<_, HashSet<_>>) =
    match t.TryGetValue(key) with
    | (true, v) -> v.Equals(value)
    | (false, _) -> false
```

This code is performant, but it exposes the mutation-based data structure that callers are responsible for maintaining. This can be wrapped inside of a class with no underlying members that can change:

```fsharp
open System.Collections.Generic

/// The results of computing the LALR(1) closure of an LR(0) kernel
type Closure1Table() =
    let t = Dictionary<Item0, HashSet<TerminalIndex>>()

    member _.Add(key, value) =
        if t.ContainsKey(key) then
            t[key] <- value
        else
            t.Add(key, value)

    member _.Count = t.Count

    member _.Contains(key, value) =
        match t.TryGetValue(key) with
        | (true, v) -> v.Equals(value)
        | (false, _) -> false
```

`Closure1Table` encapsulates the underlying mutation-based data structure, thereby not forcing callers to maintain the underlying data structure. Classes are a powerful way to encapsulate data and routines that are mutation-based without exposing the details to callers.

### Prefer `let mutable` to `ref`

Reference cells are a way to represent the reference to a value rather than the value itself. Although they can be used for performance-critical code, they are not recommended. Consider the following example:

```fsharp
let kernels =
    let acc = ref Set.empty

    processWorkList startKernels (fun kernel ->
        if not ((!acc).Contains(kernel)) then
            acc := (!acc).Add(kernel)
        ...)

    !acc |> Seq.toList
```

The use of a reference cell now "pollutes" all subsequent code with having to dereference and re-reference the underlying data. Instead, consider `let mutable`:

```fsharp
let kernels =
    let mutable acc = Set.empty

    processWorkList startKernels (fun kernel ->
        if not (acc.Contains(kernel)) then
            acc <- acc.Add(kernel)
        ...)

    acc |> Seq.toList
```

Aside from the single point of mutation in the middle of the lambda expression, all other code that touches `acc` can do so in a manner that is no different to the usage of a normal `let`-bound immutable value. This will make it easier to change over time.

## Nulls and default values

Nulls should generally be avoided in F#. By default F#-declared types do not support the use of the `null` literal, and all values and objects are initialized. However, some common .NET APIs return or accept nulls, and some common .NET-declared types such as arrays and strings allow nulls. However, the occurrence of `null` values is very rare in F# programming and one of the benefits of using F# is to avoid null reference errors in most cases.

### Avoid the use of the `AllowNullLiteral` attribute

By default F#-declared types do not support the use of the `null` literal. You can manually annotate F# types with `AllowNullLiteral` to allow this. However, it is almost always better to avoid doing this.

### Avoid the use of the `Unchecked.defaultof<_>` attribute

It is possible to generate a `null` or zero-initialized value for an F# type by using `Unchecked.defaultof<_>`. This can be useful when initializing storage for some data structures, or in some high-performance coding pattern, or in interoperability. However the use of this construct should be avoided.

### Avoid the use of the `DefaultValue` attribute

By default F# records and objects must be properly initialized on construction. The `DefaultValue` attribute can be used to populate some fields of objects with a `null` or zero-initialized value. This construct is rarely needed and its use should be avoided.

### If you check for null inputs, raise exceptions at first opportunity

When writing new F# code, in practice there's no need to check for null inputs, unless you expect that code to be used from C# or other .NET languages.

If you do decide to add checks for null inputs, perform the checks at first opportunity and raise an exception. For example:

```fsharp
let inline checkNonNull argName arg =
    if isNull arg then
        nullArg argName

module Array =
    let contains value (array:'T[]) =
        checkNonNull "array" array
        let mutable result = false
        let mutable i = 0
        while not state && i < array.Length do
            result <- value = array[i]
            i <- i + 1
        result
```

For legacy reasons some string functions in FSharp.Core still treat nulls as empty strings and do not fail on null arguments. However do not take this as guidance, and do not adopt coding patterns that attribute any semantic meaning to "null".

### Leverage F# 9 null syntax at the API boundaries

F# 9 adds syntax to explicitly state that a value can be null. It's designed to be used on the API boundaries, to make the compiler indicate the places where null handling is missing.

Here is an example of the valid usage of the syntax:

```fsharp
type CustomType(m1, m2) =
    member _.M1 = m1
    member _.M2 = m2

    override this.Equals(obj: obj | null) =
        match obj with
        | :? CustomType as other -> this.M1 = other.M1 && this.M2 = other.M2
        | _ -> false

    override this.GetHashCode() =
        hash (this.M1, this.M2)
```

**Avoid** propagating nulls further down your F# code:

```fsharp
let getLineFromStream (stream: System.IO.StreamReader) : string | null =
    stream.ReadLine()
```

**Instead**, use idiomatic F# means (for example, options):

```fsharp
let getLineFromStream (stream: System.IO.StreamReader) =
    stream.ReadLine() |> Option.ofObj
```

For raising null related exceptions you can use special `nullArgCheck` and `nonNull` functions. They're handy also because in case the value is not null, they shadow the argument with its sanitized value - the further code cannot access possible null pointers anymore.

```fsharp
let inline processNullableList list =
   let list = nullArgCheck (nameof list) list   // throws `ArgumentNullException`
   // 'list' is safe to use from now on
   list |> List.distinct

let inline processNullableList' list =
    let list = nonNull list                     // throws `NullReferenceException`
    // 'list' is safe to use from now on
    list |> List.distinct
```

## Object programming

F# has full support for objects and object-oriented (OO) concepts. Although many OO concepts are powerful and useful, not all of them are ideal to use. The following lists offer guidance on categories of OO features at a high level.

**Consider using these features in many situations:**

* Dot notation (`x.Length`)
* Instance members
* Implicit constructors
* Static members
* Indexer notation (`arr[x]`), by defining an `Item` property
* Slicing notation (`arr[x..y]`, `arr[x..]`, `arr[..y]`), by defining `GetSlice` members
* Named and Optional arguments
* Interfaces and interface implementations

**Don't reach for these features first, but do judiciously apply them when they are convenient to solve a problem:**

* Method overloading
* Encapsulated mutable data
* Operators on types
* Auto properties
* Implementing `IDisposable` and `IEnumerable`
* Type extensions
* Events
* Structs
* Delegates
* Enums

**Generally avoid these features unless you must use them:**

* Inheritance-based type hierarchies and implementation inheritance
* Nulls and `Unchecked.defaultof<_>`

### Prefer composition over inheritance

[Composition over inheritance](https://en.wikipedia.org/wiki/Composition_over_inheritance) is a long-standing idiom that good F# code can adhere to. The fundamental principle is that you should not expose a base class and force callers to inherit from that base class to get functionality.

### Use object expressions to implement interfaces if you don't need a class

Object Expressions allow you to implement interfaces on the fly, binding the implemented interface to a value without needing to do so inside of a class. This is convenient, especially if you _only_ need to implement the interface and have no need for a full class.

For example, here is the code that is run in [Ionide](https://ionide.io/) to provide a code fix action if you've added a symbol that you don't have an `open` statement for:

```fsharp
    let private createProvider () =
        { new CodeActionProvider with
            member this.provideCodeActions(doc, range, context, ct) =
                let diagnostics = context.diagnostics
                let diagnostic = diagnostics |> Seq.tryFind (fun d -> d.message.Contains "Unused open statement")
                let res =
                    match diagnostic with
                    | None -> [||]
                    | Some d ->
                        let line = doc.lineAt d.range.start.line
                        let cmd = createEmpty<Command>
                        cmd.title <- "Remove unused open"
                        cmd.command <- "fsharp.unusedOpenFix"
                        cmd.arguments <- Some ([| doc |> unbox; line.range |> unbox; |] |> ResizeArray)
                        [|cmd |]
                res
                |> ResizeArray
                |> U2.Case1
        }
```

Because there is no need for a class when interacting with the Visual Studio Code API, Object Expressions are an ideal tool for this. They are also valuable for unit testing, when you want to stub out an interface with test routines in an improvised manner.

## Consider Type Abbreviations to shorten signatures

Type Abbreviations are a convenient way to assign a label to another type, such as a function signature or a more complex type. For example, the following alias assigns a label to what's needed to define a computation with CNTK, a deep learning library:

```fsharp
open CNTK

// DeviceDescriptor, Variable, and Function all come from CNTK
type Computation = DeviceDescriptor -> Variable -> Function
```

The `Computation` name is a convenient way to denote any function that matches the signature it is aliasing. Using Type Abbreviations like this is convenient and allows for more succinct code.

### Avoid using Type Abbreviations to represent your domain

Although Type Abbreviations are convenient for giving a name to function signatures, they can be confusing when abbreviating other types. Consider this abbreviation:

```fsharp
// Does not actually abstract integers.
type BufferSize = int
```

This can be confusing in multiple ways:

* `BufferSize` is not an abstraction; it is just another name for an integer.
* If `BufferSize` is exposed in a public API, it can easily be misinterpreted to mean more than just `int`. Generally, domain types have multiple attributes to them and are not primitive types like `int`. This abbreviation violates that assumption.
* The casing of `BufferSize` (PascalCase) implies that this type holds more data.
* This alias does not offer increased clarity compared with providing a named argument to a function.
* The abbreviation will not manifest in compiled IL; it is just an integer and this alias is a compile-time construct.

```fsharp
module Networking =
    ...
    let send data (bufferSize: int) = ...
```

In summary, the pitfall with Type Abbreviations is that they are **not** abstractions over the types they are abbreviating. In the previous example, `BufferSize` is just an `int` under the covers, with no extra data, nor any benefits from the type system besides what `int` already has.

An alternative approach to using type abbreviations to represent a domain is to use single-case discriminated unions. The previous sample can be modeled as follows:

```fsharp
type BufferSize = BufferSize of int
```

If you write code that operates in terms of `BufferSize` and its underlying value, you need to construct one rather than pass in any arbitrary integer:

```fsharp
module Networking =
    ...
    let send data (BufferSize size) =
    ...
```

This reduces the likelihood of mistakenly passing an arbitrary integer into the `send` function, because the caller must construct a `BufferSize` type to wrap a value before calling the function.

# F# component design guidelines

This document is a set of component design guidelines for F# programming, based on the F# Component Design Guidelines, v14, Microsoft Research, and a version that was originally curated and maintained by the F# Software Foundation.

This document assumes you are familiar with F# programming. Many thanks to the F# community for their contributions and helpful feedback on various versions of this guide.

## Overview

This document looks at some of the issues related to F# component design and coding. A component can mean any of the following:

* A layer in your F# project that has external consumers within that project.
* A library intended for consumption by F# code across assembly boundaries.
* A library intended for consumption by any .NET language across assembly boundaries.
* A library intended for distribution via a package repository, such as [NuGet](https://nuget.org).

Techniques described in this article follow the Five principles of good F# code, and thus utilize both functional and object programming as appropriate.

Regardless of the methodology, the component and library designer faces a number of practical and prosaic issues when trying to craft an API that is most easily usable by developers. Conscientious application of the .NET Library Design Guidelines will steer you towards creating a consistent set of APIs that are pleasant to consume.

## General guidelines

There are a few universal guidelines that apply to F# libraries, regardless of the intended audience for the library.

### Learn the .NET Library Design Guidelines

Regardless of the kind of F# coding you are doing, it is valuable to have a working knowledge of the .NET Library Design Guidelines. Most other F# and .NET programmers will be familiar with these guidelines, and expect .NET code to conform to them.

The .NET Library Design Guidelines provide general guidance regarding naming, designing classes and interfaces, member design (properties, methods, events, etc.) and more, and are a useful first point of reference for a variety of design guidance.

### Add XML documentation comments to your code

XML documentation on public APIs ensures that users can get great Intellisense and Quickinfo when using these types and members, and enable building documentation files for the library. See the XML Documentation about various xml tags that can be used for additional markup within xmldoc comments.

```fsharp
/// A class for representing (x,y) coordinates
type Point =

    /// Computes the distance between this point and another
    member DistanceTo: otherPoint:Point -> float
```

You can use either the short form XML comments (`/// comment`), or standard XML comments (`///<summary>comment</summary>`).

### Consider using explicit signature files (.fsi) for stable library and component APIs

Using explicit signatures files in an F# library provides a succinct summary of public API, which helps to ensure that you know the full public surface of your library, and provides a clean separation between public documentation and internal implementation details. Signature files add friction to changing the public API, by requiring changes to be made in both the implementation and signature files. As a result, signature files should typically only be introduced when an API has become solidified and is no longer expected to change significantly.

### Follow best practices for using strings in .NET

Follow Best Practices for Using Strings in .NET guidance when the scope of the project warrants it. In particular, explicitly stating *cultural intent* in the conversion and comparison of strings (where applicable).

## Guidelines for F#-facing libraries

This section presents recommendations for developing public F#-facing libraries; that is, libraries exposing public APIs that are intended to be consumed by F# developers. There are a variety of library-design recommendations applicable specifically to F#. In the absence of the specific recommendations that follow, the .NET Library Design Guidelines are the fallback guidance.

### Naming conventions

#### Use .NET naming and capitalization conventions

The following table follows .NET naming and capitalization conventions. There are small additions to also include F# constructs. Those recommendations are especially meant for APIs that cross beyond F#-to-F# boundaries, fitting with idioms from .NET BCL and the majority of libraries.

| Construct | Case | Part | Examples | Notes |
|-----------|------|------|----------|-------|
| Concrete types | PascalCase | Noun/ adjective | List, Double, Complex | Concrete types are structs, classes, enumerations, delegates, records, and unions. Though type names are traditionally lowercase in OCaml, F# has adopted the .NET naming scheme for types. |
| DLLs           | PascalCase |                 | Fabrikam.Core.dll |  |
| Union tags     | PascalCase | Noun | Some, Add, Success | Do not use a prefix in public APIs. Optionally use a prefix when internal, such as "type Teams = TAlpha &#124; TBeta &#124; TDelta". |
| Event          | PascalCase | Verb | ValueChanged / ValueChanging |  |
| Exceptions     | PascalCase |      | WebException | Name should end with "Exception". |
| Field          | PascalCase | Noun | CurrentName  | |
| Interface types |  PascalCase | Noun/ adjective | IDisposable | Name should start with "I". |
| Method |  PascalCase |  Verb | ToString | |
| Namespace | PascalCase | | Microsoft.FSharp.Core | Generally use `<Organization>.<Technology>[.<Subnamespace>]`, though drop the organization if the technology is independent of organization. |
| Parameters | camelCase | Noun |  typeName, transform, range | |
| let values (internal) | camelCase or PascalCase | Noun/ verb |  getValue, myTable | |
| let values (external) | camelCase or PascalCase | Noun/verb  | List.map, Dates.Today | let-bound values are often public when following traditional functional design patterns. However, generally use PascalCase when the identifier can be used from other .NET languages. |
| Property  | PascalCase  | Noun/ adjective  | IsEndOfFile, BackColor  | Boolean properties generally use Is and Can and should be affirmative, as in IsEndOfFile, not IsNotEndOfFile. |

#### Avoid abbreviations

The .NET guidelines discourage the use of abbreviations (for example, "use `OnButtonClick` rather than `OnBtnClick`"). Common abbreviations, such as `Async` for "Asynchronous", are tolerated. This guideline is sometimes ignored for functional programming; for example, `List.iter` uses an abbreviation for "iterate". For this reason, using abbreviations tends to be tolerated to a greater degree in F#-to-F# programming, but should still generally be avoided in public component design.

#### Avoid casing name collisions

The .NET guidelines say that casing alone cannot be used to disambiguate name collisions, since some client languages (for example, Visual Basic) are case-insensitive.

#### Use acronyms where appropriate

Acronyms such as XML are not abbreviations and are widely used in .NET libraries in uncapitalized form (Xml). Only well-known, widely recognized acronyms should be used.

#### Use PascalCase for generic parameter names

Do use PascalCase for generic parameter names in public APIs, including for F#-facing libraries. In particular, use names like `T`, `U`, `T1`, `T2` for arbitrary generic parameters, and when specific names make sense, then for F#-facing libraries use names like `Key`, `Value`, `Arg` (but not for example, `TKey`).

#### Use either PascalCase or camelCase for public functions and values in F# modules

camelCase is used for public functions that are designed to be used unqualified (for example, `invalidArg`), and for the "standard collection functions" (for example, List.map). In both these cases, the function names act much like keywords in the language.

### Object, Type, and Module design

#### Use namespaces or modules to contain your types and modules

Each F# file in a component should begin with either a namespace declaration or a module declaration.

```fsharp
namespace Fabrikam.BasicOperationsAndTypes

type ObjectType1() =
    ...

type ObjectType2() =
     ...

module CommonOperations =
    ...
```

or

```fsharp
module Fabrikam.BasicOperationsAndTypes

type ObjectType1() =
    ...

type ObjectType2() =
    ...

module CommonOperations =
    ...
```

The differences between using modules and namespaces to organize code at the top level are as follows:

* Namespaces can span multiple files
* Namespaces cannot contain F# functions unless they are within an inner module
* The code for any given module must be contained within a single file
* Top-level modules can contain F# functions without the need for an inner module

The choice between a top-level namespace or module affects the compiled form of the code, and thus will affect the view from other .NET languages should your API eventually be consumed outside of F# code.

#### Use methods and properties for operations intrinsic to object types

When working with objects, it is best to ensure that consumable functionality is implemented as methods and properties on that type.

```fsharp
type HardwareDevice() =

    member this.ID = ...

    member this.SupportedProtocols = ...

type HashTable<'Key,'Value>(comparer: IEqualityComparer<'Key>) =

    member this.Add(key, value) = ...

    member this.ContainsKey(key) = ...

    member this.ContainsValue(value) = ...
```

The bulk of functionality for a given member need not necessarily be implemented in that member, but the consumable piece of that functionality should be.

#### Use classes to encapsulate mutable state

In F#, this only needs to be done where that state is not already encapsulated by another language construct, such as a closure, sequence expression, or asynchronous computation.

```fsharp
type Counter() =
    // let-bound values are private in classes.
    let mutable count = 0

    member this.Next() =
        count <- count + 1
        count
```

#### Use interfaces to group related operations

Use interface types to represent a set of operations. This is preferred to other options, such as tuples of functions or records of functions.

```fsharp
type Serializer =
    abstract Serialize<'T> : preserveRefEq: bool -> value: 'T -> string
    abstract Deserialize<'T> : preserveRefEq: bool -> pickle: string -> 'T
```

In preference to:

```fsharp
type Serializer<'T> = {
    Serialize: bool -> 'T -> string
    Deserialize: bool -> string -> 'T
}
```

Interfaces are first-class concepts in .NET, which you can use to achieve what Functors would normally give you. Additionally, they can be used to encode existential types into your program, which records of functions cannot.

#### Use a module to group functions that act on collections

When you define a collection type, consider providing a standard set of operations like `CollectionType.map` and `CollectionType.iter`) for new collection types.

```fsharp
module CollectionType =
    let map f c =
        ...
    let iter f c =
        ...
```

If you include such a module, follow the standard naming conventions for functions found in FSharp.Core.

#### Use a module to group functions for common, canonical functions, especially in math and DSL libraries

For example, `Microsoft.FSharp.Core.Operators` is an automatically opened collection of top-level functions (like `abs` and `sin`) provided by FSharp.Core.dll.

Likewise, a statistics library might include a module with functions `erf` and `erfc`, where this module is designed to be explicitly or automatically opened.

#### Consider using RequireQualifiedAccess and carefully apply AutoOpen attributes

Adding the `[<RequireQualifiedAccess>]` attribute to a module indicates that the module may not be opened and that references to the elements of the module require explicit qualified access. For example, the `Microsoft.FSharp.Collections.List` module has this attribute.

This is useful when functions and values in the module have names that are likely to conflict with names in other modules. Requiring qualified access can greatly increase the long-term maintainability and evolvability of a library.

It is strongly suggested to have the `[<RequireQualifiedAccess>]` attribute for custom modules that extend those provided by `FSharp.Core` (such as `Seq`, `List`, `Array`), as those modules are prevalently used in F# code and have `[<RequireQualifiedAccess>]` defined on them; more generally, it is discouraged to define custom modules lacking the attribute, when such module shadows or extend other modules that have the attribute.

Adding the `[<AutoOpen>]` attribute to a module means the module will be opened when the containing namespace is opened. The `[<AutoOpen>]` attribute may also be applied to an assembly to indicate a module that is automatically opened when the assembly is referenced.

For example, a statistics library **MathsHeaven.Statistics** might contain a `module MathsHeaven.Statistics.Operators` containing functions `erf` and `erfc`. It is reasonable to mark this module as `[<AutoOpen>]`. This means `open MathsHeaven.Statistics` will also open this module and bring the names `erf` and `erfc` into scope. Another good use of `[<AutoOpen>]` is for modules containing extension methods.

Overuse of `[<AutoOpen>]` leads to polluted namespaces, and the attribute should be used with care. For specific libraries in specific domains, judicious use of `[<AutoOpen>]` can lead to better usability.

#### Consider defining operator members on classes where using well-known operators is appropriate

Sometimes classes are used to model mathematical constructs such as Vectors. When the domain being modeled has well-known operators, defining them as members intrinsic to the class is helpful.

```fsharp
type Vector(x: float) =

    member v.X = x

    static member (*) (vector: Vector, scalar: float) = Vector(vector.X * scalar)

    static member (+) (vector1: Vector, vector2: Vector) = Vector(vector1.X + vector2.X)

let v = Vector(5.0)

let u = v * 10.0
```

This guidance corresponds to general .NET guidance for these types. However, it can be additionally important in F# coding as this allows these types to be used in conjunction with F# functions and methods with member constraints, such as List.sumBy.

#### Consider using CompiledName to provide a .NET-friendly name for other .NET language consumers

Sometimes you may wish to name something in one style for F# consumers (such as a static member in lower case so that it appears as if it were a module-bound function), but have a different style for the name when it is compiled into an assembly. You can use the `[<CompiledName>]` attribute to provide a different style for non F# code consuming the assembly.

```fsharp
type Vector(x:float, y:float) =

    member v.X = x
    member v.Y = y

    [<CompiledName("Create")>]
    static member create x y = Vector (x, y)

let v = Vector.create 5.0 3.0
```

By using `[<CompiledName>]`, you can use .NET naming conventions for non F# consumers of the assembly.

#### Use method overloading for member functions, if doing so provides a simpler API

Method overloading is a powerful tool for simplifying an API that may need to perform similar functionality, but with different options or arguments.

```fsharp
type Logger() =

    member this.Log(message) =
        ...
    member this.Log(message, retryPolicy) =
        ...
```

In F#, it is more common to overload on number of arguments rather than types of arguments.

#### Hide the representations of record and union types if the design of these types is likely to evolve

Avoid revealing concrete representations of objects. For example, the concrete representation of `System.DateTime` values is not revealed by the external, public API of the .NET library design. At run time, the Common Language Runtime knows the committed implementation that will be used throughout execution. However, compiled code doesn't itself pick up dependencies on the concrete representation.

#### Avoid the use of implementation inheritance for extensibility

In F#, implementation inheritance is rarely used. Furthermore, inheritance hierarchies are often complex and difficult to change when new requirements arrive. Inheritance implementation still exists in F# for compatibility and rare cases where it is the best solution to a problem, but alternative techniques should be sought in your F# programs when designing for polymorphism, such as interface implementation.

### Function and member signatures

#### Use tuples for return values when returning a small number of multiple unrelated values

Here is a good example of using a tuple in a return type:

```fsharp
val divrem: BigInteger -> BigInteger -> BigInteger * BigInteger
```

For return types containing many components, or where the components are related to a single identifiable entity, consider using a named type instead of a tuple.

#### Use `Async<T>` for async programming at F# API boundaries

If there is a corresponding synchronous operation named `Operation` that returns a `T`, then the async operation should be named `AsyncOperation` if it returns `Async<T>` or `OperationAsync` if it returns `Task<T>`. For commonly used .NET types that expose Begin/End methods, consider using `Async.FromBeginEnd` to write extension methods as a façade to provide the F# async programming model to those .NET APIs.

```fsharp
type SomeType =
    member this.Compute(x:int): int =
        ...
    member this.AsyncCompute(x:int): Async<int> =
        ...

type System.ServiceModel.Channels.IInputChannel with
    member this.AsyncReceive() =
        ...
```

### Exceptions

See Error Management to learn about appropriate use of exceptions, results, and options.

### Extension Members

#### Carefully apply F# extension members in F#-to-F# components

F# extension members should generally only be used for operations that are in the closure of intrinsic operations associated with a type in the majority of its modes of use. One common use is to provide APIs that are more idiomatic to F# for various .NET types:

```fsharp
type System.ServiceModel.Channels.IInputChannel with
    member this.AsyncReceive() =
        Async.FromBeginEnd(this.BeginReceive, this.EndReceive)

type System.Collections.Generic.IDictionary<'Key,'Value> with
    member this.TryGet key =
        let ok, v = this.TryGetValue key
        if ok then Some v else None
```

### Union Types

#### Use discriminated unions instead of class hierarchies for tree-structured data

Tree-like structures are recursively defined. This is awkward with inheritance, but elegant with Discriminated Unions.

```fsharp
type BST<'T> =
    | Empty
    | Node of 'T * BST<'T> * BST<'T>
```

Representing tree-like data with Discriminated Unions also allows you to benefit from exhaustiveness in pattern matching.

#### Use `[<RequireQualifiedAccess>]` on union types whose case names are not sufficiently unique

You may find yourself in a domain where the same name is the best name for different things, such as Discriminated Union cases. You can use `[<RequireQualifiedAccess>]` to disambiguate case names in order to avoid triggering confusing errors due to shadowing dependent on the ordering of `open` statements

#### Hide the representations of discriminated unions for binary compatible APIs if the design of these types is likely to evolve

Unions types rely on F# pattern-matching forms for a succinct programming model. As mentioned previously, you should avoid revealing concrete data representations if the design of these types is likely to evolve.

For example, the representation of a discriminated union can be hidden using a private or internal declaration, or by using a signature file.

```fsharp
type Union =
    private
    | CaseA of int
    | CaseB of string
```

If you reveal discriminated unions indiscriminately, you may find it hard to version your library without breaking user code. Instead, consider revealing one or more active patterns to permit pattern matching over values of your type.

Active patterns provide an alternate way to provide F# consumers with pattern matching while avoiding exposing F# Union Types directly.

### Inline Functions and Member Constraints

#### Define generic numeric algorithms using inline functions with implied member constraints and statically resolved generic types

Arithmetic member constraints and F# comparison constraints are a standard for F# programming. For example, consider the following code:

```fsharp
let inline highestCommonFactor a b =
    let rec loop a b =
        if a = LanguagePrimitives.GenericZero<_> then b
        elif a < b then loop a (b - a)
        else loop (a - b) b
    loop a b
```

The type of this function is as follows:

```fsharp
val inline highestCommonFactor : ^T -> ^T -> ^T
                when ^T : (static member Zero : ^T)
                and ^T : (static member ( - ) : ^T * ^T -> ^T)
                and ^T : equality
                and ^T : comparison
```

This is a suitable function for a public API in a mathematical library.

#### Avoid using member constraints to simulate type classes and duck typing

It is possible to simulate "duck typing" using F# member constraints. However, members that make use of this should not in general be used in F#-to-F# library designs. This is because library designs based on unfamiliar or non-standard implicit constraints tend to cause user code to become inflexible and tied to one particular framework pattern.

Additionally, there is a good chance that heavy use of member constraints in this manner can result in very long compile times.

### Operator Definitions

#### Avoid defining custom symbolic operators

Custom operators are essential in some situations and are highly useful notational devices within a large body of implementation code. For new users of a library, named functions are often easier to use. In addition, custom symbolic operators can be hard to document, and users find it more difficult to look up help on operators, due to existing limitations in IDE and search engines.

As a result, it is best to publish your functionality as named functions and members, and additionally expose operators for this functionality only if the notational benefits outweigh the documentation and cognitive cost of having them.

### Units of Measure

#### Carefully use units of measure for added type safety in F# code

Additional typing information for units of measure is erased when viewed by other .NET languages. Be aware that .NET components, tools, and reflection will see types-sans-units. For example, C# consumers will see `float` rather than `float<kg>`.

### Type Abbreviations

#### Carefully use type abbreviations to simplify F# code

.NET components, tools, and reflection will not see abbreviated names for types. Significant usage of type abbreviations can also make a domain appear more complex than it actually is, which could confuse consumers.

#### Avoid type abbreviations for public types whose members and properties should be intrinsically different to those available on the type being abbreviated

In this case, the type being abbreviated reveals too much about the representation of the actual type being defined. Instead, consider wrapping the abbreviation in a class type or a single-case discriminated union (or, when performance is essential, consider using a struct type to wrap the abbreviation).

For example, it is tempting to define a multi-map as a special case of an F# map, for example:

```fsharp
type MultiMap<'Key,'Value> = Map<'Key,'Value list>
```

However, the logical dot-notation operations on this type are not the same as the operations on a Map – for example, it is reasonable that the lookup operator `map[key]` return the empty list if the key is not in the dictionary, rather than raising an exception.

## Guidelines for libraries for Use from other .NET Languages

When designing libraries for use from other .NET languages, it is important to adhere to the .NET Library Design Guidelines. In this document, these libraries are labeled as vanilla .NET libraries, as opposed to F#-facing libraries that use F# constructs without restriction. Designing vanilla .NET libraries means providing familiar and idiomatic APIs consistent with the rest of the .NET Framework by minimizing the use of F#-specific constructs in the public API. The rules are explained in the following sections.

### Namespace and Type design (for libraries for use from other .NET Languages)

#### Apply the .NET naming conventions to the public API of your components

Pay special attention to the use of abbreviated names and the .NET capitalization guidelines.

```fsharp
type pCoord = ...
    member this.theta = ...

type PolarCoordinate = ...
    member this.Theta = ...
```

#### Use namespaces, types, and members as the primary organizational structure for your components

All files containing public functionality should begin with a `namespace` declaration, and the only public-facing entities in namespaces should be types. Do not use F# modules.

Use non-public modules to hold implementation code, utility types, and utility functions.

Static types should be preferred over modules, as they allow for future evolution of the API to use overloading and other .NET API design concepts that may not be used within F# modules.

For example, in place of the following public API:

```fsharp
module Fabrikam

module Utilities =
    let Name = "Bob"
    let Add2 x y = x + y
    let Add3 x y z = x + y + z
```

Consider instead:

```fsharp
namespace Fabrikam

[<AbstractClass; Sealed>]
type Utilities =
    static member Name = "Bob"
    static member Add(x,y) = x + y
    static member Add(x,y,z) = x + y + z
```

#### Use F# record types in vanilla .NET APIs if the design of the types won't evolve

F# record types compile to a simple .NET class. These are suitable for some simple, stable types in APIs. Consider using the `[<NoEquality>]` and `[<NoComparison>]` attributes to suppress the automatic generation of interfaces. Also avoid using mutable record fields in vanilla .NET APIs as these expose a public field. Always consider whether a class would provide a more flexible option for future evolution of the API.

For example, the following F# code exposes the public API to a C# consumer:

F#:

```fsharp
[<NoEquality; NoComparison>]
type MyRecord =
    { FirstThing: int
        SecondThing: string }
```

C#:

```csharp
public sealed class MyRecord
{
    public MyRecord(int firstThing, string secondThing);
    public int FirstThing { get; }
    public string SecondThing { get; }
}
```

#### Hide the representation of F# union types in vanilla .NET APIs

F# union types are not commonly used across component boundaries, even for F#-to-F# coding. They are an excellent implementation device when used internally within components and libraries.

When designing a vanilla .NET API, consider hiding the representation of a union type by using either a private declaration or a signature file.

```fsharp
type PropLogic =
    private
    | And of PropLogic * PropLogic
    | Not of PropLogic
    | True
```

You may also augment types that use a union representation internally with members to provide a desired .NET-facing API.

```fsharp
type PropLogic =
    private
    | And of PropLogic * PropLogic
    | Not of PropLogic
    | True

    /// A public member for use from C#
    member x.Evaluate =
        match x with
        | And(a,b) -> a.Evaluate && b.Evaluate
        | Not a -> not a.Evaluate
        | True -> true

    /// A public member for use from C#
    static member CreateAnd(a,b) = And(a,b)
```

#### Design GUI and other components using the design patterns of the framework

There are many different frameworks available within .NET, such as WinForms, WPF, and ASP.NET. Naming and design conventions for each should be used if you are designing components for use in these frameworks. For example, for WPF programming, adopt WPF design patterns for the classes you are designing. For models in user interface programming, use design patterns such as events and notification-based collections such as those found in `System.Collections.ObjectModel`.

### Object and Member design (for libraries for use from other .NET Languages)

#### Use the CLIEvent attribute to expose .NET events

Construct a `DelegateEvent` with a specific .NET delegate type that takes an object and `EventArgs` (rather than an `Event`, which just uses the `FSharpHandler` type by default) so that the events are published in the familiar way to other .NET languages.

```fsharp
type MyBadType() =
    let myEv = new Event<int>()

    [<CLIEvent>]
    member this.MyEvent = myEv.Publish

type MyEventArgs(x: int) =
    inherit System.EventArgs()
    member this.X = x

    /// A type in a component designed for use from other .NET languages
type MyGoodType() =
    let myEv = new DelegateEvent<EventHandler<MyEventArgs>>()

    [<CLIEvent>]
    member this.MyEvent = myEv.Publish
```

#### Expose asynchronous operations as methods that return .NET tasks

Tasks are used in .NET to represent active asynchronous computations. Tasks are in general less compositional than F# `Async<T>` objects, since they represent "already executing" tasks and can't be composed together in ways that perform parallel composition, or which hide the propagation of cancellation signals and other contextual parameters.

However, despite this, methods that return Tasks are the standard representation of asynchronous programming on .NET.

```fsharp
/// A type in a component designed for use from other .NET languages
type MyType() =

    let compute (x: int): Async<int> = async { ... }

    member this.ComputeAsync(x) = compute x |> Async.StartAsTask
```

You will frequently also want to accept an explicit cancellation token:

```fsharp
/// A type in a component designed for use from other .NET languages
type MyType() =
    let compute(x: int): Async<int> = async { ... }
    member this.ComputeAsTask(x, cancellationToken) = Async.StartAsTask(compute x, cancellationToken)
```

#### Use .NET delegate types instead of F# function types

Here "F# function types" mean "arrow" types like `int -> int`.

Instead of this:

```fsharp
member this.Transform(f: int->int) =
    ...
```

Do this:

```fsharp
member this.Transform(f: Func<int,int>) =
    ...
```

The F# function type appears as `class FSharpFunc<T,U>` to other .NET languages, and is less suitable for language features and tooling that understands delegate types. When authoring a higher-order method targeting .NET Framework 3.5 or higher, the `System.Func` and `System.Action` delegates are the right APIs to publish to enable .NET developers to consume these APIs in a low-friction manner. (When targeting .NET Framework 2.0, the system-defined delegate types are more limited; consider using predefined delegate types such as `System.Converter<T,U>` or defining a specific delegate type.)

On the flip side, .NET delegates are not natural for F#-facing libraries (see the next Section on F#-facing libraries). As a result, a common implementation strategy when developing higher-order methods for vanilla .NET libraries is to author all the implementation using F# function types, and then create the public API using delegates as a thin façade atop the actual F# implementation.

#### Use the TryGetValue pattern instead of returning F# option values, and prefer method overloading to taking F# option values as arguments

Common patterns of use for the F# option type in APIs are better implemented in vanilla .NET APIs using standard .NET design techniques. Instead of returning an F# option value, consider using the bool return type plus an out parameter as in the "TryGetValue" pattern. And instead of taking F# option values as parameters, consider using method overloading or optional arguments.

```fsharp
member this.ReturnOption() = Some 3

member this.ReturnBoolAndOut(outVal: byref<int>) =
    outVal <- 3
    true

member this.ParamOption(x: int, y: int option) =
    match y with
    | Some y2 -> x + y2
    | None -> x

member this.ParamOverload(x: int) = x

member this.ParamOverload(x: int, y: int) = x + y
```

#### Use the .NET collection interface types IEnumerable\<T\> and IDictionary\<Key,Value\> for parameters and return values

Avoid the use of concrete collection types such as .NET arrays `T[]`, F# types `list<T>`, `Map<Key,Value>` and `Set<T>`, and .NET concrete collection types such as `Dictionary<Key,Value>`. The .NET Library Design Guidelines have good advice regarding when to use various collection types like `IEnumerable<T>`. Some use of arrays (`T[]`) is acceptable in some circumstances, on performance grounds. Note especially that `seq<T>` is just the F# alias for `IEnumerable<T>`, and thus seq is often an appropriate type for a vanilla .NET API.

Instead of F# lists:

```fsharp
member this.PrintNames(names: string list) =
    ...
```

Use F# sequences:

```fsharp
member this.PrintNames(names: seq<string>) =
    ...
```

#### Use the unit type as the only input type of a method to define a zero-argument method, or as the only return type to define a void-returning method

Avoid other uses of the unit type. These are good:

```fsharp
✔ member this.NoArguments() = 3

✔ member this.ReturnVoid(x: int) = ()
```

This is bad:

```fsharp
member this.WrongUnit( x: unit, z: int) = ((), ())
```

#### Check for null values on vanilla .NET API boundaries

F# implementation code tends to have fewer null values, due to immutable design patterns and restrictions on use of null literals for F# types. Other .NET languages often use null as a value much more frequently. Because of this, F# code that is exposing a vanilla .NET API should check parameters for null at the API boundary, and prevent these values from flowing deeper into the F# implementation code. The `isNull` function or pattern matching on the `null` pattern can be used.

```fsharp
let checkNonNull argName (arg: obj) =
    match arg with
    | null -> nullArg argName
    | _ -> ()

let checkNonNull' argName (arg: obj) =
    if isNull arg then nullArg argName
    else ()
```

Starting with F# 9, you can leverage the new `| null` syntax to make the compiler indicate possible null values and where they need handling:

```fsharp
let checkNonNull argName (arg: obj | null) =
    match arg with
    | null -> nullArg argName
    | _ -> ()

let checkNonNull' argName (arg: obj | null) =
    if isNull arg then nullArg argName
    else ()
```

In F# 9, the compiler emits a warning when it detects that a possible null value is not handled:

```fsharp
let printLineLength (s: string) =
    printfn "%i" s.Length

let readLineFromStream (sr: System.IO.StreamReader) =
    // `ReadLine` may return null here - when the stream is finished
    let line = sr.ReadLine()
    // nullness warning: The types 'string' and 'string | null'
    // do not have equivalent nullability
    printLineLength line
```

These warnings should be addressed using F# null pattern in matching:

```fsharp
let printLineLength (s: string) =
    printfn "%i" s.Length

let readLineFromStream (sr: System.IO.StreamReader) =
    let line = sr.ReadLine()
    match line with
    | null -> ()
    | s -> printLineLength s
```

#### Avoid using tuples as return values

Instead, prefer returning a named type holding the aggregate data, or using out parameters to return multiple values. Although tuples and struct tuples exist in .NET (including C# language support for struct tuples), they will most often not provide the ideal and expected API for .NET developers.

#### Avoid the use of currying of parameters

Instead, use .NET calling conventions `Method(arg1,arg2,…,argN)`.

```fsharp
member this.TupledArguments(str, num) = String.replicate num str
```

Tip: If you're designing libraries for use from any .NET language, then there's no substitute for actually doing some experimental C# and Visual Basic programming to ensure that your libraries "feel right" from these languages. You can also use tools such as .NET Reflector and the Visual Studio Object Browser to ensure that libraries and their documentation appear as expected to developers.

## Appendix

### End-to-end example of designing F# code for use by other .NET languages

Consider the following class:

```fsharp
open System

type Point1(angle,radius) =
    new() = Point1(angle=0.0, radius=0.0)
    member x.Angle = angle
    member x.Radius = radius
    member x.Stretch(l) = Point1(angle=x.Angle, radius=x.Radius * l)
    member x.Warp(f) = Point1(angle=f(x.Angle), radius=x.Radius)
    static member Circle(n) =
        [ for i in 1..n -> Point1(angle=2.0*Math.PI/float(n), radius=1.0) ]
```

The inferred F# type of this class is as follows:

```fsharp
type Point1 =
    new : unit -> Point1
    new : angle:double * radius:double -> Point1
    static member Circle : n:int -> Point1 list
    member Stretch : l:double -> Point1
    member Warp : f:(double -> double) -> Point1
    member Angle : double
    member Radius : double
```

Let's take a look at how this F# type appears to a programmer using another .NET language. For example, the approximate C# "signature" is as follows:

```csharp
// C# signature for the unadjusted Point1 class
public class Point1
{
    public Point1();

    public Point1(double angle, double radius);

    public static Microsoft.FSharp.Collections.List<Point1> Circle(int count);

    public Point1 Stretch(double factor);

    public Point1 Warp(Microsoft.FSharp.Core.FastFunc<double,double> transform);

    public double Angle { get; }

    public double Radius { get; }
}
```

There are some important points to notice about how F# represents constructs here. For example:

* Metadata such as argument names has been preserved.

* F# methods that take two arguments become C# methods that take two arguments.

* Functions and lists become references to corresponding types in the F# library.

The following code shows how to adjust this code to take these things into account.

```fsharp
namespace SuperDuperFSharpLibrary.Types

type RadialPoint(angle:double, radius:double) =

    /// Return a point at the origin
    new() = RadialPoint(angle=0.0, radius=0.0)

    /// The angle to the point, from the x-axis
    member x.Angle = angle

    /// The distance to the point, from the origin
    member x.Radius = radius

    /// Return a new point, with radius multiplied by the given factor
    member x.Stretch(factor) =
        RadialPoint(angle=angle, radius=radius * factor)

    /// Return a new point, with angle transformed by the function
    member x.Warp(transform:Func<_,_>) =
        RadialPoint(angle=transform.Invoke angle, radius=radius)

    /// Return a sequence of points describing an approximate circle using
    /// the given count of points
    static member Circle(count) =
        seq { for i in 1..count ->
                RadialPoint(angle=2.0*Math.PI/float(count), radius=1.0) }
```

The inferred F# type of the code is as follows:

```fsharp
type RadialPoint =
    new : unit -> RadialPoint
    new : angle:double * radius:double -> RadialPoint
    static member Circle : count:int -> seq<RadialPoint>
    member Stretch : factor:double -> RadialPoint
    member Warp : transform:System.Func<double,double> -> RadialPoint
    member Angle : double
    member Radius : double
```

The C# signature is now as follows:

```csharp
public class RadialPoint
{
    public RadialPoint();

    public RadialPoint(double angle, double radius);

    public static System.Collections.Generic.IEnumerable<RadialPoint> Circle(int count);

    public RadialPoint Stretch(double factor);

    public RadialPoint Warp(System.Func<double,double> transform);

    public double Angle { get; }

    public double Radius { get; }
}
```

The fixes made to prepare this type for use as part of a vanilla .NET library are as follows:

* Adjusted several names: `Point1`, `n`, `l`, and `f` became `RadialPoint`, `count`, `factor`, and `transform`, respectively.

* Used a return type of `seq<RadialPoint>` instead of `RadialPoint list` by changing a list construction using `[ ... ]` to a sequence construction using `IEnumerable<RadialPoint>`.

* Used the .NET delegate type `System.Func` instead of an F# function type.

This makes it far nicer to consume in C# code.

# Discriminated Unions

Discriminated unions provide support for values that can be one of a number of named cases, possibly each with different values and types. Discriminated unions are useful for heterogeneous data; data that can have special cases, including valid and error cases; data that varies in type from one instance to another; and as an alternative for small object hierarchies. In addition, recursive discriminated unions are used to represent tree data structures.

## Syntax

```fsharp
[ attributes ]
type [accessibility-modifier] type-name =
    | case-identifier1 [of [ fieldname1 : ] type1 [ * [ fieldname2 : ] type2 ...]
    | case-identifier2 [of [fieldname3 : ]type3 [ * [ fieldname4 : ]type4 ...]

    [ member-list ]
```

The first pipe character (`|`) is optional. For single-case discriminated unions, you can omit it:

```fsharp
type SingleCase = Case of string
```

## Remarks

Discriminated unions are similar to union types in other languages, but there are differences. As with a union type in C++ or a variant type in Visual Basic, the data stored in the value is not fixed; it can be one of several distinct options. Unlike unions in these other languages, however, each of the possible options is given a *case identifier*. The case identifiers are names for the various possible types of values that objects of this type could be; the values are optional. If values are not present, the case is equivalent to an enumeration case. If values are present, each value can either be a single value of a specified type, or a tuple that aggregates multiple fields of the same or different types. You can give an individual field a name, but the name is optional, even if other fields in the same case are named.

Accessibility for discriminated unions defaults to `public`.

For example, consider the following declaration of a Shape type.

```fsharp
type Shape =
    | Rectangle of width : float * length : float
    | Circle of radius : float
    | Prism of width : float * float * height : float
```

The preceding code declares a discriminated union Shape, which can have values of any of three cases: Rectangle, Circle, and Prism. Each case has a different set of fields. The Rectangle case has two named fields, both of type `float`, that have the names width and length. The Circle case has just one named field, radius. The Prism case has three fields, two of which (width and height) are named fields. Unnamed fields are referred to as anonymous fields.

You construct objects by providing values for the named and anonymous fields according to the following examples.

```fsharp
let rect = Rectangle(length = 1.3, width = 10.0)
let circ = Circle (1.0)
let prism = Prism(5., 2.0, height = 3.0)
```

This code shows that you can either use the named fields in the initialization, or you can rely on the ordering of the fields in the declaration and just provide the values for each field in turn. The constructor call for `rect` in the previous code uses the named fields, but the constructor call for `circ` uses the ordering. You can mix the ordered fields and named fields, as in the construction of `prism`.

The `option` type is a simple discriminated union in the F# core library. The `option` type is declared as follows.

```fsharp
// The option type is a discriminated union.
type Option<'a> =
    | Some of 'a
    | None
```

The previous code specifies that the type `Option` is a discriminated union that has two cases, `Some` and `None`. The `Some` case has an associated value that consists of one anonymous field whose type is represented by the type parameter `'a`. The `None` case has no associated value. Thus the `option` type specifies a generic type that either has a value of some type or no value. The type `Option` also has a lowercase type alias, `option`, that is more commonly used.

The case identifiers can be used as constructors for the discriminated union type. For example, the following code is used to create values of the `option` type.

```fsharp
let myOption1 = Some(10.0)
let myOption2 = Some("string")
let myOption3 = None
```

The case identifiers are also used in pattern matching expressions. In a pattern matching expression, identifiers are provided for the values associated with the individual cases. For example, in the following code, `x` is the identifier given the value that is associated with the `Some` case of the `option` type.

```fsharp
let printValue opt =
    match opt with
    | Some x -> printfn "%A" x
    | None -> printfn "No value."
```

In pattern matching expressions, you can use named fields to specify discriminated union matches. For the Shape type that was declared previously, you can use the named fields as the following code shows to extract the values of the fields.

```fsharp
let getShapeWidth shape =
    match shape with
    | Rectangle(width = w) -> w
    | Circle(radius = r) -> 2. * r
    | Prism(width = w) -> w
```

Normally, the case identifiers can be used without qualifying them with the name of the union. If you want the name to always be qualified with the name of the union, you can apply the [RequireQualifiedAccess](https://fsharp.github.io/fsharp-core-docs/reference/fsharp-core-requirequalifiedaccessattribute.html) attribute to the union type definition.

### Unwrapping Discriminated Unions

In F# Discriminated Unions are often used in domain-modeling for wrapping a single type. It's easy to extract the underlying value via pattern matching as well. You don't need to use a match expression for a single case:

```fsharp
let ([UnionCaseIdentifier] [values]) = [UnionValue]
```

The following example demonstrates this:

```fsharp
type ShaderProgram = | ShaderProgram of id:int

let someFunctionUsingShaderProgram shaderProgram =
    let (ShaderProgram id) = shaderProgram
    // Use the unwrapped value
    ...
```

Pattern matching is also allowed directly in function parameters, so you can unwrap a single case there:

```fsharp
let someFunctionUsingShaderProgram (ShaderProgram id) =
    // Use the unwrapped value
    ...
```

## Struct Discriminated Unions

You can also represent Discriminated Unions as structs.  This is done with the `[<Struct>]` attribute.

```fsharp
[<Struct>]
type SingleCase = Case of string

[<Struct>]
type Multicase =
    | Case1 of string
    | Case2 of int
    | Case3 of double
```

Because these are value types and not reference types, there are extra considerations compared with reference discriminated unions:

1. They are copied as value types and have value type semantics.
2. You cannot use a recursive type definition with a multicase struct discriminated union.

Before F# 9, there was a requirement for each case to specify a unique case name (within the union). Starting with F# 9, the limitation is lifted.

## Using Discriminated Unions Instead of Object Hierarchies

You can often use a discriminated union as a simpler alternative to a small object hierarchy. For example, the following discriminated union could be used instead of a `Shape` base class that has derived types for circle, square, and so on.

```fsharp
type Shape =
    // The value here is the radius.
    | Circle of float
    // The value here is the side length.
    | EquilateralTriangle of double
    // The value here is the side length.
    | Square of double
    // The values here are the height and width.
    | Rectangle of double * double
```

Instead of a virtual method to compute an area or perimeter, as you would use in an object-oriented implementation, you can use pattern matching to branch to appropriate formulas to compute these quantities. In the following example, different formulas are used to compute the area, depending on the shape.

```fsharp
let pi = 3.141592654

let area myShape =
    match myShape with
    | Circle radius -> pi * radius * radius
    | EquilateralTriangle s -> (sqrt 3.0) / 4.0 * s * s
    | Square s -> s * s
    | Rectangle(h, w) -> h * w

let radius = 15.0
let myCircle = Circle(radius)
printfn "Area of circle that has radius %f: %f" radius (area myCircle)

let squareSide = 10.0
let mySquare = Square(squareSide)
printfn "Area of square that has side %f: %f" squareSide (area mySquare)

let height, width = 5.0, 10.0
let myRectangle = Rectangle(height, width)
printfn "Area of rectangle that has height %f and width %f is %f" height width (area myRectangle)
```

The output is as follows:

```console
Area of circle that has radius 15.000000: 706.858347
Area of square that has side 10.000000: 100.000000
Area of rectangle that has height 5.000000 and width 10.000000 is 50.000000
```

## Using Discriminated Unions for Tree Data Structures

Discriminated unions can be recursive, meaning that the union itself can be included in the type of one or more cases. Recursive discriminated unions can be used to create tree structures, which are used to model expressions in programming languages. In the following code, a recursive discriminated union is used to create a binary tree data structure. The union consists of two cases, `Node`, which is a node with an integer value and left and right subtrees, and `Tip`, which terminates the tree.

```fsharp
type Tree =
    | Tip
    | Node of int * Tree * Tree

let rec sumTree tree =
    match tree with
    | Tip -> 0
    | Node(value, left, right) -> value + sumTree (left) + sumTree (right)

let myTree =
    Node(0, Node(1, Node(2, Tip, Tip), Node(3, Tip, Tip)), Node(4, Tip, Tip))

let resultSumTree = sumTree myTree
```

In the previous code, `resultSumTree` has the value 10. The following illustration shows the tree structure for `myTree`.

!Diagram that shows the tree structure for myTree.

Discriminated unions work well if the nodes in the tree are heterogeneous. In the following code, the type `Expression` represents the abstract syntax tree of an expression in a simple programming language that supports addition and multiplication of numbers and variables. Some of the union cases are not recursive and represent either numbers (`Number`) or variables (`Variable`). Other cases are recursive, and represent operations (`Add` and `Multiply`), where the operands are also expressions. The `Evaluate` function uses a match expression to recursively process the syntax tree.

```fsharp
type Expression =
    | Number of int
    | Add of Expression * Expression
    | Multiply of Expression * Expression
    | Variable of string

let rec Evaluate (env: Map<string, int>) exp =
    match exp with
    | Number n -> n
    | Add(x, y) -> Evaluate env x + Evaluate env y
    | Multiply(x, y) -> Evaluate env x * Evaluate env y
    | Variable id -> env[id]

let environment = Map [ "a", 1; "b", 2; "c", 3 ]

// Create an expression tree that represents
// the expression: a + 2 * b.
let expressionTree1 = Add(Variable "a", Multiply(Number 2, Variable "b"))

// Evaluate the expression a + 2 * b, given the
// table of values for the variables.
let result = Evaluate environment expressionTree1
```

When this code is executed, the value of `result` is 5.

## Mutually Recursive Discriminated Unions

Discriminated unions in F# can be mutually recursive, meaning that multiple union types can reference each other in a recursive manner. This is useful when modeling hierarchical or interconnected structures. To define mutually recursive discriminated unions, use the `and` keyword.

For example, consider an abstract syntax tree (AST) representation where expressions can include statements, and statements can contain expressions:

```fsharp
type Expression =
    | Literal of int
    | Variable of string
    | Operation of string * Expression * Expression
and Statement =
    | Assign of string * Expression
    | Sequence of Statement list
    | IfElse of Expression * Statement * Statement
```

## Members

It is possible to define members on discriminated unions. The following example shows how to define a property and implement an interface:

```fsharp
open System

type IPrintable =
    abstract Print: unit -> unit

type Shape =
    | Circle of float
    | EquilateralTriangle of float
    | Square of float
    | Rectangle of float * float

    member this.Area =
        match this with
        | Circle r -> Math.PI * (r ** 2.0)
        | EquilateralTriangle s -> s * s * sqrt 3.0 / 4.0
        | Square s -> s * s
        | Rectangle(l, w) -> l * w

    interface IPrintable with
        member this.Print () =
            match this with
            | Circle r -> printfn $"Circle with radius %f{r}"
            | EquilateralTriangle s -> printfn $"Equilateral Triangle of side %f{s}"
            | Square s -> printfn $"Square with side %f{s}"
            | Rectangle(l, w) -> printfn $"Rectangle with length %f{l} and width %f{w}"
```

## `.Is*` properties on cases

Since F# 9, discriminated unions expose auto-generated `.Is*` properties for each case, allowing you to check if a value is of a particular case.

This is how it can be used:

```fsharp
type Contact =
    | Email of address: string
    | Phone of countryCode: int * number: string

type Person = { name: string; contact: Contact }

let canSendEmailTo person =
    person.contact.IsEmail      // .IsEmail is auto-generated
```

## Common attributes

The following attributes are commonly seen in discriminated unions:

- `[<RequireQualifiedAccess>]`
- `[<NoEquality>]`
- `[<NoComparison>]`
- `[<Struct>]`

## See also

- F# Language Reference

# Records (F#)

Records represent simple aggregates of named values, optionally with members. They can either be structs or reference types. They are reference types by default.

## Syntax

```fsharp
[ attributes ]
type [accessibility-modifier] typename =
    [accessibility-modifier] {
        [ mutable ] label1 : type1;
        [ mutable ] label2 : type2;
        ...
    }
    [ member-list ]
```

The `accessibility modifier` before the `typename` affects the visibility of the entire type, and is `public` by default. The second `accessibility modifier` only affects the constructor and fields.

## Remarks

In the previous syntax, *typename* is the name of the record type, *label1* and *label2* are names of values, referred to as *labels*, and *type1* and *type2* are the types of these values. *member-list* is the optional list of members for the type.  You can use the `[<Struct>]` attribute to create a struct record rather than a record which is a reference type.

Following are some examples.

```fsharp
// Labels are separated by semicolons when defined on the same line.
type Point = { X: float; Y: float; Z: float }

// You can define labels on their own line with or without a semicolon.
type Customer =
    { First: string
      Last: string
      SSN: uint32
      AccountNumber: uint32 }

// A struct record.
[<Struct>]
type StructPoint = { X: float; Y: float; Z: float }
```

When each label is on a separate line, the semicolon is optional.

You can set values in expressions known as *record expressions*. The compiler infers the type from the labels used (if the labels are sufficiently distinct from those of other record types). Braces ({ }) enclose the record expression. The following code shows a record expression that initializes a record with three float elements with labels `x`, `y` and `z`.

```fsharp
let mypoint = { X = 1.0; Y = 1.0; Z = -1.0 }
```

Do not use the shortened form if there could be another type that also has the same labels.

```fsharp
type Point = { X: float; Y: float; Z: float }
type Point3D = { X: float; Y: float; Z: float }
// Ambiguity: Point or Point3D?
let mypoint3D = { X = 1.0; Y = 1.0; Z = 0.0 }
```

The labels of the most recently declared type take precedence over those of the previously declared type, so in the preceding example, `mypoint3D` is inferred to be `Point3D`. You can explicitly specify the record type, as in the following code.

```fsharp
let myPoint1 = { Point.X = 1.0; Y = 1.0; Z = 0.0 }
```

Methods can be defined for record types just as for class types.

## Creating Records by Using Record Expressions

You can initialize records by using the labels that are defined in the record. An expression that does this is referred to as a *record expression*. Use braces to enclose the record expression and use the semicolon as a delimiter.

The following example shows how to create a record.

```fsharp
type MyRecord = { X: int; Y: int; Z: int }

let myRecord1 = { X = 1; Y = 2; Z = 3 }
```

The semicolons after the last field in the record expression and in the type definition are optional, regardless of whether the fields are all in one line.

When you create a record, you must supply values for each field. You cannot refer to the values of other fields in the initialization expression for any field.

In the following code, the type of `myRecord2` is inferred from the names of the fields. Optionally, you can specify the type name explicitly.

```fsharp
let myRecord2 =
    { MyRecord.X = 1
      MyRecord.Y = 2
      MyRecord.Z = 3 }
```

Another form of record construction can be useful when you have to copy an existing record, and possibly change some of the field values. The following line of code illustrates this.

```fsharp
let myRecord3 = { myRecord2 with Y = 100; Z = 2 }
```

This form of the record expression is called the *copy and update record expression*.

Records are immutable by default; however, you can easily create modified records by using a copy and update expression. You can also explicitly specify a mutable field.

```fsharp
type Car =
    { Make: string
      Model: string
      mutable Odometer: int }

let myCar =
    { Make = "Fabrikam"
      Model = "Coupe"
      Odometer = 108112 }

myCar.Odometer <- myCar.Odometer + 21
```

Don't use the DefaultValue attribute with record fields. A better approach is to define default instances of records with fields that are initialized to default values and then use a copy and update record expression to set any fields that differ from the default values.

```fsharp
// Rather than use [<DefaultValue>], define a default record.
type MyRecord =
    { Field1 : int
      Field2 : int }

let defaultRecord1 = { Field1 = 0; Field2 = 0 }
let defaultRecord2 = { Field1 = 1; Field2 = 25 }

// Use the with keyword to populate only a few chosen fields
// and leave the rest with default values.
let rr3 = { defaultRecord1 with Field2 = 42 }
```

## Compose records with spreads

To reuse fields across different models, F# 11 provides **type spreads** (`...SourceType`) and **expression spreads** (`...sourceValue`). They copy declarations or values without inheritance. See Record spread operators for examples; for a same-type update, use copy-and-update.

## Record constructors

To identify a record type directly at its construction site, use its all-fields constructor:

> Note:
> Record constructors are an F# 11.2 feature. In the .NET 11.0.100 SDK, enable `<LangVersion>preview</LangVersion>`. Record spreads don't require this setting.

```fsharp
type Person = { Name: string; Age: int }
let person = Person(Name = "Ada", Age = 36)
```

Positional arguments follow field order; named arguments avoid that dependency. Representation accessibility still applies, and a same-named value takes precedence. Constructor patterns aren't supported.

## Creating Mutually Recursive Records

Sometime when creating a record, you may want to have it depend on another type that you would like to define afterwards. This is a compile error unless you define the record types to be mutually recursive.

Defining mutually recursive records is done with the `and` keyword. This lets you link 2 or more record types together.

For example, the following code defines a `Person` and `Address` type as mutually recursive:

```fsharp
// Create a Person type and use the Address type that is not defined
type Person =
    { Name: string
      Age: int
      Address: Address }
// Define the Address type which is used in the Person record
and Address =
    { Line1: string
      Line2: string
      PostCode: string
      Occupant: Person }
```

To create instances of both, you do the following:

```fsharp
// Create a Person type and use the Address type that is not defined
let rec person =
    {
        Name = "Person name"
        Age = 12
        Address =
            {
                Line1 = "line 1"
                Line2 = "line 2"
                PostCode = "abc123"
                Occupant = person
            }
    }
```

If you were to define the previous example without the `and` keyword, then it would not compile. The `and` keyword is required for mutually recursive definitions.

## Pattern Matching with Records

Records can be used with pattern matching. You can specify some fields explicitly and provide variables for other fields that will be assigned when a match occurs. The following code example illustrates this.

```fsharp
type Point3D = { X: float; Y: float; Z: float }
let evaluatePoint (point: Point3D) =
    match point with
    | { X = 0.0; Y = 0.0; Z = 0.0 } -> printfn "Point is at the origin."
    | { X = xVal; Y = 0.0; Z = 0.0 } -> printfn "Point is on the x-axis. Value is %f." xVal
    | { X = 0.0; Y = yVal; Z = 0.0 } -> printfn "Point is on the y-axis. Value is %f." yVal
    | { X = 0.0; Y = 0.0; Z = zVal } -> printfn "Point is on the z-axis. Value is %f." zVal
    | { X = xVal; Y = yVal; Z = zVal } -> printfn "Point is at (%f, %f, %f)." xVal yVal zVal

evaluatePoint { X = 0.0; Y = 0.0; Z = 0.0 }
evaluatePoint { X = 100.0; Y = 0.0; Z = 0.0 }
evaluatePoint { X = 10.0; Y = 0.0; Z = -1.0 }
```

The output of this code is as follows.

```console
Point is at the origin.
Point is on the x-axis. Value is 100.000000.
Point is at (10.000000, 0.000000, -1.000000).
```

## Records and members

You can specify members on records much like you can with classes. There is no support for fields. A common approach is to define a `Default` static member for easy record construction:

```fsharp
type Person =
    { Name: string
      Age: int
      Address: string }

    static member Default =
        { Name = "Phillip"
          Age = 12
          Address = "123 happy fun street" }

let defaultPerson = Person.Default
```

If you use a self identifier, that identifier refers to the instance of the record whose member is called:

```fsharp
type Person =
    { Name: string
      Age: int
      Address: string }

    member this.WeirdToString() =
        this.Name + this.Address + string this.Age

let p = { Name = "a"; Age = 12; Address = "abc123" }
let weirdString = p.WeirdToString()
```

## Accessibility Modifiers on Records

The following code illustrates the use of accessibility modifiers. There are three files in the project: `Module1.fs`, `Test1.fs`, and `Test2.fs`. An internal record type and a record type with a private constructor are defined in Module1.

```fsharp
// Module1.fs

module Module1

type internal internalRecd = { X: int }

type recdWithInternalCtor = private { Y: int }
```

In the `Test1.fs` file, the internal record must be initialized with the `internal` access modifier, that's because the protection level of the value and the record must match, and both must belong to the same assembly.

```fsharp
// Test1.fs

module Test1

open Module1

let myInternalRecd1 = { X = 2 } // This line will cause a compiler error.

let internal myInternalRecd2 = { X = 4 } // This is OK
```

In the `Test2.fs` file, the record with the private constructor cannot be initialized directly due the protection level of the constructor.

```fsharp
// Test2.fs

module Test2

open Module1

let myRecdWithInternalCtor = { Y = 6 } // This line will cause a compiler error.
```

For more information about accessibility modifiers, see the Access Control article.

## Differences Between Records and Classes

Record fields differ from class fields in that they are automatically exposed as properties, and they are used in the creation and copying of records. Record construction also differs from class construction. In a record type, you cannot define a constructor. Instead, the construction syntax described in this topic applies. Classes have no direct relationship between constructor parameters, fields, and properties.

Like union and structure types, records have structural equality semantics. Classes have reference equality semantics. The following code example demonstrates this.

```fsharp
type RecordTest = { X: int; Y: int }

let record1 = { X = 1; Y = 2 }
let record2 = { X = 1; Y = 2 }

if (record1 = record2) then
    printfn "The records are equal."
else
    printfn "The records are unequal."
```

The output of this code is as follows:

```console
The records are equal.
```

If you write the same code with classes, the two class objects would be unequal because the two values would represent two objects on the heap and only the addresses would be compared (unless the class type overrides the `System.Object.Equals` method).

If you need reference equality for records, add the attribute `[<ReferenceEquality>]` above the record.

## See also

- F# Types
- Classes
- F# Language Reference
- [Reference-Equality](https://fsharp.github.io/fsharp-core-docs/reference/fsharp-core-referenceequalityattribute.html)
- Pattern Matching

# Access Control

*Access control* refers to declaring which clients can use certain program elements, such as types, methods, and functions.

## Basics of Access Control

In F#, the access control specifiers `public`, `internal`, and `private` can be applied to modules, types, methods, value definitions, functions, properties, and explicit fields.

- `public` indicates that the entity can be accessed by all callers.

- `internal` indicates that the entity can be accessed only from the same assembly.

- `private` indicates that the entity can be accessed only from the enclosing type or module.

> Note:
> The access specifier `protected` is not used in F#, although it is acceptable if you are using types authored in languages that do support `protected` access. Therefore, if you override a protected method, your method remains accessible only within the class and its descendents.

The access specifier is put in front of the name of the entity.

If no access specifier is used, the default is `public`, except for `let` bindings in a type, which are always `private` to the type.

Signatures in F# provide another mechanism for controlling access to F# program elements. Signatures are not required for access control. For more information, see Signatures.

## Rules for Access Control

Access control is subject to the following rules:

- Inheritance declarations (that is, the use of `inherit` to specify a base class for a class), interface declarations (that is, specifying that a class implements an interface), and abstract members always have the same accessibility as the enclosing type. Therefore, an access control specifier cannot be used on these constructs.

- Accessibility for individual cases in a discriminated union is determined by the accessibility of the discriminated union itself. That is, a particular union case is no less accessible than the union itself.

- Accessibility for individual fields of a record type is determined by the accessibility of the record itself. That is, a particular record label is no less accessible than the record itself.

## Example

The following code illustrates the use of access control specifiers. There are two files in the project, `Module1.fs` and `Module2.fs`. Each file is implicitly a module. Therefore, there are two modules, `Module1` and `Module2`. A private type and an internal type are defined in `Module1`. The private type cannot be accessed from `Module2`, but the internal type can.

```fsharp
// Module1.fs

module Module1

// This type is not usable outside of this file
type private MyPrivateType() =
   // x is private since this is an internal let binding
   let x = 5
   // X is private and does not appear in the QuickInfo window
   // when viewing this type in the Visual Studio editor
   member private this.X() = 10
   member this.Z() = x * 100

type internal MyInternalType() =
   let x = 5
   member private this.X() = 10
   member this.Z() = x * 100

// Top-level let bindings are public by default,
// so "private" and "internal" are needed here since a
// value cannot be more accessible than its type.
let private myPrivateObj = new MyPrivateType()
let internal myInternalObj = new MyInternalType()

// let bindings at the top level are public by default,
// so result1 and result2 are public.
let result1 = myPrivateObj.Z
let result2 = myInternalObj.Z
```

The following code tests the accessibility of the types created in `Module1.fs`.

```fsharp
// Module2.fs
module Module2

open Module1

// The following line is an error because private means
// that it cannot be accessed from another file or module
// let private myPrivateObj = new MyPrivateType()
let internal myInternalObj = new MyInternalType()

let result = myInternalObj.Z
```

## Protected base fields in closures

To use a base class's state in a callback, F# 11 permits protected base-field access from ordinary closures in a derived member. For example, a C# library defines:

```csharp
public class CounterBase
{
    protected int count = 7;
}
```

The derived F# class can use the field inside a lambda:

```fsharp
type Counter() =
    inherit CounterBase()
    member this.Project(offsets: int list) =
        offsets |> List.map (fun offset -> this.count + offset)

let counts = Counter().Project [ 1; 2; 3 ]
```

The same capability covers ordinary `async`, `seq`, and `lazy` closures. It doesn't permit direct protected-field access from an object expression. For an object expression, access the field through an allowed derived-class member or a local helper defined outside the object expression.

## See also

- F# Language Reference
- Signatures

# Modules

In the context of F#, a *module* is a grouping of F# code, such as values, types, and function values, in an F# program. Grouping code in modules helps keep related code together and helps avoid name conflicts in your program.

## Syntax

```fsharp
// Top-level module declaration.
module [accessibility-modifier] [qualified-namespace.]module-name
declarations
// Local module declaration.
module [accessibility-modifier] module-name =
    declarations
```

## Remarks

An F# module is a grouping of F# code constructs such as types, values, function values, and code in `do` bindings. It is implemented as a common language runtime (CLR) class that has only static members. There are two types of module declarations, depending on whether the whole file is included in the module: a top-level module declaration and a local module declaration. A top-level module declaration includes the whole file in the module. A top-level module declaration can appear only as the first declaration in a file.

In the syntax for the top-level module declaration, the optional *qualified-namespace* is the sequence of nested namespace names that contains the module. The qualified namespace does not have to be previously declared.

You do not have to indent declarations in a top-level module. You do have to indent all declarations in local modules. In a local module declaration, only the declarations that are indented under that module declaration are part of the module.

If a code file does not begin with a top-level module declaration or a namespace declaration, the whole contents of the file, including any local modules, becomes part of an implicitly created top-level module that has the same name as the file, without the extension, with the first letter converted to uppercase. For example, consider the following file.

```fsharp
// In the file program.fs.
let x = 40
```

This file would be compiled as if it were written in this manner:

```fsharp
module Program
let x = 40
```

If you have multiple modules in a file, you must use a local module declaration for each module. If an enclosing namespace is declared, these modules are part of the enclosing namespace. If an enclosing namespace is not declared, the modules become part of the implicitly created top-level module. The following code example shows a code file that contains multiple modules. The compiler implicitly creates a top-level module named `Multiplemodules`, and `MyModule1` and `MyModule2` are nested in that top-level module.

```fsharp
// In the file multiplemodules.fs.
// MyModule1
module MyModule1 =
    // Indent all program elements within modules that are declared with an equal sign.
    let module1Value = 100

    let module1Function x =
        x + 10

// MyModule2
module MyModule2 =

    let module2Value = 121

    // Use a qualified name to access the function.
    // from MyModule1.
    let module2Function x =
        x * (MyModule1.module1Function module2Value)
```

If you have multiple files in a project or in a single compilation, or if you are building a library, you must include a namespace declaration or module declaration at the top of the file. The F# compiler only determines a module name implicitly when there is only one file in a project or compilation command line, and you are creating an application.

The *accessibility-modifier* can be one of the following: `public`, `private`, `internal`. For more information, see Access Control. The default is public.

## Referencing Code in Modules

When you reference functions, types, and values from another module, you must either use a qualified name or open the module. If you use a qualified name, you must specify the namespaces, the module, and the identifier for the program element you want. You separate each part of the qualified path with a dot (.), as follows.

`Namespace1.Namespace2.ModuleName.Identifier`

You can open the module or one or more of the namespaces to simplify the code. For more information about opening namespaces and modules, see Import Declarations: The `open` Keyword.

The following code example shows a top-level module that contains all the code up to the end of the file.

```fsharp
module Arithmetic

let add x y =
    x + y

let sub x y =
    x - y
```

To use this code from another file in the same project, you either use qualified names or you open the module before you use the functions, as shown in the following examples.

```fsharp
// Fully qualify the function name.
let result1 = Arithmetic.add 5 9
// Open the module.
open Arithmetic
let result2 = add 5 9
```

## Nested Modules

Modules can be nested. Inner modules must be indented as far as outer module declarations to indicate that they are inner modules, not new modules. For example, compare the following two examples. Module `Z` is an inner module in the following code.

```fsharp
module Y =
    let x = 1

    module Z =
        let z = 5
```

But module `Z` is a sibling to module `Y` in the following code.

```fsharp
module Y =
    let x = 1

module Z =
    let z = 5
```
Module `Z` is also a sibling module in the following code, because it is not indented as far as other declarations in module `Y`.

```fsharp
module Y =
        let x = 1

    module Z =
        let z = 5
```
Finally, if the outer module has no declarations and is followed immediately by another module declaration, the new module declaration is assumed to be an inner module, but the compiler will warn you if the second module definition is not indented farther than the first.

```fsharp
// This code produces a warning, but treats Z as a inner module.
module Y =
module Z =
    let z = 5
```
To eliminate the warning, indent the inner module.

```fsharp
module Y =
    module Z =
        let z = 5
```
If you want all the code in a file to be in a single outer module and you want inner modules, the outer module does not require the equal sign, and the declarations, including any inner module declarations, that will go in the outer module do not have to be indented. Declarations inside the inner module declarations do have to be indented. The following code shows this case.

```fsharp
// The top-level module declaration can be omitted if the file is named
// TopLevel.fs or topLevel.fs, and the file is the only file in an
// application.
module TopLevel

let topLevelX = 5

module Inner1 =
    let inner1X = 1
module Inner2 =
    let inner2X = 5
```

## Recursive modules

F# 4.1 introduces the notion of modules which allow for all contained code to be mutually recursive.  This is done via `module rec`.  Use of `module rec` can alleviate some pains in not being able to write mutually referential code between types and modules.  The following is an example of this:

```fsharp
module rec RecursiveModule =
    type Orientation = Up | Down
    type PeelState = Peeled | Unpeeled

    // This exception depends on the type below.
    exception DontSqueezeTheBananaException of Banana

    type Banana(orientation : Orientation) =
        member val Orientation = orientation with get, set
        member val Sides: PeelState list = [ Unpeeled; Unpeeled; Unpeeled; Unpeeled ] with get, set

        member self.IsPeeled =
            self.Sides |> List.forall ((=) Peeled)

        member self.Peel() =
            BananaHelpers.peel self
            |> fun peeledSides -> self.Sides <- peeledSides

        member self.SqueezeJuiceOut() =
            raise (DontSqueezeTheBananaException self)

    module BananaHelpers =
        let peel (banana: Banana) =
            let flip (banana: Banana) =
                match banana.Orientation with
                | Up ->
                    banana.Orientation <- Down
                    banana
                | Down -> banana

            let peelSides (banana: Banana) =
                banana.Sides
                |> List.map (function
                             | Unpeeled -> Peeled
                             | Peeled -> Peeled)

            banana |> flip |> peelSides
```

Note that the exception `DontSqueezeTheBananaException` and the class `Banana` both refer to each other.  Additionally, the module `BananaHelpers` and the class `Banana` also refer to each other.  This would not be possible to express in F# if you removed the `rec` keyword from the `RecursiveModule` module.

This capability is also possible in Namespaces with F# 4.1.

## See also

- F# Language Reference
- Namespaces
- [F# RFC FS-1009 - Allow mutually referential types and modules over larger scopes within files](https://github.com/fsharp/fslang-design/blob/main/FSharp-4.1/FS-1009-mutually-referential-types-and-modules-single-scope.md)

# Signatures

A signature file contains information about the public signatures of a set of F# program elements, such as types, namespaces, and modules. It can be used to specify the accessibility of these program elements.

## Remarks

For each F# code file, you can have a *signature file*, which is a file that has the same name as the code file but with the extension .fsi instead of .fs. Signature files can also be added to the compilation command-line if you are using the command line directly. To distinguish between code files and signature files, code files are sometimes referred to as *implementation files*. In a project, the signature file should precede the associated code file.

A signature file describes the namespaces, modules, types, and members in the corresponding implementation file. You use the information in a signature file to specify what parts of the code in the corresponding implementation file can be accessed from code outside the implementation file, and what parts are internal to the implementation file. The namespaces, modules, and types that are included in the signature file must be a subset of the namespaces, modules, and types that are included in the implementation file. With some exceptions noted later in this topic, those language elements that are not listed in the signature file are considered private to the implementation file. If no signature file is found in the project or command line, the default accessibility is used.

For more information about the default accessibility, see Access Control.

In a signature file, you do not repeat the definition of the types and the implementations of each method or function. Instead, you use the signature for each method and function, which acts as a complete specification of the functionality that is implemented by a module or namespace fragment. The syntax for a type signature is the same as that used in abstract method declarations in interfaces and abstract classes, and is also shown by IntelliSense and by the F# interpreter fsi.exe when it displays correctly compiled input.

If there is not enough information in the type signature to indicate whether a type is sealed, or whether it is an interface type, you must add an attribute that indicates the nature of the type to the compiler. Attributes that you use for this purpose are described in the following table.

|Attribute|Description|
|---------|-----------|
|`[<Sealed>]`|For a type that has no abstract members, or that should not be extended.|
|`[<Interface>]`|For a type that is an interface.|

The compiler produces an error if the attributes are not consistent between the signature and the declaration in the implementation file.

Use the keyword `val` to create a signature for a value or function value. The keyword `type` introduces a type signature.

You can generate a signature file by using the `--sig` compiler option. Generally, you do not write .fsi files manually. Instead, you generate .fsi files by using the compiler, add them to your project, if you have one, and edit them by removing methods and functions that you do not want to be accessible.

There are several rules for type signatures:

- Type abbreviations in an implementation file must not match a type without an abbreviation in a signature file.

- Records and discriminated unions must expose either all or none of their fields and constructors, and the order in the signature must match the order in the implementation file. Classes can reveal some, all, or none of their fields and methods in the signature.

- Classes and structures that have constructors must expose the declarations of their base classes (the `inherits` declaration). Also, classes and structures that have constructors must expose all of their abstract methods and interface declarations.

- Interface types must reveal all their methods and interfaces.

The rules for value signatures are as follows:

- Modifiers for accessibility (`public`, `internal`, and so on) and the `inline` and `mutable` modifiers in the signature must match those in the implementation.

- The number of generic type parameters (either implicitly inferred or explicitly declared) must match, and the types and type constraints in generic type parameters must match.

- If the `Literal` attribute is used, it must appear in both the signature and the implementation, and the same literal value must be used for both.

- The pattern of parameters (also known as the *arity*) of signatures and implementations must be consistent.

- If parameter names in a signature file differ from the corresponding implementation file, the name in the signature file will be used instead, which may cause issues when debugging or profiling. If you wish to be notified of such mismatches, enable warning 3218 in your project file or when invoking the compiler (see `--warnon` under Compiler Options).

The following code example shows an example of a signature file that has namespace, module, function value, and type signatures together with the appropriate attributes. It also shows the corresponding implementation file.

```fsharp
// Module1.fsi

namespace Library1
  module Module1 =
    val function1 : int -> int
    type Type1 =
        new : unit -> Type1
        member method1 : unit -> unit
        member method2 : unit -> unit

    [<Sealed>]
    type Type2 =
        new : unit -> Type2
        member method1 : unit -> unit
        member method2 : unit -> unit

    [<Interface>]
    type InterfaceType1 =
        abstract member method1 : int -> int
        abstract member method2 : string -> unit
```

The following code shows the implementation file.

```fsharp
namespace Library1

module Module1 =

    let function1 x = x + 1


    type Type1() =
        member type1.method1() =
            printfn "type1.method1"
        member type1.method2() =
            printfn "type1.method2"


    [<Sealed>]
    type Type2() =
        member type2.method1() =
            printfn "type2.method1"
        member type2.method2() =
            printfn "type2.method2"

    [<Interface>]
    type InterfaceType1 =
        abstract member method1 : int -> int
        abstract member method2 : string -> unit
```

## Compiler-semantic attributes

To preserve an API's compile-time contract, repeat the attributes listed below on its `.fsi` declaration. F# 11 makes omissions an FS3888 error rather than a warning; it doesn't require every .NET attribute.

For example, `NoDynamicInvocation` prevents a non-inline invocation path for the following inline function. `Api.fs` contains:

```fsharp
[<NoDynamicInvocation>]
let inline increment value = value + 1
```

Its `Api.fsi` must also contain the attribute:

```fsharp
[<NoDynamicInvocation>]
val inline increment: value: int -> int
```

Both files begin with `module Api`; compile the signature first.

The checked set depends on the declaration:

| Declaration | Attributes checked for omission |
|---|---|
| Values and members | `NoDynamicInvocation`, `RequiresExplicitTypeArguments`, `Conditional`, `NoEagerConstraintApplication`, `GeneralizableValue`, `WarnOnWithoutNullArgument`, `CLIEvent`, `Extension`, `ParamArray`, and `Literal`. |
| Types and modules, where applicable | `RequireQualifiedAccess`, `NoComparison`, `NoEquality`, `CustomEquality`, `CustomComparison`, `ReferenceEquality`, `AbstractClass`, `Sealed`, `CLIMutable`, `AllowNullLiteral`, `DefaultAugmentation`, `Obsolete`, `CompilerMessage`, `Experimental`, `Unverifiable`, `EditorBrowsable`, `AttributeUsage`, `IsByRefLike`, `IsReadOnly`, `Extension`, `Measure`, `Struct`, `Class`, and `Interface`. |

The check skips types hidden by opaque signatures, but still checks modules. Runtime-only attributes such as `DllImport` and `SkipLocalsInit`, and the `StructuralEquality`/`StructuralComparison` attributes, aren't in the enforced set. For FS3888, add the missing contract attribute to the signature.

Record signatures can use type spreads or explicit fields independently of the implementation syntax, provided the elaborated shape and order agree.

## See also

- F# Language Reference
- Access Control
- Compiler Options

# Results

The `Result<'T,'TFailure>` type lets you write error-tolerant code that can be composed.

## Syntax

```fsharp
// The definition of Result in FSharp.Core
[<StructuralEquality; StructuralComparison>]
[<CompiledName("FSharpResult`2")>]
[<Struct>]
type Result<'T,'TError> =
    | Ok of ResultValue:'T
    | Error of ErrorValue:'TError
```

## Remarks

See the [`Result`](https://fsharp.github.io/fsharp-core-docs/reference/fsharp-core-resultmodule.html) module for the built-in combinators for the `Result`. type.

Note that the result type is a struct discriminated union. Structural equality semantics apply here.

The `Result` type is typically used in monadic error-handling, which is often referred to as [Railway-oriented Programming](https://swlaschin.gitbooks.io/fsharpforfunandprofit/content/posts/recipe-part2.html) within the F# community.  The following trivial example demonstrates this approach.

```fsharp
// Define a simple type which has fields that can be validated
type Request =
    { Name: string
      Email: string }

// Define some logic for what defines a valid name.
//
// Generates a Result which is an Ok if the name validates;
// otherwise, it generates a Result which is an Error.
let validateName req =
    match req.Name with
    | null -> Error "No name found."
    | "" -> Error "Name is empty."
    | "bananas" -> Error "Bananas is not a name."
    | _ -> Ok req

// Similarly, define some email validation logic.
let validateEmail req =
    match req.Email with
    | null -> Error "No email found."
    | "" -> Error "Email is empty."
    | s when s.EndsWith("bananas.com") -> Error "No email from bananas.com is allowed."
    | _ -> Ok req

let validateRequest reqResult =
    reqResult
    |> Result.bind validateName
    |> Result.bind validateEmail

let test() =
    // Now, create a Request and pattern match on the result.
    let req1 = { Name = "Phillip"; Email = "phillip@contoso.biz" }
    let res1 = validateRequest (Ok req1)
    match res1 with
    | Ok req -> printfn $"My request was valid! Name: {req.Name} Email {req.Email}"
    | Error e -> printfn $"Error: {e}"
    // Prints: "My request was valid!  Name: Phillip Email: phillip@consoto.biz"

    let req2 = { Name = "Phillip"; Email = "phillip@bananas.com" }
    let res2 = validateRequest (Ok req2)
    match res2 with
    | Ok req -> printfn $"My request was valid! Name: {req.Name} Email {req.Email}"
    | Error e -> printfn $"Error: {e}"
    // Prints: "Error: No email from bananas.com is allowed."

test()
```

As you can see, it's quite easy to chain together various validation functions if you force them all to return a `Result`.  This lets you break up functionality like this into small pieces which are as composable as you need them to be.  This also has the added value of *enforcing* the use of pattern matching at the end of a round of validation, which in turns enforces a higher degree of program correctness.

## See also

- Discriminated Unions
- Pattern Matching

# Options

The option type in F# is used when an actual value might not exist for a named value or variable. An option has an underlying type and can hold a value of that type, or it might not have a value.

## Remarks

The following code illustrates a function which generates an option type.

```fsharp
let keepIfPositive (a: int) = if a > 0 then Some(a) else None
```

As you can see, if the input `a` is greater than 0, `Some(a)` is generated.  Otherwise, `None` is generated.

The value `None` is used when an option does not have an actual value. Otherwise, the expression `Some( ... )` gives the option a value. The values `Some` and `None` are useful in pattern matching, as in the following function `exists`, which returns `true` if the option has a value and `false` if it does not.

```fsharp
let exists (x: int option) =
    match x with
    | Some(x) -> true
    | None -> false
```

## Using Options

Options are commonly used when a search does not return a matching result, as shown in the following code.

```fsharp
let rec tryFindMatch pred list =
    match list with
    | head :: tail -> if pred (head) then Some(head) else tryFindMatch pred tail
    | [] -> None

// result1 is Some 100 and its type is int option.
let result1 = tryFindMatch (fun elem -> elem = 100) [ 200; 100; 50; 25 ]

// result2 is None and its type is int option.
let result2 = tryFindMatch (fun elem -> elem = 26) [ 200; 100; 50; 25 ]
```

In the previous code, a list is searched recursively. The function `tryFindMatch` takes a predicate function `pred` that returns a Boolean value, and a list to search. If an element that satisfies the predicate is found, the recursion ends and the function returns the value as an option in the expression `Some(head)`. The recursion ends when the empty list is matched. At that point the value `head` has not been found, and `None` is returned.

Many F# library functions that search a collection for a value that may or may not exist return the `option` type. By convention, these functions begin with the `try` prefix, for example, [`Seq.tryFindIndex`](https://fsharp.github.io/fsharp-core-docs/reference/fsharp-collections-seqmodule.html#tryFindIndex).

Options can also be useful when a value might not exist, for example if it is possible that an exception will be thrown when you try to construct a value. The following code example illustrates this.

```fsharp
open System.IO

let openFile filename =
    try
        let file = File.Open(filename, FileMode.Create)
        Some(file)
    with ex ->
        eprintf "An exception occurred with message %s" ex.Message
        None
```

The `openFile` function in the previous example has type `string -> File option` because it returns a `File` object if the file opens successfully and `None` if an exception occurs. Depending on the situation, it may not be an appropriate design choice to catch an exception rather than allowing it to propagate.

Additionally, it is still possible to pass `null` or a value that is null to the `Some` case of an option. This is generally to be avoided, and typically is in routine F# programming, but is possible due to the nature of reference types in .NET.

## Option Properties and Methods

The option type supports the following properties and methods.

|Property or method|Type|Description|
|------------------|----|-----------|
|`None`|`'T option`|A static member that creates an option value that has the `None` value.|
|[IsNone](https://fsharp.github.io/fsharp-core-docs/reference/fsharp-core-option-1.html#IsNone)|`bool`|Returns `true` if the option has the `None` value.|
|[IsSome](https://fsharp.github.io/fsharp-core-docs/reference/fsharp-core-option-1.html#IsSome)|`bool`|Returns `true` if the option has a value that is not `None`.|
|`Some`|`'T option`|A static member that creates an option that has a value that is not `None`.|
|[Value](https://fsharp.github.io/fsharp-core-docs/reference/fsharp-core-option-1.html#Value)|`'T`|Returns the underlying value, or throws a `System.NullReferenceException` if the value is `None`.|

## Option Module

There is a module, [Option](https://fsharp.github.io/fsharp-core-docs/reference/fsharp-core-optionmodule.html), that contains useful functions that perform operations on options. Some functions repeat the functionality of the properties but are useful in contexts where a function is needed. [Option.isSome](https://fsharp.github.io/fsharp-core-docs/reference/fsharp-core-optionmodule.html#isSome) and [Option.isNone](https://fsharp.github.io/fsharp-core-docs/reference/fsharp-core-optionmodule.html#isNone) are both module functions that test whether an option holds a value. [Option.get](https://fsharp.github.io/fsharp-core-docs/reference/fsharp-core-optionmodule.html#get) obtains the value, if there is one. If there is no value, it throws `System.ArgumentException`.

The [Option.bind](https://fsharp.github.io/fsharp-core-docs/reference/fsharp-core-optionmodule.html#bind) function executes a function on the value, if there is a value. The function must take exactly one argument, and its parameter type must be the option type. The return value of the function is another option type.

The option module also includes functions that correspond to the functions that are available for lists, arrays, sequences, and other collection types. These functions include [`Option.map`](https://fsharp.github.io/fsharp-core-docs/reference/fsharp-core-optionmodule.html#map), [`Option.iter`](https://fsharp.github.io/fsharp-core-docs/reference/fsharp-core-optionmodule.html#iter), [`Option.forall`](https://fsharp.github.io/fsharp-core-docs/reference/fsharp-core-optionmodule.html#forall), [`Option.exists`](https://fsharp.github.io/fsharp-core-docs/reference/fsharp-core-optionmodule.html#exists), [`Option.foldBack`](https://fsharp.github.io/fsharp-core-docs/reference/fsharp-core-optionmodule.html#foldBack), [`Option.fold`](https://fsharp.github.io/fsharp-core-docs/reference/fsharp-core-optionmodule.html#fold), and [`Option.count`](https://fsharp.github.io/fsharp-core-docs/reference/fsharp-core-optionmodule.html#count). These functions enable options to be used like a collection of zero or one elements. For more information and examples, see the discussion of collection functions in Lists.

## Converting to Other Types

Options can be converted to lists or arrays. When an option is converted into either of these data structures, the resulting data structure has zero or one element. To convert an option to an array, use [`Option.toArray`](https://fsharp.github.io/fsharp-core-docs/reference/fsharp-core-optionmodule.html#toArray). To convert an option to a list, use [`Option.toList`](https://fsharp.github.io/fsharp-core-docs/reference/fsharp-core-optionmodule.html#toList).

### Converting Options with Default Values

In addition to converting to lists and arrays, options can be converted to other types by providing default values using the `Option.defaultValue` function. This is particularly useful when you want to ensure that the value is not `None`. For example:

```fsharp
let optionString = Some("F#")
let defaultString = optionString |> Option.defaultValue ""
// defaultString is "F#"

let optionInt = None
let defaultInt = optionInt |> Option.defaultValue 0
// defaultInt is 0
```

The `Option.defaultValue` function allows you to handle both `Some` and `None` cases seamlessly without pattern matching.

## See also

- F# Language Reference
- F# Types

# Pattern Matching

Patterns are rules for transforming input data. They are used throughout F# to compare data with a logical structure or structures, decompose data into constituent parts, or extract information from data in various ways.

## Remarks

Patterns are used in many language constructs, such as the `match` expression. They are used when you are processing arguments for functions in `let` bindings, lambda expressions, and in the exception handlers associated with the `try...with` expression. For more information, see Match Expressions, let Bindings, Lambda Expressions: The `fun` Keyword, and Exceptions: The `try...with` Expression.

For example, in the `match` expression, the *pattern* is what follows the pipe symbol.

```fsharp
match expression with
| pattern [ when condition ] -> result-expression
...
```

Each pattern acts as a rule for transforming input in some way. In the `match` expression, each pattern is examined in turn to see if the input data is compatible with the pattern. If a match is found, the result expression is executed. If a match is not found, the next pattern rule is tested. The optional when *condition* part is explained in Match Expressions.

Supported patterns are shown in the following table. At run time, the input is tested against each of the following patterns in the order listed in the table, and patterns are applied recursively, from first to last as they appear in your code, and from left to right for the patterns on each line.

|Name|Description|Example|
|----|-----------|-------|
|Constant pattern|Any numeric, character, or string literal, an enumeration constant, or a defined literal identifier|`1.0`, `"test"`, `30`, `Color.Red`|
|Identifier pattern|A case value of a discriminated union, an exception label, or an active pattern case|`Some(x)`<br /><br />`Failure(msg)`|
|Variable pattern|*identifier*|`a`|
|`as` pattern|*pattern* as *identifier*|`(a, b) as tuple1`|
|OR pattern|*pattern1* &#124; *pattern2*|<code>([h] &#124; [h; _])</code>|
|AND pattern|*pattern1* &amp; *pattern2*|`(a, b) & (_, "test")`|
|Cons pattern|*identifier* :: *list-identifier*|`h :: t`|
|List pattern|[ *pattern_1*; ... ; *pattern_n* ]|`[ a; b; c ]`|
|Array pattern|[&#124; *pattern_1*; ..; *pattern_n* &#124;]|<code>[&#124; a; b; c &#124;]</code>|
|Parenthesized pattern|( *pattern* )|`( a )`|
|Tuple pattern|( *pattern_1*, ... , *pattern_n* )|`( a, b )`|
|Record pattern|{ *identifier1* = *pattern_1*; ... ; *identifier_n* = *pattern_n* }|`{ Name = name; }`|
|Wildcard pattern|_|`_`|
|Pattern together with type annotation|*pattern* : *type*|`a : int`|
|Type test pattern|:? *type* [ as *identifier* ]|`:? System.DateTime as dt`|
|Null pattern|null|`null`|
|Nameof pattern|*nameof expr*|`nameof str`|

## Constant Patterns

Constant patterns are numeric, character, and string literals, enumeration constants (with the enumeration type name included). A `match` expression that has only constant patterns can be compared to a case statement in other languages. The input is compared with the literal value and the pattern matches if the values are equal. The type of the literal must be compatible with the type of the input.

The following example demonstrates the use of literal patterns, and also uses a variable pattern and an OR pattern.

```fsharp
[<Literal>]
let Three = 3

let filter123 x =
    match x with
    // The following line contains literal patterns combined with an OR pattern.
    | 1 | 2 | Three -> printfn "Found 1, 2, or 3!"
    // The following line contains a variable pattern.
    | var1 -> printfn "%d" var1

for x in 1..10 do filter123 x
```

Another example of a literal pattern is a pattern based on enumeration constants. You must specify the enumeration type name when you use enumeration constants.

```fsharp
type Color =
    | Red = 0
    | Green = 1
    | Blue = 2

let printColorName (color:Color) =
    match color with
    | Color.Red -> printfn "Red"
    | Color.Green -> printfn "Green"
    | Color.Blue -> printfn "Blue"
    | _ -> ()

printColorName Color.Red
printColorName Color.Green
printColorName Color.Blue
```

## Identifier Patterns

If the pattern is a string of characters that forms a valid identifier, the form of the identifier determines how the pattern is matched. If the identifier is longer than a single character and starts with an uppercase character, the compiler tries to make a match to the identifier pattern. The identifier for this pattern could be a value marked with the Literal attribute, a discriminated union case, an exception identifier, or an active pattern case. If no matching identifier is found, the match fails and the next pattern rule, the variable pattern, is compared to the input.

Discriminated union patterns can be simple named cases or they can have a value, or a tuple containing multiple values. If there is a value, you must specify an identifier for the value. In the case of a tuple, you must supply a tuple pattern with an identifier for each element of the tuple or an identifier with a field name for one or more named union fields. See the code examples in this section for examples.

The `option` type is a discriminated union that has two cases, `Some` and `None`. One case (`Some`) has a value, but the other (`None`) is just a named case. Therefore, `Some` needs to have a variable for the value associated with the `Some` case, but `None` must appear by itself. In the following code, the variable `var1` is given the value that is obtained by matching to the `Some` case.

```fsharp
let printOption (data : int option) =
    match data with
    | Some var1  -> printfn "%d" var1
    | None -> ()
```

In the following example, the `PersonName` discriminated union contains a mixture of strings and characters that represent possible forms of names. The cases of the discriminated union are `FirstOnly`, `LastOnly`, and `FirstLast`.

```fsharp
type PersonName =
    | FirstOnly of string
    | LastOnly of string
    | FirstLast of string * string

let constructQuery personName =
    match personName with
    | FirstOnly(firstName) -> printf "May I call you %s?" firstName
    | LastOnly(lastName) -> printf "Are you Mr. or Ms. %s?" lastName
    | FirstLast(firstName, lastName) -> printf "Are you %s %s?" firstName lastName
```

For discriminated unions that have named fields, you use the equals sign (=) to extract the value of a named field. For example, consider a discriminated union with a declaration like the following.

```fsharp
type Shape =
    | Rectangle of height : float * width : float
    | Circle of radius : float
```

You can use the named fields in a pattern matching expression as follows.

```fsharp
let matchShape shape =
    match shape with
    | Rectangle(height = h) -> printfn $"Rectangle with length %f{h}"
    | Circle(r) -> printfn $"Circle with radius %f{r}"
```

The use of the named field is optional, so in the previous example, both `Circle(r)` and `Circle(radius = r)` have the same effect.

When you specify multiple fields, use the semicolon (;) as a separator.

```fsharp
match shape with
| Rectangle(height = h; width = w) -> printfn $"Rectangle with height %f{h} and width %f{w}"
| _ -> ()
```

Active patterns enable you to define more complex custom pattern matching. For more information about active patterns, see Active Patterns.

The case in which the identifier is an exception is used in pattern matching in the context of exception handlers. For information about pattern matching in exception handling, see Exceptions: The `try...with` Expression.

## Variable Patterns

The variable pattern assigns the value being matched to a variable name, which is then available for use in the execution expression to the right of the `->` symbol. A variable pattern alone matches any input, but variable patterns often appear within other patterns, therefore enabling more complex structures such as tuples and arrays to be decomposed into variables.

The following example demonstrates a variable pattern within a tuple pattern.

```fsharp
let function1 x =
    match x with
    | (var1, var2) when var1 > var2 -> printfn "%d is greater than %d" var1 var2
    | (var1, var2) when var1 < var2 -> printfn "%d is less than %d" var1 var2
    | (var1, var2) -> printfn "%d equals %d" var1 var2

function1 (1,2)
function1 (2, 1)
function1 (0, 0)
```

## as Pattern

The `as` pattern is a pattern that has an `as` clause appended to it. The `as` clause binds the matched value to a name that can be used in the execution expression of a `match` expression, or, in the case where this pattern is used in a `let` binding, the name is added as a binding to the local scope.

The following example uses an `as` pattern.

```fsharp
let (var1, var2) as tuple1 = (1, 2)
printfn "%d %d %A" var1 var2 tuple1
```

## OR Pattern

The OR pattern is used when input data can match multiple patterns, and you want to execute the same code as a result. The types of both sides of the OR pattern must be compatible.

The following example demonstrates the OR pattern.

```fsharp
let detectZeroOR point =
    match point with
    | (0, 0) | (0, _) | (_, 0) -> printfn "Zero found."
    | _ -> printfn "Both nonzero."
detectZeroOR (0, 0)
detectZeroOR (1, 0)
detectZeroOR (0, 10)
detectZeroOR (10, 15)
```

## AND Pattern

The AND pattern requires that the input match two patterns. The types of both sides of the AND pattern must be compatible.

The following example is like `detectZeroTuple` shown in the Tuple Pattern section later in this topic, but here both `var1` and `var2` are obtained as values by using the AND pattern.

```fsharp
let detectZeroAND point =
    match point with
    | (0, 0) -> printfn "Both values zero."
    | (var1, var2) & (0, _) -> printfn "First value is 0 in (%d, %d)" var1 var2
    | (var1, var2)  & (_, 0) -> printfn "Second value is 0 in (%d, %d)" var1 var2
    | _ -> printfn "Both nonzero."
detectZeroAND (0, 0)
detectZeroAND (1, 0)
detectZeroAND (0, 10)
detectZeroAND (10, 15)
```

## Cons Pattern

The cons pattern is used to decompose a list into the first element, the *head*, and a list that contains the remaining elements, the *tail*.

```fsharp
let list1 = [ 1; 2; 3; 4 ]

// This example uses a cons pattern and a list pattern.
let rec printList l =
    match l with
    | head :: tail -> printf "%d " head; printList tail
    | [] -> printfn ""

printList list1
```

You can also chain multiple cons patterns together to match lists that start with specific sequences of elements.

```fsharp
let charList = ['A'; 'B'; 'C'; 'D']

// This example demonstrates multiple cons patterns.
let matchChars xs =
    match xs with
    | 'A'::'B'::t -> printfn "starts with 'AB', rest: %A" t
    | 'A'::t -> printfn "starts with 'A', rest: %A" t
    | 'C'::'D'::t -> printfn "starts with 'CD', rest: %A" t
    | _ -> printfn "does not match"

matchChars charList
matchChars ['A'; 'X']
matchChars ['C'; 'D'; 'E']
```

## List Pattern

The list pattern enables lists to be decomposed into a number of elements. The list pattern itself can match only lists of a specific number of elements.

```fsharp
// This example uses a list pattern.
let listLength list =
    match list with
    | [] -> 0
    | [ _ ] -> 1
    | [ _; _ ] -> 2
    | [ _; _; _ ] -> 3
    | _ -> List.length list

printfn "%d" (listLength [ 1 ])
printfn "%d" (listLength [ 1; 1 ])
printfn "%d" (listLength [ 1; 1; 1; ])
printfn "%d" (listLength [ ] )
```

## Array Pattern

The array pattern resembles the list pattern and can be used to decompose arrays of a specific length.

```fsharp
// This example uses array patterns.
let vectorLength vec =
    match vec with
    | [| var1 |] -> var1
    | [| var1; var2 |] -> sqrt (var1*var1 + var2*var2)
    | [| var1; var2; var3 |] -> sqrt (var1*var1 + var2*var2 + var3*var3)
    | _ -> failwith (sprintf "vectorLength called with an unsupported array size of %d." (vec.Length))

printfn "%f" (vectorLength [| 1. |])
printfn "%f" (vectorLength [| 1.; 1. |])
printfn "%f" (vectorLength [| 1.; 1.; 1.; |])
printfn "%f" (vectorLength [| |] )
```

## Parenthesized Pattern

Parentheses can be grouped around patterns to achieve the desired associativity. In the following example, parentheses are used to control associativity between an AND pattern and a cons pattern.

```fsharp
let countValues list value =
    let rec checkList list acc =
       match list with
       | (elem1 & head) :: tail when elem1 = value -> checkList tail (acc + 1)
       | head :: tail -> checkList tail acc
       | [] -> acc
    checkList list 0

let result = countValues [ for x in -10..10 -> x*x - 4 ] 0
printfn "%d" result
```

## Tuple Pattern

The tuple pattern matches input in tuple form and enables the tuple to be decomposed into its constituent elements by using pattern matching variables for each position in the tuple.

The following example demonstrates the tuple pattern and also uses literal patterns, variable patterns, and the wildcard pattern.

```fsharp
let detectZeroTuple point =
    match point with
    | (0, 0) -> printfn "Both values zero."
    | (0, var2) -> printfn "First value is 0 in (0, %d)" var2
    | (var1, 0) -> printfn "Second value is 0 in (%d, 0)" var1
    | _ -> printfn "Both nonzero."
detectZeroTuple (0, 0)
detectZeroTuple (1, 0)
detectZeroTuple (0, 10)
detectZeroTuple (10, 15)
```

## Record Pattern

The record pattern is used to decompose records to extract the values of fields. The pattern does not have to reference all fields of the record; any omitted fields just do not participate in matching and are not extracted.

```fsharp
// This example uses a record pattern.

type MyRecord = { Name: string; ID: int }

let IsMatchByName record1 (name: string) =
    match record1 with
    | { MyRecord.Name = nameFound; MyRecord.ID = _; } when nameFound = name -> true
    | _ -> false

let recordX = { Name = "Parker"; ID = 10 }
let isMatched1 = IsMatchByName recordX "Parker"
let isMatched2 = IsMatchByName recordX "Hartono"
```

## Wildcard Pattern

The wildcard pattern is represented by the underscore (`_`) character and matches any input, just like the variable pattern, except that the input is discarded instead of assigned to a variable. The wildcard pattern is often used within other patterns as a placeholder for values that are not needed in the expression to the right of the `->` symbol. The wildcard pattern is also frequently used at the end of a list of patterns to match any unmatched input. The wildcard pattern is demonstrated in many code examples in this topic. See the preceding code for one example.

The following code shows some additional uses of the wildcard pattern:

```fsharp
// Wildcard pattern matching "nothing" examples

// Example 1: Wildcard ignoring function parameters
let ignoreAllParams _ _ = "Ignores all input"

// Example 2: Wildcard in destructuring, ignoring elements
let getFirstOnly (first, _) = first

// Example 3: Using wildcard to ignore optional values
let handleEmpty opt =
    match opt with
    | Some _ -> "Has something"
    | None -> "Has nothing"

// Usage
printfn "%s" (ignoreAllParams 42 "test")
printfn "%d" (getFirstOnly (1, "ignored"))
printfn "%s" (handleEmpty None)
```

## Patterns That Have Type Annotations

Patterns can have type annotations. These behave like other type annotations and guide inference like other type annotations. Parentheses are required around type annotations in patterns.

A pattern with a type annotation uses the syntax `pattern : type` and provides **compile-time type information** to the type checker. This is purely a static type annotation that helps with type inference - it doesn't perform any runtime type checking or conversion. The compiler uses this information during compilation to determine the type of the pattern variable.

The following code shows a pattern that has a type annotation:

```fsharp
let detect1 x =
    match x with
    | 1 -> printfn "Found a 1!"
    | (var1 : int) -> printfn "%d" var1
detect1 0
detect1 1
```

In this example, `(var1 : int)` tells the compiler that `var1` is of type `int`. This is resolved at compile time, and the generated code treats `var1` as an integer throughout the match expression. This pattern will match any integer value and bind it to `var1`.

**Key characteristics:**

- Uses the syntax `pattern : type` (with a single colon).
- Resolved at **compile time** - provides type information to the type checker.
- Does not perform runtime type testing.
- Used for type inference and to guide the compiler.

## Type Test Pattern

The type test pattern is used to match the input against a type **at runtime**. If the input type is a match to (or a derived type of) the type specified in the pattern, the match succeeds.

A type test pattern uses the syntax `:? type` and performs **runtime type checking**, similar to the `is` or `as` operators in C#. This pattern tests whether a value is of a specific type during program execution, making it useful when working with inheritance hierarchies or interface implementations.

The following example demonstrates the type test pattern:

```fsharp
open System.Windows.Forms

let RegisterControl(control:Control) =
    match control with
    | :? Button as button -> button.Text <- "Registered."
    | :? CheckBox as checkbox -> checkbox.Text <- "Registered."
    | _ -> ()
```

If you're only checking if an identifier is of a particular derived type, you don't need the `as identifier` part of the pattern, as shown in the following example:

```fsharp
type A() = class end
type B() = inherit A()
type C() = inherit A()

let m (a: A) =
    match a with
    | :? B -> printfn "It's a B"
    | :? C -> printfn "It's a C"
    | _ -> ()
```

**Key characteristics:**

- Uses the syntax `:? type` or `:? type as identifier` (with a question mark).
- Resolved at **runtime** - performs actual type checking during execution.
- Tests if a value is an instance of a specific type or its derived types.
- Commonly used with inheritance hierarchies and polymorphic types.
- Similar to C#'s `is` operator or `as` operator.

### Contrasting Type Annotations and Type Test Patterns

While both patterns involve types, they serve very different purposes:

| Feature | Type Annotation Pattern (`pattern : type`) | Type Test Pattern (`:? type`) |
|---------|-------------------------------------------|-------------------------------|
| **Syntax** | Single colon: `a : int` | Colon with question mark: `:? Button` |
| **When resolved** | Compile time | Runtime |
| **Purpose** | Guides type inference | Tests actual type of value |
| **Use case** | Helping the compiler understand types | Checking runtime types in inheritance hierarchies |
| **Equivalent in C#** | Type annotations in switch patterns | `is` or `as` operators |

The following example demonstrates the differences:

```fsharp
// Type annotation pattern - compile time
let detect1 x =
    match x with
    | 1 -> printfn "Found a 1!"
    | (var1 : int) -> printfn "%d" var1
// The ': int' tells the compiler var1 is an int
// Everything is resolved at compile time

// Type test pattern - runtime
type A() = class end
type B() = inherit A()

let test (a: A) =
    match a with
    | :? B -> printfn "Runtime check: it's a B"
    | _ -> printfn "Runtime check: it's not a B"
// The ':? B' performs a runtime type check
// The actual type is tested during execution
```

## Null Pattern

The null pattern matches the null value that can appear when you are working with types that allow a null value. Null patterns are frequently used when interoperating with .NET Framework code. For example, the return value of a .NET API might be the input to a `match` expression. You can control program flow based on whether the return value is null, and also on other characteristics of the returned value. You can use the null pattern to prevent null values from propagating to the rest of your program.

The following example uses the null pattern and the variable pattern.

```fsharp
let ReadFromFile (reader : System.IO.StreamReader) =
    match reader.ReadLine() with
    | null -> printfn "\n"; false
    | line -> printfn "%s" line; true

let fs = System.IO.File.Open("..\..\Program.fs", System.IO.FileMode.Open)
let sr = new System.IO.StreamReader(fs)
while ReadFromFile(sr) = true do ()
sr.Close()
```

Null pattern is also recommended for the F# 9 nullability capabilities:

```fsharp
let len (str: string | null) =
    match str with
    | null -> -1
    | s -> s.Length
```

Similarly, you can use new dedicated nullability related patterns:

```fsharp
let len str =       // str is inferred to be `string | null`
    match str with
    | Null -> -1
    | NonNull (s: string) -> s.Length
```

## Nameof pattern

The `nameof` pattern matches against a string when its value is equal to the expression that follows the `nameof` keyword. This pattern is particularly useful when you need to match string values against the names of types, discriminated union cases, or other symbols in your code. Using `nameof` provides compile-time safety because if you rename a symbol, the pattern will automatically use the new name.

A common use case is deserializing data where string values represent type or case names:

```fsharp
type EventType =
    | OrderCreated
    | OrderShipped
    | OrderDelivered

let handleEvent eventName data =
    match eventName with
    | nameof OrderCreated -> printfn "Processing order creation: %s" data
    | nameof OrderShipped -> printfn "Processing order shipment: %s" data
    | nameof OrderDelivered -> printfn "Processing order delivery: %s" data
    | _ -> printfn "Unknown event type: %s" eventName

handleEvent "OrderCreated" "Order #123" // matches first case
handleEvent "OrderShipped" "Order #123" // matches second case
```

This approach is better than using string literals (like `"OrderCreated"`) because:

- If you rename `OrderCreated` to `OrderPlaced`, the pattern automatically updates.
- The compiler ensures that the symbol exists, preventing typos.
- Your code remains consistent when refactoring.

You can also use `nameof` with parameters:

```fsharp
let f (str: string) =
    match str with
    | nameof str -> "It's 'str'!"
    | _ -> "It is not 'str'!"

f "str" // matches
f "asdf" // does not match
```

See the `nameof` operator for information on what you can take a name of.

## See also

- Match Expressions
- Active Patterns
- F# Language Reference

# Classes (F#)

*Classes* are types that represent objects that can have properties, methods, and events.

## Syntax

```fsharp
// Class definition:
type [access-modifier] type-name [type-params] [access-modifier] ( parameter-list ) [ as identifier ] =
[ class ]
[ inherit base-type-name(base-constructor-args) ]
[ let-bindings ]
[ do-bindings ]
member-list
...
[ end ]
// Mutually recursive class definitions:
type [access-modifier] type-name1 ...
and [access-modifier] type-name2 ...
...
```

## Remarks

Classes represent the fundamental description of .NET object types; the class is the primary type concept that supports object-oriented programming in F#.

In the preceding syntax, the `type-name` is any valid identifier. The `type-params` describes optional generic type parameters. It consists of type parameter names and constraints enclosed in angle brackets (`<` and `>`). For more information, see Generics and Constraints. The `parameter-list` describes constructor parameters. The first access modifier pertains to the type; the second pertains to the primary constructor. In both cases, the default is `public`.

You specify the base class for a class by using the `inherit` keyword. You must supply arguments, in parentheses, for the base class constructor.

You declare fields or function values that are local to the class by using `let` bindings, and you must follow the general rules for `let` bindings. The `do-bindings` section includes code to be executed upon object construction.

The `member-list` consists of additional constructors, instance and static method declarations, interface declarations, abstract bindings, and property and event declarations. These are described in Members.

The `identifier` that is used with the optional `as` keyword gives a name to the instance variable, or self identifier, which can be used in the type definition to refer to the instance of the type. For more information, see the section Self Identifiers later in this topic.

The keywords `class` and `end` that mark the start and end of the definition are optional.

Mutually recursive types, which are types that reference each other, are joined together with the `and` keyword just as mutually recursive functions are. For an example, see the section Mutually Recursive Types.

## Constructors

The constructor is code that creates an instance of the class type. Constructors for classes work somewhat differently in F# than they do in other .NET languages. In an F# class, there is always a primary constructor whose arguments are described in the `parameter-list` that follows the type name, and whose body consists of the `let` (and `let rec`) bindings at the start of the class declaration and the `do` bindings that follow. The arguments of the primary constructor are in scope throughout the class declaration.

You can add additional constructors by using the `new` keyword to add a member, as follows:

`new`(`argument-list`) = `constructor-body`

The body of the new constructor must invoke the primary constructor that is specified at the top of the class declaration.

The following example illustrates this concept. In the following code, `MyClass` has two constructors, a primary constructor that takes two arguments and another constructor that takes no arguments.

```fsharp
type MyClass1(x: int, y: int) =
    do printfn "%d %d" x y
    new() = MyClass1(0, 0)
```

## let and do Bindings

The `let` and `do` bindings in a class definition form the body of the primary class constructor, and therefore they run whenever a class instance is created. If a `let` binding is a function, then it is compiled into a member. If the `let` binding is a value that is not used in any function or member, then it is compiled into a variable that is local to the constructor. Otherwise, it is compiled into a field of the class. The `do` expressions that follow are compiled into the primary constructor and execute initialization code for every instance. Because any additional constructors always call the primary constructor, the `let` bindings and `do` bindings always execute regardless of which constructor is called.

Fields that are created by `let` bindings can be accessed throughout the methods and properties of the class; however, they cannot be accessed from static methods, even if the static methods take an instance variable as a parameter. They cannot be accessed by using the self identifier, if one exists.

## Self Identifiers

A *self identifier* is a name that represents the current instance. Self identifiers resemble the `this` keyword in C# or C++ or `Me` in Visual Basic. You can define a self identifier in two different ways, depending on whether you want the self identifier to be in scope for the whole class definition or just for an individual method.

To define a self identifier for the whole class, use the `as` keyword after the closing parentheses of the constructor parameter list, and specify the identifier name.

To define a self identifier for just one method, provide the self identifier in the member declaration, just before the method name and a period (.) as a separator.

The following code example illustrates the two ways to create a self identifier. In the first line, the `as` keyword is used to define the self identifier. In the fifth line, the identifier `this` is used to define a self identifier whose scope is restricted to the method `PrintMessage`.

```fsharp
type MyClass2(dataIn) as self =
    let data = dataIn
    do
        self.PrintMessage()
    member this.PrintMessage() =
        printf "Creating MyClass2 with Data %d" data
```

Unlike in other .NET languages, you can name the self identifier however you want; you are not restricted to names such as `self`, `Me`, or `this`.

The self identifier that is declared with the `as` keyword is not initialized until after the base constructor. Therefore, when used before or inside the base constructor, `System.InvalidOperationException: The initialization of an object or value resulted in an object or value being accessed recursively before it was fully initialized.` will be raised during runtime. You can use the self identifier freely after the base constructor, such as in `let` bindings or `do` bindings.

## Generic Type Parameters

Generic type parameters are specified in angle brackets (`<` and `>`), in the form of a single quotation mark followed by an identifier. Multiple generic type parameters are separated by commas. The generic type parameter is in scope throughout the declaration. The following code example shows how to specify generic type parameters.

```fsharp
type MyGenericClass<'a>(x: 'a) =
    do printfn "%A" x
```

Type arguments are inferred when the type is used. In the following code, the inferred type is a sequence of tuples.

```fsharp
let g1 = MyGenericClass(seq { for i in 1..10 -> (i, i * i) })
```

## Specifying Inheritance

The `inherit` clause identifies the direct base class, if there is one. In F#, only one direct base class is allowed. Interfaces that a class implements are not considered base classes. Interfaces are discussed in the Interfaces topic.

You can access the methods and properties of the base class from the derived class by using the language keyword `base` as an identifier, followed by a period (.) and the name of the member.

For more information, see Inheritance.

## Members Section

You can define static or instance methods, properties, interface implementations, abstract members, event declarations, and additional constructors in this section. Let and do bindings cannot appear in this section. Because members can be added to a variety of F# types in addition to classes, they are discussed in a separate topic, Members.

## Mutually Recursive Types

When you define types that reference each other in a circular way, you string together the type definitions by using the `and` keyword. The `and` keyword replaces the `type` keyword on all except the first definition, as follows.

```fsharp
open System.IO

type Folder(pathIn: string) =
    let path = pathIn
    let filenameArray: string array = Directory.GetFiles(path)
    member this.FileArray = Array.map (fun elem -> new File(elem, this)) filenameArray

and File(filename: string, containingFolder: Folder) =
    member this.Name = filename
    member this.ContainingFolder = containingFolder

let folder1 = new Folder(".")

for file in folder1.FileArray do
    printfn "%s" file.Name
```

The output is a list of all the files in the current directory.

## When to Use Classes, Unions, Records, and Structures

Given the variety of types to choose from, you need to have a good understanding of what each type is designed for to select the appropriate type for a particular situation. Classes are designed for use in object-oriented programming contexts. Object-oriented programming is the dominant paradigm used in applications that are written for the .NET Framework. If your F# code has to work closely with the .NET Framework or another object-oriented library, and especially if you have to extend from an object-oriented type system such as a UI library, classes are probably appropriate.

If you are not interoperating closely with object-oriented code, or if you are writing code that is self-contained and therefore protected from frequent interaction with object-oriented code, you should consider using a mix of classes, records and discriminated unions. A single, well thought–out discriminated union, together with appropriate pattern matching code, can often be used as a simpler alternative to an object hierarchy. For more information about discriminated unions, see Discriminated Unions.

Records have the advantage of being simpler than classes, but records are not appropriate when the demands of a type exceed what can be accomplished with their simplicity. Records are basically simple aggregates of values, without separate constructors that can perform custom actions, without hidden fields, and without inheritance or interface implementations. Although members such as properties and methods can be added to records to make their behavior more complex, the fields stored in a record are still a simple aggregate of values. For more information about records, see Records.

Structures are also useful for small aggregates of data, but they differ from classes and records in that they are .NET value types. Classes and records are .NET reference types. The semantics of value types and reference types are different in that value types are passed by value. This means that they are copied bit for bit when they are passed as a parameter or returned from a function. They are also stored on the stack or, if they are used as a field, embedded inside the parent object instead of stored in their own separate location on the heap. Therefore, structures are appropriate for frequently accessed data when the overhead of accessing the heap is a problem. For more information about structures, see Structs.

## See also

- F# Language Reference
- Members
- Inheritance
- Interfaces

# Interfaces (F#)

*Interfaces* specify sets of related members that other classes implement.

## Syntax

```fsharp
// Interface declaration:
[ attributes ]
type [accessibility-modifier] interface-name =
    [ interface ]     [ inherit base-interface-name ...]
    abstract member1 : [ argument-types1 -> ] return-type1
    abstract member2 : [ argument-types2 -> ] return-type2
    ...
[ end ]

// Implementing, inside a class type definition:
interface interface-name with
    member self-identifier.member1argument-list = method-body1
    member self-identifier.member2argument-list = method-body2

// Implementing, by using an object expression:
[ attributes ]
let class-name (argument-list) =
    { new interface-name with
        member self-identifier.member1argument-list = method-body1
        member self-identifier.member2argument-list = method-body2
        [ base-interface-definitions ]
    }
    member-list
```

## Remarks

Interface declarations resemble class declarations except that no members are implemented. Instead, all the members are abstract, as indicated by the keyword `abstract`. You do not provide a method body for abstract methods. F# cannot define a default method implementation on an interface, but it is compatible with default implementations defined by C#. Default implementations using the `default` keyword are only supported when inheriting from a non-interface base class.

The default accessibility for interfaces is `public`.

You can optionally give each method parameter a name using normal F# syntax:

```fsharp
type ISprintable =
    abstract member Print: format: string -> unit
```

In the above `ISprintable` example, the `Print` method has a single parameter of the type `string` with the name `format`.

There are two ways to implement interfaces: by using object expressions, and by using types. In either case, the type or object expression provides method bodies for abstract methods of the interface. Implementations are specific to each type that implements the interface. Therefore, interface methods on different types might be different from each other.

The keywords `interface` and `end`, which mark the start and end of the definition, are optional when you use lightweight syntax. If you do not use these keywords, the compiler attempts to infer whether the type is a class or an interface by analyzing the constructs that you use. If you define a member or use other class syntax, the type is interpreted as a class.

The .NET coding style is to begin all interfaces with a capital `I`.

You can specify multiple parameters in two ways: F#-style and .NET-style. Both will compile the same way for .NET consumers, but F#-style will force F# callers to use F#-style parameter application and .NET-style will force F# callers to use tupled argument application.

```fsharp
type INumericFSharp =
    abstract Add: x: int -> y: int -> int

type INumericDotNet =
    abstract Add: x: int * y: int -> int
```

## Implementing Interfaces by Using Class Types

You can implement one or more interfaces in a class type by using the `interface` keyword, the name of the interface, and the `with` keyword, followed by the interface member definitions, as shown in the following code.

```fsharp
type IPrintable =
    abstract member Print: unit -> unit

type SomeClass1(x: int, y: float) =
    interface IPrintable with
        member this.Print() = printfn "%d %f" x y
```

Interface implementations are inherited, so any derived classes do not need to reimplement them.

## Define empty or marker interfaces

Empty interfaces, also known as marker interfaces, can be used to identify a set of types without requiring any specific behavior. These interfaces have no members and serve as a way to mark or tag types for categorization purposes.

You define an empty interface using the `interface end` syntax:

```fsharp
// Define an empty interface (also known as a marker interface)
type IMarker =
    interface end

// Implement the empty interface in a record type
type MyRecord =
    { Name: string }
    interface IMarker

// Implement the empty interface in a class type
type MyClass(value: int) =
    member _.Value = value
    interface IMarker
```

In the example above, `IMarker` is defined as an empty interface. Both `MyRecord` and `MyClass` implement this interface without needing to provide any method implementations, since the interface has no members. This allows you to use the interface type to identify and work with these types in a common way.

## Calling Interface Methods

Interface methods can be called only through the interface, not through any object of the type that implements the interface. Thus, you might have to upcast to the interface type by using the `:>` operator or the `upcast` operator in order to call these methods.

To call the interface method when you have an object of type `SomeClass`, you must upcast the object to the interface type, as shown in the following code.

```fsharp
let x1 = new SomeClass1(1, 2.0)
(x1 :> IPrintable).Print()
```

An alternative is to declare a method on the object that upcasts and calls the interface method, as in the following example.

```fsharp
type SomeClass2(x: int, y: float) =
    member this.Print() = (this :> IPrintable).Print()

    interface IPrintable with
        member this.Print() = printfn "%d %f" x y

let x2 = new SomeClass2(1, 2.0)
x2.Print()
```

## Implementing Interfaces by Using Object Expressions

Object expressions provide a short way to implement an interface. They are useful when you do not have to create a named type, and you just want an object that supports the interface methods, without any additional methods. An object expression is illustrated in the following code.

```fsharp
let makePrintable (x: int, y: float) =
    { new IPrintable with
        member this.Print() = printfn "%d %f" x y }

let x3 = makePrintable (1, 2.0)
x3.Print()
```

## Interface Inheritance

Interfaces can inherit from one or more base interfaces.

```fsharp
type Interface1 =
    abstract member Method1: int -> int

type Interface2 =
    abstract member Method2: int -> int

type Interface3 =
    inherit Interface1
    inherit Interface2
    abstract member Method3: int -> int

type MyClass() =
    interface Interface3 with
        member this.Method1(n) = 2 * n
        member this.Method2(n) = n + 100
        member this.Method3(n) = n / 10
```

## Implementing interfaces with default implementations

C# supports defining interfaces with default implementations, like so:

```csharp
using System;

namespace CSharp
{
    public interface MyDim
    {
        public int Z => 0;
    }
}
```

These are directly consumable from F#:

```fsharp
open CSharp

// You can implement the interface via a class
type MyType() =
    member _.M() = ()

    interface MyDim

let md = MyType() :> MyDim
printfn $"DIM from C#: %d{md.Z}"

// You can also implement it via an object expression
let md' = { new MyDim }
printfn $"DIM from C# but via Object Expression: %d{md'.Z}"
```

You can override a default implementation with `override`, like overriding any virtual member.

Any members in an interface that do not have a default implementation must still be explicitly implemented.

### Inherited default implementations

Starting with F# 11, an implementation of a derived interface can rely on that interface's default implementation of a base slot, without a redundant explicit declaration of the covered base interface.

For example, this C# library supplies a default health-check result:

```csharp
public interface IHealthCheck
{
    string Status();
}

public interface IReadyCheck : IHealthCheck
{
    string IHealthCheck.Status() => "Ready";
}
```

The F# implementation only names the derived interface:

```fsharp
type ReadyCheck() =
    interface IReadyCheck

let health = ReadyCheck() :> IHealthCheck
let status = health.Status()
```

`status` is `"Ready"`. Members without a covering default implementation still require an implementation. This feature requires a runtime that supports default interface implementations; it doesn't introduce F# syntax for declaring those default bodies.

## Implementing the same interface at different generic instantiations

F# supports implementing the same interface at different generic instantiations like so:

```fsharp
type IA<'T> =
    abstract member Get : unit -> 'T

type MyClass() =
    interface IA<int> with
        member x.Get() = 1
    interface IA<string> with
        member x.Get() = "hello"

let mc = MyClass()
let iaInt = mc :> IA<int>
let iaString = mc :> IA<string>

iaInt.Get() // 1
iaString.Get() // "hello"
```

## See also

- F# Language Reference
- Object Expressions
- Classes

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

### Microsoft.FSharp.Collections.SetModule

```fsharp
namespace Microsoft.FSharp.Collections
/// Contains operations for working with values of type `Microsoft.FSharp.Collections.FSharpSet`1`.
[<CompilationRepresentation (enum<CompilationRepresentationFlags> (4)); RequireQualifiedAccess>]
module Set =
  /// Returns a new set with an element added to the set. No exception is raised if
  /// the set already contains the given element.
  /// value: The value to add.
  /// set: The input set.
  /// Returns: A new set containing `value`.
  /// Example:
  /// let set = Set.empty.Add(1).Add(1).Add(2)
  /// printfn $"The new set is: {set}"
  /// The sample evaluates to the following output: `The new set is: set [1; 2]`
  /// This is an O(log n) operation, where n is the number of elements in the set.
  val add: value: 'T -> set: Set<'T> -> Set<'T> when 'T: comparison
  /// Evaluates to "true" if the given element is in the given set.
  /// element: The element to test.
  /// set: The input set.
  /// Returns: True if `element` is in `set`.
  /// Example:
  /// let set = Set.empty.Add(2).Add(3)
  /// printfn $"Does the set contain 1? {set.Contains(1))}"
  /// The sample evaluates to the following output: `Does the set contain 1? false`
  /// This is an O(log n) operation, where n is the number of elements in the set.
  val contains: element: 'T -> set: Set<'T> -> bool when 'T: comparison
  /// Returns the number of elements in the set. Same as `size`.
  /// set: The input set.
  /// Returns: The number of elements in the set.
  /// Example:
  /// let set = Set.empty.Add(1).Add(2).Add(3)
  /// printfn $"The set has {set.Count} elements"
  /// The sample evaluates to the following output: `The set has 3 elements`
  /// This is an O(n) operation.
  val count: set: Set<'T> -> int when 'T: comparison
  /// Returns a new set with the elements of the second set removed from the first.
  /// set1: The first input set.
  /// set2: The set whose elements will be removed from `set1`.
  /// Returns: The set with the elements of `set2` removed from `set1`.
  /// Example:
  /// let set1 = Set.empty.Add(1).Add(2).Add(3)
  /// let set2 = Set.empty.Add(2).Add(3).Add(4)
  /// printfn $"The difference of {set1} and {set2} is {Set.difference set1 set2}"
  /// The sample evaluates to the following output: `The difference of set [1; 2; 3] and set [2; 3; 4] is set [1]`
  /// This is an O(m log n) operation, where m is the number of elements in the second set and n is the number of elements in the first set.
  val difference: set1: Set<'T> -> set2: Set<'T> -> Set<'T> when 'T: comparison
  /// The empty set for the type 'T.
  /// Example:
  /// Set.empty<int>
  /// Evaluates to `set [ ]`.
  /// This is an O(1) operation.
  [<GeneralizableValue; CompiledName ("Empty")>]
  val empty<'T when 'T: comparison> : Set<'T> when 'T: comparison
  /// Tests if any element of the collection satisfies the given predicate.
  /// If the input function is `predicate` and the elements are `i0...iN`
  /// then computes `p i0 or ... or p iN`.
  /// predicate: The function to test set elements.
  /// set: The input set.
  /// Returns: True if any element of `set` satisfies `predicate`.
  /// Example:
  /// let set = Set.empty.Add(1).Add(2).Add(3)
  /// printfn $"Does the set contain 1? {Set.exists (fun x -> x = 1) set}"
  /// The sample evaluates to the following output: `Does the set contain 1? true`
  /// This is an O(n) operation, where n is the number of elements in the set.
  val exists: predicate: ('T -> bool) -> set: Set<'T> -> bool when 'T: comparison
  /// Returns a new collection containing only the elements of the collection
  /// for which the given predicate returns True.
  /// predicate: The function to test set elements.
  /// set: The input set.
  /// Returns: The set containing only the elements for which `predicate` returns true.
  /// Example:
  /// let set = Set.empty.Add(1).Add(2).Add(3).Add(4)
  /// printfn $"The set with even numbers is {Set.filter (fun x -> x % 2 = 0) set}"
  /// The sample evaluates to the following output: `The set with even numbers is set [2; 4]`
  /// This is an O(n log n) operation, where n is the number of elements in the set.
  val filter: predicate: ('T -> bool) -> set: Set<'T> -> Set<'T> when 'T: comparison
  /// Applies the given accumulating function to all the elements of the set
  /// folder: The accumulating function.
  /// state: The initial state.
  /// set: The input set.
  /// Returns: The final state.
  /// Example:
  /// let set = Set.empty.Add(1).Add(2).Add(3)
  /// printfn $"The sum of the set is {Set.fold (+) 0 set}"
  /// printfn $"The product of the set is {Set.fold (*) 1 set}"
  /// printfn $"The reverse of the set is {Set.fold (fun x y -> y :: x) [] set}"
  /// The sample evaluates to the following output: `The sum of the set is 6
  /// The product of the set is 6
  /// The reverse of the set is [3; 2; 1]`
  /// This is an O(n) operation, where n is the number of elements in the set.
  val fold<'T,'State when 'T: comparison> : folder: ('State -> 'T -> 'State) -> state: 'State -> set: Set<'T> -> 'State when 'T: comparison
  /// Applies the given accumulating function to all the elements of the set.
  /// folder: The accumulating function.
  /// set: The input set.
  /// state: The initial state.
  /// Returns: The final state.
  /// Example:
  /// let set = Set.empty.Add(1).Add(2).Add(3)
  /// printfn $"The sum of the set is {Set.foldBack (+) set 0}"
  /// printfn $"The set is {Set.foldBack (fun x acc -> x :: acc) set []}"
  /// The sample evaluates to the following output: `The sum of the set is 6
  /// The set is [1; 2; 3]`
  /// This is an O(n) operation, where n is the number of elements in the set.
  val foldBack: folder: ('T -> 'State -> 'State) -> set: Set<'T> -> state: 'State -> 'State when 'T: comparison
  /// Tests if all elements of the collection satisfy the given predicate.
  /// If the input function is `f` and the elements are `i0...iN` and "j0...jN"
  /// then computes `p i0 && ... && p iN`.
  /// predicate: The function to test set elements.
  /// set: The input set.
  /// Returns: True if all elements of `set` satisfy `predicate`.
  /// Example:
  /// let set = Set.empty.Add(1).Add(2).Add(3)
  /// printfn $"Does the set contain even numbers? {Set.forall (fun x -> x % 2 = 0) set}"
  /// The sample evaluates to the following output: `Does the set contain even numbers? false`
  /// This is an O(n) operation, where n is the number of elements in the set.
  val forall: predicate: ('T -> bool) -> set: Set<'T> -> bool when 'T: comparison
  /// Computes the intersection of the two sets.
  /// set1: The first input set.
  /// set2: The second input set.
  /// Returns: The intersection of `set1` and `set2`.
  /// Example:
  /// let set1 = Set.empty.Add(1).Add(2).Add(3)
  /// let set2 = Set.empty.Add(2).Add(3).Add(4)
  /// printfn $"The intersection of {set1} and {set2} is {Set.intersect set1 set2}"
  /// The sample evaluates to the following output: `The intersection of set [1; 2; 3] and set [2; 3; 4] is set [2; 3]`
  /// This is an O(m log n) operation, where m is the number of elements in the first set and n is the number of elements in the second set.
  val intersect: set1: Set<'T> -> set2: Set<'T> -> Set<'T> when 'T: comparison
  /// Computes the intersection of a sequence of sets. The sequence must be non-empty.
  /// sets: The sequence of sets to intersect.
  /// Returns: The intersection of the input sets.
  /// Example:
  /// let headersByFile = seq{
  /// yield [ "id"; "name"; "date"; "color" ]
  /// yield [ "id"; "age"; "date" ]
  /// yield [ "id"; "sex"; "date"; "animal" ]
  /// }
  /// headersByFile
  /// |> Seq.map Set.ofList
  /// |> Set.intersectMany
  /// |> printfn "The intersection of %A is %A" headersByFile
  /// The sample evaluates to the following output: `The intersection of seq
  /// [["id"; "name"; "date"; "color"]; ["id"; "age"; "date"];
  /// ["id"; "sex"; "date"; "animal"]] is set ["date"; "id"]`
  /// This is an O((k-1) * m log n) operation, where k is the number of sets in the sequence, m is the size of each set, and n is the size of the accumulated intersection.
  val intersectMany: sets: Set<'T> seq -> Set<'T> when 'T: comparison
  /// Returns "true" if the set is empty.
  /// set: The input set.
  /// Returns: True if `set` is empty.
  /// Example:
  /// let set = Set.empty.Add(2).Add(3)
  /// printfn $"Is the set empty? {set.IsEmpty}"
  /// The sample evaluates to the following output: `Is the set empty? false`
  /// This is an O(1) operation.
  val isEmpty: set: Set<'T> -> bool when 'T: comparison
  /// Evaluates to "true" if all elements of the first set are in the second, and at least
  /// one element of the second is not in the first.
  /// set1: The potential subset.
  /// set2: The set to test against.
  /// Returns: True if `set1` is a proper subset of `set2`.
  /// Example:
  /// let set1 = Set.empty.Add(1).Add(2).Add(3)
  /// let set2 = Set.empty.Add(1).Add(2).Add(3).Add(4)
  /// printfn $"Is {set1} a proper subset of {set2}? {Set.isProperSubset set1 set2}"
  /// The sample evaluates to the following output: `Is set [1; 2; 3] a proper subset of set [1; 2; 3; 4]? true`
  /// This is an O(m log n) operation, where m is the number of elements in `set1` and n is the number of elements in `set2`.
  val isProperSubset: set1: Set<'T> -> set2: Set<'T> -> bool when 'T: comparison
  /// Evaluates to "true" if all elements of the second set are in the first, and at least
  /// one element of the first is not in the second.
  /// set1: The potential superset.
  /// set2: The set to test against.
  /// Returns: True if `set1` is a proper superset of `set2`.
  /// Example:
  /// let set1 = Set.empty.Add(1).Add(2).Add(3)
  /// let set2 = Set.empty.Add(1).Add(2).Add(3).Add(4)
  /// printfn $"Is {set1} a proper superset of {set2}? {Set.isProperSuperset set1 set2}"
  /// The sample evaluates to the following output: `Is set [1; 2; 3] a proper superset of set [1; 2; 3; 4]? false`
  /// This is an O(m log n) operation, where m is the number of elements in `set2` and n is the number of elements in `set1`.
  val isProperSuperset: set1: Set<'T> -> set2: Set<'T> -> bool when 'T: comparison
  /// Evaluates to "true" if all elements of the first set are in the second
  /// set1: The potential subset.
  /// set2: The set to test against.
  /// Returns: True if `set1` is a subset of `set2`.
  /// Example:
  /// let set1 = Set.empty.Add(1).Add(2).Add(3)
  /// let set2 = Set.empty.Add(1).Add(2).Add(3).Add(4)
  /// printfn $"Is {set1} a subset of {set2}? {Set.isSubset set1 set2}"
  /// The sample evaluates to the following output: `Is set [1; 2; 3] a subset of set [1; 2; 3; 4]? true`
  /// This is an O(m log n) operation, where m is the number of elements in `set1` and n is the number of elements in `set2`.
  val isSubset: set1: Set<'T> -> set2: Set<'T> -> bool when 'T: comparison
  /// Evaluates to "true" if all elements of the second set are in the first.
  /// set1: The potential superset.
  /// set2: The set to test against.
  /// Returns: True if `set1` is a superset of `set2`.
  /// Example:
  /// let set1 = Set.empty.Add(1).Add(2).Add(3)
  /// let set2 = Set.empty.Add(1).Add(2).Add(3).Add(4)
  /// printfn $"Is {set1} a superset of {set2}? {Set.isSuperset set1 set2}"
  /// The sample evaluates to the following output: `Is set [1; 2; 3] a superset of set [1; 2; 3; 4]? false`
  /// This is an O(m log n) operation, where m is the number of elements in `set2` and n is the number of elements in `set1`.
  val isSuperset: set1: Set<'T> -> set2: Set<'T> -> bool when 'T: comparison
  /// Applies the given function to each element of the set, in order according
  /// to the comparison function.
  /// action: The function to apply to each element.
  /// set: The input set.
  /// Example:
  /// let set = Set.empty.Add(1).Add(2).Add(3)
  /// Set.iter (fun x -> printfn $"The set contains {x}") set
  /// The sample evaluates to the following output: `
  /// The set contains 1
  /// The set contains 2
  /// The set contains 3`
  /// This is an O(n) operation, where n is the number of elements in the set.
  val iter: action: ('T -> unit) -> set: Set<'T> -> unit when 'T: comparison
  /// Returns a new collection containing the results of applying the
  /// given function to each element of the input set.
  /// mapping: The function to transform elements of the input set.
  /// set: The input set.
  /// Returns: A set containing the transformed elements.
  /// Example:
  /// let set = Set.empty.Add(1).Add(2).Add(3)
  /// printfn $"The set with doubled values is {Set.map (fun x -> x * 2) set}"
  /// The sample evaluates to the following output: `The set with doubled values is set [2; 4; 6]`
  /// This is an O(n log n) operation, where n is the number of elements in the set.
  val map: mapping: ('T -> 'U) -> set: Set<'T> -> Set<'U> when 'T: comparison and 'U: comparison
  /// Returns the highest element in the set according to the ordering being used for the set.
  /// set: The input set.
  /// Returns: The max value from the set.
  /// Example:
  /// let set = Set.empty.Add(1).Add(2).Add(3)
  /// printfn $"The min element of {set} is {Set.minElement set}"
  /// The sample evaluates to the following output: `The max element of set [1; 2; 3] is 3`
  /// This is an O(log n) operation, where n is the number of elements in the set.
  val maxElement: set: Set<'T> -> 'T when 'T: comparison
  /// Returns the lowest element in the set according to the ordering being used for the set.
  /// set: The input set.
  /// Returns: The min value from the set.
  /// Example:
  /// let set = Set.empty.Add(1).Add(2).Add(3)
  /// printfn $"The min element of {set} is {Set.minElement set}"
  /// The sample evaluates to the following output: `The min element of set [1; 2; 3] is 1`
  /// This is an O(log n) operation, where n is the number of elements in the set.
  val minElement: set: Set<'T> -> 'T when 'T: comparison
  /// Builds a set that contains the same elements as the given array.
  /// array: The input array.
  /// Returns: A set containing the elements of `array`.
  /// Example:
  /// let set = Set.ofArray [|1, 2, 3|]
  /// printfn $"The set is {set} and type is {set.GetType().Name}"
  /// The sample evaluates to the following output: `The set is set [(1, 2, 3)] and type is "FSharpSet`1"`
  /// This is an O(n log n) operation, where n is the number of elements in the array.
  val ofArray: array: 'T array -> Set<'T> when 'T: comparison
  /// Builds a set that contains the same elements as the given list.
  /// elements: The input list.
  /// Returns: A set containing the elements form the input list.
  /// Example:
  /// let set = Set.ofList [1, 2, 3]
  /// printfn $"The set is {set} and type is {set.GetType().Name}"
  /// The sample evaluates to the following output: `The set is set [(1, 2, 3)] and type is "FSharpSet`1"`
  /// This is an O(n log n) operation, where n is the number of elements in the list.
  val ofList: elements: 'T list -> Set<'T> when 'T: comparison
  /// Builds a new collection from the given enumerable object.
  /// elements: The input sequence.
  /// Returns: The set containing `elements`.
  /// Example:
  /// let set = Set.ofSeq [1, 2, 3]
  /// printfn $"The set is {set} and type is {set.GetType().Name}"
  /// The sample evaluates to the following output: `The set is set [(1, 2, 3)] and type is "FSharpSet`1"`
  /// This is an O(n log n) operation, where n is the number of elements in the sequence.
  val ofSeq: elements: 'T seq -> Set<'T> when 'T: comparison
  /// Splits the set into two sets containing the elements for which the given predicate
  /// returns true and false respectively.
  /// predicate: The function to test set elements.
  /// set: The input set.
  /// Returns: A pair of sets with the first containing the elements for which `predicate` returns
  /// true and the second containing the elements for which `predicate` returns false.
  /// Example:
  /// let set = Set.empty.Add(1).Add(2).Add(3).Add(4)
  /// printfn $"The set with even numbers is {Set.partition (fun x -> x % 2 = 0) set}"
  /// The sample evaluates to the following output: `The partitioned sets are: (set [2; 4], set [1; 3])`
  /// This is an O(n log n) operation, where n is the number of elements in the set.
  val partition: predicate: ('T -> bool) -> set: Set<'T> -> Set<'T> * Set<'T> when 'T: comparison
  /// Splits the set into two sets, by applying the given partitioning function
  /// to each element. Returns `Choice1Of2` elements in the first set and
  /// `Choice2Of2` elements in the second set.
  /// partitioner: The function to transform and classify each input element into one of two output types.
  /// set: The input set.
  /// Returns: A tuple of two sets. The first containing values from `Choice1Of2` results and the second
  /// containing values from `Choice2Of2` results.
  /// Example:
  /// let inputs = Set.ofList [1; 2; 3; 4; 5]
  /// let evens, odds =
  ///     inputs |> Set.partitionWith (fun x ->
  ///         if x % 2 = 0 then Choice1Of2 (x * 10)
  ///         else Choice2Of2 (string x))
  /// Evaluates `evens` to `set [20; 40]` and `odds` to `set ["1"; "3"; "5"]`.
  /// This is an O(n log n) operation, where n is the number of elements in the set.
  val partitionWith: partitioner: ('T -> Choice<'T1,'T2>) -> set: Set<'T> -> Set<'T1> * Set<'T2> when 'T: comparison and 'T1: comparison and 'T2: comparison
  /// Returns a new set with the given element removed. No exception is raised if
  /// the set doesn't contain the given element.
  /// value: The element to remove.
  /// set: The input set.
  /// Returns: The input set with `value` removed.
  /// Example:
  /// let set = Set.empty.Add(1).Add(2).Add(3)
  /// printfn $"The set without 1 is {Set.remove 1 set}"
  /// The sample evaluates to the following output: `The set without 1 is set [2; 3]`
  /// This is an O(log n) operation, where n is the number of elements in the set.
  val remove: value: 'T -> set: Set<'T> -> Set<'T> when 'T: comparison
  /// The set containing the given element.
  /// value: The value for the set to contain.
  /// Returns: The set containing `value`.
  /// Example:
  /// Set.singleton 7
  /// Evaluates to `set [ 7 ]`.
  /// This is an O(1) operation.
  val singleton: value: 'T -> Set<'T> when 'T: comparison
  /// Builds an array that contains the elements of the set in order.
  /// set: The input set.
  /// Returns: An ordered array of the elements of `set`.
  /// Example:
  /// let set = Set.empty.Add(1).Add(2).Add(3)
  /// let array = Set.toArray set
  /// printfn$ "The set is {set} and type is {array.GetType().Name}"
  /// The sample evaluates to the following output: `The set is [|1; 2; 3|] and type is System.Int32 array`
  /// This is an O(n) operation, where n is the number of elements in the set.
  val toArray: set: Set<'T> -> 'T array when 'T: comparison
  /// Builds a list that contains the elements of the set in order.
  /// set: The input set.
  /// Returns: An ordered list of the elements of `set`.
  /// Example:
  /// let set = Set.empty.Add(1).Add(2).Add(3)
  /// let list = Set.toList set
  /// printfn $"The set is {list} and type is {list.GetType().Name}"
  /// The sample evaluates to the following output: `The set is [1; 2; 3] and type is "FSharpList`1"`
  /// This is an O(n) operation, where n is the number of elements in the set.
  val toList: set: Set<'T> -> 'T list when 'T: comparison
  /// Returns an ordered view of the collection as an enumerable object.
  /// set: The input set.
  /// Returns: An ordered sequence of the elements of `set`.
  /// Example:
  /// let set = Set.empty.Add(1).Add(2).Add(3)
  /// let seq = Set.toSeq set
  /// printfn $"The set is {set} and type is {seq.GetType().Name}"
  /// The sample evaluates to the following output: `he set is set [1; 2; 3] and type is Microsoft.FSharp.Collections.FSharpSet`1[System.Int32]`
  /// This is an O(1) operation.
  val toSeq: set: Set<'T> -> 'T seq when 'T: comparison
  /// Computes the union of the two sets.
  /// set1: The first input set.
  /// set2: The second input set.
  /// Returns: The union of `set1` and `set2`.
  /// Example:
  /// let set1 = Set.empty.Add(1).Add(2).Add(3)
  /// let set2 = Set.empty.Add(2).Add(3).Add(4)
  /// printfn $"The union of {set1} and {set2} is {(Set.union set1 set2)}"
  /// The sample evaluates to the following output: `The union of set [1; 2; 3] and set [2; 3; 4] is set [1; 2; 3; 4]`
  /// This is an O(m log n) operation, where m is the number of elements in the first set and n is the number of elements in the second set.
  val union: set1: Set<'T> -> set2: Set<'T> -> Set<'T> when 'T: comparison
  /// Computes the union of a sequence of sets.
  /// sets: The sequence of sets to union.
  /// Returns: The union of the input sets.
  /// Example:
  /// let headersByFile = seq{
  /// yield [ "id"; "name"; "date"; "color" ]
  /// yield [ "id"; "age"; "date" ]
  /// yield [ "id"; "sex"; "date"; "animal" ]
  /// }
  /// headersByFile
  /// |> Seq.map Set.ofList
  /// |> Set.intersectMany
  /// |> printfn "The intersection of %A is %A" headersByFile
  /// The sample evaluates to the following output: `The union of seq
  /// [["id"; "name"; "date"; "color"]; ["id"; "age"; "date"];
  /// ["id"; "sex"; "date"; "animal"]] is set ["age"; "animal"; "color"; "date"; "id"; "name"; "sex"]`
  /// This is an O(k * m log n) operation, where k is the number of sets in the sequence, m is the average size of each set, and n is the size of the accumulated union.
  val unionMany: sets: Set<'T> seq -> Set<'T> when 'T: comparison

```

### Microsoft.FSharp.Collections.MapModule

```fsharp
namespace Microsoft.FSharp.Collections
/// Contains operations for working with values of type `Microsoft.FSharp.Collections.FSharpMap`2`.
[<CompilationRepresentation (enum<CompilationRepresentationFlags> (4)); RequireQualifiedAccess>]
module Map =
  /// Returns a new map with the binding added to the given map.
  /// If a binding with the given key already exists in the input map, the existing binding is replaced by the new binding in the result map.
  /// key: The input key.
  /// value: The input value.
  /// table: The input map.
  /// Returns: The resulting map.
  /// Maps are represented as binary trees so this is an O(log n) operation, where n is the number of bindings in the map.
  /// Example:
  /// let input = Map [ (1, "a"); (2, "b") ]
  /// input |> Map.add 3 "c" // evaluates to map [(1, "a"); (2, "b"); (3, "c")]
  /// input |> Map.add 2 "aa" // evaluates to map [(1, "a"); (2, "aa")]
  val add: key: 'Key -> value: 'T -> table: Map<'Key,'T> -> Map<'Key,'T> when 'Key: comparison
  /// Returns a new map with the value stored under key changed according to f.
  /// key: The input key.
  /// f: The change function.
  /// table: The input map.
  /// Returns: The resulting map.
  /// Maps are represented as binary trees so this is an O(log n) operation, where n is the number of bindings in the map.
  /// Example:
  /// let input = Map [ (1, "a"); (2, "b") ]
  /// input |> Map.change 1 (fun x ->
  ///     match x with
  ///     | Some s -> Some (s + "z")
  ///     | None -> None
  /// ) // evaluates to map [(1, "az"); (2, "b")]
  val change: key: 'Key -> f: ('T option -> 'T option) -> table: Map<'Key,'T> -> Map<'Key,'T> when 'Key: comparison
  /// Tests if an element is in the domain of the map.
  /// key: The input key.
  /// table: The input map.
  /// Returns: True if the map contains the key.
  /// Maps are represented as binary trees so this is an O(log n) operation, where n is the number of bindings in the map.
  /// Example:
  /// let sample = Map [ (1, "a"); (2, "b") ]
  /// sample |> Map.containsKey 1 // evaluates to true
  /// sample |> Map.containsKey 3 // evaluates to false
  val containsKey: key: 'Key -> table: Map<'Key,'T> -> bool when 'Key: comparison
  /// The number of bindings in the map.
  /// This is an O(n) operation, where n is the number of bindings in the map.
  /// Example:
  /// let sample = Map [ (1, "a"); (2, "b") ]
  /// sample |> Map.count // evaluates to 2
  /// This is an O(n) operation, where n is the number of bindings in the map.
  val count: table: Map<'Key,'T> -> int when 'Key: comparison
  /// The empty map.
  /// This is an O(1) operation.
  /// Example:
  /// let emptyMap = Map.empty<int, string>
  [<GeneralizableValue; CompiledName ("Empty")>]
  val empty<'Key,'T when 'Key: comparison> : Map<'Key,'T> when 'Key: comparison
  /// Returns true if the given predicate returns true for one of the
  /// bindings in the map.
  /// predicate: The function to test the input elements.
  /// table: The input map.
  /// Returns: True if the predicate returns true for one of the key/value pairs.
  /// This is an O(n) operation in the worst case, where n is the number of bindings in the map.
  /// Example:
  /// let sample = Map [ (1, "a"); (2, "b") ]
  /// sample |> Map.exists (fun n s -> n = s.Length) // evaluates to true
  /// sample |> Map.exists (fun n s -> n < s.Length) // evaluates to false
  val exists: predicate: ('Key -> 'T -> bool) -> table: Map<'Key,'T> -> bool when 'Key: comparison
  /// Builds a new map containing only the bindings for which the given predicate returns 'true'.
  /// predicate: The function to test the key/value pairs.
  /// table: The input map.
  /// Returns: The filtered map.
  /// This is an O(n log n) operation, where n is the number of bindings in the map.
  /// Example:
  /// let sample = Map [ (1, "a"); (2, "b") ]
  /// sample |> Map.filter (fun n s -> n = s.Length) // evaluates to map [(1, "a")]
  val filter: predicate: ('Key -> 'T -> bool) -> table: Map<'Key,'T> -> Map<'Key,'T> when 'Key: comparison
  /// Lookup an element in the map, raising `KeyNotFoundException` if no binding
  /// exists in the map.
  /// key: The input key.
  /// table: The input map.
  /// Raises System.Collections.Generic.KeyNotFoundException: Thrown when the key does not exist in the map.
  /// Returns: The value mapped to the given key.
  /// Maps are represented as binary trees so this is an O(log n) operation, where n is the number of bindings in the map.
  /// Example:
  /// let sample = Map [ (1, "a"); (2, "b") ]
  /// sample |> Map.find 1 // evaluates to "a"
  /// sample |> Map.find 3 // throws KeyNotFoundException
  val find: key: 'Key -> table: Map<'Key,'T> -> 'T when 'Key: comparison
  /// Evaluates the function on each mapping in the collection. Returns the key for the first mapping
  /// where the function returns 'true'. Raise `KeyNotFoundException` if no such element exists.
  /// predicate: The function to test the input elements.
  /// table: The input map.
  /// Raises System.Collections.Generic.KeyNotFoundException: Thrown if the key does not exist in the map.
  /// Returns: The first key for which the predicate evaluates true.
  /// This is an O(n) operation in the worst case, where n is the number of bindings in the map.
  /// Example:
  /// let sample = Map [ (1, "a"); (2, "b") ]
  /// sample |> Map.findKey (fun n s -> n = s.Length) // evaluates to 1
  /// sample |> Map.findKey (fun n s -> n < s.Length) // throws KeyNotFoundException
  val findKey: predicate: ('Key -> 'T -> bool) -> table: Map<'Key,'T> -> 'Key when 'Key: comparison
  /// Folds over the bindings in the map
  /// folder: The function to update the state given the input key/value pairs.
  /// state: The initial state.
  /// table: The input map.
  /// Returns: The final state value.
  /// This is an O(n) operation, where n is the number of bindings in the map.
  /// Example:
  /// let sample = Map [ (1, "a"); (2, "b") ]
  /// ("initial", sample) ||> Map.fold (fun state n s -> sprintf "%s %i %s" state n s)
  /// Evaluates to `"initial 1 a 2 b"`.
  val fold<'Key,'T,'State when 'Key: comparison> : folder: ('State -> 'Key -> 'T -> 'State) -> state: 'State -> table: Map<'Key,'T> -> 'State when 'Key: comparison
  /// Folds over the bindings in the map.
  /// folder: The function to update the state given the input key/value pairs.
  /// table: The input map.
  /// state: The initial state.
  /// Returns: The final state value.
  /// This is an O(n) operation, where n is the number of bindings in the map.
  /// Example:
  /// let sample = Map [ (1, "a"); (2, "b") ]
  /// (sample, "initial") ||> Map.foldBack (fun n s state -> sprintf "%i %s %s" n s state)
  /// Evaluates to `"1 a 2 b initial"`
  val foldBack: folder: ('Key -> 'T -> 'State -> 'State) -> table: Map<'Key,'T> -> state: 'State -> 'State when 'Key: comparison
  /// Returns true if the given predicate returns true for all of the
  /// bindings in the map.
  /// predicate: The function to test the input elements.
  /// table: The input map.
  /// Returns: True if the predicate evaluates to true for all of the bindings in the map.
  /// This is an O(n) operation, where n is the number of bindings in the map.
  /// Example:
  /// let sample = Map [ (1, "a"); (2, "b") ]
  /// sample |> Map.forall (fun n s -> n >= s.Length) // evaluates to true
  /// sample |> Map.forall (fun n s -> n = s.Length)  // evaluates to false
  val forall: predicate: ('Key -> 'T -> bool) -> table: Map<'Key,'T> -> bool when 'Key: comparison
  /// Is the map empty?
  /// table: The input map.
  /// Returns: True if the map is empty.
  /// This is an O(1) operation.
  /// Example:
  /// let emptyMap = Map.empty<int, string>
  /// emptyMap |> Map.isEmpty  // evaluates to true
  /// let notEmptyMap = Map [ (1, "a"); (2, "b") ]
  /// emptyMap |> Map.isEmpty // evaluates to false
  val isEmpty: table: Map<'Key,'T> -> bool when 'Key: comparison
  /// Applies the given function to each binding in the dictionary
  /// action: The function to apply to each key/value pair.
  /// table: The input map.
  /// This is an O(n) operation, where n is the number of bindings in the map.
  /// Example:
  /// let sample = Map [ (1, "a"); (2, "b") ]
  /// sample |> Map.iter (fun n s -> printf "%i %s " n s)
  /// Prints `"1 a 2 b "`.
  val iter: action: ('Key -> 'T -> unit) -> table: Map<'Key,'T> -> unit when 'Key: comparison
  /// The keys in the map.
  /// The sequence will be ordered by the keys of the map.
  /// This is an O(n) operation, where n is the number of bindings in the map.
  /// Example:
  /// let sample = Map [ (1, "a"); (2, "b") ]
  /// sample |> Map.keys // evaluates to seq [1; 2]
  val keys: table: Map<'Key,'T> -> System.Collections.Generic.ICollection<'Key> when 'Key: comparison
  /// Builds a new collection whose elements are the results of applying the given function
  /// to each of the elements of the collection. The key passed to the
  /// function indicates the key of element being transformed.
  /// mapping: The function to transform the key/value pairs.
  /// table: The input map.
  /// Returns: The resulting map of keys and transformed values.
  /// This is an O(n) operation, creating a new map with the same keys.
  /// Example:
  /// let sample = Map [ (1, "a"); (2, "b") ]
  /// sample |> Map.map (fun n s -> sprintf "%i %s" n s) // evaluates to map [(1, "1 a"); (2, "2 b")]
  val map: mapping: ('Key -> 'T -> 'U) -> table: Map<'Key,'T> -> Map<'Key,'U> when 'Key: comparison
  /// Returns binding for the largest key in the map.
  /// Raise `KeyNotFoundException` when map is empty.
  /// table: The input map.
  /// Raises System.Collections.Generic.KeyNotFoundException: Thrown if the map is empty.
  /// This is an O(log n) operation, where n is the number of bindings in the map.
  /// Example:
  /// let sample = Map [ (1, "a"); (2, "b") ]
  /// sample |> Map.maxKeyValue // evaluates to (2, "b")
  val maxKeyValue: table: Map<'Key,'T> -> 'Key * 'T when 'Key: comparison
  /// Returns binding for the smallest key in the map.
  /// Raise `KeyNotFoundException` when map is empty.
  /// table: The input map.
  /// Raises System.Collections.Generic.KeyNotFoundException: Thrown if the map is empty.
  /// This is an O(log n) operation, where n is the number of bindings in the map.
  /// Example:
  /// let sample = Map [ (1, "a"); (2, "b") ]
  /// sample |> Map.minKeyValue // evaluates to (1, "a")
  val minKeyValue: table: Map<'Key,'T> -> 'Key * 'T when 'Key: comparison
  /// Returns a new map made from the given bindings.
  /// elements: The input array of key/value pairs.
  /// Returns: The resulting map.
  /// This is an O(n log n) operation, where n is the length of the array.
  /// Example:
  /// let input = [| (1, "a"); (2, "b") |]
  /// input |> Map.ofArray // evaluates to map [(1, "a"); (2, "b")]
  val ofArray: elements: ('Key * 'T) array -> Map<'Key,'T> when 'Key: comparison
  /// Returns a new map made from the given bindings.
  /// elements: The input list of key/value pairs.
  /// Returns: The resulting map.
  /// This is an O(n log n) operation, where n is the length of the list.
  /// Example:
  /// let input = [ (1, "a"); (2, "b") ]
  /// input |> Map.ofList // evaluates to map [(1, "a"); (2, "b")]
  val ofList: elements: ('Key * 'T) list -> Map<'Key,'T> when 'Key: comparison
  /// Returns a new map made from the given bindings.
  /// elements: The input sequence of key/value pairs.
  /// Returns: The resulting map.
  /// This is an O(n log n) operation, where n is the number of elements in the sequence.
  /// Example:
  /// let input = seq { (1, "a"); (2, "b") }
  /// input |> Map.ofSeq // evaluates to map [(1, "a"); (2, "b")]
  val ofSeq: elements: ('Key * 'T) seq -> Map<'Key,'T> when 'Key: comparison
  /// Builds two new maps, one containing the bindings for which the given predicate returns 'true',
  /// and the other the remaining bindings.
  /// predicate: The function to test the input elements.
  /// table: The input map.
  /// Returns: A pair of maps in which the first contains the elements for which the predicate returned true
  /// and the second containing the elements for which the predicated returned false.
  /// This is an O(n log n) operation, where n is the number of bindings in the map.
  /// Example:
  /// let sample = Map [ (1, "a"); (2, "b") ]
  /// sample |> Map.partition (fun n s -> n = s.Length) // evaluates to (map [(1, "a")], map [(2, "b")])
  val partition: predicate: ('Key -> 'T -> bool) -> table: Map<'Key,'T> -> Map<'Key,'T> * Map<'Key,'T> when 'Key: comparison
  /// Searches the map looking for the first element where the given function returns a `Some` value.
  /// Raise `KeyNotFoundException` if no such element exists.
  /// chooser: The function to generate options from the key/value pairs.
  /// table: The input map.
  /// Raises System.Collections.Generic.KeyNotFoundException: Thrown if no element returns a `Some`
  /// value when evaluated by the chooser function
  /// Returns: The first result.
  /// This is an O(n) operation in the worst case, where n is the number of bindings in the map.
  /// Example:
  /// let sample = Map [ (1, "a"); (2, "b"); (10, "ccc"); (20, "ddd") ]
  /// sample |> Map.pick (fun n s -> if n > 5 && s.Length > 2 then Some s else None)
  /// Evaluates to `"ccc"`
  /// Example:
  /// let sample = Map [ (1, "a"); (2, "b"); (10, "ccc"); (20, "ddd") ]
  /// sample |> Map.pick (fun n s -> if n > 5 && s.Length > 4 then Some s else None)
  /// Raises `KeyNotFoundException`
  val pick: chooser: ('Key -> 'T -> 'U option) -> table: Map<'Key,'T> -> 'U when 'Key: comparison
  /// Removes an element from the domain of the map. No exception is raised if the element is not present.
  /// key: The input key.
  /// table: The input map.
  /// Returns: The resulting map.
  /// Maps are represented as binary trees so this is an O(log n) operation, where n is the number of bindings in the map.
  /// Example:
  /// let sample = Map [ (1, "a"); (2, "b") ]
  /// sample |> Map.remove 1 // evaluates to map [(2, "b")]
  /// sample |> Map.remove 3 // equal to sample
  val remove: key: 'Key -> table: Map<'Key,'T> -> Map<'Key,'T> when 'Key: comparison
  /// Returns an array of all key-value pairs in the mapping.
  /// The array will be ordered by the keys of the map.
  /// table: The input map.
  /// Returns: The array of key/value pairs.
  /// This is an O(n) operation, where n is the number of bindings in the map.
  /// Example:
  /// let input = Map [ (1, "a"); (2, "b") ]
  /// input |> Map.toArray // evaluates to [|(1, "a"); (2, "b")|]
  val toArray: table: Map<'Key,'T> -> ('Key * 'T) array when 'Key: comparison
  /// Returns a list of all key-value pairs in the mapping.
  /// The list will be ordered by the keys of the map.
  /// table: The input map.
  /// Returns: The list of key/value pairs.
  /// This is an O(n) operation, where n is the number of bindings in the map.
  /// Example:
  /// let input = Map [ (1, "a"); (2, "b") ]
  /// input |> Map.toList // evaluates to [(1, "a"); (2, "b")]
  val toList: table: Map<'Key,'T> -> ('Key * 'T) list when 'Key: comparison
  /// Views the collection as an enumerable sequence of pairs.
  /// The sequence will be ordered by the keys of the map.
  /// table: The input map.
  /// Returns: The sequence of key/value pairs.
  /// This is an O(n) operation, where n is the number of bindings in the map.
  /// Example:
  /// let input = Map [ (1, "a"); (2, "b") ]
  /// input |> Map.toSeq // evaluates to seq [(1, "a"); (2, "b")]
  val toSeq: table: Map<'Key,'T> -> ('Key * 'T) seq when 'Key: comparison
  /// Lookup an element in the map, returning a `Some` value if the element is in the domain
  /// of the map and `None` if not.
  /// key: The input key.
  /// table: The input map.
  /// Returns: The found `Some` value or `None`.
  /// Maps are represented as binary trees so this is an O(log n) operation, where n is the number of bindings in the map.
  /// Example:
  /// let sample = Map [ (1, "a"); (2, "b") ]
  /// sample |> Map.tryFind 1 // evaluates to Some "a"
  /// sample |> Map.tryFind 3 // evaluates to None
  val tryFind: key: 'Key -> table: Map<'Key,'T> -> 'T option when 'Key: comparison
  /// Returns the key of the first mapping in the collection that satisfies the given predicate.
  /// Returns 'None' if no such element exists.
  /// predicate: The function to test the input elements.
  /// table: The input map.
  /// Returns: The first key for which the predicate returns true or None if the predicate evaluates to false for each key/value pair.
  /// This is an O(n) operation in the worst case, where n is the number of bindings in the map.
  /// Example:
  /// let sample = Map [ (1, "a"); (2, "b") ]
  /// sample |> Map.tryFindKey (fun n s -> n = s.Length) // evaluates to Some 1
  /// sample |> Map.tryFindKey (fun n s -> n < s.Length) // evaluates to None
  val tryFindKey: predicate: ('Key -> 'T -> bool) -> table: Map<'Key,'T> -> 'Key option when 'Key: comparison
  /// Searches the map looking for the first element where the given function returns a `Some` value.
  /// chooser: The function to generate options from the key/value pairs.
  /// table: The input map.
  /// Returns: The first result.
  /// This is an O(n) operation in the worst case, where n is the number of bindings in the map.
  /// Example:
  /// let sample = Map [ (1, "a"); (2, "b"); (10, "ccc"); (20, "ddd") ]
  /// sample |> Map.tryPick (fun n s -> if n > 5 && s.Length > 2 then Some s else None)
  /// Evaluates to `Some "ccc"`.
  /// Example:
  /// let sample = Map [ (1, "a"); (2, "b"); (10, "ccc"); (20, "ddd") ]
  /// sample |> Map.tryPick (fun n s -> if n > 5 && s.Length > 4 then Some s else None)
  /// Evaluates to `None`.
  val tryPick: chooser: ('Key -> 'T -> 'U option) -> table: Map<'Key,'T> -> 'U option when 'Key: comparison
  /// The values in the map, including the duplicates.
  /// The sequence will be ordered by the keys of the map.
  /// This is an O(n) operation, where n is the number of bindings in the map.
  /// Example:
  /// let sample = Map [ (1, "a"); (2, "b") ]
  /// sample |> Map.values // evaluates to seq ["a"; "b"]
  val values: table: Map<'Key,'T> -> System.Collections.Generic.ICollection<'T> when 'Key: comparison

```
