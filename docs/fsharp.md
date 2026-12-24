# The F# language and FSharp.Core 10.1

Source: https://github.com/dotnet/docs at 614ef6a1052b01e4e81a1b110b114eba76548fc4. License: CC BY 4.0, Microsoft and contributors.

## Guide

# Functions

Functions are the fundamental unit of program execution in any programming language. As in other languages, an F# function has a name, can have parameters and take arguments, and has a body. F# also supports functional programming constructs such as treating functions as values, using unnamed functions in expressions, composition of functions to form new functions, curried functions, and the implicit definition of functions by way of the partial application of function arguments.

You define functions by using the `let` keyword, or, if the function is recursive, the `let rec` keyword combination.

## Syntax

```fsharp
// Non-recursive function definition.
let [inline] function-name parameter-list [: return-type ] = function-body
// Recursive function definition.
let rec function-name parameter-list = recursive-function-body
```

## Remarks

The *function-name* is an identifier that represents the function. The *parameter-list* consists of successive parameters that are separated by spaces. You can specify an explicit type for each parameter, as described in the Parameters section. If you do not specify a specific argument type, the compiler attempts to infer the type from the function body. The *function-body* consists of an expression. The expression that makes up the function body is typically a compound expression consisting of a number of expressions that culminate in a final expression that is the return value. The *return-type* is a colon followed by a type and is optional. If you do not specify the type of the return value explicitly, the compiler determines the return type from the final expression.

A simple function definition resembles the following:

```fsharp
let f x = x + 1
```

In the previous example, the function name is `f`, the argument is `x`, which has type `int`, the function body is `x + 1`, and the return value is of type `int`.

Functions can be marked `inline`. For information about `inline`, see Inline Functions.

## Scope

At any level of scope other than module scope, it is not an error to reuse a value or function name. If you reuse a name, the name declared later shadows the name declared earlier. However, at the top level scope in a module, names must be unique. For example, the following code produces an error when it appears at module scope, but not when it appears inside a function:

```fsharp
let list1 = [ 1; 2; 3 ]
// Error: duplicate definition.
let list1 = []

let function1 () =
    let list1 = [ 1; 2; 3 ]
    let list1 = []
    list1
```

But the following code is acceptable at any level of scope:

```fsharp
let list1 = [ 1; 2; 3 ]

let sumPlus x =
    // OK: inner list1 hides the outer list1.
    let list1 = [ 1; 5; 10 ]
    x + List.sum list1
```

### Parameters

Names of parameters are listed after the function name. You can specify a type for a parameter, as shown in the following example:

```fsharp
let f (x: int) = x + 1
```

If you specify a type, it follows the name of the parameter and is separated from the name by a colon. If you omit the type for the parameter, the parameter type is inferred by the compiler. For example, in the following function definition, the argument `x` is inferred to be of type `int` because 1 is of type `int`.

```fsharp
let f x = x + 1
```

However, the compiler will attempt to make the function as generic as possible. For example, note the following code:

```fsharp
let f x = (x, x)
```

The function creates a tuple from one argument of any type. Because the type is not specified, the function can be used with any argument type. For more information, see Automatic Generalization.

## Function Bodies

A function body can contain definitions of local variables and functions. Such variables and functions are in scope in the body of the current function but not outside it. You must use indentation to indicate that a definition is in a function body, as shown in the following example:

```fsharp
let cylinderVolume radius length =
    // Define a local value pi.
    let pi = 3.14159
    length * pi * radius * radius
```

For more information, see Code Formatting Guidelines and Verbose Syntax.

## Return Values

The compiler uses the final expression in a function body to determine the return value and type. The compiler might infer the type of the final expression from previous expressions. In the function `cylinderVolume`, shown in the previous section, the type of `pi` is determined from the type of the literal `3.14159` to be `float`. The compiler uses the type of `pi` to determine the type of the expression `length * pi * radius * radius` to be `float`. Therefore, the overall return type of the function is `float`.

To specify the return type explicitly, write the code as follows:

```fsharp
let cylinderVolume radius length : float =
    // Define a local value pi.
    let pi = 3.14159
    length * pi * radius * radius
```

As the code is written above, the compiler applies **float** to the entire function; if you mean to apply it to the parameter types as well, use the following code:

```fsharp
let cylinderVolume (radius: float) (length: float) : float
```

## Calling a Function

You call functions by specifying the function name followed by a space and then any arguments separated by spaces. For example, to call the function **cylinderVolume** and assign the result to the value **vol**, you write the following code:

```fsharp
let vol = cylinderVolume 2.0 3.0
```

## Partial Application of Arguments

If you supply fewer than the specified number of arguments, you create a new function that expects the remaining arguments. This method of handling arguments is referred to as *currying* and is a characteristic of functional programming languages like F#. For example, suppose you are working with two sizes of pipe: one has a radius of **2.0** and the other has a radius of **3.0**. You could create functions that determine the volume of pipe as follows:

```fsharp
let smallPipeRadius = 2.0
let bigPipeRadius = 3.0

// These define functions that take the length as a remaining
// argument:

let smallPipeVolume = cylinderVolume smallPipeRadius
let bigPipeVolume = cylinderVolume bigPipeRadius
```

You would then supply the final argument as needed for various lengths of pipe of the two different sizes:

```fsharp
let length1 = 30.0
let length2 = 40.0
let smallPipeVol1 = smallPipeVolume length1
let smallPipeVol2 = smallPipeVolume length2
let bigPipeVol1 = bigPipeVolume length1
let bigPipeVol2 = bigPipeVolume length2
```

## Recursive Functions

*Recursive functions* are functions that call themselves. They require that you specify the **rec** keyword following the **let** keyword. Invoke the recursive function from within the body of the function just as you would invoke any function call. The following recursive function computes the *n*<sup>th</sup> Fibonacci number. The Fibonacci number sequence has been known since antiquity and is a sequence in which each successive number is the sum of the previous two numbers in the sequence.

```fsharp
let rec fib n =
    if n < 2 then 1 else fib (n - 1) + fib (n - 2)
```

Some recursive functions might overflow the program stack or perform inefficiently if you do not write them with care and with awareness of special techniques, such as the use of tail recursion, accumulators, and continuations.

## Function Values

In F#, all functions are considered values; in fact, they are known as *function values*. Because functions are values, they can be used as arguments to other functions or in other contexts where values are used. Following is an example of a function that takes a function value as an argument:

```fsharp
let apply1 (transform: int -> int) y = transform y
```

You specify the type of a function value by using the `->` token. On the left side of this token is the type of the argument, and on the right side is the return value. In the previous example, `apply1` is a function that takes a function `transform` as an argument, where `transform` is a function that takes an integer and returns another integer. The following code shows how to use `apply1`:

```fsharp
let increment x = x + 1

let result1 = apply1 increment 100
```

The value of `result` will be 101 after the previous code runs.

Multiple arguments are separated by successive `->` tokens, as shown in the following example:

```fsharp
let apply2 (f: int -> int -> int) x y = f x y

let mul x y = x * y

let result2 = apply2 mul 10 20
```

The result is 200.

## Lambda Expressions

A *lambda expression* is an unnamed function. In the previous examples, instead of defining named functions **increment** and **mul**, you could use lambda expressions as follows:

```fsharp
let result3 = apply1 (fun x -> x + 1) 100

let result4 = apply2 (fun x y -> x * y) 10 20
```

You define lambda expressions by using the `fun` keyword. A lambda expression resembles a function definition, except that instead of the `=` token, the `->` token is used to separate the argument list from the function body. As in a regular function definition, the argument types can be inferred or specified explicitly, and the return type of the lambda expression is inferred from the type of the last expression in the body. For more information, see Lambda Expressions: The `fun` Keyword.

## Pipelines

The pipe operator `|>` is used extensively when processing data in F#. This operator allows you to establish "pipelines" of functions in a flexible manner. Pipelining enables function calls to be chained together as successive operations:

```fsharp
let result = 100 |> function1 |> function2
```

The following sample walks through how you can use these operators to build a simple functional pipeline:

```fsharp
/// Square the odd values of the input and add one, using F# pipe operators.
let squareAndAddOdd values =
    values |> List.filter (fun x -> x % 2 <> 0) |> List.map (fun x -> x * x + 1)

let numbers = [ 1; 2; 3; 4; 5 ]

let result = squareAndAddOdd numbers
```

The result is `[2; 10; 26]`. The previous sample uses list processing functions, demonstrating how functions can be used to process data when building pipelines. The pipeline operator itself is defined in the F# core library as follows:

```fsharp
let (|>) x f = f x
```

## Function composition

Functions in F# can be composed from other functions. The composition of two functions **function1** and **function2** is another function that represents the application of **function1** followed by the application of **function2**:

```fsharp
let function1 x = x + 1
let function2 x = x * 2
let h = function1 >> function2
let result5 = h 100
```

The result is 202.

The composition operator `>>` takes two functions and returns a function; by contrast, the pipeline operator `|>` takes a value and a function and returns a value. The following code example shows the difference between the pipeline and composition operators by showing the differences in the function signatures and usage.

```fsharp
// Function composition and pipeline operators compared.
let addOne x = x + 1
let timesTwo x = 2 * x

// Composition operator
// ( >> ) : ('T1 -> 'T2) -> ('T2 -> 'T3) -> 'T1 -> 'T3
let Compose2 = addOne >> timesTwo

// Backward composition operator
// ( << ) : ('T2 -> 'T3) -> ('T1 -> 'T2) -> 'T1 -> 'T3
let Compose1 = addOne << timesTwo

// Result is 5
let result1 = Compose1 2

// Result is 6
let result2 = Compose2 2

// Pipelining
// Pipeline operator
// ( |> ) : 'T1 -> ('T1 -> 'U) -> 'U
let Pipeline2 x = addOne x |> timesTwo

// Backward pipeline operator
// ( <| ) : ('T -> 'U) -> 'T -> 'U
let Pipeline1 x = addOne <| timesTwo x

// Result is 5
let result3 = Pipeline1 2

// Result is 6
let result4 = Pipeline2 2
```

## Overloading Functions

You can overload methods of a type but not functions. For more information, see Methods.

## See also

- Values
- F# Language Reference

# Recursive Functions: The rec Keyword

The `rec` keyword is used together with the `let` keyword to define a recursive function.

## Syntax

```fsharp
// Recursive function:
let rec function-name parameter-list =
    function-body

// Mutually recursive functions:
let rec function1-name parameter-list =
    function1-body

and function2-name parameter-list =
    function2-body
...
```

## Remarks

Recursive functions - functions that call themselves - are identified explicitly in the F# language with the `rec` keyword. The `rec` keyword makes the name of the `let` binding available in its body.

The following example shows a recursive function that computes the *n*<sup>th</sup> Fibonacci number using the mathematical definition.

```fsharp
let rec fib n =
    match n with
    | 0 | 1 -> n
    | n -> fib (n-1) + fib (n-2)
```

> Note:
> In practice, code like the previous sample is not ideal because it unnecessarily recomputes values that have already been computed. This is because it is not tail recursive, which is explained further in this article.

Methods are implicitly recursive within the type they are defined in, meaning there is no need to add the `rec` keyword. For example:

```fsharp
type MyClass() =
    member this.Fib(n) =
        match n with
        | 0 | 1 -> n
        | n -> this.Fib(n-1) + this.Fib(n-2)
```

`let` bindings within classes are not implicitly recursive, though. All `let`-bound functions require the `rec` keyword.

## Tail recursion

For some recursive functions, it is necessary to refactor a more "pure" definition to one that is [tail recursive](https://cs.stackexchange.com/questions/6230/what-is-tail-recursion). This prevents unnecessary recomputations. For example, the previous Fibonacci number generator can be rewritten like this:

```fsharp
let fib n =
    let rec loop acc1 acc2 n =
        match n with
        | 0 -> acc1
        | 1 -> acc2
        | _ ->
            loop acc2 (acc1 + acc2) (n - 1)
    loop 0 1 n
```

Generating a Fibonacci number is a great example of a "naive" algorithm that's mathematically pure but inefficient in practice. While this is a more complicated implementation, several aspects make it efficient in F# while still remaining recursively defined:

* A recursive inner function named `loop`, which is an idiomatic F# pattern.
* Two accumulator parameters, which pass accumulated values to recursive calls.
* A check on the value of `n` to return a specific accumulator.

If this example were written iteratively with a loop, the code would look similar with two different values accumulating numbers until a particular condition was met.

The reason why this is tail-recursive is because the recursive call does not need to save any values on the call stack. All intermediate values being calculated are accumulated via inputs to the inner function. This also allows the F# compiler to optimize the code to be just as fast as if you had written something like a `while` loop.

It's common to write F# code that recursively processes something with an inner and outer function, as the previous example shows. The inner function uses tail recursion, while the outer function has a better interface for callers.

Starting with F# 8.0, you can use the `TailCall` attribute to explicitly state your intention of defining a tail-recursive function to the compiler. The compiler will then warn you if your function makes non-tail recursive calls. You can use the attribute on methods and module-level functions.
For example, using it on the first `fib` definition:

```fsharp
[<TailCall>]
let rec fib n =
    match n with
    | 0 | 1 -> n
    | n -> fib (n-1) + fib (n-2)
```

would trigger compiler warnings about the two non-tail recursive calls.

## Mutually Recursive Functions

Sometimes functions are *mutually recursive*, meaning that calls form a circle, where one function calls another which in turn calls the first, with any number of calls in between. You must define such functions together in one `let` binding, using the `and` keyword to link them together.

The following example shows two mutually recursive functions.

```fsharp
let rec Even x = if x = 0 then true else Odd(x - 1)
and Odd x = if x = 0 then false else Even(x - 1)
```

## Recursive values

You can also define a `let`-bound value to be recursive. This is sometimes done for logging. With F# 5 and the `nameof` function, you can do this:

```fsharp
let rec nameDoubles = nameof nameDoubles + nameof nameDoubles
```

## See also

- Functions

# Inline Functions

*Inline functions* are functions that are integrated directly into the calling code.

## Using Inline Functions

When you use static type parameters, any functions that are parameterized by type parameters must be inline. This guarantees that the compiler can resolve these type parameters. When you use ordinary generic type parameters, there is no such restriction.

Other than enabling the use of member constraints, inline functions can be helpful in optimizing code. However, overuse of inline functions can cause your code to be less resistant to changes in compiler optimizations and the implementation of library functions. For this reason, you should avoid using inline functions for optimization unless you have tried all other optimization techniques. Making a function or method inline can sometimes improve performance, but that is not always the case. Therefore, you should also use performance measurements to verify that making any given function inline does in fact have a positive effect.

The `inline` modifier can be applied to functions at the top level, at the module level, or at the method level in a class.

The following code example illustrates an inline function at the top level, an inline instance method, and an inline static method.

```fsharp
let inline increment x = x + 1
type WrapInt32() =
    member inline this.incrementByOne(x) = x + 1
    static member inline Increment(x) = x + 1
```

## Inline Functions and Type Inference

The presence of `inline` affects type inference. This is because inline functions can have statically resolved type parameters, whereas non-inline functions cannot. The following code example shows a case where `inline` is helpful because you are using a function that has a statically resolved type parameter, the `float` conversion operator.

```fsharp
let inline printAsFloatingPoint number =
    printfn "%f" (float number)
```

Without the `inline` modifier, type inference forces the function to take a specific type, in this case `int`. But with the `inline` modifier, the function is also inferred to have a statically resolved type parameter. With the `inline` modifier, the type is inferred to be the following:

```fsharp
^a -> unit when ^a : (static member op_Explicit : ^a -> float)
```

This means that the function accepts any type that supports a conversion to **float**.

## InlineIfLambda

The F# compiler includes an optimizer that performs inlining of code. The `InlineIfLambda` attribute allows code to optionally indicate that, if an argument is determined to be a lambda function, then that argument should itself always be inlined at call sites. For more information, see [F# RFC FS-1098](https://github.com/fsharp/fslang-design/blob/main/FSharp-6.0/FS-1098-inline-if-lambda.md).

For example, consider the following `iterateTwice` function to traverse an array:

```fsharp
let inline iterateTwice ([<InlineIfLambda>] action) (array: 'T[]) =
    for i = 0 to array.Length-1 do
        action array[i]
    for i = 0 to array.Length-1 do
        action array[i]
```

If the call site is:

```fsharp
let arr = [| 1.. 100 |]
let mutable sum = 0
arr  |> iterateTwice (fun x ->
    sum <- sum + x)
```

Then after inlining and other optimizations, the code becomes:

```fsharp
let arr = [| 1..100 |]
let mutable sum = 0
for i = 0 to arr.Length - 1 do
    sum <- sum + arr[i]
for i = 0 to arr.Length - 1 do
    sum <- sum + arr[i]
```

This optimization is applied regardless of the size of the lambda expression involved. This feature can also be used to implement loop unrolling and similar transformations more reliably.

An opt-in warning (`/warnon:3517` or property `<WarnOn>3517</WarnOn>`) can be turned on to indicate places in your code where `InlineIfLambda` arguments are not bound to lambda expressions at call sites. In normal situations, this warning should not be enabled. However, in certain kinds of high-performance programming, it can be useful to ensure all code is inlined and flattened.

## Optimize curried callbacks

To avoid repeated arity adaptation when a callback can't be inlined, F# 11 supports `OptimizeClosureIfNotInlined` alongside `InlineIfLambda`:

```fsharp
let inline foldItems
    ([<InlineIfLambda; OptimizeClosureIfNotInlined>] folder)
    state
    (items: 'T[]) =
    let mutable total = state
    for item in items do
        total <- folder total item
    total
```

The function must be inline, both attributes must be present, and the callback must be curried with two through five arguments. A known lambda can inline; an opaque callback can be adapted once. This requires FSharp.Core 11 and compiler support, but doesn't guarantee zero allocations.

## Debug inline functions

To step into inline helpers, compile without optimization and retain debugging information. F# 11 prefers normal calls in these builds:

```fsharp
let inline addFee (fee: decimal) (amount: decimal) =
    let total = amount + fee
    total

let invoiceTotal = addFee 2m 40m
printfn "%M" invoiceTotal
// 42
```

In the [sample project](https://github.com/dotnet/docs/blob/main/docs/fsharp/language-reference/snippets/inline-functions/DebugInline.fsproj), set a breakpoint on `let total`, step into `addFee`, and inspect its arguments.

Optimized builds still inline by default. Some constructs, including resumable code and operations requiring static expansion, must inline even without optimization. Use `--always-inline` to request the older behavior.

## Inline extension constraints across libraries

F# 11.2 can use public extension members to satisfy SRTP requirements. See Extension members for SRTP constraints for language settings, scope, and library requirements.

## See also

- Functions
- Constraints
- Statically Resolved Type Parameters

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

# Tuples

A *tuple* is a grouping of unnamed but ordered values, possibly of different types.  Tuples can either be reference types or structs.

## Syntax

```fsharp
(element, ... , element)
struct(element, ... ,element )
```

## Remarks

Each *element* in the previous syntax can be any valid F# expression.

## Examples

Examples of tuples include pairs, triples, and so on, of the same or different types. Some examples are illustrated in the following code.

```fsharp
(1, 2)

// Triple of strings.
("one", "two", "three")

// Tuple of generic types.
(a, b)

// Tuple that has mixed types.
("one", 1, 2.0)

// Tuple of integer expressions.
(a + 1, b + 1)

// Struct Tuple of floats
struct (1.025f, 1.5f)
```

## Obtaining Individual Values

You can use pattern matching to access and assign names for tuple elements, as shown in the following code.

```fsharp
let print tuple1 =
   match tuple1 with
    | (a, b) -> printfn "Pair %A %A" a b
```

You can also deconstruct a tuple via pattern matching outside of a `match` expression via  `let` binding:

```fsharp
let (a, b) = (1, 2)

// Or as a struct
let struct (c, d) = struct (1, 2)
```

Or you can pattern match on tuples as inputs to functions:

```fsharp
let getDistance ((x1,y1): float*float) ((x2,y2): float*float) =
    // Note the ability to work on individual elements
    (x1*x2 - y1*y2)
    |> abs
    |> sqrt
```

If you need only one element of the tuple, the wildcard character (the underscore) can be used to avoid creating a new name for a value that you do not need.

```fsharp
let (a, _) = (1, 2)

```

Copying elements from a reference tuple into a struct tuple is also simple:

```fsharp
// Create a reference tuple
let (a, b) = (1, 2)

// Construct a struct tuple from it
let struct (c, d) = struct (a, b)
```

The functions `fst` and `snd` (reference tuples only) return the first and second elements of a tuple, respectively.

```fsharp
let c = fst (1, 2)
let d = snd (1, 2)
```

There is no built-in function that returns the third element of a triple, but you can easily write one as follows.

```fsharp
let third (_, _, c) = c
```

Generally, it is better to use pattern matching to access individual tuple elements.

## Using Tuples

Tuples provide a convenient way to return multiple values from a function, as shown in the following example. This example performs integer division and returns the rounded result of the operation as a first member of a tuple pair and the remainder as a second member of the pair.

```fsharp
let divRem a b =
   let x = a / b
   let y = a % b
   (x, y)
```

Tuples can also be used as function arguments when you want to avoid the implicit currying of function arguments that is implied by the usual function syntax.

```fsharp
let sumNoCurry (a, b) = a + b
```

The usual syntax for defining the function `let sum a b = a + b` enables you to define a function that is the partial application of the first argument of the function, as shown in the following code.

```fsharp
let sum a b = a + b

let addTen = sum 10
let result = addTen 95
// Result is 105.
```

Using a tuple as the parameter disables currying. For more information, see "Partial Application of Arguments" in Functions.

## Names of Tuple Types

When you write out the name of a type that is a tuple, you use the `*` symbol to separate elements. For a tuple that consists of an `int`, a `float`, and a `string`, such as `(10, 10.0, "ten")`, the type would be written as follows.

```fsharp
int * float * string
```

Note that outer parentheses are mandatory when creating a type alias for a struct tuple type.

```fsharp
type TupleAlias = string * float
type StructTupleAlias = (struct (string * float))
```

## Interoperation with C# Tuples

Tuples in C# are structs, and are equivalent to struct tuples in F#.  If you need to interoperate with C#, you must use struct tuples.

This is easy to do.  For example, imagine you have to pass a tuple to a C# class and then consume its result, which is also a tuple:

```csharp
namespace CSharpTupleInterop
{
    public static class Example
    {
        public static (int, int) AddOneToXAndY((int x, int y) a) =>
            (a.x + 1, a.y + 1);
    }
}
```

In your F# code, you can then pass a struct tuple as the parameter and consume the result as a struct tuple.

```fsharp
open TupleInterop

let struct (newX, newY) = Example.AddOneToXAndY(struct (1, 2))
// newX is now 2, and newY is now 3
```

### Converting between Reference Tuples and Struct Tuples

Because Reference Tuples and Struct Tuples have a completely different underlying representation, they are not implicitly convertible.  That is, code such as the following won't compile:

```fsharp
// Will not compile!
let (a, b) = struct (1, 2)

// Will not compile!
let struct (c, d) = (1, 2)

// Won't compile!
let f(t: struct(int*int)): int*int = t
```

You must pattern match on one tuple and construct the other with the constituent parts.  For example:

```fsharp
// Pattern match on the result.
let (a, b) = (1, 2)

// Construct a new tuple from the parts you pattern matched on.
let struct (c, d) = struct (a, b)
```

## Compiled Form of Reference Tuples

This section explains the form of tuples when they're compiled.  The information here isn't necessary to read unless you are targeting .NET Framework 3.5 or lower.

Tuples are compiled into objects of one of several generic types, all named `System.Tuple`, that are overloaded on the arity, or number of type parameters. Tuple types appear in this form when you view them from another language, such as C# or Visual Basic, or when you are using a tool that is not aware of F# constructs. The `Tuple` types were introduced in .NET Framework 4. If you are targeting an earlier version of .NET Framework, the compiler uses versions of `System.Tuple` from the 2.0 version of the F# Core Library. The types in this library are used only for applications that target the 2.0, 3.0, and 3.5 versions of .NET Framework. Type forwarding is used to ensure binary compatibility between .NET Framework 2.0 and .NET Framework 4 F# components.

### Compiled Form of Struct Tuples

Struct tuples (for example, `struct (x, y)`), are fundamentally different from reference tuples.  They are compiled into the `System.ValueTuple` type, overloaded by arity, or the number of type parameters.  They are equivalent to C# Tuples and Visual Basic Tuples, and interoperate bidirectionally.

## Tuple extensions for generic operations

To carry an audit trail alongside a calculation, F# 11.2 supports tuple extension operators. With the composition adapters in scope:

```fsharp
let priced =
    (["catalogue price"], fun units -> decimal units * 12m)
        <*> (["validated quantity"], 3)

printfn "%A" priced
// (["catalogue price"; "validated quantity"], 36M)
```

In the .NET 11.0.100 SDK, enable preview for these F# 11.2 features. Native reference and struct tuple-extension headers support two through seven elements. They extend CLR tuple types for static-member/operator use, not instance-dot calls. See Tuple operators and context for language settings, declarations, and limits.

## See also

- F# Language Reference
- F# Types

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

# Match expressions

The `match` expression provides branching control that is based on the comparison of an expression with a set of patterns.

## Syntax

```fsharp
// Match expression.
match test-expression with
| pattern1 [ when condition ] -> result-expression1
| pattern2 [ when condition ] -> result-expression2
| ...

// Pattern matching function.
function
| pattern1 [ when condition ] -> result-expression1
| pattern2 [ when condition ] -> result-expression2
| ...
```

## Remarks

The pattern matching expressions allow for complex branching based on the comparison of a test expression with a set of patterns. In the `match` expression, the *test-expression* is compared with each pattern in turn, and when a match is found, the corresponding *result-expression* is evaluated and the resulting value is returned as the value of the match expression.

The pattern matching function shown in the previous syntax is a lambda expression in which pattern matching is performed immediately on the argument. The pattern matching function shown in the previous syntax is equivalent to the following.

```fsharp
fun arg ->
    match arg with
    | pattern1 [ when condition ] -> result-expression1
    | pattern2 [ when condition ] -> result-expression2
    | ...
```

For more information about lambda expressions, see Lambda Expressions: The `fun` Keyword.

The whole set of patterns should cover all the possible matches of the input variable. Frequently, you use the wildcard pattern (`_`) as the last pattern to match any previously unmatched input values.

The following code illustrates some of the ways in which the `match` expression is used. For a reference and examples of all the possible patterns that can be used, see Pattern Matching.

```fsharp
let list1 = [ 1; 5; 100; 450; 788 ]

// Pattern matching by using the cons pattern and a list
// pattern that tests for an empty list.
let rec printList listx =
    match listx with
    | head :: tail -> printf "%d " head; printList tail
    | [] -> printfn ""

printList list1

// Pattern matching with multiple alternatives on the same line.
let filter123 x =
    match x with
    | 1 | 2 | 3 -> printfn "Found 1, 2, or 3!"
    | a -> printfn "%d" a

// The same function written with the pattern matching
// function syntax.
let filterNumbers =
    function | 1 | 2 | 3 -> printfn "Found 1, 2, or 3!"
             | a -> printfn "%d" a
```

## Guards on patterns

You can use a `when` clause to specify an additional condition that the variable must satisfy to match a pattern. Such a clause is referred to as a *guard*. The expression following the `when` keyword is not evaluated unless a match is made to the pattern associated with that guard.

The following example illustrates the use of a guard to specify a numeric range for a variable pattern. Note that multiple conditions are combined by using Boolean operators.

```fsharp
let rangeTest testValue mid size =
    match testValue with
    | var1 when var1 >= mid - size/2 && var1 <= mid + size/2 -> printfn "The test value is in range."
    | _ -> printfn "The test value is out of range."

rangeTest 10 20 5
rangeTest 10 20 10
rangeTest 10 20 40
```

Note that because values other than literals cannot be used in the pattern, you must use a `when` clause if you have to compare some part of the input against a value. This is shown in the following code:

```fsharp
// This example uses patterns that have when guards.
let detectValue point target =
    match point with
    | (a, b) when a = target && b = target -> printfn "Both values match target %d." target
    | (a, b) when a = target -> printfn "First value matched target in (%d, %d)" target b
    | (a, b) when b = target -> printfn "Second value matched target in (%d, %d)" a target
    | _ -> printfn "Neither value matches target."
detectValue (0, 0) 0
detectValue (1, 0) 0
detectValue (0, 10) 0
detectValue (10, 15) 0
```

Note that when a union pattern is covered by a guard, the guard applies to **all** of the patterns, not just the last one. For example, given the following code, the guard `when a > 41` applies to both `A a` and `B a`:

```fsharp
type Union =
    | A of int
    | B of int

let foo() =
    let test = A 40
    match test with
    | A a
    | B a when a > 41 -> a // the guard applies to both patterns
    | _ -> 1

foo() // returns 1
```

## See also

- F# Language Reference
- Active Patterns
- Pattern Matching

# Active Patterns

*Active patterns* enable you to define named partitions that subdivide input data, so that you can use these names in a pattern matching expression just as you would for a discriminated union. You can use active patterns to decompose data in a customized manner for each partition.

## Syntax

```fsharp
// Active pattern of one choice.
let (|identifier|) [arguments] valueToMatch = expression

// Active Pattern with multiple choices.
// Uses a FSharp.Core.Choice<_,...,_> based on the number of case names. In F#, the limitation n <= 7 applies.
let (|identifier1|identifier2|...|) valueToMatch = expression

// Partial active pattern definition.
// Can use FSharp.Core.option<_>, FSharp.Core.voption<_> or bool to represent if the type is satisfied at the call site.
let (|identifier|_|) [arguments] valueToMatch = expression
```

## Remarks

In the previous syntax, the identifiers are names for partitions of the input data that is represented by *arguments*, or, in other words, names for subsets of the set of all values of the arguments. There can be up to seven partitions in an active pattern definition. The *expression* describes the form into which to decompose the data. You can use an active pattern definition to define the rules for determining which of the named partitions the values given as arguments belong to. The (| and |) symbols are referred to as *banana clips* and the function created by this type of let binding is called an *active recognizer*.

As an example, consider the following active pattern with an argument.

```fsharp
let (|Even|Odd|) input = if input % 2 = 0 then Even else Odd
```

You can use the active pattern in a pattern matching expression, as in the following example.

```fsharp
let TestNumber input =
   match input with
   | Even -> printfn "%d is even" input
   | Odd -> printfn "%d is odd" input

TestNumber 7
TestNumber 11
TestNumber 32
```

The output of this program is as follows:

```console
7 is odd
11 is odd
32 is even
```

Another use of active patterns is to decompose data types in multiple ways, such as when the same underlying data has various possible representations. For example, a `Color` object could be decomposed into an RGB representation or an HSB representation.

```fsharp
open System.Drawing

let (|RGB|) (col : System.Drawing.Color) =
     ( col.R, col.G, col.B )

let (|HSB|) (col : System.Drawing.Color) =
   ( col.GetHue(), col.GetSaturation(), col.GetBrightness() )

let printRGB (col: System.Drawing.Color) =
   match col with
   | RGB(r, g, b) -> printfn " Red: %d Green: %d Blue: %d" r g b

let printHSB (col: System.Drawing.Color) =
   match col with
   | HSB(h, s, b) -> printfn " Hue: %f Saturation: %f Brightness: %f" h s b

let printAll col colorString =
  printfn "%s" colorString
  printRGB col
  printHSB col

printAll Color.Red "Red"
printAll Color.Black "Black"
printAll Color.White "White"
printAll Color.Gray "Gray"
printAll Color.BlanchedAlmond "BlanchedAlmond"
```

The output of the above program is as follows:

```console
Red
 Red: 255 Green: 0 Blue: 0
 Hue: 360.000000 Saturation: 1.000000 Brightness: 0.500000
Black
 Red: 0 Green: 0 Blue: 0
 Hue: 0.000000 Saturation: 0.000000 Brightness: 0.000000
White
 Red: 255 Green: 255 Blue: 255
 Hue: 0.000000 Saturation: 0.000000 Brightness: 1.000000
Gray
 Red: 128 Green: 128 Blue: 128
 Hue: 0.000000 Saturation: 0.000000 Brightness: 0.501961
BlanchedAlmond
 Red: 255 Green: 235 Blue: 205
 Hue: 36.000000 Saturation: 1.000000 Brightness: 0.901961
```

In combination, these two ways of using active patterns enable you to partition and decompose data into just the appropriate form and perform the appropriate computations on the appropriate data in the form most convenient for the computation.

The resulting pattern matching expressions enable data to be written in a convenient way that is very readable, greatly simplifying potentially complex branching and data analysis code.

## Partial Active Patterns

Sometimes, you need to partition only part of the input space. In that case, you write a set of partial patterns each of which match some inputs but fail to match other inputs. Active patterns that do not always produce a value are called *partial active patterns*; they have a return value that is an option type. To define a partial active pattern, you use a wildcard character (\_) at the end of the list of patterns inside the banana clips. The following code illustrates the use of a partial active pattern.

```fsharp
let (|Integer|_|) (str: string) =
   let mutable intvalue = 0
   if System.Int32.TryParse(str, &intvalue) then Some(intvalue)
   else None

let (|Float|_|) (str: string) =
   let mutable floatvalue = 0.0
   if System.Double.TryParse(str, &floatvalue) then Some(floatvalue)
   else None

let parseNumeric str =
   match str with
   | Integer i -> printfn "%d : Integer" i
   | Float f -> printfn "%f : Floating point" f
   | _ -> printfn "%s : Not matched." str

parseNumeric "1.1"
parseNumeric "0"
parseNumeric "0.0"
parseNumeric "10"
parseNumeric "Something else"
```

The output of the previous example is as follows:

```console
1.100000 : Floating point
0 : Integer
0.000000 : Floating point
10 : Integer
Something else : Not matched.
```

When using partial active patterns, sometimes the individual choices can be disjoint or mutually exclusive, but they need not be. In the following example, the pattern Square and the pattern Cube are not disjoint, because some numbers are both squares and cubes, such as 64. The following program uses the AND pattern to combine the Square and Cube patterns. It prints out all integers up to 1000 that are both squares and cubes, as well as those which are only cubes.

```fsharp
let err = 1.e-10

let isNearlyIntegral (x:float) = abs (x - round(x)) < err

let (|Square|_|) (x : int) =
  if isNearlyIntegral (sqrt (float x)) then Some(x)
  else None

let (|Cube|_|) (x : int) =
  if isNearlyIntegral ((float x) ** ( 1.0 / 3.0)) then Some(x)
  else None

let findSquareCubes x =
   match x with
   | Cube x & Square _ -> printfn "%d is a cube and a square" x
   | Cube x -> printfn "%d is a cube" x
   | _ -> ()


[ 1 .. 1000 ] |> List.iter (fun elem -> findSquareCubes elem)
```

The output is as follows:

```console
1 is a cube and a square
8 is a cube
27 is a cube
64 is a cube and a square
125 is a cube
216 is a cube
343 is a cube
512 is a cube
729 is a cube and a square
1000 is a cube
```

## Parameterized Active Patterns

Active patterns always take at least one argument for the item being matched, but they may take additional arguments as well, in which case the name *parameterized active pattern* applies. Additional arguments allow a general pattern to be specialized. For example, active patterns that use regular expressions to parse strings often include the regular expression as an extra parameter, as in the following code, which also uses the partial active pattern `Integer` defined in the previous code example. In this example, strings that use regular expressions for various date formats are given to customize the general ParseRegex active pattern. The Integer active pattern is used to convert the matched strings into integers that can be passed to the DateTime constructor.

```fsharp
open System.Text.RegularExpressions

// ParseRegex parses a regular expression and returns a list of the strings that match each group in
// the regular expression.
// List.tail is called to eliminate the first element in the list, which is the full matched expression,
// since only the matches for each group are wanted.
let (|ParseRegex|_|) regex str =
   let m = Regex(regex).Match(str)
   if m.Success
   then Some (List.tail [ for x in m.Groups -> x.Value ])
   else None

// Three different date formats are demonstrated here. The first matches two-
// digit dates and the second matches full dates. This code assumes that if a two-digit
// date is provided, it is an abbreviation, not a year in the first century.
let parseDate str =
   match str with
   | ParseRegex "(\d{1,2})/(\d{1,2})/(\d{1,2})$" [Integer m; Integer d; Integer y]
          -> new System.DateTime(y + 2000, m, d)
   | ParseRegex "(\d{1,2})/(\d{1,2})/(\d{3,4})" [Integer m; Integer d; Integer y]
          -> new System.DateTime(y, m, d)
   | ParseRegex "(\d{1,4})-(\d{1,2})-(\d{1,2})" [Integer y; Integer m; Integer d]
          -> new System.DateTime(y, m, d)
   | _ -> new System.DateTime()

let dt1 = parseDate "12/22/08"
let dt2 = parseDate "1/1/2009"
let dt3 = parseDate "2008-1-15"
let dt4 = parseDate "1995-12-28"

printfn "%s %s %s %s" (dt1.ToString()) (dt2.ToString()) (dt3.ToString()) (dt4.ToString())
```

The output of the previous code is as follows:

```console
12/22/2008 12:00:00 AM 1/1/2009 12:00:00 AM 1/15/2008 12:00:00 AM 12/28/1995 12:00:00 AM
```

Active patterns are not restricted only to pattern matching expressions, you can also use them on let-bindings.

```fsharp
let (|Default|) onNone value =
    match value with
    | None -> onNone
    | Some e -> e

let greet (Default "random citizen" name) =
    printfn "Hello, %s!" name

greet None
greet (Some "George")
```

The output of the previous code is as follows:

```console
Hello, random citizen!
Hello, George!
```

Note however that only single-case active patterns can be parameterized.

```fsharp
// A single-case partial active pattern can be parameterized
let (| Foo|_|) s x = if x = s then Some Foo else None
// A multi-case active patterns cannot be parameterized
// let (| Even|Odd|Special |) (s: int) (x: int) = if x = s then Special elif x % 2 = 0 then Even else Odd
```

## Return Type for Partial Active Patterns

Partial active patterns return `Some ()` to indicate a match and `None` otherwise.

Consider this match:

```fsharp
match key with
| CaseInsensitive "foo" -> ...
| CaseInsensitive "bar" -> ...
```

The partial active pattern for it would be:

```fsharp
let (|CaseInsensitive|_|) (pattern: string) (value: string) =
    if String.Equals(value, pattern, StringComparison.OrdinalIgnoreCase) then
        Some ()
    else
        None
```

Starting with F# 9, such patterns can also return `bool`:

```fsharp
let (|CaseInsensitive|_|) (pattern: string) (value: string) =
    String.Equals(value, pattern, StringComparison.OrdinalIgnoreCase)
```

## Struct Representations for Partial Active Patterns

By default, if a partial active pattern returns an `option`, this will involve an allocation for the `Some` value on a successful match. To avoid it, you can use a value option as a return value through the use of the `Struct` attribute:

```fsharp
open System

[<return: Struct>]
let (|Int|_|) str =
   match Int32.TryParse(str) with
   | (true, n) -> ValueSome n
   | _ -> ValueNone
```

The attribute must be specified, because the use of a struct return is not inferred from simply changing the return type to `ValueOption`. For more information, see [RFC FS-1039](https://github.com/fsharp/fslang-design/blob/main/FSharp-6.0/FS-1039-struct-representation-for-active-patterns.md).

## Null active patterns

In F# 9, nullability related active patterns were added.

The first one is `| Null | NonNull x |`, which is a recommended way to handle possible nulls. In the following example, parameter `s` is inferred nullable via this active pattern usage:

```fsharp
 let len s =
    match s with
    | Null -> -1
    | NonNull s -> String.length s
```

If you rather want to automatically throw `NullReferenceException`, you can use the `| NonNullQuick |` pattern:

```fsharp
let len (NonNullQuick str) =  // throws if the argument is null
    String.length str
```

## See also

- F# Language Reference
- Match Expressions

# F# collection types

By reviewing this topic, you can determine which F# collection type best suits a particular need. These collection types differ from the collection types in .NET, such as those in the `System.Collections.Generic` namespace, in that the F# collection types are designed from a functional programming perspective rather than an object-oriented perspective. More specifically, only the array collection has mutable elements. Therefore, when you modify a collection, you create an instance of the modified collection instead of altering the original collection.

Collection types also differ in the type of data structure in which objects are stored. Data structures such as hash tables, linked lists, and arrays have different performance characteristics and a different set of available operations.

## Table of collection types

The following table shows F# collection types.

|Type|Description|Related Links|
|----|-----------|-------------|
|[List](https://fsharp.github.io/fsharp-core-docs/reference/fsharp-collections-list-1.html)|An ordered, immutable series of elements of the same type. Implemented as a linked list.|Lists<br /><br />[List Module](https://fsharp.github.io/fsharp-core-docs/reference/fsharp-collections-listmodule.html)|
|[Array](https://fsharp.github.io/fsharp-core-docs/reference/fsharp-core-array-1.html)|A fixed-size, zero-based, mutable collection of consecutive data elements that are all of the same type.|Arrays<br /><br />[Array Module](https://fsharp.github.io/fsharp-core-docs/reference/fsharp-collections-arraymodule.html)<br /><br />[Array2D Module](https://fsharp.github.io/fsharp-core-docs/reference/fsharp-collections-array2dmodule.html)<br /><br />[Array3D Module](https://fsharp.github.io/fsharp-core-docs/reference/fsharp-collections-array3dmodule.html)|
|[seq](https://fsharp.github.io/fsharp-core-docs/reference/fsharp-collections-seq-1.html)|A logical series of elements that are all of one type. Sequences are particularly useful when you have a large, ordered collection of data but don't necessarily expect to use all the elements. Individual sequence elements are computed only as required, so a sequence can perform better than a list if not all the elements are used. Sequences are represented by the `seq<'T>` type, which is an alias for `IEnumerable<T>`. Therefore, any .NET Framework type that implements `System.Collections.Generic.IEnumerable<'T>` can be used as a sequence.|Sequences<br /><br />[Seq Module](https://fsharp.github.io/fsharp-core-docs/reference/fsharp-collections-seqmodule.html)|
|[Map](https://fsharp.github.io/fsharp-core-docs/reference/fsharp-collections-fsharpmap-2.html)|An immutable dictionary of elements. Elements are accessed by key.|[Map Module](https://fsharp.github.io/fsharp-core-docs/reference/fsharp-collections-mapmodule.html)|
|[Set](https://fsharp.github.io/fsharp-core-docs/reference/fsharp-collections-fsharpset-1.html)|An immutable set that's based on binary trees, where comparison is the F# structural comparison function, which potentially uses implementations of the `System.IComparable` interface on key values.|[Set Module](https://fsharp.github.io/fsharp-core-docs/reference/fsharp-collections-setmodule.html)|

### Table of functions

This section compares the functions that are available on F# collection types. The computational complexity of the function is given, where N is the size of the first collection, and M is the size of the second collection, if any. A dash (-) indicates that this function isn't available on the collection. Because sequences are lazily evaluated, a function such as `Seq.distinct` may be O(1) because it returns immediately, although it still affects the performance of the sequence when enumerated.

|Function|Array|List|Sequence|Map|Set|Description|
|--------|-----|----|--------|---|---|-----------|
|append|O(N)|O(N)|O(N)|-|-|Returns a new collection that contains the elements of the first collection followed by elements of the second collection.|
|add|-|-|-|O(log(N))|O(log(N))|Returns a new collection with the element added.|
|average|O(N)|O(N)|O(N)|-|-|Returns the average of the elements in the collection.|
|averageBy|O(N)|O(N)|O(N)|-|-|Returns the average of the results of the provided function applied to each element.|
|blit|O(N)|-|-|-|-|Copies a section of an array.|
|cache|-|-|O(N)|-|-|Computes and stores elements of a sequence.|
|cast|-|-|O(N)|-|-|Converts the elements to the specified type.|
|choose|O(N)|O(N)|O(N)|-|-|Applies the given function `f` to each element `x` of the list. Returns the list that contains the results for each element where the function returns `Some(f(x))`.|
|collect|O(N)|O(N)|O(N)|-|-|Applies the given function to each element of the collection, concatenates all the results, and returns the combined list.|
|compareWith|-|-|O(N)|-|-|Compares two sequences by using the given comparison function, element by element.|
|concat|O(N)|O(N)|O(N)|-|-|Combines the given enumeration-of-enumerations as a single concatenated enumeration.|
|contains|-|-|-|-|O(log(N))|Returns true if the set contains the specified element.|
|containsKey|-|-|-|O(log(N))|-|Tests whether an element is in the domain of a map.|
|count|-|-|-|-|O(N)|Returns the number of elements in the set.|
|countBy|-|-|O(N)|-|-|Applies a key-generating function to each element of a sequence, and returns a sequence that yields unique keys and their number of occurrences in the original sequence.|
|copy|O(N)|-|O(N)|-|-|Copies the collection.|
|create|O(N)|-|-|-|-|Creates an array of whole elements that are all initially the given value.|
|delay|-|-|O(1)|-|-|Returns a sequence that's built from the given delayed specification of a sequence.|
|difference|-|-|-|-|O(M\*log(N))|Returns a new set with the elements of the second set removed from the first set.|
|distinct|||O(1)\*|||Returns a sequence that contains no duplicate entries according to generic hash and equality comparisons on the entries. If an element occurs multiple times in the sequence, later occurrences are discarded.|
|distinctBy|||O(1)\*|||Returns a sequence that contains no duplicate entries according to the generic hash and equality comparisons on the keys that the given key-generating function returns. If an element occurs multiple times in the sequence, later occurrences are discarded.|
|empty|O(1)|O(1)|O(1)|O(1)|O(1)|Creates an empty collection.|
|exists|O(N)|O(N)|O(N)|O(log(N))|O(log(N))|Tests whether any element of the sequence satisfies the given predicate.|
|exists2|O(min(N,M))|-|O(min(N,M))|||Tests whether any pair of corresponding elements of the input sequences satisfies the given predicate.|
|fill|O(N)|||||Sets a range of elements of the array to the given value.|
|filter|O(N)|O(N)|O(N)|O(N)|O(N)|Returns a new collection that contains only the elements of the collection for which the given predicate returns `true`.|
|find|O(N)|O(N)|O(N)|O(log(N))|-|Returns the first element for which the given function returns `true`. Returns `System.Collections.Generic.KeyNotFoundException` if no such element exists.|
|findIndex|O(N)|O(N)|O(N)|-|-|Returns the index of the first element in the array that satisfies the given predicate. Raises `System.Collections.Generic.KeyNotFoundException` if no element satisfies the predicate.|
|findKey|-|-|-|O(log(N))|-|Evaluates the function on each mapping in the collection, and returns the key for the first mapping where the function returns `true`. If no such element exists, this function raises `System.Collections.Generic.KeyNotFoundException`.|
|fold|O(N)|O(N)|O(N)|O(N)|O(N)|Applies a function to each element of the collection, threading an accumulator argument through the computation. If the input function is f and the elements are i0...iN, this function computes f (... (f s i0)...) iN.|
|fold2|O(N)|O(N)|-|-|-|Applies a function to corresponding elements of two collections, threading an accumulator argument through the computation. The collections must have identical sizes. If the input function is f and the elements are i0...iN and j0...jN, this function computes f (... (f s i0 j0)...) iN jN.|
|foldBack|O(N)|O(N)|-|O(N)|O(N)|Applies a function to each element of the collection, threading an accumulator argument through the computation. If the input function is f and the elements are i0...iN, this function computes f i0 (...(f iN s)).|
|foldBack2|O(N)|O(N)|-|-|-|Applies a function to corresponding elements of two collections, threading an accumulator argument through the computation. The collections must have identical sizes. If the input function is f and the elements are i0...iN and j0...jN, this function computes f i0 j0 (...(f iN jN s)).|
|forall|O(N)|O(N)|O(N)|O(N)|O(N)|Tests whether all elements of the collection satisfy the given predicate.|
|forall2|O(N)|O(N)|O(N)|-|-|Tests whether all corresponding elements of the collection satisfy the given predicate pairwise.|
|get / nth|O(1)|O(N)|O(N)|-|-|Returns an element from the collection given its index.|
|head|-|O(1)|O(1)|-|-|Returns the first element of the collection.|
|init|O(N)|O(N)|O(1)|-|-|Creates a collection given the dimension and a generator function to compute the elements.|
|initInfinite|-|-|O(1)|-|-|Generates a sequence that, when iterated, returns successive elements by calling the given function.|
|intersect|-|-|-|-|O(log(N)\*log(M))|Computes the intersection of two sets.|
|intersectMany|-|-|-|-|O(N1\*N2...)|Computes the intersection of a sequence of sets. The sequence must not be empty.|
|isEmpty|O(1)|O(1)|O(1)|O(1)|-|Returns `true` if the collection is empty.|
|isProperSubset|-|-|-|-|O(M\*log(N))|Returns `true` if all elements of the first set are in the second set, and at least one element of the second set isn't in the first set.|
|isProperSuperset|-|-|-|-|O(M\*log(N))|Returns `true` if all elements of the second set are in the first set, and at least one element of the first set isn't in the second set.|
|isSubset|-|-|-|-|O(M\*log(N))|Returns `true` if all elements of the first set are in the second set.|
|isSuperset|-|-|-|-|O(M\*log(N))|Returns `true` if all elements of the second set are in the first set.|
|iter|O(N)|O(N)|O(N)|O(N)|O(N)|Applies the given function to each element of the collection.|
|iteri|O(N)|O(N)|O(N)|-|-|Applies the given function to each element of the collection. The integer that's passed to the function indicates the index of the element.|
|iteri2|O(N)|O(N)|-|-|-|Applies the given function to a pair of elements that are drawn from matching indices in two arrays. The integer that's passed to the function indicates the index of the elements. The two arrays must have the same length.|
|iter2|O(N)|O(N)|O(N)|-|-|Applies the given function to a pair of elements that are drawn from matching indices in two arrays. The two arrays must have the same length.|
|last|O(1)|O(N)|O(N)|-|-|Returns the last item in the applicable collection.|
|length|O(1)|O(N)|O(N)|-|-|Returns the number of elements in the collection.|
|map|O(N)|O(N)|O(1)|-|-|Builds a collection whose elements are the results of applying the given function to each element of the array.|
|map2|O(N)|O(N)|O(1)|-|-|Builds a collection whose elements are the results of applying the given function to the corresponding elements of the two collections pairwise. The two input arrays must have the same length.|
|map3|-|O(N)|-|-|-|Builds a collection whose elements are the results of applying the given function to the corresponding elements of the three collections simultaneously.|
|mapi|O(N)|O(N)|O(N)|-|-|Builds an array whose elements are the results of applying the given function to each element of the array. The integer index that's passed to the function indicates the index of the element that's being transformed.|
|mapi2|O(N)|O(N)|-|-|-|Builds a collection whose elements are the results of applying the given function to the corresponding elements of the two collections pairwise, also passing the index of the elements. The two input arrays must have the same length.|
|max|O(N)|O(N)|O(N)|-|-|Returns the greatest element in the collection, compared by using the [max](https://fsharp.github.io/fsharp-core-docs/reference/fsharp-core-operators.html#max) operator.|
|maxBy|O(N)|O(N)|O(N)|-|-|Returns the greatest element in the collection, compared by using [max](https://fsharp.github.io/fsharp-core-docs/reference/fsharp-core-operators.html#max) on the function result.|
|maxElement|-|-|-|-|O(log(N))|Returns the greatest element in the set according to the ordering that's used for the set.|
|min|O(N)|O(N)|O(N)|-|-|Returns the least element in the collection, compared by using the [min](https://fsharp.github.io/fsharp-core-docs/reference/fsharp-core-operators.html#min) operator.|
|minBy|O(N)|O(N)|O(N)|-|-|Returns the least element in the collection, compared by using the [min](https://fsharp.github.io/fsharp-core-docs/reference/fsharp-core-operators.html#min) operator on the function result.|
|minElement|-|-|-|-|O(log(N))|Returns the lowest element in the set according to the ordering that's used for the set.|
|ofArray|-|O(N)|O(1)|O(N)|O(N)|Creates a collection that contains the same elements as the given array.|
|ofList|O(N)|-|O(1)|O(N)|O(N)|Creates a collection that contains the same elements as the given list.|
|ofSeq|O(N)|O(N)|-|O(N)|O(N)|Creates a collection that contains the same elements as the given sequence.|
|pairwise|-|-|O(N)|-|-|Returns a sequence of each element in the input sequence and its predecessor except for the first element, which is returned only as the predecessor of the second element.|
|partition|O(N)|O(N)|-|O(N)|O(N)|Splits the collection into two collections. The first collection contains the elements for which the given predicate returns `true`, and the second collection contains the elements for which the given predicate returns `false`.|
|permute|O(N)|O(N)|-|-|-|Returns an array with all elements permuted according to the specified permutation.|
|pick|O(N)|O(N)|O(N)|O(log(N))|-|Applies the given function to successive elements, returning the first result where the function returns Some. If the function never returns Some, `System.Collections.Generic.KeyNotFoundException` is raised.|
|randomChoice|O(1)|O(1)|O(1)|-|-|Returns a random element from the given collection.|
|randomChoiceBy|O(1)|O(1)|O(1)|-|-|Returns a random element from the given collection with the specified `randomizer` function.|
|randomChoiceWith|O(1)|O(1)|O(1)|-|-|Returns a random element from the given collection with the specified `Random` instance.|
|randomChoices|O(count)|O(count)|O(count)|-|-|Returns a collection of random elements from the given collection, each element can be selected multiple times.|
|randomChoicesBy|O(count)|O(count)|O(count)|-|-|Returns a collection of random elements from the given collection with the specified `randomizer` function, each element can be selected multiple times.|
|randomChoicesWith|O(count)|O(count)|O(count)|-|-|Returns a collection of random elements from the given collection with the specified `Random` instance, each element can be selected multiple times.|
|randomSample|O(count)|O(count)|O(count)|-|-|Returns a random sample of elements from the given collection, each element can be selected only once.|
|randomSampleBy|O(count)|O(count)|O(count)|-|-|Returns a random sample of elements from the given collection with the specified `randomizer` function, each element can be selected only once.|
|randomSampleWith|O(count)|O(count)|O(count)|-|-|Returns a random sample of elements from the given collection with the specified `Random` instance, each element can be selected only once.|
|randomShuffle|O(N)|O(N)|O(N)|-|-|Return a new collection shuffled in a random order.|
|randomShuffleBy|O(N)|O(N)|O(N)|-|-|Return a new collection shuffled in a random order with the specified `randomizer` function.|
|randomShuffleWith|O(N)|O(N)|O(N)|-|-|Return a new collection shuffled in a random order with the specified `Random` instance.|
|randomShuffleInPlace|O(N)|-|-|-|-|Sorts input array in a random order by mutating the array in-place.|
|randomShuffleInPlaceBy|O(N)|-|-|-|-|Sorts input array in a random order using the specified `randomizer` function by mutating the array in-place.|
|randomShuffleInPlaceWith|O(N)|-|-|-|-|Sorts input array in a random order with the specified `Random` instance by mutating the array in-place.|
|readonly|-|-|O(N)|-|-|Creates a sequence object that delegates to the given sequence object. This operation ensures that a type cast can't rediscover and mutate the original sequence. For example, if given an array, the returned sequence will return the elements of the array, but you can't cast the returned sequence object to an array.|
|reduce|O(N)|O(N)|O(N)|-|-|Applies a function to each element of the collection, threading an accumulator argument through the computation. This function starts by applying the function to the first two elements, passes this result into the function along with the third element, and so on. The function returns the final result.|
|reduceBack|O(N)|O(N)|-|-|-|Applies a function to each element of the collection, threading an accumulator argument through the computation. If the input function is f and the elements are i0...iN, this function computes f i0 (...(f iN-1 iN)).|
|remove|-|-|-|O(log(N))|O(log(N))|Removes an element from the domain of the map. No exception is raised if the element isn't present.|
|replicate|-|O(N)|-|-|-|Creates a list of a specified length with every element set to the given value.|
|rev|O(N)|O(N)|-|-|-|Returns a new list with the elements in reverse order.|
|scan|O(N)|O(N)|O(N)|-|-|Applies a function to each element of the collection, threading an accumulator argument through the computation. This operation applies the function to the second argument and the first element of the list. The operation then passes this result into the function along with the second element and so on. Finally, the operation returns the list of intermediate results and the final result.|
|scanBack|O(N)|O(N)|-|-|-|Resembles the foldBack operation but returns both the intermediate and final results.|
|singleton|-|-|O(1)|-|O(1)|Returns a sequence that yields only one item.|
|set|O(1)|-|-|-|-|Sets an element of an array to the specified value.|
|skip|-|-|O(N)|-|-|Returns a sequence that skips N elements of the underlying sequence and then yields the remaining elements of the sequence.|
|skipWhile|-|-|O(N)|-|-|Returns a sequence that, when iterated, skips elements of the underlying sequence while the given predicate returns `true` and then yields the remaining elements of the sequence.|
|sort|O(N\*log(N)) average<br /><br />O(N^2) worst case|O(N\*log(N))|O(N\*log(N))|-|-|Sorts the collection by element value. Elements are compared using [compare](https://fsharp.github.io/fsharp-core-docs/reference/fsharp-core-operators.html#compare).|
|sortBy|O(N\*log(N)) average<br /><br />O(N^2) worst case|O(N\*log(N))|O(N\*log(N))|-|-|Sorts the given list by using keys that the given projection provides. Keys are compared using [compare](https://fsharp.github.io/fsharp-core-docs/reference/fsharp-core-operators.html#compare).|
|sortInPlace|O(N\*log(N)) average<br /><br />O(N^2) worst case|-|-|-|-|Sorts the elements of an array by mutating it in place and using the given comparison function. Elements are compared by using [compare](https://fsharp.github.io/fsharp-core-docs/reference/fsharp-core-operators.html#compare).|
|sortInPlaceBy|O(N\*log(N)) average<br /><br />O(N^2) worst case|-|-|-|-|Sorts the elements of an array by mutating it in place and using the given projection for the keys. Elements are compared by using [compare](https://fsharp.github.io/fsharp-core-docs/reference/fsharp-core-operators.html#compare).|
|sortInPlaceWith|O(N\*log(N)) average<br /><br />O(N^2) worst case|-|-|-|-|Sorts the elements of an array by mutating it in place and using the given comparison function as the order.|
|sortWith|O(N\*log(N)) average<br /><br />O(N^2) worst case|O(N\*log(N))|-|-|-|Sorts the elements of a collection, using the given comparison function as the order and returning a new collection.|
|sub|O(N)|-|-|-|-|Builds an array that contains the given subrange that's specified by starting index and length.|
|sum|O(N)|O(N)|O(N)|-|-|Returns the sum of the elements in the collection.|
|sumBy|O(N)|O(N)|O(N)|-|-|Returns the sum of the results that are generated by applying the function to each element of the collection.|
|tail|-|O(1)|-|-|-|Returns the list without its first element.|
|take|-|-|O(N)|-|-|Returns the elements of the sequence up to a specified count.|
|takeWhile|-|-|O(1)|-|-|Returns a sequence that, when iterated, yields elements of the underlying sequence while the given predicate returns `true` and then returns no more elements.|
|toArray|-|O(N)|O(N)|O(N)|O(N)|Creates an array from the given collection.|
|toList|O(N)|-|O(N)|O(N)|O(N)|Creates a list from the given collection.|
|toSeq|O(1)|O(1)|-|O(1)|O(1)|Creates a sequence from the given collection.|
|truncate|-|-|O(1)|-|-|Returns a sequence that, when enumerated, returns no more than N elements.|
|tryFind|O(N)|O(N)|O(N)|O(log(N))|-|Searches for an element that satisfies a given predicate.|
|tryFindIndex|O(N)|O(N)|O(N)|-|-|Searches for the first element that satisfies a given predicate and returns the index of the matching element, or `None` if no such element exists.|
|tryFindKey|-|-|-|O(log(N))|-|Returns the key of the first mapping in the collection that satisfies the given predicate, or returns `None` if no such element exists.|
|tryPick|O(N)|O(N)|O(N)|O(log(N))|-|Applies the given function to successive elements, returning the first result where the function returns `Some` for some value. If no such element exists, the operation returns `None`.|
|unfold|-|-|O(N)|-|-|Returns a sequence that contains the elements that the given computation generates.|
|union|-|-|-|-|O(M\*log(N))|Computes the union of the two sets.|
|unionMany|-|-|-|-|O(N1\*N2...)|Computes the union of a sequence of sets.|
|unzip|O(N)|O(N)|O(N)|-|-|Splits a list of pairs into two lists.|
|unzip3|O(N)|O(N)|O(N)|-|-|Splits a list of triples into three lists.|
|windowed|-|-|O(N)|-|-|Returns a sequence that yields sliding windows of containing elements that are drawn from the input sequence. Each window is returned as a fresh array.|
|zip|O(N)|O(N)|O(N)|-|-|Combines the two collections into a list of pairs. The two lists must have equal lengths.|
|zip3|O(N)|O(N)|O(N)|-|-|Combines the three collections into a list of triples. The lists must have equal lengths.|

## See also

- F# Types
- F# Language Reference

# Lists

A list in F# is an ordered, immutable series of elements of the same type. To perform basic operations on lists, use the functions in the [List module](https://fsharp.github.io/fsharp-core-docs/reference/fsharp-collections-listmodule.html).

## Creating and Initializing Lists

You can define a list by explicitly listing out the elements, separated by semicolons and enclosed in square brackets, as shown in the following line of code.

```fsharp
let list123 = [ 1; 2; 3 ]
```

You can also put line breaks between elements, in which case the semicolons are optional. The latter syntax can result in more readable code when the element initialization expressions are longer, or when you want to include a comment for each element.

```fsharp
let list123 = [ 1; 2; 3 ]
```

Normally, all list elements must be the same type. An exception is that a list in which the elements are specified to be a base type can have elements that are derived types. Thus the following is acceptable, because both `Button` and `CheckBox` derive from `Control`.

```fsharp
let myControlList: Control list = [ new Button(); new CheckBox() ]
```

You can also define list elements by using a range indicated by integers separated by the range operator (`..`), as shown in the following code.

```fsharp
let list1 = [ 1..10 ]
```

An empty list is specified by a pair of square brackets with nothing in between them.

```fsharp
// An empty list.
let listEmpty = []
```

You can also use a sequence expression to create a list. See Sequence Expressions for more information. For example, the following code creates a list of squares of integers from 1 to 10.

```fsharp
let listOfSquares = [ for i in 1..10 -> i * i ]
```

## Operators for Working with Lists

You can attach elements to a list by using the `::` (cons) operator. If `list1` is `[2; 3; 4]`, the following code creates `list2` as `[100; 2; 3; 4]`.

```fsharp
let list2 = 100 :: list1
```

You can concatenate lists that have compatible types by using the `@` operator, as in the following code. If `list1` is `[2; 3; 4]` and `list2` is `[100; 2; 3; 4]`, this code creates `list3` as `[2; 3; 4; 100; 2; 3; 4]`.

```fsharp
let list3 = list1 @ list2
```

Functions for performing operations on lists are available in the [List module](https://fsharp.github.io/fsharp-core-docs/reference/fsharp-collections-listmodule.html).

Because lists in F# are immutable, any modifying operations generate new lists instead of modifying existing lists.

Lists in F# are implemented as singly linked lists, which means that operations that access only the head of the list are O(1), and element access is O(*n*).

## Properties

The list type supports the following properties:

|Property|Type|Description|
|--------|----|-----------|
|[Head](https://fsharp.github.io/fsharp-core-docs/reference/fsharp-collections-list-1.html#Head)|`'T`|The first element.|
|[Empty](https://fsharp.github.io/fsharp-core-docs/reference/fsharp-collections-list-1.html#Empty)|`'T list`|A static property that returns an empty list of the appropriate type.|
|[IsEmpty](https://fsharp.github.io/fsharp-core-docs/reference/fsharp-collections-list-1.html#IsEmpty)|`bool`|`true` if the list has no elements.|
|[Item](https://fsharp.github.io/fsharp-core-docs/reference/fsharp-collections-list-1.html#Item)|`'T`|The element at the specified index (zero-based).|
|[Length](https://fsharp.github.io/fsharp-core-docs/reference/fsharp-collections-list-1.html#Length)|`int`|The number of elements.|
|[Tail](https://fsharp.github.io/fsharp-core-docs/reference/fsharp-collections-list-1.html#Tail)|`'T list`|The list without the first element.|

Following are some examples of using these properties.

```fsharp
let list1 = [ 1; 2; 3 ]

// Properties
printfn "list1.IsEmpty is %b" (list1.IsEmpty)
printfn "list1.Length is %d" (list1.Length)
printfn "list1.Head is %d" (list1.Head)
printfn "list1.Tail.Head is %d" (list1.Tail.Head)
printfn "list1.Tail.Tail.Head is %d" (list1.Tail.Tail.Head)
printfn "list1.Item(1) is %d" (list1.Item(1))
```

## Using Lists

Programming with lists enables you to perform complex operations with a small amount of code. This section describes common operations on lists that are important to functional programming.

### Recursion with Lists

Lists are uniquely suited to recursive programming techniques. Consider an operation that must be performed on every element of a list. You can do this recursively by operating on the head of the list and then passing the tail of the list, which is a smaller list that consists of the original list without the first element, back again to the next level of recursion.

To write such a recursive function, you use the cons operator (`::`) in pattern matching, which enables you to separate the head of a list from the tail.

The following code example shows how to use pattern matching to implement a recursive function that performs operations on a list.

```fsharp
let rec sum list =
    match list with
    | head :: tail -> head + sum tail
    | [] -> 0
```

The previous code works well for small lists, but for larger lists, it could overflow the stack. The following code improves on this code by using an accumulator argument, a standard technique for working with recursive functions. The use of the accumulator argument makes the function tail recursive, which saves stack space.

```fsharp
let sum list =
    let rec loop list acc =
        match list with
        | head :: tail -> loop tail (acc + head)
        | [] -> acc

    loop list 0
```

The function `RemoveAllMultiples` is a recursive function that takes two lists. The first list contains the numbers whose multiples will be removed, and the second list is the list from which to remove the numbers. The code in the following example uses this recursive function to eliminate all the non-prime numbers from a list, leaving a list of prime numbers as the result.

```fsharp
let IsPrimeMultipleTest n x = x = n || x % n <> 0

let rec RemoveAllMultiples listn listx =
    match listn with
    | head :: tail -> RemoveAllMultiples tail (List.filter (IsPrimeMultipleTest head) listx)
    | [] -> listx


let GetPrimesUpTo n =
    let max = int (sqrt (float n))
    RemoveAllMultiples [ 2..max ] [ 1..n ]

printfn "Primes Up To %d:\n %A" 100 (GetPrimesUpTo 100)
```

The output is as follows:

```console
Primes Up To 100:
[2; 3; 5; 7; 11; 13; 17; 19; 23; 29; 31; 37; 41; 43; 47; 53; 59; 61; 67; 71; 73; 79; 83; 89; 97]
```

## Module Functions

The [List module](https://fsharp.github.io/fsharp-core-docs/reference/fsharp-collections-listmodule.html) provides functions that access the elements of a list. The head element is the fastest and easiest to access. Use the property [Head](https://fsharp.github.io/fsharp-core-docs/reference/fsharp-collections-list-1.html#Head) or the module function [List.head](https://fsharp.github.io/fsharp-core-docs/reference/fsharp-collections-listmodule.html#head). You can access the tail of a list by using the [Tail](https://fsharp.github.io/fsharp-core-docs/reference/fsharp-collections-list-1.html#Tail) property or the [List.tail](https://fsharp.github.io/fsharp-core-docs/reference/fsharp-collections-listmodule.html#tail) function. To find an element by index, use the [List.nth](https://fsharp.github.io/fsharp-core-docs/reference/fsharp-collections-listmodule.html#nth) function. `List.nth` traverses the list. Therefore, it is O(*n*). If your code uses `List.nth` frequently, you might want to consider using an array instead of a list. Element access in arrays is O(1).

### Boolean Operations on Lists

The [List.isEmpty](https://fsharp.github.io/fsharp-core-docs/reference/fsharp-collections-listmodule.html#isEmpty) function determines whether a list has any elements.

The [List.exists](https://fsharp.github.io/fsharp-core-docs/reference/fsharp-collections-listmodule.html#exists) function applies a Boolean test to elements of a list and returns `true` if any element satisfies the test. [List.exists2](https://fsharp.github.io/fsharp-core-docs/reference/fsharp-collections-listmodule.html#exists2) is similar but operates on successive pairs of elements in two lists.

The following code demonstrates the use of `List.exists`.

```fsharp
// Use List.exists to determine whether there is an element of a list satisfies a given Boolean expression.
// containsNumber returns true if any of the elements of the supplied list match
// the supplied number.
let containsNumber number list = List.exists (fun elem -> elem = number) list
let list0to3 = [0 .. 3]
printfn "For list %A, contains zero is %b" list0to3 (containsNumber 0 list0to3)
```

The output is as follows:

```console
For list [0; 1; 2; 3], contains zero is true
```

The following example demonstrates the use of `List.exists2`.

```fsharp
// Use List.exists2 to compare elements in two lists.
// isEqualElement returns true if any elements at the same position in two supplied
// lists match.
let isEqualElement list1 list2 = List.exists2 (fun elem1 elem2 -> elem1 = elem2) list1 list2
let list1to5 = [ 1 .. 5 ]
let list5to1 = [ 5 .. -1 .. 1 ]
if (isEqualElement list1to5 list5to1) then
    printfn "Lists %A and %A have at least one equal element at the same position." list1to5 list5to1
else
    printfn "Lists %A and %A do not have an equal element at the same position." list1to5 list5to1
```

The output is as follows:

```console
Lists [1; 2; 3; 4; 5] and [5; 4; 3; 2; 1] have at least one equal element at the same position.
```

You can use [List.forall](https://fsharp.github.io/fsharp-core-docs/reference/fsharp-collections-listmodule.html#forall) if you want to test whether all the elements of a list meet a condition.

```fsharp
let isAllZeroes list = List.forall (fun elem -> elem = 0.0) list
printfn "%b" (isAllZeroes [0.0; 0.0])
printfn "%b" (isAllZeroes [0.0; 1.0])
```

The output is as follows:

```console
true
false
```

Similarly, [List.forall2](https://fsharp.github.io/fsharp-core-docs/reference/fsharp-collections-listmodule.html#forall2) determines whether all elements in the corresponding positions in two lists satisfy a Boolean expression that involves each pair of elements.

```fsharp
let listEqual list1 list2 = List.forall2 (fun elem1 elem2 -> elem1 = elem2) list1 list2
printfn "%b" (listEqual [0; 1; 2] [0; 1; 2])
printfn "%b" (listEqual [0; 0; 0] [0; 1; 0])
```

The output is as follows:

```console
true
false
```

### Sort Operations on Lists

The [List.sort](https://fsharp.github.io/fsharp-core-docs/reference/fsharp-collections-listmodule.html#sort), [List.sortBy](https://fsharp.github.io/fsharp-core-docs/reference/fsharp-collections-listmodule.html#sortBy), and [List.sortWith](https://fsharp.github.io/fsharp-core-docs/reference/fsharp-collections-listmodule.html#sortWith) functions sort lists. The sorting function determines which of these three functions to use. `List.sort` uses default generic comparison. Generic comparison uses global operators based on the generic compare function to compare values. It works efficiently with a wide variety of element types, such as simple numeric types, tuples, records, discriminated unions, lists, arrays, and any type that implements `System.IComparable`. For types that implement `System.IComparable`, generic comparison uses the `System.IComparable.CompareTo()` function. Generic comparison also works with strings, but uses a culture-independent sorting order. Generic comparison should not be used on unsupported types, such as function types. Also, the performance of the default generic comparison is best for small structured types; for larger structured types that need to be compared and sorted frequently, consider implementing `System.IComparable` and providing an efficient implementation of the `System.IComparable.CompareTo()` method.

`List.sortBy` takes a function that returns a value that is used as the sort criterion, and `List.sortWith` takes a comparison function as an argument. These latter two functions are useful when you are working with types that do not support comparison, or when the comparison requires more complex comparison semantics, as in the case of culture-aware strings.

The following example demonstrates the use of `List.sort`.

```fsharp
let sortedList1 = List.sort [1; 4; 8; -2; 5]
printfn "%A" sortedList1
```

The output is as follows:

```console
[-2; 1; 4; 5; 8]
```

The following example demonstrates the use of `List.sortBy`.

```fsharp
let sortedList2 = List.sortBy (fun elem -> abs elem) [1; 4; 8; -2; 5]
printfn "%A" sortedList2
```

The output is as follows:

```console
[1; -2; 4; 5; 8]
```

The next example demonstrates the use of `List.sortWith`. In this example, the custom comparison function `compareWidgets` is used to first compare one field of a custom type, and then another when the values of the first field are equal.

```fsharp
type Widget = { ID: int; Rev: int }

let compareWidgets widget1 widget2 =
   if widget1.ID < widget2.ID then -1 else
   if widget1.ID > widget2.ID then 1 else
   if widget1.Rev < widget2.Rev then -1 else
   if widget1.Rev > widget2.Rev then 1 else
   0

let listToCompare = [
    { ID = 92; Rev = 1 }
    { ID = 110; Rev = 1 }
    { ID = 100; Rev = 5 }
    { ID = 100; Rev = 2 }
    { ID = 92; Rev = 1 }
    ]

let sortedWidgetList = List.sortWith compareWidgets listToCompare
printfn "%A" sortedWidgetList
```

The output is as follows:

```console
[{ID = 92;
Rev = 1;}; {ID = 92;
Rev = 1;}; {ID = 100;
Rev = 2;}; {ID = 100;
Rev = 5;}; {ID = 110;
Rev = 1;}]
```

### Search Operations on Lists

Numerous search operations are supported for lists. The simplest, [List.find](https://fsharp.github.io/fsharp-core-docs/reference/fsharp-collections-listmodule.html#find), enables you to find the first element that matches a given condition.

The following code example demonstrates the use of `List.find` to find the first number that is divisible by 5 in a list.

```fsharp
let isDivisibleBy number elem = elem % number = 0
let result = List.find (isDivisibleBy 5) [ 1 .. 100 ]
printfn "%d " result
```

The result is 5.

If the elements must be transformed first, call [List.pick](https://fsharp.github.io/fsharp-core-docs/reference/fsharp-collections-listmodule.html#pick), which takes a function that returns an option, and looks for the first option value that is `Some(x)`. Instead of returning the element, `List.pick` returns the result `x`. If no matching element is found, `List.pick` throws `System.Collections.Generic.KeyNotFoundException`. The following code shows the use of `List.pick`.

```fsharp
let valuesList = [ ("a", 1); ("b", 2); ("c", 3) ]

let resultPick = List.pick (fun elem ->
                    match elem with
                    | (value, 2) -> Some value
                    | _ -> None) valuesList
printfn "%A" resultPick
```

The output is as follows:

```console
"b"
```

Another group of search operations, [List.tryFind](https://fsharp.github.io/fsharp-core-docs/reference/fsharp-collections-listmodule.html#tryFind) and related functions, return an option value. The `List.tryFind` function returns the first element of a list that satisfies a condition if such an element exists, but the option value `None` if not. The variation [List.tryFindIndex](https://fsharp.github.io/fsharp-core-docs/reference/fsharp-collections-listmodule.html#tryFindIndex) returns the index of the element, if one is found, rather than the element itself. These functions are illustrated in the following code.

```fsharp
let list1d = [1; 3; 7; 9; 11; 13; 15; 19; 22; 29; 36]
let isEven x = x % 2 = 0
match List.tryFind isEven list1d with
| Some value -> printfn "The first even value is %d." value
| None -> printfn "There is no even value in the list."

match List.tryFindIndex isEven list1d with
| Some value -> printfn "The first even value is at position %d." value
| None -> printfn "There is no even value in the list."
```

The output is as follows:

```console
The first even value is 22.
The first even value is at position 8.
```

### Arithmetic Operations on Lists

Common arithmetic operations such as sum and average are built into the [List module](https://fsharp.github.io/fsharp-core-docs/reference/fsharp-collections-listmodule.html). To work with [List.sum](https://fsharp.github.io/fsharp-core-docs/reference/fsharp-collections-listmodule.html#sum), the list element type must support the `+` operator and have a zero value. All built-in arithmetic types satisfy these conditions. To work with [List.average](https://fsharp.github.io/fsharp-core-docs/reference/fsharp-collections-listmodule.html#average), the element type must support division without a remainder, which excludes integral types but allows for floating point types. The [List.sumBy](https://fsharp.github.io/fsharp-core-docs/reference/fsharp-collections-listmodule.html#sumBy) and [List.averageBy](https://fsharp.github.io/fsharp-core-docs/reference/fsharp-collections-listmodule.html#averageBy) functions take a function as a parameter, and this function's results are used to calculate the values for the sum or average.

The following code demonstrates the use of `List.sum`, `List.sumBy`, and `List.average`.

```fsharp
// Compute the sum of the first 10 integers by using List.sum.
let sum1 = List.sum [1 .. 10]

// Compute the sum of the squares of the elements of a list by using List.sumBy.
let sum2 = List.sumBy (fun elem -> elem*elem) [1 .. 10]

// Compute the average of the elements of a list by using List.average.
let avg1 = List.average [0.0; 1.0; 1.0; 2.0]

printfn "%f" avg1
```

The output is `1.000000`.

The following code shows the use of `List.averageBy`.

```fsharp
let avg2 = List.averageBy (fun elem -> float elem) [1 .. 10]
printfn "%f" avg2
```

The output is `5.5`.

### Lists and Tuples

Lists that contain tuples can be manipulated by zip and unzip functions. These functions combine two lists of single values into one list of tuples or separate one list of tuples into two lists of single values. The simplest [List.zip](https://fsharp.github.io/fsharp-core-docs/reference/fsharp-collections-listmodule.html#zip) function takes two lists of single elements and produces a single list of tuple pairs. Another version, [List.zip3](https://fsharp.github.io/fsharp-core-docs/reference/fsharp-collections-listmodule.html#zip3), takes three lists of single elements and produces a single list of tuples that have three elements. The following code example demonstrates the use of `List.zip`.

```fsharp
let list1 = [ 1; 2; 3 ]
let list2 = [ -1; -2; -3 ]
let listZip = List.zip list1 list2
printfn "%A" listZip
```

The output is as follows:

```console
[(1, -1); (2, -2); (3; -3)]
```

The following code example demonstrates the use of `List.zip3`.

```fsharp
let list3 = [ 0; 0; 0]
let listZip3 = List.zip3 list1 list2 list3
printfn "%A" listZip3
```

The output is as follows:

```console
[(1, -1, 0); (2, -2, 0); (3, -3, 0)]
```

The corresponding unzip versions, [List.unzip](https://fsharp.github.io/fsharp-core-docs/reference/fsharp-collections-listmodule.html#unzip) and [List.unzip3](https://fsharp.github.io/fsharp-core-docs/reference/fsharp-collections-listmodule.html#unzip3), take lists of tuples and return lists in a tuple, where the first list contains all the elements that were first in each tuple, and the second list contains the second element of each tuple, and so on.

The following code example demonstrates the use of [List.unzip](https://fsharp.github.io/fsharp-core-docs/reference/fsharp-collections-listmodule.html#unzip).

```fsharp
let lists = List.unzip [(1,2); (3,4)]
printfn "%A" lists
printfn "%A %A" (fst lists) (snd lists)
```

The output is as follows:

```console
([1; 3], [2; 4])
[1; 3] [2; 4]
```

The following code example demonstrates the use of [List.unzip3](https://fsharp.github.io/fsharp-core-docs/reference/fsharp-collections-listmodule.html#unzip3).

```fsharp
let listsUnzip3 = List.unzip3 [(1,2,3); (4,5,6)]
printfn "%A" listsUnzip3
```

The output is as follows:

```console
([1; 4], [2; 5], [3; 6])
```

### Operating on List Elements

F# supports a variety of operations on list elements. The simplest is [List.iter](https://fsharp.github.io/fsharp-core-docs/reference/fsharp-collections-listmodule.html#iter), which enables you to call a function on every element of a list. Variations include [List.iter2](https://fsharp.github.io/fsharp-core-docs/reference/fsharp-collections-listmodule.html#iter2), which enables you to perform an operation on elements of two lists, [List.iteri](https://fsharp.github.io/fsharp-core-docs/reference/fsharp-collections-listmodule.html#iteri), which is like `List.iter` except that the index of each element is passed as an argument to the function that is called for each element, and [List.iteri2](https://fsharp.github.io/fsharp-core-docs/reference/fsharp-collections-listmodule.html#iteri2), which is a combination of the functionality of `List.iter2` and `List.iteri`. The following code example illustrates these functions.

```fsharp
let list1 = [1; 2; 3]
let list2 = [4; 5; 6]
List.iter (fun x -> printfn "List.iter: element is %d" x) list1
List.iteri(fun i x -> printfn "List.iteri: element %d is %d" i x) list1
List.iter2 (fun x y -> printfn "List.iter2: elements are %d %d" x y) list1 list2
List.iteri2 (fun i x y ->
                printfn "List.iteri2: element %d of list1 is %d element %d of list2 is %d"
                  i x i y)
            list1 list2
```

The output is as follows:

```console
List.iter: element is 1
List.iter: element is 2
List.iter: element is 3
List.iteri: element 0 is 1
List.iteri: element 1 is 2
List.iteri: element 2 is 3
List.iter2: elements are 1 4
List.iter2: elements are 2 5
List.iter2: elements are 3 6
List.iteri2: element 0 of list1 is 1; element 0 of list2 is 4
List.iteri2: element 1 of list1 is 2; element 1 of list2 is 5
List.iteri2: element 2 of list1 is 3; element 2 of list2 is 6
```

Another frequently used function that transforms list elements is [List.map](https://fsharp.github.io/fsharp-core-docs/reference/fsharp-collections-listmodule.html#map), which enables you to apply a function to each element of a list and put all the results into a new list. [List.map2](https://fsharp.github.io/fsharp-core-docs/reference/fsharp-collections-listmodule.html#map2) and [List.map3](https://fsharp.github.io/fsharp-core-docs/reference/fsharp-collections-listmodule.html#map3) are variations that take multiple lists. You can also use [List.mapi](https://fsharp.github.io/fsharp-core-docs/reference/fsharp-collections-listmodule.html#mapi) and [List.mapi2](https://fsharp.github.io/fsharp-core-docs/reference/fsharp-collections-listmodule.html#mapi2), if, in addition to the element, the function needs to be passed the index of each element. The only difference between `List.mapi2` and `List.mapi` is that `List.mapi2` works with two lists. The following example illustrates [List.map](https://fsharp.github.io/fsharp-core-docs/reference/fsharp-collections-listmodule.html#map).

```fsharp
let list1 = [1; 2; 3]
let newList = List.map (fun x -> x + 1) list1
printfn "%A" newList
```

The output is as follows:

```console
[2; 3; 4]
```

The following example shows the use of `List.map2`.

```fsharp
let list1 = [1; 2; 3]
let list2 = [4; 5; 6]
let sumList = List.map2 (fun x y -> x + y) list1 list2
printfn "%A" sumList
```

The output is as follows:

```console
[5; 7; 9]
```

The following example shows the use of `List.map3`.

```fsharp
let newList2 = List.map3 (fun x y z -> x + y + z) list1 list2 [2; 3; 4]
printfn "%A" newList2
```

The output is as follows:

```console
[7; 10; 13]
```

The following example shows the use of `List.mapi`.

```fsharp
let newListAddIndex = List.mapi (fun i x -> x + i) list1
printfn "%A" newListAddIndex
```

The output is as follows:

```console
[1; 3; 5]
```

The following example shows the use of `List.mapi2`.

```fsharp
let listAddTimesIndex = List.mapi2 (fun i x y -> (x + y) * i) list1 list2
printfn "%A" listAddTimesIndex
```

The output is as follows:

```console
[0; 7; 18]
```

[List.collect](https://fsharp.github.io/fsharp-core-docs/reference/fsharp-collections-listmodule.html#collect) is like `List.map`, except that each element produces a list and all these lists are concatenated into a final list. In the following code, each element of the list generates three numbers. These are all collected into one list.

```fsharp
let collectList = List.collect (fun x -> [for i in 1..3 -> x * i]) list1
printfn "%A" collectList
```

The output is as follows:

```console
[1; 2; 3; 2; 4; 6; 3; 6; 9]
```

You can also use [List.filter](https://fsharp.github.io/fsharp-core-docs/reference/fsharp-collections-listmodule.html#filter), which takes a Boolean condition and produces a new list that consists only of elements that satisfy the given condition.

```fsharp
let evenOnlyList = List.filter (fun x -> x % 2 = 0) [1; 2; 3; 4; 5; 6]
```

The resulting list is `[2; 4; 6]`.

A combination of map and filter, [List.choose](https://fsharp.github.io/fsharp-core-docs/reference/fsharp-collections-listmodule.html#choose) enables you to transform and select elements at the same time. `List.choose` applies a function that returns an option to each element of a list, and returns a new list of the results for elements when the function returns the option value `Some`.

The following code demonstrates the use of `List.choose` to select capitalized words out of a list of words.

```fsharp
let listWords = [ "and"; "Rome"; "Bob"; "apple"; "zebra" ]
let isCapitalized (string1:string) = System.Char.IsUpper string1[0]
let results = List.choose (fun elem ->
    match elem with
    | elem when isCapitalized elem -> Some(elem + "'s")
    | _ -> None) listWords
printfn "%A" results
```

The output is as follows:

```console
["Rome's"; "Bob's"]
```

### Operating on Multiple Lists

Lists can be joined together. To join two lists into one, use [List.append](https://fsharp.github.io/fsharp-core-docs/reference/fsharp-collections-listmodule.html#append). To join more than two lists, use [List.concat](https://fsharp.github.io/fsharp-core-docs/reference/fsharp-collections-listmodule.html#concat).

```fsharp
let list1to10 = List.append [1; 2; 3] [4; 5; 6; 7; 8; 9; 10]
let listResult = List.concat [ [1; 2; 3]; [4; 5; 6]; [7; 8; 9] ]
List.iter (fun elem -> printf "%d " elem) list1to10
printfn ""
List.iter (fun elem -> printf "%d " elem) listResult
```

### Fold and Scan Operations

Some list operations involve interdependencies between all of the list elements. The fold and scan operations are like `List.iter` and `List.map` in that you invoke a function on each element, but these operations provide an additional parameter called the *accumulator* that carries information through the computation.

Use `List.fold` to perform a calculation on a list.

The following code example demonstrates the use of [List.fold](https://fsharp.github.io/fsharp-core-docs/reference/fsharp-collections-listmodule.html#fold) to perform various operations.

The list is traversed; the accumulator `acc` is a value that is passed along as the calculation proceeds. The first argument takes the accumulator and the list element, and returns the interim result of the calculation for that list element. The second argument is the initial value of the accumulator.

```fsharp
let sumList list = List.fold (fun acc elem -> acc + elem) 0 list
printfn "Sum of the elements of list %A is %d." [ 1 .. 3 ] (sumList [ 1 .. 3 ])

// The following example computes the average of a list.
let averageList list = (List.fold (fun acc elem -> acc + float elem) 0.0 list / float list.Length)

// The following example computes the standard deviation of a list.
// The standard deviation is computed by taking the square root of the
// sum of the variances, which are the differences between each value
// and the average.
let stdDevList list =
    let avg = averageList list
    sqrt (List.fold (fun acc elem -> acc + (float elem - avg) ** 2.0 ) 0.0 list / float list.Length)

let testList listTest =
    printfn "List %A average: %f stddev: %f" listTest (averageList listTest) (stdDevList listTest)

testList [1; 1; 1]
testList [1; 2; 1]
testList [1; 2; 3]

// List.fold is the same as to List.iter when the accumulator is not used.
let printList list = List.fold (fun acc elem -> printfn "%A" elem) () list
printList [0.0; 1.0; 2.5; 5.1 ]

// The following example uses List.fold to reverse a list.
// The accumulator starts out as the empty list, and the function uses the cons operator
// to add each successive element to the head of the accumulator list, resulting in a
// reversed form of the list.
let reverseList list = List.fold (fun acc elem -> elem::acc) [] list
printfn "%A" (reverseList [1 .. 10])
```

The versions of these functions that have a digit in the function name operate on more than one list. For example, [List.fold2](https://fsharp.github.io/fsharp-core-docs/reference/fsharp-collections-listmodule.html#fold2) performs computations on two lists.

The following example demonstrates the use of `List.fold2`.

```fsharp
// Use List.fold2 to perform computations over two lists (of equal size) at the same time.
// Example: Sum the greater element at each list position.
let sumGreatest list1 list2 = List.fold2 (fun acc elem1 elem2 ->
                                              acc + max elem1 elem2) 0 list1 list2

let sum = sumGreatest [1; 2; 3] [3; 2; 1]
printfn "The sum of the greater of each pair of elements in the two lists is %d." sum
```

`List.fold` and [List.scan](https://fsharp.github.io/fsharp-core-docs/reference/fsharp-collections-listmodule.html#scan) differ in that `List.fold` returns the final value of the extra parameter, but `List.scan` returns the list of the intermediate values (along with the final value) of the extra parameter.

Each of these functions includes a reverse variation, for example, [List.foldBack](https://fsharp.github.io/fsharp-core-docs/reference/fsharp-collections-listmodule.html#foldBack), which differs in the order in which the list is traversed and the order of the arguments. Also, `List.fold` and `List.foldBack` have variations, [List.fold2](https://fsharp.github.io/fsharp-core-docs/reference/fsharp-collections-listmodule.html#fold2) and [List.foldBack2](https://fsharp.github.io/fsharp-core-docs/reference/fsharp-collections-listmodule.html#foldBack2), that take two lists of equal length. The function that executes on each element can use corresponding elements of both lists to perform some action. The element types of the two lists can be different, as in the following example, in which one list contains transaction amounts for a bank account, and the other list contains the type of transaction: deposit or withdrawal.

```fsharp
// Discriminated union type that encodes the transaction type.
type Transaction =
    | Deposit
    | Withdrawal

let transactionTypes = [Deposit; Deposit; Withdrawal]
let transactionAmounts = [100.00; 1000.00; 95.00 ]
let initialBalance = 200.00

// Use fold2 to perform a calculation on the list to update the account balance.
let endingBalance = List.fold2 (fun acc elem1 elem2 ->
                                match elem1 with
                                | Deposit -> acc + elem2
                                | Withdrawal -> acc - elem2)
                                initialBalance
                                transactionTypes
                                transactionAmounts
printfn "%f" endingBalance
```

For a calculation like summation, `List.fold` and `List.foldBack` have the same effect because the result does not depend on the order of traversal. In the following example, `List.foldBack` is used to add the elements in a list.

```fsharp
let sumListBack list = List.foldBack (fun elem acc -> acc + elem) list 0
printfn "%d" (sumListBack [1; 2; 3])

// For a calculation in which the order of traversal is important, fold and foldBack have different
// results. For example, replacing fold with foldBack in the listReverse function
// produces a function that copies the list, rather than reversing it.
let copyList list = List.foldBack (fun elem acc -> elem::acc) list []
printfn "%A" (copyList [1 .. 10])
```

The following example returns to the bank account example. This time a new transaction type is added: an interest calculation. The ending balance now depends on the order of transactions.

```fsharp
type Transaction2 =
    | Deposit
    | Withdrawal
    | Interest

let transactionTypes2 = [Deposit; Deposit; Withdrawal; Interest]
let transactionAmounts2 = [100.00; 1000.00; 95.00; 0.05 / 12.0 ]
let initialBalance2 = 200.00

// Because fold2 processes the lists by starting at the head element,
// the interest is calculated last, on the balance of 1205.00.
let endingBalance2 = List.fold2 (fun acc elem1 elem2 ->
                                match elem1 with
                                | Deposit -> acc + elem2
                                | Withdrawal -> acc - elem2
                                | Interest -> acc * (1.0 + elem2))
                                initialBalance2
                                transactionTypes2
                                transactionAmounts2
printfn "%f" endingBalance2


// Because foldBack2 processes the lists by starting at end of the list,
// the interest is calculated first, on the balance of only 200.00.
let endingBalance3 = List.foldBack2 (fun elem1 elem2 acc ->
                                match elem1 with
                                | Deposit -> acc + elem2
                                | Withdrawal -> acc - elem2
                                | Interest -> acc * (1.0 + elem2))
                                transactionTypes2
                                transactionAmounts2
                                initialBalance2
printfn "%f" endingBalance3
```

The function [List.reduce](https://fsharp.github.io/fsharp-core-docs/reference/fsharp-collections-listmodule.html#reduce) is somewhat like `List.fold` and `List.scan`, except that instead of passing around a separate accumulator, `List.reduce` takes a function that takes two arguments of the element type instead of just one, and one of those arguments acts as the accumulator, meaning that it stores the intermediate result of the computation. `List.reduce` starts by operating on the first two list elements, and then uses the result of the operation along with the next element. Because there is not a separate accumulator that has its own type, `List.reduce` can be used in place of `List.fold` only when the accumulator and the element type have the same type. The following code demonstrates the use of `List.reduce`. `List.reduce` throws an exception if the list provided has no elements.

In the following code, the first call to the lambda expression is given the arguments 2 and 4, and returns 6, and the next call is given the arguments 6 and 10, so the result is 16.

```fsharp
let sumAList list =
    try
        List.reduce (fun acc elem -> acc + elem) list
    with
       | :? System.ArgumentException as exc -> 0

let resultSum = sumAList [2; 4; 10]
printfn "%d " resultSum
```

### Converting Between Lists and Other Collection Types

The `List` module provides functions for converting to and from both sequences and arrays. To convert to or from a sequence, use [List.toSeq](https://fsharp.github.io/fsharp-core-docs/reference/fsharp-collections-listmodule.html#toSeq) or [List.ofSeq](https://fsharp.github.io/fsharp-core-docs/reference/fsharp-collections-listmodule.html#ofSeq). To convert to or from an array, use [List.toArray](https://fsharp.github.io/fsharp-core-docs/reference/fsharp-collections-listmodule.html#toArray) or [List.ofArray](https://fsharp.github.io/fsharp-core-docs/reference/fsharp-collections-listmodule.html#ofArray).

### Additional Operations

For information about additional operations on lists, see the library reference topic [List Module](https://fsharp.github.io/fsharp-core-docs/reference/fsharp-collections-listmodule.html).

## See also

- F# Language Reference
- F# Types
- Sequences
- Arrays
- Options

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

# Units of Measure

Floating point and signed integer values in F# can have associated units of measure, which are typically used to indicate length, volume, mass, and so on. By using quantities with units, you enable the compiler to verify that arithmetic relationships have the correct units, which helps prevent programming errors.

> Note:
> These examples demonstrates correctness in arithmetic computations involving units of measure, the feature can also be leveraged for adding type safe annotation with zero representation costs to other types, with approach such as [FSharp.UMX](https://github.com/fsprojects/FSharp.UMX) project.

## Syntax

```fsharp
[<Measure>] type unit-name [ = measure ]
```

## Remarks

The previous syntax defines *unit-name* as a unit of measure. The optional part is used to define a new measure in terms of previously defined units. For example, the following line defines the measure `cm` (centimeter).

```fsharp
[<Measure>] type cm
```

The following line defines the measure `ml` (milliliter) as a cubic centimeter (`cm^3`).

```fsharp
[<Measure>] type ml = cm^3
```

In the previous syntax, *measure* is a formula that involves units. In formulas that involve units, integral powers are supported (positive and negative), spaces between units indicate a product of the two units, `*` also indicates a product of units, and `/` indicates a quotient of units. For a reciprocal unit, you can either use a negative integer power or a `/` that indicates a separation between the numerator and denominator of a unit formula. Multiple units in the denominator should be surrounded by parentheses. Units separated by spaces after a `/` are interpreted as being part of the denominator, but any units following a `*` are interpreted as being part of the numerator.

You can use 1 in unit expressions, either alone to indicate a dimensionless quantity, or together with other units, such as in the numerator. For example, the units for a rate would be written as `1/s`, where `s` indicates seconds. Parentheses are not used in unit formulas. You do not specify numeric conversion constants in the unit formulas; however, you can define conversion constants with units separately and use them in unit-checked computations.

Unit formulas that mean the same thing can be written in various equivalent ways. Therefore, the compiler converts unit formulas into a consistent form, which converts negative powers to reciprocals, groups units into a single numerator and a denominator, and alphabetizes the units in the numerator and denominator.

For example, the unit formulas `kg m s^-2` and `m /s s * kg` are both converted to `kg m/s^2`.

You use units of measure in floating point expressions. Using floating point numbers together with associated units of measure adds another level of type safety and helps avoid the unit mismatch errors that can occur in formulas when you use weakly typed floating point numbers. If you write a floating point expression that uses units, the units in the expression must match.

You can annotate literals with a unit formula in angle brackets, as shown in the following examples.

```fsharp
1.0<cm>
55.0<miles/hour>
```

You do not put a space between the number and the angle bracket; however, you can include a literal suffix such as `f`, as in the following example.

```fsharp
// The f indicates single-precision floating point.
55.0f<miles/hour>
```

Such an annotation changes the type of the literal from its primitive type (such as `float`) to a dimensioned type, such as `float<cm>` or, in this case, `float<miles/hour>`. A unit annotation of `<1>` indicates a dimensionless quantity, and its type is equivalent to the primitive type without a unit parameter.

The type of a unit of measure is a floating point or signed integral type together with an extra unit annotation, indicated in brackets. Thus, when you write the type of a conversion from `g` (grams) to `kg` (kilograms), you describe the types as follows.

```fsharp
let convertg2kg (x : float<g>) = x / 1000.0<g/kg>
```

Units of measure are used for compile-time unit checking but are not persisted in the run-time environment. Therefore, they do not affect performance.

Units of measure can be applied to any type, not just floating point types; however, only floating point types, signed integral types, and decimal types support dimensioned quantities. Therefore, it only makes sense to use units of measure on the primitive types and on aggregates that contain these primitive types.

The following example illustrates the use of units of measure.

```fsharp
// Mass, grams.
[<Measure>] type g
// Mass, kilograms.
[<Measure>] type kg
// Weight, pounds.
[<Measure>] type lb

// Distance, meters.
[<Measure>] type m
// Distance, cm
[<Measure>] type cm

// Distance, inches.
[<Measure>] type inch
// Distance, feet
[<Measure>] type ft

// Time, seconds.
[<Measure>] type s

// Force, Newtons.
[<Measure>] type N = kg m / s^2

// Pressure, bar.
[<Measure>] type bar
// Pressure, Pascals
[<Measure>] type Pa = N / m^2

// Volume, milliliters.
[<Measure>] type ml
// Volume, liters.
[<Measure>] type L

// Define conversion constants.
let gramsPerKilogram : float<g kg^-1> = 1000.0<g/kg>
let cmPerMeter : float<cm/m> = 100.0<cm/m>
let cmPerInch : float<cm/inch> = 2.54<cm/inch>

let mlPerCubicCentimeter : float<ml/cm^3> = 1.0<ml/cm^3>
let mlPerLiter : float<ml/L> = 1000.0<ml/L>

// Define conversion functions.
let convertGramsToKilograms (x : float<g>) = x / gramsPerKilogram
let convertCentimetersToInches (x : float<cm>) = x / cmPerInch
```

The following code example illustrates how to convert from a dimensionless floating point number to a dimensioned floating point value. You just multiply by 1.0, applying the dimensions to the 1.0. You can abstract this into a function like `degreesFahrenheit`.

Also, when you pass dimensioned values to functions that expect dimensionless floating point numbers, you must cancel out the units or cast to `float` by using the `float` operator. In this example, you divide by `1.0<degC>` for the arguments to `printf` because `printf` expects dimensionless quantities.

```fsharp
[<Measure>] type degC // temperature, Celsius/Centigrade
[<Measure>] type degF // temperature, Fahrenheit

let convertCtoF ( temp : float<degC> ) = 9.0<degF> / 5.0<degC> * temp + 32.0<degF>
let convertFtoC ( temp: float<degF> ) = 5.0<degC> / 9.0<degF> * ( temp - 32.0<degF>)

// Define conversion functions from dimensionless floating point values.
let degreesFahrenheit temp = temp * 1.0<degF>
let degreesCelsius temp = temp * 1.0<degC>

printfn "Enter a temperature in degrees Fahrenheit."
let input = System.Console.ReadLine()
let parsedOk, floatValue = System.Double.TryParse(input)
if parsedOk
   then
      printfn "That temperature in Celsius is %8.2f degrees C." ((convertFtoC (degreesFahrenheit floatValue))/(1.0<degC>))
   else
      printfn "Error parsing input."
```

The following example session shows the outputs from and inputs to this code.

```console
Enter a temperature in degrees Fahrenheit.
90
That temperature in degrees Celsius is    32.22.
```

## Primitive Types supporting Units of Measure

The following types or type abbreviation aliases support unit-of-measure annotations:

 F# alias     | CLR Type
--------------|------------------
`float32`/`single`     | `System.Single`
`float`/`double`     | `System.Double`
`decimal` | `System.Decimal`
`sbyte`/`int8`       | `System.SByte`
`int16`       | `System.Int16`
`int`/`int32`      | `System.Int32`
`int64`      | `System.Int64`
`byte`/`uint8`       | `System.Byte`
`uint16`     | `System.UInt16`
`uint`/`uint32`     | `System.UInt32`
`uint64`     | `System.UIn64`
`nativeint`  | `System.IntPtr`
`unativeint` | `System.UIntPtr`

For example, you can annotate an unsigned integer as follows:

```fsharp
[<Measure>]
type days

let better_age = 3u<days>
```

The addition of unsigned integer types to this feature is documented in [F# RFC FS-1091](https://github.com/fsharp/fslang-design/blob/main/FSharp-6.0/FS-1091-Extend-Units-of-Measure.md).

## Pre-defined Units of Measure

A unit library is available in the `FSharp.Data.UnitSystems.SI` namespace. It includes SI units in both their symbol form (like `m` for meter) in the `UnitSymbols` subnamespace, and in their full name (like `meter` for meter) in the `UnitNames` subnamespace.

## Using Generic Units

You can write generic functions that operate on data that has an associated unit of measure. You do this by specifying a type together with a generic unit as a type parameter, as shown in the following code example.

```fsharp
// Distance, meters.
[<Measure>] type m
// Time, seconds.
[<Measure>] type s

let genericSumUnits ( x : float<'u>) (y: float<'u>) = x + y

let v1 = 3.1<m/s>
let v2 = 2.7<m/s>
let x1 = 1.2<m>
let t1 = 1.0<s>

// OK: a function that has unit consistency checking.
let result1 = genericSumUnits v1 v2
// Error reported: mismatched units.
// Uncomment to see error.
// let result2 = genericSumUnits v1 x1
```

## Creating Collection Types with Generic Units

The following code shows how to create an aggregate type that consists of individual floating point values that have units that are generic. This enables a single type to be created that works with a variety of units. Also, generic units preserve type safety by ensuring that a generic type that has one set of units is a different type than the same generic type with a different set of units. The basis of this technique is that the `Measure` attribute can be applied to the type parameter.

```fsharp
// Distance, meters.
[<Measure>] type m
// Time, seconds.
[<Measure>] type s

// Define a vector together with a measure type parameter.
// Note the attribute applied to the type parameter.
type vector3D<[<Measure>] 'u> = { x : float<'u>; y : float<'u>; z : float<'u>}

// Create instances that have two different measures.
// Create a position vector.
let xvec : vector3D<m> = { x = 0.0<m>; y = 0.0<m>; z = 0.0<m> }
// Create a velocity vector.
let v1vec : vector3D<m/s> = { x = 1.0<m/s>; y = -1.0<m/s>; z = 0.0<m/s> }
```

## Units at Runtime

Units of measure are used for static type checking. When floating point values are compiled, the units of measure are eliminated, so the units are lost at run time. Therefore, any attempt to implement functionality that depends on checking the units at run time is not possible. For example, implementing a `ToString` function to print out the units is not possible.

## Conversions

To convert a type that has units (for example, `float<'u>`) to a type that does not have units, you can use the standard conversion function. For example, you can use `float` to convert to a `float` value that does not have units, as shown in the following code.

```fsharp
[<Measure>]
type cm
let length = 12.0<cm>
let x = float length
```

To convert a unitless value to a value that has units, you can multiply by a 1 or 1.0 value that is annotated with the appropriate units. However, for writing interoperability layers, there are also some explicit functions that you can use to convert unitless values to values with units. These are in the [FSharp.Core.LanguagePrimitives](https://fsharp.github.io/fsharp-core-docs/reference/fsharp-core-languageprimitives.html) module. For example, to convert from a unitless `float` to a `float<cm>`, use [FloatWithMeasure](https://fsharp.github.io/fsharp-core-docs/reference/fsharp-core-languageprimitives.html#FloatWithMeasure), as shown in the following code.

```fsharp
open Microsoft.FSharp.Core
let height:float<cm> = LanguagePrimitives.FloatWithMeasure x
```

## See also

- F# Language Reference

# Operator Overloading

This topic describes how to overload arithmetic operators in a class or record type, and at the global level.

## Syntax

```fsharp
// Overloading an operator as a class or record member.
static member (operator-symbols) (parameter-list) =
    method-body
// Overloading an operator at the global level
let [inline] (operator-symbols) parameter-list = function-body
```

## Remarks

In the previous syntax, the *operator-symbol* is one of `+`, `-`, `*`, `/`, `=`, and so on. The *parameter-list* specifies the operands in the order they appear in the usual syntax for that operator. The *method-body* constructs the resulting value.

Operator overloads for operators must be static. Operator overloads for unary operators, such as `+` and `-`, must use a tilde (`~`) in the *operator-symbol* to indicate that the operator is a unary operator and not a binary operator, as shown in the following declaration.

```fsharp
static member (~-) (v : Vector)
```

The following code illustrates a vector class that has just two operators, one for unary minus and one for multiplication by a scalar. In the example, two overloads for scalar multiplication are needed because the operator must work regardless of the order in which the vector and scalar appear.

```fsharp
type Vector(x: float, y : float) =
   member this.x = x
   member this.y = y
   static member (~-) (v : Vector) =
     Vector(-1.0 * v.x, -1.0 * v.y)
   static member (*) (v : Vector, a) =
     Vector(a * v.x, a * v.y)
   static member (*) (a, v: Vector) =
     Vector(a * v.x, a * v.y)
   override this.ToString() =
     this.x.ToString() + " " + this.y.ToString()

let v1 = Vector(1.0, 2.0)

let v2 = v1 * 2.0
let v3 = 2.0 * v1

let v4 = - v2

printfn "%s" (v1.ToString())
printfn "%s" (v2.ToString())
printfn "%s" (v3.ToString())
printfn "%s" (v4.ToString())
```

**Output:**

```console
1 2
2 4
2 4
-2 -4
```

## Creating New Operators

You can overload all the standard operators, but you can also create new operators out of sequences of certain characters. Allowed operator characters are `!`, `$`, `%`, `&`, `*`, `+`, `-`, `.`, `/`, `<`, `=`, `>`, `?`, `@`, `^`, `|`, and `~`. The `~` character has the special meaning of making an operator unary, and is not part of the operator character sequence. Not all operators can be made unary.

Depending on the exact character sequence you use, your operator will have a certain precedence and associativity. Associativity can be either left to right or right to left and is used whenever operators of the same level of precedence appear in sequence without parentheses.

The operator character `.` does not affect precedence, so that, for example, if you want to define your own version of multiplication that has the same precedence and associativity as ordinary multiplication, you could create operators such as `.*`.

The `$` operator must stand alone and without additional symbols.

A table that shows the precedence of all operators in F# can be found in Symbol and Operator Reference.

## Overloaded Operator Names

When the F# compiler compiles an operator expression, it generates a method that has a compiler-generated name for that operator. This is the name that appears in the common intermediate language (CIL) for the method, and also in reflection and IntelliSense. You do not normally need to use these names in F# code.

The following table shows the standard operators and their corresponding generated names.

|Operator|Generated name|
|--------|--------------|
|`[]`|`op_Nil`|
|`::`|`op_Cons`|
|`+`|`op_Addition`|
|`-`|`op_Subtraction`|
|`*`|`op_Multiply`|
|`/`|`op_Division`|
|`@`|`op_Append`|
|`^`|`op_Concatenate`|
|`%`|`op_Modulus`|
|`&&&`|`op_BitwiseAnd`|
|<code>&#124;&#124;&#124;</code>|`op_BitwiseOr`|
|`^^^`|`op_ExclusiveOr`|
|`<<<`|`op_LeftShift`|
|`~~~`|`op_LogicalNot`|
|`>>>`|`op_RightShift`|
|`~+`|`op_UnaryPlus`|
|`~-`|`op_UnaryNegation`|
|`=`|`op_Equality`|
|`<=`|`op_LessThanOrEqual`|
|`>=`|`op_GreaterThanOrEqual`|
|`<`|`op_LessThan`|
|`>`|`op_GreaterThan`|
|`?`|`op_Dynamic`|
|`?<-`|`op_DynamicAssignment`|
|<code>&#124;></code>|`op_PipeRight`|
|<code><&#124;</code>|`op_PipeLeft`|
|`!`|`op_Dereference`|
|`>>`|`op_ComposeRight`|
|`<<`|`op_ComposeLeft`|
|`<@ @>`|`op_Quotation`|
|`<@@ @@>`|`op_QuotationUntyped`|
|`+=`|`op_AdditionAssignment`|
|`-=`|`op_SubtractionAssignment`|
|`*=`|`op_MultiplyAssignment`|
|`/=`|`op_DivisionAssignment`|
|`..`|`op_Range`|
|`.. ..`|`op_RangeStep`|

Note that the `not` operator in F# does not emit `op_Inequality` because it is not a symbolic operator. It is a function that emits IL that negates a boolean expression.

Other combinations of operator characters that are not listed here can be used as operators and have names that are made up by concatenating names for the individual characters from the following table. For example, `+!` becomes `op_PlusBang`.

|Operator character|Name|
|------------------|----|
|`>`|`Greater`|
|`<`|`Less`|
|`+`|`Plus`|
|`-`|`Minus`|
|`*`|`Multiply`|
|`/`|`Divide`|
|`=`|`Equals`|
|`~`|`Twiddle`|
|`$`|`Dollar`|
|`%`|`Percent`|
|`.`|`Dot`|
|`&`|`Amp`|
|<code>&#124;</code>|`Bar`|
|`@`|`At`|
|`^`|`Hat`|
|`!`|`Bang`|
|`?`|`Qmark`|
|`(`|`LParen`|
|`,`|`Comma`|
|`)`|`RParen`|
|`[`|`LBrack`|
|`]`|`RBrack`|
|`:`|`Colon`|

Use of `:` in custom operators is partially reserved. It may only be used in operators where the first character is `>` or `.` where the first character after any number of leading `.` is `>` e.g. `>:` or `.>:`.

## Prefix and Infix Operators

*Prefix* operators are expected to be placed in front of an operand or operands, much like a function. *Infix* operators are expected to be placed between the two operands.

Only certain operators can be used as prefix operators. Some operators are always prefix operators, others can be infix or prefix, and the rest are always infix operators. Operators that begin with `!`, except `!=`, and the operator `~`, or repeated sequences of `~`, are always prefix operators. The operators `+`, `-`, `+.`, `-.`, `&`, `&&`, `%`, and `%%` can be prefix operators or infix operators. You distinguish the prefix version of these operators from the infix version by adding a `~` at the beginning of a prefix operator when it is defined. The `~` is not used when you use the operator, only when it is defined.

## Example

The following code illustrates the use of operator overloading to implement a fraction type. A fraction is represented by a numerator and a denominator. The function `hcf` is used to determine the highest common factor, which is used to reduce fractions.

```fsharp
// Determine the highest common factor between
// two positive integers, a helper for reducing
// fractions.
let rec hcf a b =
  if a = 0u then b
  elif a<b then hcf a (b - a)
  else hcf (a - b) b

// type Fraction: represents a positive fraction
// (positive rational number).
type Fraction =
   {
      // n: Numerator of fraction.
      n : uint32
      // d: Denominator of fraction.
      d : uint32
   }

   // Produce a string representation. If the
   // denominator is "1", do not display it.
   override this.ToString() =
      if (this.d = 1u)
        then this.n.ToString()
        else this.n.ToString() + "/" + this.d.ToString()

   // Add two fractions.
   static member (+) (f1 : Fraction, f2 : Fraction) =
      let nTemp = f1.n * f2.d + f2.n * f1.d
      let dTemp = f1.d * f2.d
      let hcfTemp = hcf nTemp dTemp
      { n = nTemp / hcfTemp; d = dTemp / hcfTemp }

   // Adds a fraction and a positive integer.
   static member (+) (f1: Fraction, i : uint32) =
      let nTemp = f1.n + i * f1.d
      let dTemp = f1.d
      let hcfTemp = hcf nTemp dTemp
      { n = nTemp / hcfTemp; d = dTemp / hcfTemp }

   // Adds a positive integer and a fraction.
   static member (+) (i : uint32, f2: Fraction) =
      let nTemp = f2.n + i * f2.d
      let dTemp = f2.d
      let hcfTemp = hcf nTemp dTemp
      { n = nTemp / hcfTemp; d = dTemp / hcfTemp }

   // Subtract one fraction from another.
   static member (-) (f1 : Fraction, f2 : Fraction) =
      if (f2.n * f1.d > f1.n * f2.d)
        then failwith "This operation results in a negative number, which is not supported."
      let nTemp = f1.n * f2.d - f2.n * f1.d
      let dTemp = f1.d * f2.d
      let hcfTemp = hcf nTemp dTemp
      { n = nTemp / hcfTemp; d = dTemp / hcfTemp }

   // Multiply two fractions.
   static member (*) (f1 : Fraction, f2 : Fraction) =
      let nTemp = f1.n * f2.n
      let dTemp = f1.d * f2.d
      let hcfTemp = hcf nTemp dTemp
      { n = nTemp / hcfTemp; d = dTemp / hcfTemp }

   // Divide two fractions.
   static member (/) (f1 : Fraction, f2 : Fraction) =
      let nTemp = f1.n * f2.d
      let dTemp = f2.n * f1.d
      let hcfTemp = hcf nTemp dTemp
      { n = nTemp / hcfTemp; d = dTemp / hcfTemp }

   // A full set of operators can be quite lengthy. For example,
   // consider operators that support other integral data types,
   // with fractions, on the left side and the right side for each.
   // Also consider implementing unary operators.

let fraction1 = { n = 3u; d = 4u }
let fraction2 = { n = 1u; d = 2u }
let result1 = fraction1 + fraction2
let result2 = fraction1 - fraction2
let result3 = fraction1 * fraction2
let result4 = fraction1 / fraction2
let result5 = fraction1 + 1u
printfn "%s + %s = %s" (fraction1.ToString()) (fraction2.ToString()) (result1.ToString())
printfn "%s - %s = %s" (fraction1.ToString()) (fraction2.ToString()) (result2.ToString())
printfn "%s * %s = %s" (fraction1.ToString()) (fraction2.ToString()) (result3.ToString())
printfn "%s / %s = %s" (fraction1.ToString()) (fraction2.ToString()) (result4.ToString())
printfn "%s + 1 = %s" (fraction1.ToString()) (result5.ToString())
```

**Output:**

```console
3/4 + 1/2 = 5/4
3/4 - 1/2 = 1/4
3/4 * 1/2 = 3/8
3/4 / 1/2 = 3/2
3/4 + 1 = 7/4
```

## Operators at the Global Level

You can also define operators at the global level. The following code defines an operator `+?`.

```fsharp
let inline (+?) (x: int) (y: int) = x + 2*y
printf "%d" (10 +? 1)
```

The output of the above code is `12`.

You can redefine the regular arithmetic operators in this manner because the scoping rules for F# dictate that newly defined operators take precedence over the built-in operators.

The keyword `inline` is often used with global operators, which are often small functions that are best integrated into the calling code. Making operator functions inline also enables them to work with statically resolved type parameters to produce statically resolved generic code. For more information, see Inline Functions and Statically Resolved Type Parameters.

## Operators supplied by extensions

To combine existing types without wrappers, F# 11.2 can use optional extension operators as SRTP witnesses. These adapters add counts and append observation lists:

```fsharp
type System.Int32 with
        static member (++) (left: int, right: int) = left + right

    type List<'T> with
        static member (++) (left: 'T list, right: 'T list) = left @ right

    type ('T1 * 'T2) with
        static member inline (++) ((a, b), (c, d)) = (a ++ c, b ++ d)
```

In the .NET 11.0.100 SDK, enable preview at native tuple headers and extension-solving call sites. Built-in primitive solutions retain priority. See Extension members for SRTP constraints for language settings, complete calls, scope, and limits.

## See also

- Members

# Generics

F# function values, methods, properties, and aggregate types such as classes, records, and discriminated unions can be *generic*. Generic constructs contain at least one type parameter, which is usually supplied by the user of the generic construct. Generic functions and types enable you to write code that works with a variety of types without repeating the code for each type. Making your code generic can be simple in F#, because often your code is implicitly inferred to be generic by the compiler's type inference and automatic generalization mechanisms.

## Syntax

```fsharp
// Explicitly generic function.
let function-name<type-parameters> parameter-list =
function-body

// Explicitly generic method.
[ static ] member object-identifier.method-name<type-parameters> parameter-list [ return-type ] =
method-body

// Explicitly generic class, record, interface, structure,
// or discriminated union.
type type-name<type-parameters> type-definition
```

## Remarks

The declaration of an explicitly generic function or type is much like that of a non-generic function or type, except for the specification (and use) of the type parameters, in angle brackets after the function or type name.

Declarations are often implicitly generic. If you do not fully specify the type of every parameter that is used to compose a function or type, the compiler attempts to infer the type of each parameter, value, and variable from the code you write. For more information, see Type Inference. If the code for your type or function does not otherwise constrain the types of parameters, the function or type is implicitly generic. This process is named *automatic generalization*. There are some limits on automatic generalization. For example, if the F# compiler is unable to infer the types for a generic construct, the compiler reports an error that refers to a restriction called the *value restriction*. In that case, you may have to add some type annotations. For more information about automatic generalization and the value restriction, and how to change your code to address the problem, see Automatic Generalization.

In the previous syntax, *type-parameters* is a comma-separated list of parameters that represent unknown types, each of which starts with a single quotation mark, optionally with a constraint clause that further limits what types may be used for that type parameter. For the syntax for constraint clauses of various kinds and other information about constraints, see Constraints.

The *type-definition* in the syntax is the same as the type definition for a non-generic type. It includes the constructor parameters for a class type, an optional `as` clause, the equal symbol, the record fields, the `inherit` clause, the choices for a discriminated union, `let` and `do` bindings, member definitions, and anything else permitted in a non-generic type definition.

The other syntax elements are the same as those for non-generic functions and types. For example, *object-identifier* is an identifier that represents the containing object itself.

Properties, fields, and constructors cannot be more generic than the enclosing type. Also, values in a module cannot be generic.

## Implicitly Generic Constructs

When the F# compiler infers the types in your code, it automatically treats any function that can be generic as generic. If you specify a type explicitly, such as a parameter type, you prevent automatic generalization.

In the following code example, `makeList` is generic, even though neither it nor its parameters are explicitly declared as generic.

```fsharp
let makeList a b = [ a; b ]
```

The signature of the function is inferred to be `'a -> 'a -> 'a list`. Note that `a` and `b` in this example are inferred to have the same type. This is because they are included in a list together, and all elements of a list must be of the same type.

You can also make a function generic by using the single quotation mark syntax in a type annotation to indicate that a parameter type is a generic type parameter. In the following code, `function1` is generic because its parameters are declared in this manner, as type parameters.

```fsharp
let function1 (x: 'a) (y: 'a) = printfn "%A %A" x y
```

## Explicitly Generic Constructs

You can also make a function generic by explicitly declaring its type parameters in angle brackets (`<type-parameter>`). The following code illustrates this.

```fsharp
let function2<'T> (x: 'T) (y: 'T) = printfn "%A, %A" x y
```

## Using Generic Constructs

When you use generic functions or methods, you might not have to specify the type arguments. The compiler uses type inference to infer the appropriate type arguments. If there is still an ambiguity, you can supply type arguments in angle brackets, separating multiple type arguments with commas.

The following code shows the use of the functions that are defined in the previous sections.

```fsharp
// In this case, the type argument is inferred to be int.
function1 10 20
// In this case, the type argument is float.
function1 10.0 20.0
// Type arguments can be specified, but should only be specified
// if the type parameters are declared explicitly. If specified,
// they have an effect on type inference, so in this example,
// a and b are inferred to have type int.
let function3 a b =
    // The compiler reports a warning:
    function1<int> a b
    // No warning.
    function2<int> a b
```

> Note:
> There are two ways to refer to a generic type by name. For example, `list<int>` and `int list` are two ways to refer to a generic type `list` that has a single type argument `int`. The latter form is conventionally used only with built-in F# types such as `list` and `option`. If there are multiple type arguments, you normally use the syntax `Dictionary<int, string>` but you can also use the syntax `(int, string) Dictionary`.

## Wildcards as Type Arguments

To specify that a type argument should be inferred by the compiler, you can use the underscore, or wildcard symbol (`_`), instead of a named type argument. This is shown in the following code.

```fsharp
let printSequence (sequence1: Collections.seq<_>) =
    Seq.iter (fun elem -> printf "%s " (elem.ToString())) sequence1
```

## Constraints in Generic Types and Functions

In a generic type or function definition, you can use only those constructs that are known to be available on the generic type parameter. This is required to enable the verification of function and method calls at compile time. If you declare your type parameters explicitly, you can apply an explicit constraint to a generic type parameter to notify the compiler that certain methods and functions are available. However, if you allow the F# compiler to infer your generic parameter types, it will determine the appropriate constraints for you. For more information, see Constraints.

## Statically Resolved Type Parameters

There are two kinds of type parameters that can be used in F# programs. The first are generic type parameters of the kind described in the previous sections. This first kind of type parameter is equivalent to the generic type parameters that are used in languages such as Visual Basic and C#. Another kind of type parameter is specific to F# and is referred to as a *statically resolved type parameter*. For information about these constructs, see Statically Resolved Type Parameters.

## Examples

```fsharp
// A generic function.
// In this example, the generic type parameter 'a makes function3 generic.
let function3 (x: 'a) (y: 'a) = printf "%A %A" x y

// A generic record, with the type parameter in angle brackets.
type GR<'a> = { Field1: 'a; Field2: 'a }

// A generic class.
type C<'a>(a: 'a, b: 'a) =
    let z = a
    let y = b
    member this.GenericMethod(x: 'a) = printfn "%A %A %A" x y z

// A generic discriminated union.
type U<'a> =
    | Choice1 of 'a
    | Choice2 of 'a * 'a

type Test() =
    // A generic member
    member this.Function1<'a>(x, y) = printfn "%A, %A" x y

    // A generic abstract method.
    abstract abstractMethod<'a, 'b> : 'a * 'b -> unit
    override this.abstractMethod<'a, 'b>(x: 'a, y: 'b) = printfn "%A, %A" x y
```

## See also

- Language Reference
- Types
- Statically Resolved Type Parameters
- Generics
- Automatic Generalization
- Constraints

# Automatic Generalization

F# uses type inference to evaluate the types of functions and expressions. This topic describes how F# automatically generalizes the arguments and types of functions so that they work with multiple types when this is possible.

## Automatic Generalization

The F# compiler, when it performs type inference on a function, determines whether a given parameter can be generic. The compiler examines each parameter and determines whether the function has a dependency on the specific type of that parameter. If it does not, the type is inferred to be generic.

The following code example illustrates a function that the compiler infers to be generic.

```fsharp
let max a b = if a > b then a else b
```

The type is inferred to be `'a -> 'a -> 'a`.

The type indicates that this is a function that takes two arguments of the same unknown type and returns a value of that same type. One of the reasons that the previous function can be generic is that the greater-than operator (`>`) is itself generic. The greater-than operator has the signature `'a -> 'a -> bool`. Not all operators are generic, and if the code in a function uses a parameter type together with a non-generic function or operator, that parameter type cannot be generalized.

Because `max` is generic, it can be used with types such as `int`, `float`, and so on, as shown in the following examples.

```fsharp
let biggestFloat = max 2.0 3.0
let biggestInt = max 2 3
```

However, the two arguments must be of the same type. The signature is `'a -> 'a -> 'a`, not `'a -> 'b -> 'a`. Therefore, the following code produces an error because the types do not match.

```fsharp
// Error: type mismatch.
let biggestIntFloat = max 2.0 3
```

The `max` function also works with any type that supports the greater-than operator. Therefore, you could also use it on a string, as shown in the following code.

```fsharp
let testString = max "cab" "cat"
```

## Value Restriction

The compiler performs automatic generalization only on complete function definitions that have explicit arguments, and on simple immutable values.

This means that the compiler issues an error if you try to compile code that is not sufficiently constrained to be a specific type, but is also not generalizable. The error message for this problem refers to this restriction on automatic generalization for values as the *value restriction*.

Typically, the value restriction error occurs either when you want a construct to be generic but the compiler has insufficient information to generalize it, or when you unintentionally omit sufficient type information in a nongeneric construct. The solution to the value restriction error is to provide more explicit information to more fully constrain the type inference problem, in one of the following ways:

- Constrain a type to be nongeneric by adding an explicit type annotation to a value or parameter.

- If the problem is using a nongeneralizable construct to define a generic function, such as a function composition or incompletely applied curried function arguments, try to rewrite the function as an ordinary function definition.

- If the problem is an expression that is too complex to be generalized, make it into a function by adding an extra, unused parameter.

- Add explicit generic type parameters. This option is rarely used.

The following code examples illustrate each of these scenarios.

Case 1: Too complex an expression. In this example, the list `counter` is intended to be `int option ref`, but it is not defined as a simple immutable value.

```fsharp
let counter = ref None
// Adding a type annotation fixes the problem:
let counter : int option ref = ref None
```

Case 2: Using a nongeneralizable construct to define a generic function. In this example, the construct is nongeneralizable because it involves partial application of function arguments.

```fsharp
let maxhash = max << hash
// The following is acceptable because the argument for maxhash is explicit:
let maxhash obj = (max << hash) obj
```

Case 3: Adding an extra, unused parameter. Because this expression is not simple enough for generalization, the compiler issues the value restriction error.

```fsharp
let emptyList10 = Array.create 10 []
// Adding an extra (unused) parameter makes it a function, which is generalizable.
let emptyList10 () = Array.create 10 []
```

Case 4: Adding type parameters.

```fsharp
let arrayOf10Lists = Array.create 10 []
// Adding a type parameter and type annotation lets you write a generic value.
let arrayOf10Lists<'T> = Array.create 10 ([]:'T list)
```

In the last case, the value becomes a type function, which may be used to create values of many different types, for example as follows:

```fsharp
let intLists = arrayOf10Lists<int>
let floatLists = arrayOf10Lists<float>
```

## See also

- Type Inference
- Generics
- Statically Resolved Type Parameters
- Constraints

# Constraints

This topic describes constraints that you can apply to generic type parameters to specify the requirements for a type argument in a generic type or function.

## Syntax

```fsharp
type-parameter-list when constraint1 [ and constraint2]
```

## Remarks

There are several different constraints you can apply to limit the types that can be used in a generic type. The following table lists and describes these constraints.

|Constraint|Syntax|Description|
|----------|------|-----------|
|Type Constraint|*type-parameter* :&gt; *type*|The provided type must be equal to or derived from the type specified, or, if the type is an interface, the provided type must implement the interface.|
|Null Constraint|*type-parameter* : null|The provided type must support the null value. This includes all .NET object types but not F# list, tuple, function, class, record, or union types.|
|Not Null Constraint|*type-parameter* : not null|The provided type must not support the null value. This disallows both `null` annotated types and types which have null as their representation value (such as the option type or types defined with AllowNullLiteral attribute). This generic constraint does allow value types, since those can never be null.|
|Explicit Member Constraint|[(]*type-parameter* [or ... or *type-parameter*)] : (*member-signature*)|At least one of the type arguments provided must have a member that has the specified signature; not intended for common use. Members must be either explicitly defined on the type or part of an implicit type extension to be valid targets for an Explicit Member Constraint.|
|Constructor Constraint|*type-parameter* : ( new : unit -&gt; 'a )|The provided type must have a parameterless constructor.|
|Value Type Constraint|*type-parameter* : struct|The provided type must be a .NET value type.|
|Reference Type Constraint|*type-parameter* : not struct|The provided type must be a .NET reference type.|
|Enumeration Type Constraint|*type-parameter* : enum&lt;*underlying-type*&gt;|The provided type must be an enumerated type that has the specified underlying type; not intended for common use.|
|Delegate Constraint|*type-parameter* : delegate&lt;*tuple-parameter-type*, *return-type*&gt;|The provided type must be a delegate type that has the specified arguments and return value; not intended for common use.|
|Comparison Constraint|*type-parameter* : comparison|The provided type must support comparison.|
|Equality Constraint|*type-parameter* : equality|The provided type must support equality.|
|Unmanaged Constraint|*type-parameter* : unmanaged|The provided type must be an unmanaged type. Unmanaged types are either certain primitive types (`sbyte`, `byte`, `char`, `nativeint`, `unativeint`, `float32`, `float`, `int16`, `uint16`, `int32`, `uint32`, `int64`, `uint64`, or `decimal`), enumeration types, `nativeptr<_>`, or a non-generic structure whose fields are all unmanaged types.|

You have to add a constraint when your code has to use a feature that is available on the constraint type but not on types in general. For example, if you use the type constraint to specify a class type, you can use any one of the methods of that class in the generic function or type.

Specifying constraints is sometimes required when writing type parameters explicitly, because without a constraint, the compiler has no way of verifying that the features that you are using will be available on any type that might be supplied at run time for the type parameter.

The most common constraints you use in F# code are type constraints that specify base classes or interfaces. The other constraints are either used by the F# library to implement certain functionality, such as the explicit member constraint, which is used to implement operator overloading for arithmetic operators, or are provided mainly because F# supports the complete set of constraints that is supported by the common language runtime.

During the type inference process, some constraints are inferred automatically by the compiler. For example, if you use the `+` operator in a function, the compiler infers an explicit member constraint on variable types that are used in the expression.

The following code illustrates some constraint declarations:

```fsharp
// Base Type Constraint
type Class1<'T when 'T :> System.Exception> =
    class end

// Interface Type Constraint
type Class2<'T when 'T :> System.IComparable> =
    class end

// Null constraint
type Class3<'T when 'T : null> =
    class end

// Not Null constraint
type Class4<'T when 'T : not null> =
    class end

// Member constraint with instance member
type Class5<'T when 'T : (member Method1 : 'T -> int)> =
    class end

// Member constraint with property
type Class6<'T when 'T : (member Property1 : int)> =
    class end

// Constructor constraint
type Class7<'T when 'T : (new : unit -> 'T)>() =
    member val Field = new 'T()

// Reference type constraint
type Class8<'T when 'T : not struct> =
    class end

// Enumeration constraint with underlying value specified
type Class9<'T when 'T : enum<uint32>> =
    class end

// 'T must implement IComparable, or be an array type with comparable
// elements, or be System.IntPtr or System.UIntPtr. Also, 'T must not have
// the NoComparison attribute.
type Class10<'T when 'T : comparison> =
    class end

// 'T must support equality. This is true for any type that does not
// have the NoEquality attribute.
type Class11<'T when 'T : equality> =
    class end

type Class12<'T when 'T : delegate<obj * System.EventArgs, unit>> =
    class end

type Class13<'T when 'T : unmanaged> =
    class end

// Member constraints with two type parameters
// Most often used with static type parameters in inline functions
let inline add(value1 : ^T when ^T : (static member (+) : ^T * ^T -> ^T), value2: ^T) =
    value1 + value2

// ^T and ^U must support operator +
let inline heterogenousAdd(value1 : ^T when (^T or ^U) : (static member (+) : ^T * ^U -> ^T), value2 : ^U) =
    value1 + value2

// If there are multiple constraints, use the and keyword to separate them.
type Class14<'T,'U when 'T : equality and 'U : equality> =
    class end
```

## See also

- Generics

# Statically Resolved Type Parameters

A *statically resolved type parameter* is a type parameter that is replaced with an actual type at compile time instead of at run time.

## Syntax

```fsharp
'type-parameter
```

Up to version 7.0 of F#, one had to use the following syntax

```fsharp
^type-parameter
```

## Remarks

In F#, there are two distinct kinds of type parameters. The first kind is the standard generic type parameter. They are equivalent to generic type parameters in other .NET languages. The other kind is statically resolved and can only be used in inlined functions.

Statically resolved type parameters are primarily useful in conjunction with member constraints, which are constraints that allow you to specify that a type argument must have a particular member or members in order to be used. There is no way to create this kind of constraint by using a regular generic type parameter.

The following table summarizes the similarities and differences between the two kinds of type parameters.

|Feature|Generic|Statically resolved|
|-------|-------|-------------------|
|Resolution time|Run time|Compile time|
|Member constraints|Cannot be used with member constraints.|Can be used with member constraints.|
|Code generation|A type (or method) with standard generic type parameters results in the generation of a single generic type or method.|Multiple instantiations of types and methods are generated, one for each type that is needed.|
|Use with types|Can be used on types.|Cannot be used on types.|
|Use with inline functions| An inline function cannot be parameterized with a standard generic type parameter. If the inputs aren't fully generic, the F# compiler specializes them or, if there are no options to specialize, gives an error.|Statically resolved type parameters cannot be used on functions or methods that are not inline.|

Many F# core library functions, especially operators, have statically resolved type parameters. These functions and operators are inline, and result in efficient code generation for numeric computations.

Inline methods and functions that use operators, or use other functions that have statically resolved type parameters, can also use statically resolved type parameters themselves. Often, type inference infers such inline functions to have statically resolved type parameters. The following example illustrates an operator definition that is inferred to have a statically resolved type parameter.

```fsharp
let inline (+@) x y = x + x * y
// Call that uses int.
printfn "%d" (1 +@ 1)
// Call that uses float.
printfn "%f" (1.0 +@ 0.5)
```

The resolved type of `(+@)` is based on the use of both `(+)` and `(*)`, both of which cause type inference to infer member constraints on the statically resolved type parameters. The resolved type, as shown in the F# interpreter, is as follows.

```fsharp
'a -> 'c -> 'd
when ('a or 'b) : (static member ( + ) : 'a * 'b -> 'd) and
('a or 'c) : (static member ( * ) : 'a * 'c -> 'b)
```

The output is as follows.

```console
2
1.500000
```

The following example illustrates the usage of SRTPs with methods and static methods:

```fsharp
type Record =
    { Number: int }
    member this.Double() = { Number = this.Number * 2 }
    static member Zero() = { Number = 0 }

let inline double<'a when 'a:(member Double: unit -> 'a)> (x: 'a) = x.Double()
let inline zero<'a when 'a:(static member Zero: unit -> 'a)> () = 'a.Zero()

let r: Record = zero ()
let doubleR = double r
```

Starting with F# 7.0, you can use `'a.Zero()` instead of having to repeat the constraint as in the example below.

Starting with F# 4.1, you can also specify concrete type names in statically resolved type parameter signatures. In previous versions of the language, the type name was inferred by the compiler, but could not be specified in the signature. As of F# 4.1, you may also specify concrete type names in statically resolved type parameter signatures. Here's an example (please note that in this example, `^` must still be used because the simplification to use `'` is not supported):

```fsharp
let inline konst x _ = x

type CFunctor() =
    static member inline fmap (f: ^a -> ^b, a: ^a list) = List.map f a
    static member inline fmap (f: ^a -> ^b, a: ^a option) =
        match a with
        | None -> None
        | Some x -> Some (f x)

    // default implementation of replace
    static member inline replace< ^a, ^b, ^c, ^d, ^e when ^a :> CFunctor and (^a or ^d): (static member fmap: (^b -> ^c) * ^d -> ^e) > (a, f) =
        ((^a or ^d) : (static member fmap : (^b -> ^c) * ^d -> ^e) (konst a, f))

    // call overridden replace if present
    static member inline replace< ^a, ^b, ^c when ^b: (static member replace: ^a * ^b -> ^c)>(a: ^a, f: ^b) =
        (^b : (static member replace: ^a * ^b -> ^c) (a, f))

let inline replace_instance< ^a, ^b, ^c, ^d when (^a or ^c): (static member replace: ^b * ^c -> ^d)> (a: ^b, f: ^c) =
        ((^a or ^c): (static member replace: ^b * ^c -> ^d) (a, f))

// Note the concrete type 'CFunctor' specified in the signature
let inline replace (a: ^a) (f: ^b): ^a0 when (CFunctor or  ^b): (static member replace: ^a *  ^b ->  ^a0) =
    replace_instance<CFunctor, _, _, _> (a, f)
```

## Extension member constraints

F# 11.2 can select public, in-scope extension members as constraint solutions. In the .NET 11.0.100 SDK, enable `<LangVersion>preview</LangVersion>`. The following function can use `Map` extensions on existing list and option types:

```fsharp
let inline map (mapping: 'T -> 'U) (source: ^Input) : ^Output =
        (^Input :
            (static member Map: ^Input * ('T -> 'U) -> ^Output)
            (source, mapping))
```

See Extension members for SRTP constraints for the adapters, call sites, and library-scope requirements.

## See also

- Generics
- Type Inference
- Automatic Generalization
- Constraints
- Inline Functions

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

### Microsoft.FSharp.Collections.ListModule

```fsharp
namespace Microsoft.FSharp.Collections
/// Contains operations for working with values of type `Microsoft.FSharp.Collections.list`1`.
/// Operations for collections such as lists, arrays, sets, maps and sequences. See also
/// F# Collection Types in the F# Language Guide.
[<CompilationRepresentation (enum<CompilationRepresentationFlags> (4)); RequireQualifiedAccess>]
module List =
  /// Returns a new list that contains all pairings of elements from two lists.
  /// list1: The first input list.
  /// list2: The second input list.
  /// Returns: The resulting list of pairs.
  /// Example:
  /// let people = [ "Kirk"; "Spock"; "McCoy" ]
  /// let numbers = [ 1; 2 ]
  /// people |> List.allPairs numbers
  /// Evaluates to
  /// [ (1, "Kirk"); (1, "Spock"); (1, "McCoy"); (2, "Kirk"); (2, "Spock"); (2, "McCoy") ]
  /// This is an O(n*m) operation, where n and m are the lengths of the input lists.
  val allPairs: list1: 'T1 list -> list2: 'T2 list -> ('T1 * 'T2) list
  /// Returns a new list that contains the elements of the first list
  /// followed by elements of the second list.
  /// list1: The first input list.
  /// list2: The second input list.
  /// Returns: The resulting list.
  /// Example:
  /// List.append [ 1..3 ] [ 4..7 ]
  /// [ 4..7 ] |> List.append [ 1..3 ]
  /// Evaluates to
  /// [ 1; 2; 3; 4; 5; 6; 7 ]
  /// This is an O(n) operation, where n is the length of the first list.
  val append: list1: 'T list -> list2: 'T list -> 'T list
  /// Returns the average of the values in a non-empty list.
  /// list: The input list.
  /// Raises System.ArgumentException: Thrown when the input list is empty.
  /// Returns: The resulting average.
  /// Example:
  /// [1.0 .. 9.0] |> List.average
  /// Evaluates to
  /// 5.0
  /// This is an O(n) operation, where n is the length of the list.
  val inline average<^T when ^T: (static member (+) : ^T * ^T -> ^T) and ^T: (static member DivideByInt: ^T * int -> ^T) and ^T: (static member Zero: ^T)> : list: ^T list -> ^T
  /// Returns the average of values in a list generated by applying a function to each element of the list.
  /// projection: The function to transform the list elements into the values to be averaged.
  /// list: The input list.
  /// Raises System.ArgumentException: Thrown when the list is empty.
  /// Returns: The resulting average.
  /// Example:  Calculate average age of persons by extracting their age from a record type.
  /// type People = { Name: string; Age: int }
  /// let getAgeAsFloat person = float person.Age
  /// let people =
  ///     [ { Name = "Kirk"; Age = 26 }
  ///       { Name = "Spock"; Age = 90 }
  ///       { Name = "McCoy"; Age = 37 } ]
  /// people |> List.averageBy getAgeAsFloat
  /// Evaluates to
  /// 51.0
  /// This is an O(n) operation, where n is the length of the list.
  val inline averageBy<'T,^U when ^U: (static member (+) : ^U * ^U -> ^U) and ^U: (static member DivideByInt: ^U * int -> ^U) and ^U: (static member Zero: ^U)> : projection: ('T -> ^U) -> list: 'T list -> ^U
  /// Applies a function to each element in a list and then returns
  /// a list of values `v` where the applied function returned `Some(v)`.
  /// Returns an empty list when the input list is empty or when the applied chooser function
  /// returns `None` for all elements.
  /// chooser: The function to be applied to the list elements.
  /// list: The input list.
  /// Returns: The resulting list comprising the values `v` where the chooser function returned `Some(x)`.
  /// Example:
  /// Using the identity function `id` (is defined like `fun x -> x`):
  /// let input1 = [ Some 1; None; Some 3; None ]
  /// input1 |> List.choose id
  /// Evaluates to
  /// [ 1; 3 ]
  /// Example:
  /// type Happiness =
  ///     | AlwaysHappy
  ///     | MostOfTheTimeGrumpy
  /// type People = { Name: string; Happiness: Happiness }
  /// let takeJustHappyPersons person =
  ///     match person.Happiness with
  ///     | AlwaysHappy -> Some person.Name
  ///     | MostOfTheTimeGrumpy -> None
  /// let candidatesForTheTrip =
  ///     [ { Name = "SpongeBob"
  ///         Happiness = AlwaysHappy }
  ///       { Name = "Patrick"
  ///         Happiness = AlwaysHappy }
  ///       { Name = "Squidward"
  ///         Happiness = MostOfTheTimeGrumpy } ]
  /// candidatesForTheTrip
  /// |> List.choose takeJustHappyPersons
  /// Evaluates to
  /// [ "SpongeBob"; "Patrick" ]
  /// Example:
  /// let input3: int option list = []
  /// input3 |> List.choose id
  /// Evaluates to:
  /// empty list
  /// Example:
  /// let input4: string option list = [None; None]
  /// input4 |> List.choose id
  /// Evaluates to
  /// empty list
  /// Example:
  /// Using the identity function `id` (is defined like `fun x -> x`):
  /// let input5 = [ Some 1; None; Some 3; None ]
  /// input5 |> List.choose id  // evaluates [1; 3]
  /// This is an O(n) operation, where n is the length of the list.
  val choose: chooser: ('T -> 'U option) -> list: 'T list -> 'U list
  /// Divides the input list into lists (chunks) of size at most `chunkSize`.
  /// Returns a new list containing the generated lists (chunks) as its elements.
  /// Returns an empty list when the input list is empty.
  /// chunkSize: The maximum size of each chunk.
  /// list: The input list.
  /// Returns: The list divided into chunks.
  /// Raises System.ArgumentException: Thrown when `chunkSize` is not positive.
  /// Example:
  /// [ 1..10 ] |> List.chunkBySize 3
  /// Evaluates to
  /// [ [ 1; 2; 3 ]
  ///   [ 4; 5; 6 ]
  ///   [ 7; 8; 9 ]
  ///   [ 10 ] ]
  /// Example:
  /// [ 1..5 ] |> List.chunkBySize 10
  /// Evaluates to
  /// [ [ 1; 2; 3; 4; 5 ] ]
  /// This is an O(n) operation, where n is the length of the list.
  val chunkBySize: chunkSize: int -> list: 'T list -> 'T list list
  /// For each element of the list, applies the given function. Concatenates all the results and returns the combined list.
  /// mapping: The function to transform each input element into a sublist to be concatenated.
  /// list: The input list.
  /// Returns: The concatenation of the transformed sublists.
  /// Example:  For each positive number in the array we are generating all the previous positive numbers
  /// [1..4] |> List.collect (fun x -> [1..x])
  /// The sample evaluates to `[1;   1; 2;   1; 2; 3;   1; 2; 3; 4]` (added extra spaces for easy reading)
  /// This is an O(n) operation, where n is the total length of all resulting sublists.
  val collect: mapping: ('T -> 'U list) -> list: 'T list -> 'U list
  /// Compares two lists using the given comparison function, element by element.
  /// comparer: A function that takes an element from each list and returns an int.
  /// If it evaluates to a non-zero value iteration is stopped and that value is returned.
  /// list1: The first input list.
  /// list2: The second input list.
  /// Returns: Returns the first non-zero result from the comparison function. If the first list has a
  /// larger element, the return value is always positive. If the second list has a larger
  /// element, the return value is always negative. When the elements are equal in the two
  /// lists, 1 is returned if the first list is longer, 0 is returned if they are equal in
  /// length, and -1 is returned when the second list is longer.
  /// Example:
  /// let closerToNextDozen a b =
  ///   (a % 12).CompareTo(b % 12)
  /// let input1 = [1; 10]
  /// let input2 = [1; 10]
  /// (input1, input2) ||> List.compareWith closerToNextDozen
  /// Evaluates to `0`
  /// Example:
  /// let closerToNextDozen a b =
  ///   (a % 12).CompareTo(b % 12)
  /// let input1 = [1; 5]
  /// let input2 = [1; 8]
  /// (input1, input2) ||> List.compareWith closerToNextDozen
  /// Evaluates to `-1`
  /// Example:
  /// let closerToNextDozen a b =
  ///   (a % 12).CompareTo(b % 12)
  /// let input1 = [1; 11]
  /// let input2 = [1; 13]
  /// (input1, input2) ||> List.compareWith closerToNextDozen
  /// Evaluates to `1`
  /// Example:
  /// let closerToNextDozen a b =
  ///   (a % 12).CompareTo(b % 12)
  /// let input1 = [1; 2]
  /// let input2 = [1]
  /// (input1, input2) ||> List.compareWith closerToNextDozen
  /// Evaluates to `1`
  /// Example:
  /// let closerToNextDozen a b =
  ///   (a % 12).CompareTo(b % 12)
  /// let input1 = [1]
  /// let input2 = [1; 2]
  /// (input1, input2) ||> List.compareWith closerToNextDozen
  /// Evaluates to `-1`
  /// This is an O(min(n,m)) operation, where n and m are the lengths of the lists.
  val inline compareWith: comparer: ('T -> 'T -> int) -> list1: 'T list -> list2: 'T list -> int
  /// Returns a new list that contains the elements of each of the lists in order.
  /// lists: The input sequence of lists.
  /// Returns: The resulting concatenated list.
  /// Example:
  /// let input = [ [1;2]
  ///               [3;4;5]
  ///               [6;7;8;9] ]
  /// input |> List.concat  // evaluates [1; 2; 3; 4; 5; 6; 7; 8; 9]
  /// This is an O(n) operation, where n is the total number of elements across all lists.
  val concat: lists: 'T list seq -> 'T list
  /// Tests if the list contains the specified element.
  /// value: The value to locate in the input list.
  /// source: The input list.
  /// Returns: True if the input list contains the specified element; false otherwise.
  /// Example:
  /// [1..9] |> List.contains 0
  /// Evaluates to `false`.
  /// Example:
  /// [1..9] |> List.contains 3
  /// Evaluates to `true`.
  /// Example:
  /// let input = [1, "SpongeBob"; 2, "Patrick"; 3, "Squidward"; 4, "Mr. Krabs"]
  /// input |> List.contains (2, "Patrick")
  /// Evaluates to `true`.
  /// Example:
  /// let input = [1, "SpongeBob"; 2, "Patrick"; 3, "Squidward"; 4, "Mr. Krabs"]
  /// input |> List.contains (22, "Patrick")
  /// Evaluates to `false`.
  /// This is an O(n) operation, where n is the length of the list.
  val inline contains: value: 'T -> source: 'T list -> bool when 'T: equality
  /// Applies a key-generating function to each element of a list and returns a list yielding unique
  /// keys and their number of occurrences in the original list.
  /// projection: A function transforming each item of the input list into a key to be
  /// compared against the others.
  /// list: The input list.
  /// Returns: The result list.
  /// Example:  Counting the number of occurrences of chars
  /// let input = ['H'; 'a'; 'p'; 'p'; 'y']
  /// input |> List.countBy id
  /// Evaluates `[('H', 1); ('a', 1); ('p', 2); ('y', 1)]`
  /// This is an O(n) operation, where n is the length of the list.
  val countBy: projection: ('T -> 'Key) -> list: 'T list -> ('Key * int) list when 'Key: equality
  /// Returns a list that contains no duplicate entries according to generic hash and
  /// equality comparisons on the entries.
  /// If an element occurs multiple times in the list then the later occurrences are discarded.
  /// list: The input list.
  /// Returns: The result list.
  /// Example:
  /// let input = [6;1;2;3;1;4;5;5]
  /// input |> List.distinct
  /// Evaluates to `[6; 1; 2; 3; 4; 5]`.
  /// This is an O(n) operation, where n is the length of the list.
  val distinct: list: 'T list -> 'T list when 'T: equality
  /// Returns a list that contains no duplicate entries according to the
  /// generic hash and equality comparisons on the keys returned by the given key-generating function.
  /// If an element occurs multiple times in the list then the later occurrences are discarded.
  /// projection: A function transforming the list items into comparable keys.
  /// list: The input list.
  /// Returns: The result list.
  /// Example:
  /// let isEven x = 0 = x % 2
  /// let input = [6;1;2;3;1;4;5;5]
  /// input |> List.distinctBy isEven  // evaluates [6; 1]
  /// This is an O(n) operation, where n is the length of the list.
  val distinctBy: projection: ('T -> 'Key) -> list: 'T list -> 'T list when 'Key: equality
  /// Returns an empty list of the given type.
  /// This is an O(1) operation.
  [<GeneralizableValue; CompiledName ("Empty")>]
  val empty<'T> : 'T list
  /// Returns the only element of the list.
  /// list: The input list.
  /// Returns: The only element of the list.
  /// Raises System.ArgumentException: Thrown when the input does not have precisely one element.
  /// Example:
  /// ["the chosen one"] |> List.exactlyOne // evaluates "the chosen one"
  /// Example:
  /// let input : string list = []
  /// input |> List.exactlyOne
  /// Will throw the exception: `System.ArgumentException: The input sequence was empty`
  /// Example:
  /// [1..5] |> List.exactlyOne
  /// Will throw the exception: `System.ArgumentException: The input sequence contains more than one element`
  /// This is an O(1) operation.
  val exactlyOne: list: 'T list -> 'T
  /// Returns a new list with the distinct elements of the input list which do not appear in the itemsToExclude sequence,
  /// using generic hash and equality comparisons to compare values.
  /// itemsToExclude: A sequence whose elements that also occur in the input list will cause those elements to be
  /// removed from the result.
  /// list: A list whose elements that are not also in itemsToExclude will be returned.
  /// Returns: A list that contains the distinct elements of `list` that do not appear in `itemsToExclude`.
  /// Raises System.ArgumentNullException: Thrown when itemsToExclude is null.
  /// Example:
  /// let input = [1, "Kirk"; 2, "Spock"; 3, "Kenobi"]
  /// input |> List.except [3, "Kenobi"]
  /// Evaluates to `[(1, "Kirk"); (2, "Spock")]`.
  /// Example:
  /// [0..10] |> List.except [1..5]  // evaluates [0; 6; 7; 8; 9; 10]
  /// Example:
  /// [1..5] |> List.except [0..10]  // evaluates []
  /// This is an O(n+m) operation, where n is the length of the list and m is the length of the items to exclude.
  val except: itemsToExclude: 'T seq -> list: 'T list -> 'T list when 'T: equality
  /// Tests if any element of the list satisfies the given predicate.
  /// The predicate is applied to the elements of the input list. If any application
  /// returns true then the overall result is true and no further elements are tested.
  /// Otherwise, false is returned. This is an O(n) operation in the worst case, where n is the length of the list.
  /// predicate: The function to test the input elements.
  /// list: The input list.
  /// Returns: True if any element satisfies the predicate.
  /// Example:
  /// let input = [1, "Kirk"; 2, "Spock"; 3, "Kenobi"]
  /// input |> List.exists (fun x -> x = (3, "Kenobi"))  // evaluates true
  /// input |> List.exists (fun (n, name) -> n > 5)      // evaluates false
  val exists: predicate: ('T -> bool) -> list: 'T list -> bool
  /// Tests if any pair of corresponding elements of the lists satisfies the given predicate.
  /// The predicate is applied to matching elements in the two collections up to the lesser of the
  /// two lengths of the collections. If any application returns true then the overall result is
  /// true and no further elements are tested. Otherwise, if one collections is longer
  /// than the other then the `System.ArgumentException` exception is raised.
  /// Otherwise, false is returned. This is an O(n) operation in the worst case, where n is the length of the lists.
  /// predicate: The function to test the input elements.
  /// list1: The first input list.
  /// list2: The second input list.
  /// Raises System.ArgumentException: Thrown when the input lists differ in length.
  /// Returns: True if any pair of elements satisfy the predicate.
  /// Example:  Check if the sum of pairs (from 2 different lists) have at least one even number
  /// let anEvenSum a b  = 0 = (a + b) % 2
  /// ([1..4], [2..5])
  /// ||> List.exists2 anEvenSum     // evaluates false
  /// ([1..4], [2;4;5;6])
  /// ||> List.exists2 anEvenSum   // evaluates true
  val exists2: predicate: ('T1 -> 'T2 -> bool) -> list1: 'T1 list -> list2: 'T2 list -> bool
  /// Returns a new collection containing only the elements of the collection
  /// for which the given predicate returns "true"
  /// predicate: The function to test the input elements.
  /// list: The input list.
  /// Returns: A list containing only the elements that satisfy the predicate.
  /// Example:
  /// let input = [1, "Luke"; 2, "Kirk"; 3, "Kenobi"; 4, "Spock"]
  /// let isEven x = 0 = x % 2
  /// let isComingFromStarTrek (x,_) = isEven x
  /// input |> List.filter isComingFromStarTrek
  /// Evaluates to `[(2, "Kirk"); (4, "Spock")]`
  /// This is an O(n) operation, where n is the length of the list.
  val filter: predicate: ('T -> bool) -> list: 'T list -> 'T list
  /// Returns the first element for which the given function returns True.
  /// Raises `KeyNotFoundException` if no such element exists.
  /// predicate: The function to test the input elements.
  /// list: The input list.
  /// Raises System.Collections.Generic.KeyNotFoundException: Thrown if the predicate evaluates to false for
  /// all the elements of the list.
  /// Returns: The first element that satisfies the predicate.
  /// Example:
  /// let isEven x  = 0 = x % 2
  /// let isGreaterThan x y = y > x
  /// let input = [1, "Luke"; 2, "Kirk"; 3, "Spock"; 4, "Kenobi"]
  /// input |> List.find (fun (x,_) -> isEven x)              // evaluates (2, "Kirk")
  /// input |> List.find (fun (x,_) -> x |> isGreaterThan 6)  // raises an exception
  /// This is an O(n) operation in the worst case, where n is the length of the list.
  val find: predicate: ('T -> bool) -> list: 'T list -> 'T
  /// Returns the last element for which the given function returns True.
  /// Raises `KeyNotFoundException` if no such element exists.
  /// predicate: The function to test the input elements.
  /// list: The input list.
  /// Raises System.Collections.Generic.KeyNotFoundException: Thrown if the predicate evaluates to false for
  /// all the elements of the list.
  /// Returns: The last element that satisfies the predicate.
  /// Example:
  /// let isEven x  = 0 = x % 2
  /// let isGreaterThan x y = y > x
  /// let input = [1, "Luke"; 2, "Kirk"; 3, "Spock"; 4, "Kenobi"]
  /// input |> List.findBack (fun (x,_) -> isEven x)              // evaluates (4, "Kenobi")
  /// input |> List.findBack (fun (x,_) -> x |> isGreaterThan 6)  // raises an exception
  /// This is an O(n) operation, where n is the length of the list.
  val findBack: predicate: ('T -> bool) -> list: 'T list -> 'T
  /// Returns the index of the first element in the list
  /// that satisfies the given predicate.
  /// Raises `KeyNotFoundException` if no such element exists.
  /// predicate: The function to test the input elements.
  /// list: The input list.
  /// Raises System.ArgumentException: Thrown if the predicate evaluates to false for all the
  /// elements of the list.
  /// Returns: The index of the first element that satisfies the predicate.
  /// Example:
  /// let isEven x  = 0 = x % 2
  /// let isGreaterThan x y = y > x
  /// let input = [1, "Luke"; 2, "Kirk"; 3, "Spock"; 4, "Kenobi"]
  /// input |> List.findIndex (fun (x,_) -> isEven x)              // evaluates 1
  /// input |> List.findIndex (fun (x,_) -> x |> isGreaterThan 6)  // raises an exception
  /// This is an O(n) operation in the worst case, where n is the length of the list.
  val findIndex: predicate: ('T -> bool) -> list: 'T list -> int
  /// Returns the index of the last element in the list
  /// that satisfies the given predicate.
  /// Raises `KeyNotFoundException` if no such element exists.
  /// predicate: The function to test the input elements.
  /// list: The input list.
  /// Raises System.ArgumentException: Thrown if the predicate evaluates to false for all the
  /// elements of the list.
  /// Returns: The index of the last element that satisfies the predicate.
  /// Example:
  /// let isEven x  = 0 = x % 2
  /// let isGreaterThan x y = y > x
  /// let input = [1, "Luke"; 2, "Kirk"; 3, "Spock"; 4, "Kenobi"]
  /// input |> List.findIndexBack (fun (x,_) -> isEven x)              // evaluates 3
  /// input |> List.findIndexBack (fun (x,_) -> x |> isGreaterThan 6)  // raises an exception
  /// This is an O(n) operation, where n is the length of the list.
  val findIndexBack: predicate: ('T -> bool) -> list: 'T list -> int
  /// Applies a function to each element of the collection, threading an accumulator argument
  /// through the computation. Take the second argument, and apply the function to it
  /// and the first element of the list. Then feed this result into the function along
  /// with the second element and so on. Return the final result.
  /// If the input function is `f` and the elements are `i0...iN` then
  /// computes `f (... (f s i0) i1 ...) iN`.
  /// folder: The function to update the state given the input elements.
  /// state: The initial state.
  /// list: The input list.
  /// Returns: The final state value.
  /// Example:  Making the sum of squares for the first 5 natural numbers
  /// (0, [1..5]) ||> List.fold (fun s v -> s + v * v)  // evaluates 55
  /// Example:  Shopping for fruits hungry, you tend to take more of each as the hunger grows
  /// type Fruit = Apple | Pear | Orange
  /// type BagItem = { fruit: Fruit; quantity: int }
  /// let takeMore (previous: BagItem list) fruit =
  ///     let toTakeThisTime =
  ///         match previous with
  ///         | bagItem :: otherBagItems -> bagItem.quantity + 1
  ///         | [] -> 1
  ///     { fruit = fruit; quantity = toTakeThisTime } :: previous
  /// let inputs = [ Apple; Pear; Orange ]
  /// ([], inputs) ||> List.fold takeMore
  /// Evaluates to
  ///  [{ fruit = Orange; quantity = 3 }
  ///   { fruit = Pear; quantity = 2 }
  ///   { fruit = Apple; quantity = 1 }]
  /// This is an O(n) operation, where n is the length of the list.
  val fold<'T,'State> : folder: ('State -> 'T -> 'State) -> state: 'State -> list: 'T list -> 'State
  /// Applies a function to corresponding elements of two collections, threading an accumulator argument
  /// through the computation. The collections must have identical sizes.
  /// If the input function is `f` and the elements are `i0...iN` and `j0...jN`
  /// then computes `f (... (f s i0 j0)...) iN jN`.
  /// folder: The function to update the state given the input elements.
  /// state: The initial state.
  /// list1: The first input list.
  /// list2: The second input list.
  /// Returns: The final state value.
  /// Example: Count the number of times the coins match:
  /// type CoinToss = Head | Tails
  /// let inputs1 = [Tails; Head; Tails]
  /// let inputs2 = [Tails; Head; Head]
  /// (0, inputs1, inputs2) |||> List.fold2 (fun acc input1 input2 ->
  ///     match (input1, input2) with
  ///     | Head, Head -> acc + 1
  ///     | Tails, Tails -> acc + 1
  ///     | _ -> acc)
  /// Evaluates to `2`. Note `acc` is a commonly used abbreviation for "accumulator".
  /// This is an O(n) operation, where n is the length of the lists.
  val fold2<'T1,'T2,'State> : folder: ('State -> 'T1 -> 'T2 -> 'State) -> state: 'State -> list1: 'T1 list -> list2: 'T2 list -> 'State
  /// Applies a function to each element of the collection, starting from the end, threading an accumulator argument
  /// through the computation. If the input function is `f` and the elements are `i0...iN` then
  /// computes `f i0 (...(f iN s))`.
  /// folder: The function to update the state given the input elements.
  /// list: The input list.
  /// state: The initial state.
  /// Returns: The state object after the folding function is applied to each element of the list.
  /// Example:  Making the sum of squares for the first 5 natural numbers
  /// ([1..5], 0) ||> List.foldBack (fun v acc -> acc + v * v)  // evaluates 55
  /// Note `acc` is a commonly used abbreviation for "accumulator".
  /// Example:  Shopping for fruits hungry, you tend to take more of each as the hunger grows
  /// type Fruit = Apple | Pear | Orange
  /// type BagItem = { fruit: Fruit; quantity: int }
  /// let takeMore fruit (previous: BagItem list) =
  ///     let toTakeThisTime =
  ///         match previous with
  ///         | bagItem :: otherBagItems -> bagItem.quantity + 1
  ///         | [] -> 1
  ///     { fruit = fruit; quantity = toTakeThisTime } :: previous
  /// let input = [ Apple; Pear; Orange ]
  /// (input, []) ||> List.foldBack takeMore
  /// Evaluates to
  ///  [{ fruit = Apple; quantity = 3 }
  ///   { fruit = Pear; quantity = 2 }
  ///   { fruit = Orange; quantity = 1 }]
  /// This is an O(n) operation, where n is the length of the list.
  val foldBack: folder: ('T -> 'State -> 'State) -> list: 'T list -> state: 'State -> 'State
  /// Applies a function to corresponding elements of two collections, threading an accumulator argument
  /// through the computation. The collections must have identical sizes.
  /// If the input function is `f` and the elements are `i0...iN` and `j0...jN`
  /// then computes `f i0 j0 (...(f iN jN s))`.
  /// folder: The function to update the state given the input elements.
  /// list1: The first input list.
  /// list2: The second input list.
  /// state: The initial state.
  /// Returns: The final state value.
  /// Example: Count the positives, negatives and accumulate some text from back to front:
  /// type Count =
  ///   { Positive: int
  ///     Negative: int
  ///     Text: string }
  /// let inputs1 = [ -1; -2; -3 ]
  /// let inputs2 = [ 3; 2; 1 ]
  /// let initialState = {Positive = 0; Negative = 0; Text = ""}
  /// (inputs1, inputs2, initialState) |||> List.foldBack2 (fun a b acc  ->
  ///     let text = acc.Text + "(" + string a + "," + string b + ") "
  ///     if a + b >= 0 then
  ///         { acc with
  ///             Positive = acc.Positive + 1
  ///             Text = text }
  ///     else
  ///         { acc with
  ///             Negative = acc.Negative + 1
  ///             Text = text }
  /// )
  /// Evaluates to
  /// { Positive = 2
  ///   Negative = 1
  ///   Text = "(-3,1) (-2,2) (-1,3) " }
  /// Note `acc` is a commonly used abbreviation for "accumulator".
  /// This is an O(n) operation, where n is the length of the lists.
  val foldBack2: folder: ('T1 -> 'T2 -> 'State -> 'State) -> list1: 'T1 list -> list2: 'T2 list -> state: 'State -> 'State
  /// Tests if all elements of the collection satisfy the given predicate.
  /// The predicate is applied to the elements of the input list. If any application
  /// returns false then the overall result is false and no further elements are tested.
  /// Otherwise, true is returned. This is an O(n) operation in the worst case, where n is the length of the list.
  /// predicate: The function to test the input elements.
  /// list: The input list.
  /// Returns: True if all of the elements satisfy the predicate.
  /// Example:
  /// let isEven a = a % 2 = 0
  /// [2; 42] |> List.forall isEven // evaluates to true
  /// [1; 2] |> List.forall isEven // evaluates to false
  val forall: predicate: ('T -> bool) -> list: 'T list -> bool
  /// Tests if all corresponding elements of the collection satisfy the given predicate pairwise.
  /// The predicate is applied to matching elements in the two collections up to the lesser of the
  /// two lengths of the collections. If any application returns false then the overall result is
  /// false and no further elements are tested. Otherwise, if one collection is longer
  /// than the other then the `System.ArgumentException` exception is raised.
  /// Otherwise, true is returned. This is an O(n) operation in the worst case, where n is the length of the lists.
  /// predicate: The function to test the input elements.
  /// list1: The first input list.
  /// list2: The second input list.
  /// Raises System.ArgumentException: Thrown when the input lists differ in length.
  /// Returns: True if all of the pairs of elements satisfy the predicate.
  /// Example:
  /// let inputs1 = [1; 2; 3]
  /// let inputs2 = [1; 2; 3]
  /// (inputs1, inputs2) ||> List.forall2 (=)
  /// Evaluates to `true`.
  /// Example:
  /// let items1 = [2017; 1; 1]
  /// let items2 = [2019; 19; 8]
  /// (items1, items2) ||> List.forall2 (=)
  /// Evaluates to `false`.
  /// Example:
  /// let items1 = [1; 2; 3]
  /// let items2 = [1; 2]
  /// (items1, items2) ||> List.forall2 (=)
  /// Throws `ArgumentException`.
  val forall2: predicate: ('T1 -> 'T2 -> bool) -> list1: 'T1 list -> list2: 'T2 list -> bool
  /// Applies a key-generating function to each element of a list and yields a list of
  /// unique keys. Each unique key contains a list of all elements that match
  /// to this key.
  /// projection: A function that transforms an element of the list into a comparable key.
  /// list: The input list.
  /// Returns: The result list.
  /// Example:
  /// let inputs = [1; 2; 3; 4; 5]
  /// inputs |> List.groupBy (fun n -> n % 2)
  /// Evaluates to `[(1, [1; 3; 5]); (0, [2; 4])]`
  /// This is an O(n) operation, where n is the length of the list.
  val groupBy: projection: ('T -> 'Key) -> list: 'T list -> ('Key * 'T list) list when 'Key: equality
  /// Returns the first element of the list.
  /// list: The input list.
  /// Raises System.ArgumentException: Thrown when the list is empty.
  /// Returns: The first element of the list.
  /// Example:
  /// let inputs = ["banana"; "pear"]
  /// inputs |> List.head
  /// Evaluates to `banana`
  /// Example:
  /// [] |> List.head
  /// Throws `ArgumentException`
  /// Lists are represented as linked lists so this is an O(1) operation.
  val head: list: 'T list -> 'T
  /// Returns a new list whose elements are the corresponding elements
  /// of the input list paired with the index (from 0) of each element.
  /// list: The input list.
  /// Returns: The list of indexed elements.
  /// Example:
  /// let inputs = ["a"; "b"; "c"]
  /// inputs |> List.indexed
  /// Evaluates to `[(0, "a"); (1, "b"); (2, "c")]`
  /// This is an O(n) operation, where n is the length of the list.
  val indexed: list: 'T list -> (int * 'T) list
  /// Creates a list by calling the given generator on each index.
  /// length: The length of the list to generate.
  /// initializer: The function to generate an element from an index.
  /// Raises System.ArgumentException: Thrown when the input length is negative.
  /// Returns: The list of generated elements.
  /// Example:
  /// List.init 4 (fun v -> v + 5)
  /// Evaluates to `[5; 6; 7; 8]`
  /// Example:
  /// List.init -5 (fun v -> v + 5)
  /// Throws `ArgumentException`
  /// This is an O(n) operation, where n is the specified count.
  val init: length: int -> initializer: (int -> 'T) -> 'T list
  /// Return a new list with a new item inserted before the given index.
  /// index: The index where the item should be inserted.
  /// value: The value to insert.
  /// source: The input list.
  /// Returns: The result list.
  /// Raises System.ArgumentException: Thrown when index is below 0 or greater than source.Length.
  /// Example:
  /// let inputs = [ 0; 1; 2 ]
  /// inputs |> List.insertAt 1 9
  /// Evaluates to `[ 0; 9; 1; 2 ]`.
  /// This is an O(n) operation, where n is the length of the list.
  val insertAt: index: int -> value: 'T -> source: 'T list -> 'T list
  /// Return a new list with new items inserted before the given index.
  /// index: The index where the items should be inserted.
  /// values: The values to insert.
  /// source: The input list.
  /// Returns: The result list.
  /// Raises System.ArgumentException: Thrown when index is below 0 or greater than source.Length.
  /// Example:
  /// let inputs = [ 0; 1; 2 ]
  /// inputs |> List.insertManyAt 1 [ 8; 9 ]
  /// Evaluates to `[ 0; 8; 9; 1; 2 ]`.
  /// This is an O(n+m) operation, where n is the length of the list and m is the number of elements to insert.
  val insertManyAt: index: int -> values: 'T seq -> source: 'T list -> 'T list
  /// Returns true if the list contains no elements, false otherwise.
  /// list: The input list.
  /// Returns: True if the list is empty.
  /// Example:
  /// [ ] |> List.isEmpty
  /// Evaluates to `true`
  /// Example:
  /// [ "pear"; "banana" ] |> List.isEmpty
  /// Evaluates to `false`
  /// This is an O(1) operation.
  val isEmpty: list: 'T list -> bool
  /// Indexes into the list. The first element has index 0.
  /// index: The index to retrieve.
  /// list: The input list.
  /// Returns: The value at the given index.
  /// Raises System.ArgumentException: Thrown when the index is negative or the input list does not contain enough elements.
  /// Example:
  /// let inputs = [ "a"; "b"; "c" ]
  /// inputs |> List.item 1
  /// Evaluates to `"b"`
  /// Example:
  /// let inputs = [ "a"; "b"; "c" ]
  /// inputs |> List.item 4
  /// Throws `ArgumentException`
  /// Lists are represented as linked lists so this is an O(n) operation, where n is the index.
  val item: index: int -> list: 'T list -> 'T
  /// Applies the given function to each element of the collection.
  /// action: The function to apply to elements from the input list.
  /// list: The input list.
  /// Example:
  /// let inputs = [ "a"; "b"; "c" ]
  /// inputs |> List.iter (printfn "%s")
  /// Evaluates to `unit` and prints
  /// a
  /// b
  /// c
  /// in the console.
  /// This is an O(n) operation, where n is the length of the list.
  val inline iter: action: ('T -> unit) -> list: 'T list -> unit
  /// Applies the given function to two collections simultaneously. The
  /// collections must have identical sizes.
  /// action: The function to apply to pairs of elements from the input lists.
  /// list1: The first input list.
  /// list2: The second input list.
  /// Example:
  /// let inputs1 = [ "a"; "b"; "c" ]
  /// let inputs2 = [ 1; 2; 3 ]
  /// (inputs1, inputs2) ||> List.iter2 (printfn "%s: %i")
  /// Evaluates to `unit` and prints
  /// a: 1
  /// b: 2
  /// c: 3
  /// in the console.
  /// This is an O(n) operation, where n is the length of the lists.
  val iter2: action: ('T1 -> 'T2 -> unit) -> list1: 'T1 list -> list2: 'T2 list -> unit
  /// Applies the given function to each element of the collection. The integer passed to the
  /// function indicates the index of the element.
  /// action: The function to apply to the elements of the list along with their index.
  /// list: The input list.
  /// Example:
  /// let inputs = [ "a"; "b"; "c" ]
  /// inputs |> List.iteri (fun i v -> printfn "{i}: {v}")
  /// Evaluates to `unit` and prints
  /// 0: a
  /// 1: b
  /// 2: c
  /// in the console.
  /// This is an O(n) operation, where n is the length of the list.
  val inline iteri: action: (int -> 'T -> unit) -> list: 'T list -> unit
  /// Applies the given function to two collections simultaneously. The
  /// collections must have identical sizes. The integer passed to the
  /// function indicates the index of the element.
  /// action: The function to apply to a pair of elements from the input lists along with their index.
  /// list1: The first input list.
  /// list2: The second input list.
  /// Example:
  /// let inputs1 = [ "a"; "b"; "c" ]
  /// let inputs2 = [ "banana"; "pear"; "apple" ]
  /// (inputs1, inputs2) ||> List.iteri2 (fun i s1 s2 -> printfn "Index %d: %s - %s" i s1 s2)
  /// Evaluates to `unit` and prints
  /// Index 0: a - banana
  /// Index 1: b - pear
  /// Index 2: c - apple
  /// in the console.
  /// This is an O(n) operation, where n is the length of the lists.
  val iteri2: action: (int -> 'T1 -> 'T2 -> unit) -> list1: 'T1 list -> list2: 'T2 list -> unit
  /// Returns the last element of the list.
  /// list: The input list.
  /// Returns: The last element of the list.
  /// Raises System.ArgumentException: Thrown when the input does not have any elements.
  /// Example:
  /// [ "pear"; "banana" ] |> List.last
  /// Evaluates to `banana`
  /// Example:
  /// [ ] |> List.last
  /// Throws `ArgumentException`
  /// Lists are represented as linked lists so this is an O(n) operation, where n is the length of the list.
  val last: list: 'T list -> 'T
  /// Returns the length of the list.
  /// list: The input list.
  /// Returns: The length of the list.
  /// The notation `list.Length` is preferred. This is an O(n) operation, where n is the length of the list.
  /// Example:
  /// let inputs = [ "a"; "b"; "c" ]
  /// inputs |> List.length
  /// Evaluates to `3`
  /// This is an O(n) operation, where n is the length of the list.
  val length: list: 'T list -> int
  /// Builds a new collection whose elements are the results of applying the given function
  /// to each of the elements of the collection.
  /// mapping: The function to transform elements from the input list.
  /// list: The input list.
  /// Returns: The list of transformed elements.
  /// Example:
  /// let inputs = [ "a"; "bbb"; "cc" ]
  /// inputs |> List.map (fun x -> x.Length)
  /// Evaluates to `[ 1; 3; 2 ]`
  /// This is an O(n) operation, where n is the length of the list.
  val map: mapping: ('T -> 'U) -> list: 'T list -> 'U list
  /// Builds a new collection whose elements are the results of applying the given function
  /// to the corresponding elements of the two collections pairwise.
  /// mapping: The function to transform pairs of elements from the input lists.
  /// list1: The first input list.
  /// list2: The second input list.
  /// Returns: The list of transformed elements.
  /// Example:
  /// let inputs1 = ["a"; "bad"; "good"]
  /// let inputs2 = [0; 2; 1]
  /// (inputs1, inputs2) ||> List.map2 (fun x y -> x.[y])
  /// Evaluates to `seq ['a'; 'd'; 'o']`
  /// This is an O(n) operation, where n is the length of the lists.
  val map2: mapping: ('T1 -> 'T2 -> 'U) -> list1: 'T1 list -> list2: 'T2 list -> 'U list
  /// Builds a new collection whose elements are the results of applying the given function
  /// to the corresponding elements of the three collections simultaneously.
  /// mapping: The function to transform triples of elements from the input lists.
  /// list1: The first input list.
  /// list2: The second input list.
  /// list3: The third input list.
  /// Returns: The list of transformed elements.
  /// Example:
  /// let inputs1 = [ "a"; "t"; "ti" ]
  /// let inputs2 = [ "l"; "h"; "m" ]
  /// let inputs3 = [ "l"; "e"; "e" ]
  /// (inputs1, inputs2, inputs3) |||> List.map3 (fun x y z -> x + y + z)
  /// Evaluates to `[ "all"; "the"; "time" ]`
  /// This is an O(n) operation, where n is the length of the lists.
  val map3: mapping: ('T1 -> 'T2 -> 'T3 -> 'U) -> list1: 'T1 list -> list2: 'T2 list -> list3: 'T3 list -> 'U list
  /// Combines map and fold. Builds a new list whose elements are the results of applying the given function
  /// to each of the elements of the input list. The function is also used to accumulate a final value.
  /// mapping: The function to transform elements from the input list and accumulate the final value.
  /// state: The initial state.
  /// list: The input list.
  /// Returns: The list of transformed elements, and the final accumulated value.
  /// Example: Accumulate the charges, and double them as well
  /// type Charge =
  ///     | In of int
  ///     | Out of int
  /// let inputs = [ In 1; Out 2; In 3 ]
  /// let newCharges, balance =
  ///     (0, inputs) ||> List.mapFold (fun acc charge ->
  ///         match charge with
  ///         | In i -> In (i*2), acc + i
  ///         | Out o -> Out (o*2), acc - o)
  /// Evaluates `newCharges` to `[In 2; Out 4; In 6]` and `balance` to `2`.
  /// Note `acc` is a commonly used abbreviation for "accumulator".
  /// This is an O(n) operation, where n is the length of the list.
  val mapFold<'T,'State,'Result> : mapping: ('State -> 'T -> 'Result * 'State) -> state: 'State -> list: 'T list -> 'Result list * 'State
  /// Combines map and foldBack. Builds a new list whose elements are the results of applying the given function
  /// to each of the elements of the input list. The function is also used to accumulate a final value.
  /// mapping: The function to transform elements from the input list and accumulate the final value.
  /// list: The input list.
  /// state: The initial state.
  /// Returns: The list of transformed elements, and the final accumulated value.
  /// Example: Accumulate the charges from back to front, and double them as well
  /// type Charge =
  ///     | In of int
  ///     | Out of int
  /// let charges = [ In 1; Out 2; In 3 ]
  /// let newCharges, balance =
  ///     (charges, 0) ||> List.mapFoldBack (fun charge acc ->
  ///         match charge with
  ///         | In i -> In (i*2), acc + i
  ///         | Out o -> Out (o*2), acc - o)
  /// Evaluates `newCharges` to `[In 2; Out 4; In 6]` and `balance` to `2`.
  /// Note `acc` is a commonly used abbreviation for "accumulator".
  /// This is an O(n) operation, where n is the length of the list.
  val mapFoldBack: mapping: ('T -> 'State -> 'Result * 'State) -> list: 'T list -> state: 'State -> 'Result list * 'State
  /// Builds a new collection whose elements are the results of applying the given function
  /// to each of the elements of the collection. The integer index passed to the
  /// function indicates the index (from 0) of the element being transformed.
  /// mapping: The function to transform elements and their indices.
  /// list: The input list.
  /// Returns: The list of transformed elements.
  /// Example:
  /// let inputs = [ 10; 10; 10 ]
  /// inputs |> List.mapi (fun i x -> i + x)
  /// Evaluates to `[ 10; 11; 12 ]`
  /// This is an O(n) operation, where n is the length of the list.
  val mapi: mapping: (int -> 'T -> 'U) -> list: 'T list -> 'U list
  /// Like mapi, but mapping corresponding elements from two lists of equal length.
  /// mapping: The function to transform pairs of elements from the two lists and their index.
  /// list1: The first input list.
  /// list2: The second input list.
  /// Returns: The list of transformed elements.
  /// Example:
  /// let inputs1 = ["a"; "bad"; "good"]
  /// let inputs2 = [0; 2; 1]
  /// (inputs1, inputs2) ||> List.mapi2 (fun i x y -> i, x[y])
  /// Evaluates to `[(0, 'a'); (1, 'd'); (2, 'o')]`
  /// This is an O(n) operation, where n is the length of the lists.
  val mapi2: mapping: (int -> 'T1 -> 'T2 -> 'U) -> list1: 'T1 list -> list2: 'T2 list -> 'U list
  /// Return the greatest of all elements of the list, compared via Operators.max.
  /// Raises `System.ArgumentException` if `list` is empty. This is an O(n) operation, where n is the length of the list.
  /// list: The input list.
  /// Raises System.ArgumentException: Thrown when the list is empty.
  /// Returns: The maximum element.
  /// Example:
  /// let inputs = [ 10; 12; 11 ]
  /// inputs |> List.max
  /// Evaluates to `12`
  /// Example:
  /// let inputs = [ ]
  /// inputs |> List.max
  /// Throws `System.ArgumentException`.
  val inline max: list: 'T list -> 'T when 'T: comparison
  /// Returns the greatest of all elements of the list, compared via Operators.max on the function result.
  /// Returns the first maximal element of the list if there are multiple equal maximum elements.
  /// Raises `System.ArgumentException` if `list` is empty. This is an O(n) operation, where n is the length of the list.
  /// projection: The function to transform the list elements into the type to be compared.
  /// list: The input list.
  /// Raises System.ArgumentException: Thrown when the list is empty.
  /// Returns: The maximum element.
  /// Example:
  /// let inputs = ["aaa"; "b"; "cccc"]
  /// inputs |> List.maxBy (fun s -> s.Length)
  /// Evaluates to `"cccc"`
  /// Example:
  /// let inputs = []
  /// inputs |> List.maxBy (fun (s: string) -> s.Length)
  /// Throws `System.ArgumentException`.
  val inline maxBy: projection: ('T -> 'U) -> list: 'T list -> 'T when 'U: comparison
  /// Returns the lowest of all elements of the list, compared via Operators.min.
  /// Raises `System.ArgumentException` if `list` is empty This is an O(n) operation, where n is the length of the list.
  /// list: The input list.
  /// Raises System.ArgumentException: Thrown when the list is empty.
  /// Returns: The minimum value.
  /// Example:
  /// let inputs = [10; 12; 11]
  /// inputs |> List.min
  /// Evaluates to `10`
  /// Example:
  /// let inputs = []
  /// inputs |> List.min
  /// Throws `System.ArgumentException`.
  val inline min: list: 'T list -> 'T when 'T: comparison
  /// Returns the lowest of all elements of the list, compared via Operators.min on the function result
  /// Returns the first minimal element of the list if there are multiple equal minimal elements.
  /// Raises `System.ArgumentException` if `list` is empty. This is an O(n) operation, where n is the length of the list.
  /// projection: The function to transform list elements into the type to be compared.
  /// list: The input list.
  /// Raises System.ArgumentException: Thrown when the list is empty.
  /// Returns: The minimum value.
  /// Example:
  /// let inputs = ["aaa"; "b"; "cccc"]
  /// inputs |> List.minBy (fun s -> s.Length)
  /// Evaluates to `"b"`
  /// Example:
  /// let inputs = []
  /// inputs |> List.minBy (fun (s: string) -> s.Length)
  /// Throws `System.ArgumentException`.
  val inline minBy: projection: ('T -> 'U) -> list: 'T list -> 'T when 'U: comparison
  /// Indexes into the list. The first element has index 0.
  /// list: The input list.
  /// index: The index to retrieve.
  /// Returns: The value at the given index.
  /// Raises System.ArgumentException: Thrown when the index is negative or the input list does not contain enough elements.
  /// Lists are represented as linked lists so this is an O(n) operation, where n is the index.
  val nth: list: 'T list -> index: int -> 'T
  /// Builds a list from the given array.
  /// array: The input array.
  /// Returns: The list of elements from the array.
  /// Example:
  /// let inputs = [| 1; 2; 5 |]
  /// inputs |> List.ofArray
  /// Evaluates to `[ 1; 2; 5 ]`.
  /// This is an O(n) operation, where n is the length of the array.
  val ofArray: array: 'T array -> 'T list
  /// Builds a new list from the given enumerable object.
  /// source: The input sequence.
  /// Returns: The list of elements from the sequence.
  /// Example:
  /// let inputs = seq { 1; 2; 5 }
  /// inputs |> List.ofSeq
  /// Evaluates to `[ 1; 2; 5 ]`.
  /// This is an O(n) operation, where n is the length of the sequence.
  val ofSeq: source: 'T seq -> 'T list
  /// Returns a list of each element in the input list paired with its predecessor, with the
  /// exception of the first element which is only returned as the predecessor of the second element.
  /// The predecessor comes first in the returned pairs.
  /// list: The input list.
  /// Returns: The result list.
  /// Example:
  /// let inputs = [1; 2; 3; 4]
  /// inputs |> List.pairwise
  /// Evaluates to `[(1, 2); (2, 3); (3, 4)]`.
  /// This is an O(n) operation, where n is the length of the list.
  val pairwise: list: 'T list -> ('T * 'T) list
  /// Splits the collection into two collections, containing the
  /// elements for which the given predicate returns True and False
  /// respectively. Element order is preserved in both of the created lists.
  /// predicate: The function to test the input elements.
  /// list: The input list.
  /// Returns: A list containing the elements for which the predicate evaluated to true and a list
  /// containing the elements for which the predicate evaluated to false.
  /// Example:
  /// let inputs = [1; 2; 3; 4]
  /// let evens, odds = inputs |> List.partition (fun x -> x % 2 = 0)
  /// Evaluates `evens` to `[2; 4]` and `odds` to `[1; 3]`.
  /// This is an O(n) operation, where n is the length of the list.
  val partition: predicate: ('T -> bool) -> list: 'T list -> 'T list * 'T list
  /// Splits the collection into two collections, by applying the given partitioning function
  /// to each element. Returns `Choice1Of2` elements in the first list and
  /// `Choice2Of2` elements in the second list. Element order is preserved in both of the created lists.
  /// partitioner: The function to transform and classify each input element into one of two output types.
  /// list: The input list.
  /// Returns: A tuple of two lists. The first containing values from `Choice1Of2` results and the second
  /// containing values from `Choice2Of2` results.
  /// Example:
  /// let inputs = [1; 2; 3; 4; 5]
  /// let evens, odds =
  ///     inputs |> List.partitionWith (fun x ->
  ///         if x % 2 = 0 then Choice1Of2 (x * 10)
  ///         else Choice2Of2 (string x))
  /// Evaluates `evens` to `[20; 40]` and `odds` to `["1"; "3"; "5"]`.
  /// This is an O(n) operation, where n is the length of the list.
  val inline partitionWith: partitioner: ('T -> Choice<'T1,'T2>) -> list: 'T list -> 'T1 list * 'T2 list
  /// Returns a list with all elements permuted according to the
  /// specified permutation.
  /// indexMap: The function to map input indices to output indices.
  /// list: The input list.
  /// Returns: The permuted list.
  /// Raises System.ArgumentException: Thrown when indexMap does not produce a valid permutation.
  /// Example:
  /// let inputs = [1; 2; 3; 4]
  /// inputs |> List.permute (fun x -> (x + 1) % 4)
  /// Evaluates to `[4; 1; 2; 3]`.
  /// This is an O(n) operation, where n is the length of the list.
  val permute: indexMap: (int -> int) -> list: 'T list -> 'T list
  /// Applies the given function to successive elements, returning the first
  /// result where function returns `Some(x)` for some x. If no such
  /// element exists then raise `System.Collections.Generic.KeyNotFoundException`
  /// chooser: The function to generate options from the elements.
  /// list: The input list.
  /// Raises System.Collections.Generic.KeyNotFoundException: Thrown when the list is empty.
  /// Returns: The first resulting value.
  /// Example:
  /// let input = [1; 2; 3]
  /// input |> List.pick (fun n -> if n % 2 = 0 then Some (string n) else None)
  /// Evaluates to `"2"`.
  /// Example:
  /// let input = [1; 2; 3]
  /// input |> List.pick (fun n -> if n > 3 then Some (string n) else None)
  /// Throws `KeyNotFoundException`.
  /// This is an O(n) operation in the worst case, where n is the length of the list.
  val pick: chooser: ('T -> 'U option) -> list: 'T list -> 'U
  /// Returns a random element from the given list.
  /// source: The input list.
  /// Returns: A randomly selected element from the input list.
  /// Raises System.ArgumentException: Thrown when the input list is empty.
  /// Example:
  /// let inputs = [ 0; 1; 2; 3; 4 ]
  /// inputs |> List.randomChoice
  /// Can evaluate to `3`.
  /// This is an O(n) operation, where n is the length of the list.
  val randomChoice: source: 'T list -> 'T
  /// Returns a random element from the given list using the specified `randomizer` function.
  /// randomizer: The randomizer function, must return a float number from [0.0..1.0) range.
  /// source: The input list.
  /// Returns: A randomly selected element from the input list.
  /// Raises System.ArgumentException: Thrown when the input list is empty.
  /// Raises System.ArgumentOutOfRangeException: Thrown when the randomizer function returns a value outside the range [0, 1).
  /// Example:
  /// let inputs = [ 0; 1; 2; 3; 4 ]
  /// inputs |> List.randomChoiceBy Random.Shared.NextDouble
  /// Can evaluate to `3`.
  /// This is an O(n) operation, where n is the length of the list.
  val randomChoiceBy: randomizer: (unit -> float) -> source: 'T list -> 'T
  /// Returns a random element from the given list with the specified `Random` instance, each element can be selected multiple times.
  /// random: The `Random` instance.
  /// source: The input list.
  /// Returns: A randomly selected element from the input list.
  /// Raises System.ArgumentNullException: Thrown when the random argument is null.
  /// Raises System.ArgumentException: Thrown when the input list is empty.
  /// Example:
  /// let inputs = [ 0; 1; 2; 3; 4 ]
  /// inputs |> List.randomChoiceWith Random.Shared
  /// Can evaluate to `3`.
  /// This is an O(n) operation, where n is the length of the list.
  val randomChoiceWith: random: System.Random -> source: 'T list -> 'T
  /// Returns a list of random elements from the given list.
  /// count: The number of elements to return.
  /// source: The input list.
  /// Returns: A list of randomly selected elements from the input list.
  /// Raises System.ArgumentException: Thrown when count is more than 0 and the input list is empty.
  /// Raises System.ArgumentException: Thrown when count is less than 0.
  /// Example:
  /// let inputs = [ 0; 1; 2; 3; 4 ]
  /// inputs |> List.randomChoices 3
  /// Can evaluate to `[ 3; 1; 3 ]`.
  /// This is an O(n * count) operation, where n is the length of the list.
  val randomChoices: count: int -> source: 'T list -> 'T list
  /// Returns a list of random elements from the given list using the specified `randomizer` function.
  /// randomizer: The randomizer function, must return a float number from [0.0..1.0) range.
  /// count: The number of elements to return.
  /// source: The input list.
  /// Returns: A list of randomly selected elements from the input list.
  /// Raises System.ArgumentException: Thrown when the input list is empty.
  /// Raises System.ArgumentException: Thrown when count is more than 0 and the input list is empty.
  /// Raises System.ArgumentException: Thrown when count is less than 0.
  /// Raises System.ArgumentOutOfRangeException: Thrown when the randomizer function returns a value outside the range [0, 1).
  /// Example:
  /// let inputs = [ 0; 1; 2; 3; 4 ]
  /// inputs |> List.randomChoicesBy Random.Shared.NextDouble 3
  /// Can evaluate to `[ 3; 1; 3 ]`.
  /// This is an O(n * count) operation, where n is the length of the list.
  val randomChoicesBy: randomizer: (unit -> float) -> count: int -> source: 'T list -> 'T list
  /// Returns a list of random elements from the given list with the specified `Random` instance, each element can be selected multiple times.
  /// random: The `Random` instance.
  /// count: The number of elements to return.
  /// source: The input list.
  /// Returns: A list of randomly selected elements from the input list.
  /// Raises System.ArgumentNullException: Thrown when the random argument is null.
  /// Raises System.ArgumentException: Thrown when count is more than 0 and the input list is empty.
  /// Raises System.ArgumentException: Thrown when count is less than 0.
  /// Example:
  /// let inputs = [ 0; 1; 2; 3; 4 ]
  /// inputs |> Array.randomChoicesWith Random.Shared 3
  /// Can evaluate to `[ 3; 1; 3 ]`.
  /// This is an O(n * count) operation, where n is the length of the list.
  val randomChoicesWith: random: System.Random -> count: int -> source: 'T list -> 'T list
  /// Returns a random sample of elements from the given list, each element can be selected only once.
  /// count: The number of elements to return.
  /// source: The input list.
  /// Returns: A list of randomly selected elements from the input list.
  /// Raises System.ArgumentException: Thrown when count is more than 0 and the input list is empty.
  /// Raises System.ArgumentException: Thrown when count is less than 0.
  /// Raises System.ArgumentException: Thrown when count is greater than the length of the input list.
  /// Example:
  /// let inputs = [ 0; 1; 2; 3; 4 ]
  /// inputs |> List.randomSample 3
  /// Can evaluate to `[ 3; 1; 2 ]`.
  /// This is an O(n) operation, where n is the length of the list.
  val randomSample: count: int -> source: 'T list -> 'T list
  /// Returns a random sample of elements from the given list using the specified `randomizer` function, each element can be selected only once.
  /// randomizer: The randomizer function, must return a float number from [0.0..1.0) range.
  /// count: The number of elements to return.
  /// source: The input list.
  /// Returns: A list of randomly selected elements from the input list.
  /// Raises System.ArgumentException: Thrown when count is more than 0 and the input list is empty.
  /// Raises System.ArgumentException: Thrown when count is less than 0.
  /// Raises System.ArgumentException: Thrown when count is greater than the length of the input list.
  /// Raises System.ArgumentOutOfRangeException: Thrown when the randomizer function returns a value outside the range [0, 1).
  /// Example:
  /// let inputs = [ 0; 1; 2; 3; 4 ]
  /// inputs |> List.randomSampleBy Random.Shared.NextDouble 3
  /// Can evaluate to `[ 3; 1; 2 ]`.
  /// This is an O(n) operation, where n is the length of the list.
  val randomSampleBy: randomizer: (unit -> float) -> count: int -> source: 'T list -> 'T list
  /// Returns a random sample of elements from the given list with the specified `Random` instance, each element can be selected only once.
  /// random: The `Random` instance.
  /// count: The number of elements to return.
  /// source: The input list.
  /// Returns: A list of randomly selected elements from the input list.
  /// Raises System.ArgumentNullException: Thrown when the random argument is null.
  /// Raises System.ArgumentException: Thrown when count is more than 0 and the input list is empty.
  /// Raises System.ArgumentException: Thrown when count is less than 0.
  /// Raises System.ArgumentException: Thrown when count is greater than the length of the input list.
  /// Example:
  /// let inputs = [ 0; 1; 2; 3; 4 ]
  /// inputs |> List.randomSampleWith Random.Shared 3
  /// Can evaluate to `[ 3; 1; 2 ]`.
  /// This is an O(n) operation, where n is the length of the list.
  val randomSampleWith: random: System.Random -> count: int -> source: 'T list -> 'T list
  /// Return a new list shuffled in a random order.
  /// source: The input list.
  /// Returns: The result list.
  /// Example:
  /// let inputs = [ 0; 1; 2; 3; 4 ]
  /// inputs |> List.randomShuffle
  /// Can evaluate to `[ 0; 2; 4; 3; 1 ]`.
  /// This is an O(n) operation, where n is the length of the list.
  val randomShuffle: source: 'T list -> 'T list
  /// Return a new list shuffled in a random order using the specified `randomizer` function.
  /// randomizer: The randomizer function, must return a float number from [0.0..1.0) range.
  /// source: The input list.
  /// Returns: The result list.
  /// Raises System.ArgumentOutOfRangeException: Thrown when the randomizer function returns a value outside the range [0, 1).
  /// Example:
  /// let inputs = [ 0; 1; 2; 3; 4 ]
  /// inputs |> List.randomShuffleBy Random.Shared.NextDouble
  /// Can evaluate to `[ 0; 2; 4; 3; 1 ]`.
  /// This is an O(n) operation, where n is the length of the list.
  val randomShuffleBy: randomizer: (unit -> float) -> source: 'T list -> 'T list
  /// Return a new list shuffled in a random order with the specified `Random` instance.
  /// random: The `Random` instance.
  /// source: The input list.
  /// Returns: The result list.
  /// Raises System.ArgumentNullException: Thrown when the random argument is null.
  /// Example:
  /// let inputs = [ 0; 1; 2; 3; 4 ]
  /// inputs |> List.randomShuffleWith Random.Shared
  /// Can evaluate to `[ 0; 2; 4; 3; 1 ]`.
  /// This is an O(n) operation, where n is the length of the list.
  val randomShuffleWith: random: System.Random -> source: 'T list -> 'T list
  /// Apply a function to each element of the collection, threading an accumulator argument
  /// through the computation. Apply the function to the first two elements of the list.
  /// Then feed this result into the function along with the third element and so on.
  /// Return the final result. If the input function is `f` and the elements are `i0...iN` then computes
  /// `f (... (f i0 i1) i2 ...) iN`.
  /// Raises `System.ArgumentException` if `list` is empty. This is an O(n) operation, where n is the length of the list.
  /// reduction: The function to reduce two list elements to a single element.
  /// list: The input list.
  /// Raises System.ArgumentException: Thrown when the list is empty.
  /// Returns: The final reduced value.
  /// Example:
  /// let inputs = [1; 3; 4; 2]
  /// inputs |> List.reduce (fun a b -> a * 10 + b)
  /// Evaluates to `1342`, by computing `((1 * 10 + 3) * 10 + 4) * 10 + 2`
  val reduce: reduction: ('T -> 'T -> 'T) -> list: 'T list -> 'T
  /// Applies a function to each element of the collection, starting from the end, threading an accumulator argument
  /// through the computation. If the input function is `f` and the elements are `i0...iN` then computes
  /// `f i0 (...(f iN-1 iN))`.
  /// reduction: A function that takes in the next-to-last element of the list and the
  /// current accumulated result to produce the next accumulated result.
  /// list: The input list.
  /// Raises System.ArgumentException: Thrown when the list is empty.
  /// Returns: The final result of the reductions.
  /// Example:
  /// let inputs = [1; 3; 4; 2]
  /// inputs |> List.reduceBack (fun a b -> a + b * 10)
  /// Evaluates to `2431`, by computing `1 + (3 + (4 + 2 * 10) * 10) * 10`
  /// This is an O(n) operation, where n is the length of the list.
  val reduceBack: reduction: ('T -> 'T -> 'T) -> list: 'T list -> 'T
  /// Return a new list with the item at a given index removed.
  /// index: The index of the item to be removed.
  /// source: The input list.
  /// Returns: The result list.
  /// Raises System.ArgumentException: Thrown when index is outside 0..source.Length - 1
  /// Example:
  /// let inputs = [ 0; 1; 2 ]
  /// inputs |> List.removeAt 1
  /// let inputs = [ 0; 2 ]
  /// This is an O(n) operation, where n is the length of the list.
  val removeAt: index: int -> source: 'T list -> 'T list
  /// Return a new list with the number of items starting at a given index removed.
  /// index: The index of the item to be removed.
  /// count: The number of items to remove.
  /// source: The input list.
  /// Returns: The result list.
  /// Raises System.ArgumentException: Thrown when index is outside 0..source.Length - count
  /// Example:
  /// let inputs = [ 0; 1; 2; 3 ]
  /// inputs |> List.removeManyAt 1 2
  /// Evaluates to `[ 0; 3 ]`.
  /// This is an O(n) operation, where n is the length of the list.
  val removeManyAt: index: int -> count: int -> source: 'T list -> 'T list
  /// Creates a list by replicating the given initial value.
  /// count: The number of elements to replicate.
  /// initial: The value to replicate
  /// Returns: The generated list.
  /// Example:
  /// List.replicate 3 "a"
  /// Evaluates to `[ "a"; "a"; "a" ]`.
  /// This is an O(n) operation, where n is the specified count.
  val replicate: count: int -> initial: 'T -> 'T list
  /// Returns a new list with the elements in reverse order.
  /// list: The input list.
  /// Returns: The reversed list.
  /// Example:
  /// let inputs = [ 0; 1; 2 ]
  /// inputs |> List.rev
  /// Evaluates to `[ 2; 1; 0 ]`.
  /// This is an O(n) operation, where n is the length of the list.
  val rev: list: 'T list -> 'T list
  /// Applies a function to each element of the collection, threading an accumulator argument
  /// through the computation. Take the second argument, and apply the function to it
  /// and the first element of the list. Then feed this result into the function along
  /// with the second element and so on. Returns the list of intermediate results and the final result.
  /// folder: The function to update the state given the input elements.
  /// state: The initial state.
  /// list: The input list.
  /// Returns: The list of states.
  /// Example: Apply a list charges and collect the running balances as each is applied:
  /// type Charge =
  ///     | In of int
  ///     | Out of int
  /// let inputs = [In 1; Out 2; In 3]
  /// (0, inputs) ||> List.scan (fun acc charge ->
  ///     match charge with
  ///     | In i -> acc + i
  ///     | Out o -> acc - o)
  /// Evaluates to `[0; 1; -1; 2]`. Note `0` is the initial
  /// state, `1` the next state, `-1` the next state, and `2` the final state.
  /// Note `acc` is a commonly used abbreviation for "accumulator".
  /// This is an O(n) operation, where n is the length of the list.
  val scan<'T,'State> : folder: ('State -> 'T -> 'State) -> state: 'State -> list: 'T list -> 'State list
  /// Like `foldBack`, but returns both the intermediary and final results
  /// folder: The function to update the state given the input elements.
  /// list: The input list.
  /// state: The initial state.
  /// Returns: The list of states.
  /// Example: Apply a list charges from back to front, and collect the running balances as each is applied:
  /// type Charge =
  ///     | In of int
  ///     | Out of int
  /// let inputs = [ In 1; Out 2; In 3 ]
  /// (inputs, 0) ||> List.scanBack (fun charge acc ->
  ///     match charge with
  ///     | In i -> acc + i
  ///     | Out o -> acc - o)
  /// Evaluates to ` [2; 1; 3; 0]` by processing each input from back to front. Note `0` is the initial
  /// state, `3` the next state, `1` the next state, and `2` the final state, and the states
  /// are produced from back to front.
  /// Note `acc` is a commonly used abbreviation for "accumulator".
  /// This is an O(n) operation, where n is the length of the list.
  val scanBack: folder: ('T -> 'State -> 'State) -> list: 'T list -> state: 'State -> 'State list
  /// Returns a list that contains one item only.
  /// value: The input item.
  /// Returns: The result list of one item.
  /// Example:
  /// List.singleton 7
  /// Evaluates to `[ 7 ]`.
  /// This is an O(1) operation.
  val inline singleton: value: 'T -> 'T list
  /// Returns the list after removing the first N elements.
  /// count: The number of elements to skip. If the number is 0 or negative the input list is returned.
  /// list: The input list.
  /// Returns: The list after removing the first N elements.
  /// Raises System.ArgumentException: Thrown when count exceeds the number of
  /// elements in the list.
  /// Example:
  /// let inputs = ["a"; "b"; "c"; "d"]
  /// inputs |> List.skip 2
  /// Evaluates to `["c"; "d"]`
  /// Example:
  /// let inputs = ["a"; "b"; "c"; "d"]
  /// inputs |> List.skip 5
  /// Throws `ArgumentException`.
  /// Example:
  /// let inputs = ["a"; "b"; "c"; "d"]
  /// inputs |> List.skip -1
  /// Evaluates to `["a"; "b"; "c"; "d"]`.
  /// This is an O(n) operation, where n is the number of elements to skip.
  val skip: count: int -> list: 'T list -> 'T list
  /// Bypasses elements in a list while the given predicate returns True, and then returns
  /// the remaining elements of the list.
  /// predicate: A function that evaluates an element of the list to a boolean value.
  /// list: The input list.
  /// Returns: The result list.
  /// Example:
  /// let inputs = ["a"; "bbb"; "cc"; "d"]
  /// inputs |> List.skipWhile (fun x -> x.Length < 3)
  /// Evaluates to `["bbb"; "cc"; "d"]`
  /// This is an O(n) operation in the worst case, where n is the length of the list.
  val skipWhile: predicate: ('T -> bool) -> list: 'T list -> 'T list
  /// Sorts the given list using `Microsoft.FSharp.Core.Operators.compare`.
  /// This is a stable sort, i.e. the original order of equal elements is preserved. This is an O(n log n) operation, where n is the length of the list.
  /// list: The input list.
  /// Returns: The sorted list.
  /// Example:
  /// let input = [8; 4; 3; 1; 6; 1]
  /// List.sort input
  /// Evaluates to `[1; 1; 3; 4; 6; 8]`.
  val sort: list: 'T list -> 'T list when 'T: comparison
  /// Sorts the given list using keys given by the given projection. Keys are compared using `Microsoft.FSharp.Core.Operators.compare`.
  /// This is a stable sort, i.e. the original order of equal elements is preserved. This is an O(n log n) operation, where n is the length of the list.
  /// projection: The function to transform the list elements into the type to be compared.
  /// list: The input list.
  /// Returns: The sorted list.
  /// Example:
  /// let input = [ "a"; "bbb"; "cccc"; "dd" ]
  /// input |> List.sortBy (fun s -> s.Length)
  /// Evaluates to `["a"; "dd"; "bbb"; "cccc"]`.
  val sortBy: projection: ('T -> 'Key) -> list: 'T list -> 'T list when 'Key: comparison
  /// Sorts the given list in descending order using keys given by the given projection. Keys are compared using `Microsoft.FSharp.Core.Operators.compare`.
  /// This is a stable sort, i.e. the original order of equal elements is preserved. This is an O(n log n) operation, where n is the length of the list.
  /// projection: The function to transform the list elements into the type to be compared.
  /// list: The input list.
  /// Returns: The sorted list.
  /// Example:
  /// let input = ["a"; "bbb"; "cccc"; "dd"]
  /// input |> List.sortByDescending (fun s -> s.Length)
  /// Evaluates to `["cccc"; "bbb"; "dd"; "a"]`.
  val inline sortByDescending: projection: ('T -> 'Key) -> list: 'T list -> 'T list when 'Key: comparison
  /// Sorts the given list in descending order using `Microsoft.FSharp.Core.Operators.compare`.
  /// This is a stable sort, i.e. the original order of equal elements is preserved. This is an O(n log n) operation, where n is the length of the list.
  /// list: The input list.
  /// Returns: The sorted list.
  /// Example:
  /// let input = [8; 4; 3; 1; 6; 1]
  /// input |> List.sortDescending
  /// Evaluates to `[8; 6; 4; 3; 1; 1]`.
  val inline sortDescending: list: 'T list -> 'T list when 'T: comparison
  /// Sorts the given list using the given comparison function.
  /// This is a stable sort, i.e. the original order of equal elements is preserved. This is an O(n log n) operation, where n is the length of the list.
  /// comparer: The function to compare the list elements.
  /// list: The input list.
  /// Returns: The sorted list.
  /// Example: Sort a list of pairs using a comparison function that compares string lengths then index numbers:
  /// let compareEntries (n1: int, s1: string) (n2: int, s2: string) =
  ///     let c = compare s1.Length s2.Length
  ///     if c <> 0 then c else
  ///     compare n1 n2
  /// let input = [ (0,"aa"); (1,"bbb"); (2,"cc"); (3,"dd") ]
  /// input |> List.sortWith compareEntries
  /// Evaluates to `[(0, "aa"); (2, "cc"); (3, "dd"); (1, "bbb")]`.
  val sortWith: comparer: ('T -> 'T -> int) -> list: 'T list -> 'T list
  /// Splits a list into two lists, at the given index.
  /// index: The index at which the list is split.
  /// list: The input list.
  /// Returns: The two split lists.
  /// Raises System.InvalidOperationException: Thrown when split index exceeds the number of elements
  /// in the list.
  /// Example:
  /// let input = [8; 4; 3; 1; 6; 1]
  /// let front, back = input |> List.splitAt 3
  /// Evaluates `front` to `[8; 4; 3]` and `back` to `[1; 6; 1]`.
  /// This is an O(n) operation, where n is the index.
  val splitAt: index: int -> list: 'T list -> 'T list * 'T list
  /// Splits the input list into at most `count` chunks.
  /// count: The maximum number of chunks.
  /// list: The input list.
  /// Returns: The list split into chunks.
  /// Raises System.ArgumentException: Thrown when `count` is not positive.
  /// Example:
  /// [1..10] |> List.splitInto 2
  /// Evaluates to `[[1; 2; 3; 4; 5]; [6; 7; 8; 9; 10]]`.
  /// Example:
  /// [1..10] |> List.splitInto 4
  /// Evaluates to `[[1; 2; 3]; [4; 5; 6]; [7; 8]; [9; 10]]`.
  /// This is an O(n) operation, where n is the length of the list.
  val splitInto: count: int -> list: 'T list -> 'T list list
  /// Returns the sum of the elements in the list.
  /// list: The input list.
  /// Returns: The resulting sum.
  /// Example:
  /// let input = [ 1; 5; 3; 2 ]
  /// input |> List.sum
  /// Evaluates to `11`.
  /// This is an O(n) operation, where n is the length of the list.
  val inline sum<^T when ^T: (static member (+) : ^T * ^T -> ^T) and ^T: (static member Zero: ^T)> : list: ^T list -> ^T
  /// Returns the sum of the results generated by applying the function to each element of the list.
  /// projection: The function to transform the list elements into the type to be summed.
  /// list: The input list.
  /// Returns: The resulting sum.
  /// Example:
  /// let input = [ "aa"; "bbb"; "cc" ]
  /// input |> List.sumBy (fun s -> s.Length)
  /// Evaluates to `7`.
  /// This is an O(n) operation, where n is the length of the list.
  val inline sumBy<'T,^U when ^U: (static member (+) : ^U * ^U -> ^U) and ^U: (static member Zero: ^U)> : projection: ('T -> ^U) -> list: 'T list -> ^U
  /// Returns the list after removing the first element.
  /// list: The input list.
  /// Raises System.ArgumentException: Thrown when the list is empty.
  /// Returns: The list after removing the first element.
  /// Example:
  /// let inputs = ["a"; "bb"; "ccc"]
  /// inputs |> List.tail
  /// Evaluates to `["bb"; "ccc"]`
  /// Lists are represented as linked lists so this is an O(1) operation.
  val tail: list: 'T list -> 'T list
  /// Returns the first N elements of the list.
  /// Throws `InvalidOperationException`
  /// if the count exceeds the number of elements in the list. `List.truncate`
  /// returns as many items as the list contains instead of throwing an exception. This is an O(count) operation.
  /// count: The number of items to take.
  /// list: The input list.
  /// Returns: The result list.
  /// Raises System.ArgumentException: Thrown when the input list is empty.
  /// Raises System.InvalidOperationException: Thrown when count exceeds the number of elements
  /// in the list.
  /// Example:
  /// let inputs = ["a"; "b"; "c"; "d"]
  /// inputs |> List.take 2
  /// Evaluates to `["a"; "b"]`
  /// Example:
  /// let inputs = ["a"; "b"; "c"; "d"]
  /// inputs |> List.take 6
  /// Throws `InvalidOperationException`.
  /// Example:
  /// let inputs = ["a"; "b"; "c"; "d"]
  /// inputs |> List.take 0
  /// Evaluates to the empty list.
  val take: count: int -> list: 'T list -> 'T list
  /// Returns a list that contains all elements of the original list while the
  /// given predicate returns True, and then returns no further elements.
  /// predicate: A function that evaluates to false when no more items should be returned.
  /// list: The input list.
  /// Returns: The result list.
  /// Example:
  /// let inputs = ["a"; "bb"; "ccc"; "d"]
  /// inputs |> List.takeWhile (fun x -> x.Length < 3)
  /// Evaluates to `["a"; "bb"]`
  /// This is an O(n) operation in the worst case, where n is the length of the list.
  val takeWhile: predicate: ('T -> bool) -> list: 'T list -> 'T list
  /// Builds an array from the given list.
  /// list: The input list.
  /// Returns: The array containing the elements of the list.
  /// Example:
  /// let inputs = [ 1; 2; 5 ]
  /// inputs |> List.toArray
  /// Evaluates to `[| 1; 2; 5 |]`.
  /// This is an O(n) operation, where n is the length of the list.
  val toArray: list: 'T list -> 'T array
  /// Views the given list as a sequence.
  /// list: The input list.
  /// Returns: The sequence of elements in the list.
  /// Example:
  /// let inputs = [ 1; 2; 5 ]
  /// inputs |> List.toSeq
  /// Evaluates to `seq { 1; 2; 5 }`.
  /// This is an O(1) operation.
  val toSeq: list: 'T list -> 'T seq
  /// Returns the transpose of the given sequence of lists.
  /// lists: The input sequence of list.
  /// Returns: The transposed list.
  /// Raises System.ArgumentNullException: Thrown when the input sequence is null.
  /// Raises System.ArgumentException: Thrown when the input lists differ in length.
  /// Example:
  /// let inputs =
  ///     [ [ 10; 20; 30 ]
  ///       [ 11; 21; 31 ] ]
  /// inputs |> List.transpose
  /// Evaluates to `[ [10; 11]; [20; 21]; [30; 31] ]`.
  /// This is an O(n*m) operation, where n is the number of inner lists and m is the length of each inner list.
  val transpose: lists: 'T list seq -> 'T list list
  /// Returns at most N elements in a new list.
  /// count: The maximum number of items to return.
  /// list: The input list.
  /// Returns: The result list.
  /// Example:
  /// let inputs = ["a"; "b"; "c"; "d"]
  /// inputs |> List.truncate 2
  /// Evaluates to `["a"; "b"]`
  /// Example:
  /// let inputs = ["a"; "b"; "c"; "d"]
  /// inputs |> List.truncate 6
  /// Evaluates to `["a"; "b"; "c"; "d"]`
  /// Example:
  /// let inputs = ["a"; "b"; "c"; "d"]
  /// inputs |> List.truncate 0
  /// Evaluates to the empty list.
  /// This is an O(n) operation, where n is the number of elements to return.
  val truncate: count: int -> list: 'T list -> 'T list
  /// Returns the only element of the list or `None` if it is empty or contains more than one element.
  /// list: The input list.
  /// Returns: The only element of the list or None.
  /// Example:
  /// [1] |> List.tryExactlyOne               // evaluates Some 1
  /// [1;2] |> List.tryExactlyOne             // evaluates None
  /// ([] : int list) |> List.tryExactlyOne   // evaluates None
  /// This is an O(1) operation.
  val tryExactlyOne: list: 'T list -> 'T option
  /// Returns the first element for which the given function returns True.
  /// Return None if no such element exists.
  /// predicate: The function to test the input elements.
  /// list: The input list.
  /// Returns: The first element for which the predicate returns true, or None if
  /// every element evaluates to false.
  /// Example: Try to find the first even number:
  /// let inputs = [1; 2; 3]
  /// inputs |> List.tryFind (fun elm -> elm % 2 = 0)
  /// Evaluates to `Some 2`
  /// Example: Try to find the first even number:
  /// let inputs = [1; 5; 3]
  /// inputs |> List.tryFind (fun elm -> elm % 2 = 0)
  /// Evaluates to `None`
  /// This is an O(n) operation in the worst case, where n is the length of the list.
  val tryFind: predicate: ('T -> bool) -> list: 'T list -> 'T option
  /// Returns the last element for which the given function returns True.
  /// Return None if no such element exists.
  /// predicate: The function to test the input elements.
  /// list: The input list.
  /// Returns: The last element for which the predicate returns true, or None if
  /// every element evaluates to false.
  /// Example: Try to find the first even number from the back:
  /// let inputs = [1; 2; 3; 4; 5]
  /// inputs |> List.tryFindBack (fun elm -> elm % 2 = 0)
  /// Evaluates to `Some 4`
  /// Example: Try to find the first even number from the back:
  /// let inputs = [1; 5; 3]
  /// inputs |> List.tryFindBack (fun elm -> elm % 2 = 0)
  /// Evaluates to `None`
  /// This is an O(n) operation, where n is the length of the list.
  val tryFindBack: predicate: ('T -> bool) -> list: 'T list -> 'T option
  /// Returns the index of the first element in the list
  /// that satisfies the given predicate.
  /// Return `None` if no such element exists.
  /// predicate: The function to test the input elements.
  /// list: The input list.
  /// Returns: The index of the first element for which the predicate returns true, or None if
  /// every element evaluates to false.
  /// Example: Try to find the index of the first even number:
  /// let inputs = [1; 2; 3; 4; 5]
  /// inputs |> List.tryFindIndex (fun elm -> elm % 2 = 0)
  /// Evaluates to `Some 1`
  /// Example: Try to find the index of the first even number:
  /// let inputs = [1; 3; 5; 7]
  /// inputs |> List.tryFindIndex (fun elm -> elm % 2 = 0)
  /// Evaluates to `None`
  /// This is an O(n) operation in the worst case, where n is the length of the list.
  val tryFindIndex: predicate: ('T -> bool) -> list: 'T list -> int option
  /// Returns the index of the last element in the list
  /// that satisfies the given predicate.
  /// Return `None` if no such element exists.
  /// predicate: The function to test the input elements.
  /// list: The input list.
  /// Returns: The index of the last element for which the predicate returns true, or None if
  /// every element evaluates to false.
  /// Example: Try to find the index of the first even number from the back:
  /// let inputs = [1; 2; 3; 4; 5]
  /// inputs |> List.tryFindIndexBack (fun elm -> elm % 2 = 0)
  /// Evaluates to `Some 3`
  /// Example: Try to find the index of the first even number from the back:
  /// let inputs = [1; 3; 5; 7]
  /// inputs |> List.tryFindIndexBack (fun elm -> elm % 2 = 0)
  /// Evaluates to `None`
  /// This is an O(n) operation, where n is the length of the list.
  val tryFindIndexBack: predicate: ('T -> bool) -> list: 'T list -> int option
  /// Returns the first element of the list, or
  /// `None` if the list is empty.
  /// list: The input list.
  /// Returns: The first element of the list or None.
  /// Example:
  /// let inputs = [ "banana"; "pear" ]
  /// inputs |> List.tryHead
  /// Evaluates to `Some "banana"`
  /// Example:
  /// let inputs : int list = []
  /// inputs |> List.tryHead
  /// Evaluates to `None`
  /// Lists are represented as linked lists so this is an O(1) operation.
  val tryHead: list: 'T list -> 'T option
  /// Tries to find the nth element in the list.
  /// Returns `None` if index is negative or the list does not contain enough elements.
  /// index: The index to retrieve.
  /// list: The input list.
  /// Returns: The value at the given index or `None`.
  /// Example:
  /// let inputs = ["a"; "b"; "c"]
  /// inputs |> List.tryItem 1
  /// Evaluates to `Some "b"`.
  /// Example:
  /// let inputs = ["a"; "b"; "c"]
  /// inputs |> List.tryItem 4
  /// Evaluates to `None`.
  /// Lists are represented as linked lists so this is an O(n) operation, where n is the index.
  val tryItem: index: int -> list: 'T list -> 'T option
  /// Returns the last element of the list.
  /// Return `None` if no such element exists.
  /// list: The input list.
  /// Returns: The last element of the list or None.
  /// Example:
  /// [ "pear"; "banana" ] |> List.tryLast
  /// Evaluates to `Some "banana"`
  /// Example:
  /// [ ] |> List.tryLast
  /// Evaluates to `None`
  /// Lists are represented as linked lists so this is an O(n) operation, where n is the length of the list.
  val tryLast: list: 'T list -> 'T option
  /// Applies the given function to successive elements, returning `Some(x)` the first
  /// result where function returns `Some(x)` for some x. If no such element
  /// exists then return `None`.
  /// chooser: The function to generate options from the elements.
  /// list: The input list.
  /// Returns: The first resulting value or None.
  /// Example:
  /// let input = [1; 2; 3]
  /// input |> List.tryPick (fun n -> if n % 2 = 0 then Some (string n) else None)
  /// Evaluates to `Some "2"`.
  /// Example:
  /// let input = [1; 2; 3]
  /// input |> List.tryPick (fun n -> if n > 3 then Some (string n) else None)
  /// Evaluates to `None`.
  /// This is an O(n) operation in the worst case, where n is the length of the list.
  val tryPick: chooser: ('T -> 'U option) -> list: 'T list -> 'U option
  /// Returns a list that contains the elements generated by the given computation.
  /// The generator is repeatedly called to build the list until it returns `None`.
  /// The given initial `state` argument is passed to the element generator.
  /// generator: A function that takes in the current state and returns an option tuple of the next
  /// element of the list and the next state value.
  /// state: The initial state value.
  /// Returns: The result list.
  /// Example:
  /// 1 |> List.unfold (fun state -> if state > 100 then None else Some (state, state * 2))
  /// Evaluates to `[1; 2; 4; 8; 16; 32; 64]`
  /// This is an O(n) operation, where n is the number of elements generated.
  val unfold<'T,'State> : generator: ('State -> ('T * 'State) option) -> state: 'State -> 'T list
  /// Splits a list of pairs into two lists.
  /// list: The input list.
  /// Returns: Two lists of split elements.
  /// Example:
  /// let inputs = [(1, "one"); (2, "two")]
  /// let numbers, names = inputs |> List.unzip
  /// Evaluates `numbers` to `[1; 2]` and `names` to `["one"; "two"]`.
  /// This is an O(n) operation, where n is the length of the list.
  val unzip: list: ('T1 * 'T2) list -> 'T1 list * 'T2 list
  /// Splits a list of triples into three lists.
  /// list: The input list.
  /// Returns: Three lists of split elements.
  /// Example:
  /// let inputs = [(1, "one", "I"); (2, "two", "II")]
  /// let numbers, names, roman = inputs |> List.unzip3
  /// Evaluates `numbers` to `[1; 2]`, `names` to `["one"; "two"]` and `roman` to `["I"; "II"]`.
  /// This is an O(n) operation, where n is the length of the list.
  val unzip3: list: ('T1 * 'T2 * 'T3) list -> 'T1 list * 'T2 list * 'T3 list
  /// Return a new list with the item at a given index set to the new value.
  /// index: The index of the item to be replaced.
  /// value: The new value.
  /// source: The input list.
  /// Returns: The result list.
  /// Raises System.ArgumentException: Thrown when index is outside 0..source.Length - 1
  /// Example:
  /// let inputs = [ 0; 1; 2 ]
  /// inputs |> List.updateAt 1 9
  /// Evaluates to `[ 0; 9; 2 ]`.
  /// This is an O(n) operation, where n is the length of the list.
  val updateAt: index: int -> value: 'T -> source: 'T list -> 'T list
  /// Returns a new list containing only the elements of the list
  /// for which the given predicate returns "true"
  /// predicate: The function to test the input elements.
  /// list: The input list.
  /// Returns: A list containing only the elements that satisfy the predicate.
  /// This is identical to `List.filter`. This is an O(n) operation, where n is the length of the list.
  /// Example: Select only the even numbers:
  /// let inputs = [1; 2; 3; 4]
  /// inputs |> List.where (fun elm -> elm % 2 = 0)
  /// Evaluates to `[2; 4]`
  val where: predicate: ('T -> bool) -> list: 'T list -> 'T list
  /// Returns a list of sliding windows containing elements drawn from the input
  /// list. Each window is returned as a fresh list.
  /// windowSize: The number of elements in each window.
  /// list: The input list.
  /// Returns: The result list.
  /// Raises System.ArgumentException: Thrown when windowSize is not positive.
  /// Example:
  /// let inputs = [1; 2; 3; 4; 5]
  /// inputs |> List.windowed 3
  /// Evaluates to `[[1; 2; 3]; [2; 3; 4]; [3; 4; 5]]`
  /// This is an O(n*windowSize) operation, where n is the length of the list.
  val windowed: windowSize: int -> list: 'T list -> 'T list list
  /// Combines the two lists into a list of pairs. The two lists must have equal lengths.
  /// list1: The first input list.
  /// list2: The second input list.
  /// Returns: A single list containing pairs of matching elements from the input lists.
  /// Example:
  /// let numbers = [1; 2]
  /// let names = ["one"; "two"]
  /// List.zip numbers names
  /// Evaluates to `[(1, "one"); (2, "two")]`.
  /// This is an O(n) operation, where n is the length of the lists.
  val zip: list1: 'T1 list -> list2: 'T2 list -> ('T1 * 'T2) list
  /// Combines the three lists into a list of triples. The lists must have equal lengths.
  /// list1: The first input list.
  /// list2: The second input list.
  /// list3: The third input list.
  /// Returns: A single list containing triples of matching elements from the input lists.
  /// Example:
  /// let numbers = [1; 2]
  /// let names = ["one"; "two"]
  /// let roman = ["I"; "II"]
  /// List.zip3 numbers names roman
  /// Evaluates to `[(1, "one", "I"); (2, "two", "II")]`.
  /// This is an O(n) operation, where n is the length of the lists.
  val zip3: list1: 'T1 list -> list2: 'T2 list -> list3: 'T3 list -> ('T1 * 'T2 * 'T3) list

```
