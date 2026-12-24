# FsCheck 3.6.0

Source: https://github.com/fscheck/FsCheck at 3.6.0. License: BSD 3-Clause License, Kurt Schelfthout and contributors.

## Guide

FsCheck: Random Testing for .NET
================================

FsCheck is a tool for testing .NET programs automatically. The programmer provides a specification of the program, in the form of properties which functions, methods or objects should satisfy, and FsCheck then tests that the properties hold in a large number of randomly generated cases. While writing the properties, you are actually writing a testable specification of your program. Specifications are expressed in F#, C# or VB, using combinators defined in the FsCheck library. FsCheck provides combinators to define properties, observe the distribution of test data, and define test data generators. When a property fails, FsCheck automatically displays a minimal counterexample.

FsCheck, NUnit and xUnit.NET plugins can be <a href="https://www.nuget.org/packages?q=fscheck">installed from NuGet</a> using your favorite package manager.

Users have also created integrations with [Expecto](https://github.com/haf/Expecto),
[Fuchu](https://github.com/mausch/Fuchu),
[AutoFixture](https://github.com/AutoFixture/AutoFixture) and
[MSTest](https://github.com/microsoft/testfx) that
you can [find on NuGet](https://www.nuget.org/packages?q=fscheck).



The guides below have been updated to include FsCheck 3, but some explanations and examples may still be incomplete or out of date. The API reference is generated from the current code and describes the current public API. If a guide conflicts with the API reference, follow the API reference and please report the documentation issue.

The documentation and API docs for 2.x are not easily accessible anymore. The last commit of the 2.x documentation site is [here](https://github.com/fscheck/FsCheck/tree/1458b268b4311f7e4b25871715f1f9b5d58a21b3).

FsCheck welcomes contributions of all kinds, big or small. See [issues](https://github.com/fscheck/FsCheck/issues?q=is%3Aissue+is%3Aopen+label%3A%22help+wanted%22) for inspiration. Feel free to open an issue to highlight specific  problems or gaps, even if you're not sure it really is a problem. At worst you'll get an answer to your question.

Documentation
-------------

 * [QuickStart](QuickStart.html) to get started.

 * [Properties](Properties.html) describes FsCheck's language to express tests -
   in other frameworks these are often called parametrized tests or
   generative tests. FsCheck calls them properties.

 * [Generating test data](TestData.html) describes how to guide FsCheck to
   generate better data or to stop it from generating data that doesn't make
   sense for what you're trying to test. FsCheck has a flexible language to describe test
   value generators and shrinkers, and apply them to your properties.

 * [Running Tests](RunningTests.html) explains various ways to run FsCheck tests and how to
   integrate with unit testing frameworks.

 * [Model based testing](StatefulTesting.html), for testing stateful systems and objects. Since this is in the Experimental namespace, semantic versioning promises do not apply to this part of the API.

 * [Tips and tricks](TipsAndTricks.html)

 * [API Reference](reference/index.html) contains automatically generated documentation for all types, modules
   and functions.



Contributing and copyright
--------------------------

The project is hosted on [GitHub][gh] where you can [report issues][issues], fork
the project and submit pull requests. If you're adding new public API, please also
consider adding [samples][content] that can be turned into documentation.

The library is available under the BSD license, which allows modification and
redistribution for both commercial and non-commercial purposes. For more information see the
[License file][license] in the GitHub repository.

  [content]: https://github.com/fscheck/FsCheck/tree/master/docs
  [gh]: https://github.com/fscheck/FsCheck
  [issues]: https://github.com/fscheck/FsCheck/issues
  [readme]: https://github.com/fscheck/FsCheck/blob/master/README.md
  [license]: https://github.com/fscheck/FsCheck/blob/master/License.txt

```fsharp
#r @"../src/FsCheck.Xunit/bin/Release/netstandard2.0/FsCheck.Xunit.dll"
#r @"nuget: xunit.core"
#r "FsCheck"
```

# Quick Start

The fastest way to understand how FsCheck works is by writing some *properties* - FsCheck's terminology for a parametrized
test, or a generative test - and run them using the built-in test runner. Later on, we'll describe how they can be integrated
with existing test frameworks like NUnit, xUnit.net or MsTest.

First install FsCheck, open an fsx file and start with:

```fsharp
#r "nuget:FsCheck"

open FsCheck
```

In C#: to easily experiment, start a new console app to execute the snippets below (the output is written to console
by default). Alternatively, in LinqPad, reference FsCheck.dll and FSharp.Core.dll, open namespace FsCheck, change the language to "C# statements"
and you should be able to execute most of the snippets as well.

## A Simple Example

A simple example of a property - a test with parameters - is written as a normal F# function that returns a bool:

```fsharp
let revRevIsOrig (xs:list<int>) = List.rev(List.rev xs) = xs
```

This property asserts that the reverse of the reverse of a list is the list itself.
To check the property, we load this definition in F# interactive and then invoke

```fsharp
Check.Quick revRevIsOrig
```

In C#:

    [lang=csharp,file=../examples/FsCheck.Docs.CSharpSnippets/QuickStart.cs,key=revRevIsOrig]

When a property fails, FsCheck displays a counter-example. For example, if we define

```fsharp
let revIsOrig (xs:list<int>) = List.rev xs = xs
Check.Quick revIsOrig
```

In C#:

    [lang=csharp,file=../examples/FsCheck.Docs.CSharpSnippets/QuickStart.cs,key=revIsOrig]

FsCheck also *shrinks* the counterexample: it tries to find the minimal counterexample that
still fails the property. The counterexample is indeed minimal:
the list must have at least two different elements for the test to fail. FsCheck displays how many times it
found a smaller (in some way) counterexample and so proceeded to shrink further.

To learn more on how to write properties, see [Properties](Properties.html).

## What do I do if a test loops or encounters an error?

In this case we know that the property does not hold, but Check.Quick does not display the counter-example.
There is another testing function provided for this situation. Repeat the test using:
<pre>Check.Verbose</pre> or in C# <pre>VerboseCheck()</pre>
which displays each test case before running the test: the last test case displayed is thus
the one in which the loop or error arises.

To learn more on how to run FsCheck tests see [Running Tests](RunningTests.html).

## FsCheck teaches us a lesson

The property above (the reverse of the reverse of a list is the list itself) is not always correct.
Consider a list of floats that contains `NaN` (not a number). Since `NaN <> NaN`, the reverse of
the reverse of `[NaN]` is not actually equal to `[NaN]`. FsCheck has a knack for finding this kind of specification problem.
To see this error, ask FsCheck to generate lists of floats:

```fsharp
let revRevIsOrigFloat (xs:list<float>) = List.rev(List.rev xs) = xs
Check.Quick revRevIsOrigFloat
```

That said, the example in C# using floats actually works!

    [lang=csharp,file=../examples/FsCheck.Docs.CSharpSnippets/QuickStart.cs,key=revRevIsOrigFloat]

This is because SequenceEquals uses the default equality comparer under the hood, which uses `Double`'s `Equals` method, which
has a special provision for `NaN`, as you can see in the [reference source](http://referencesource.microsoft.com/#mscorlib/system/double.cs,152).
If we pass an `EqualityComparer` that uses `==` to `SequenceEquals`, the C# example also fails.

As this seemingly trivial example shows, FsCheck helps you discover interesting properties of your code - and so ultimately,
more bugs!

## Using FsCheck with other testing frameworks

Once you have finished your initial exploration of FsCheck, you'll probably want to use it with your existing
unit test framework to augment unit tests or just to run the properties more easily. Below, we'll show some
integration, but we leave it up to you to choose whichever suits your environment best.

### Integration with Expecto

Some testing frameworks like Expecto have an out-of-the-box integration with FsCheck. By using one of the runners that
support FsCheck out of the box, you gain access to the frameworks' reporting capabilities and integrations with IDEs
and build tooling.

Here's a sample:

```fsharp
open Expecto
open Expecto.ExpectoFsCheck

let config = { FsCheckConfig.defaultConfig with maxTest = 10000 }

let properties =
  testList "FsCheck samples" [
    testProperty "Addition is commutative" <| fun a b ->
      a + b = b + a

    testProperty "Reverse of reverse of a list is the original list" <|
      fun (xs:list<int>) -> List.rev (List.rev xs) = xs

    // you can also override the FsCheck config
    testPropertyWithConfig config "Product is distributive over addition" <|
      fun a b c ->
        a * (b + c) = a * b + a * c
  ]

runTestsWithCLIArgs [] [||] properties
```

### Integration with xUnit

Another frequently used runner is xUnit.net. Here is how to write
the unit test above so it can be run from xUnit.net:

```fsharp
open global.Xunit

[<Fact>]
let ``Reverse of reverse of a list is the original list`` () =
  let revRevIsOrig (xs:list<int>) = List.rev(List.rev xs) = xs
  Check.QuickThrowOnFailure revRevIsOrig
```

[lang=csharp,file=../examples/FsCheck.Docs.CSharpSnippets/QuickStart.cs,key=revRevIsOrigFact]

For xUnit, the test looks like any normal test, and the QuickThrowOnFailure ensures that if the test fails,
an exception with the necessary information is raised so xUnit knows the test failed. The output of the test is the same
as above.

### Using FsCheck with xUnit.net using the plugin

xUnit.net is "blessed" with an FsCheck plugin. To use it, install the FsCheck.Xunit NuGet package. The test above can now
be written more tersely as follows:

```fsharp
open FsCheck.Xunit

[<Property>]
let ``Reverse of reverse of a list is the original list `` (xs:list<int>) =
  List.rev(List.rev xs) = xs
```

xUnit now shows the test similarly to a regular test, and is able to run it directly.

To learn more on how to use this integration or integration with other frameworks like NUnit,
see [Running Tests](RunningTests.html).

```fsharp
#r "FsCheck"

open FsCheck
open FsCheck.FSharp
open System
```

# Properties

Properties are expressed as F# function definitions or C# lambdas or methods.
Properties are universally quantified over their parameters, so:

```fsharp
let revRevIsOrig (xs:list<int>) = List.rev(List.rev xs) = xs
```

[lang=csharp,file=../examples/FsCheck.Docs.CSharpSnippets/Properties.cs,key=revRevIsOrig]

means that the equality holds for all lists xs.

Properties must not have generic types - because there can be so many different
kinds of constraints on generic types, some of which may not even be visible from the
type signature, we currently think allowing FsCheck to generate a generic type is not worth the added complexity.
It's very simple to fix any types anyway simply by adding some type annotations.

FsCheck can check properties of various forms - these forms are called testable,
and are indicated in the API by a generic type called `'Testable`. A `'Testable` may
be a function of any number of parameters that returns `bool` or `unit`. In the latter case,
 a test passes if it does not throw. The entry point to create properties is the `Prop` module.

 Like all of FsCheck's API, there are C# counterparts for all of the F# methods described.

## Conditional Properties

Properties may take the form `<condition> ==> <property>`

For example:

```fsharp
let rec ordered xs =
  match xs with
  | [] -> true
  | [x] -> true
  | x::y::ys ->  (x <= y) && ordered (y::ys)
let rec insert x xs =
  match xs with
  | [] -> [x]
  | c::cs -> if x <= c then x::xs else c::(insert x cs)


let insertKeepsOrder (x:int) xs = ordered xs ==> ordered (insert x xs)
Check.Quick insertKeepsOrder
```

[lang=csharp,file=../examples/FsCheck.Docs.CSharpSnippets/Properties.cs,key=insertKeepsOrder]

Such a property holds if the property after `==>` holds whenever the condition does.

Testing discards test cases which do not satisfy the condition. Test case generation
continues until 100 cases which do satisfy the condition have been found, or until
an overall limit on the number of test cases is reached (to avoid looping if the condition
never holds). In this case a message such as "Arguments exhausted after 97 tests."
indicates that 97 test cases satisfying the condition were found, and that the property held in those 97 cases.

Notice that in this case the generated values had to be restricted to `int`. This is because the generated
values need to be comparable, but this is not reflected in the types. Therefore, without the explicit
restriction, FsCheck could generate lists containing different types (subtypes of objects), and these are not mutually comparable.

## Lazy Properties

Since F# has eager evaluation by default, the above property does more work than necessary:
it evaluates the property at the right of the condition no matter what the
outcome of the condition on the left. While only a performance consideration in the above
example, this may limit the expressiveness of properties - consider:

```fsharp
let tooEager a = a <> 0 ==> (1/a = 1/a)
Check.Quick tooEager
```

Non-strict evaluation is needed here to make sure the property is checked correctly:

```fsharp
let moreLazy a = a <> 0 ==> (lazy (1/a = 1/a))
Check.Quick moreLazy
```

[lang=csharp,file=../examples/FsCheck.Docs.CSharpSnippets/Properties.cs,key=lazy]

## Quantified Properties

Properties may take the form `forAll <arbitrary>  (fun <args> -> <property>)`.

For example:

```fsharp
let orderedList = ArbMap.defaults |> ArbMap.arbitrary<list<int>> |> Arb.mapFilter List.sort ordered
let insertWithArb x = Prop.forAll orderedList (fun xs -> ordered(insert x xs))
Check.Quick insertWithArb
```

[lang=csharp,file=../examples/FsCheck.Docs.CSharpSnippets/Properties.cs,key=insertWithArb]

The first argument of `forAll` is an `IArbitrary` instance. Such an instance
encapsulates a test data generator and a shrinker (more on that in [Test Data](TestData.html)).
By supplying a custom generator, instead of using the default generator
for that type, it is possible to control the distribution of test data. In
the example, by supplying a custom generator for ordered lists, rather than
filtering out test cases which are not ordered, we guarantee that 100 test
cases can be generated without reaching the overall limit on test cases.
Combinators for defining generators are described in [Test Data](TestData.html).

## Expecting exceptions

You may want to test that a function or method throws an exception under certain circumstances.
Use `throws<'e :> exn,'a> Lazy<'a>` to achieve this. For example:

```fsharp
let expectDivideByZero() = Prop.throws<DivideByZeroException,_> (lazy (raise <| DivideByZeroException()))
Check.Quick expectDivideByZero
```

This functionality is not available in the C# API.


## Observing Test Case Distribution

It is important to be aware of the distribution of test cases: if test data is not well
distributed then conclusions drawn from the test results may be invalid. In particular,
the `==>` operator can skew the distribution of test data badly, since only test data which
satisfies the given condition is used.

FsCheck provides several ways to observe the distribution of test data. Code for
making observations is incorporated into the statement of properties, each time
the property is actually tested the observation is made, and the collected observations
are then summarized when testing is complete.

### Counting Trivial Cases

A property may take the form `trivial <condition> <property>`

For example:

```fsharp
let insertTrivial (x:int) xs =
  ordered xs ==> (ordered (insert x xs))
  |> Prop.trivial (List.length xs = 0)
Check.Quick insertTrivial
```

[lang=csharp,file=../examples/FsCheck.Docs.CSharpSnippets/Properties.cs,key=insertTrivial]

Test cases for which the condition is true are classified as trivial, and the proportion of
trivial test cases in the total is reported:

### Classifying Test Cases

A property may take the form `classify <condition> <string> <property>`

For example:

```fsharp
let insertClassify (x:int) xs =
  ordered xs ==> (ordered (insert x xs))
  |> Prop.classify (ordered (x::xs)) "at-head"
  |> Prop.classify (ordered (xs @ [x])) "at-tail"
Check.Quick insertClassify
```

[lang=csharp,file=../examples/FsCheck.Docs.CSharpSnippets/Properties.cs,key=insertClassify]

Test cases satisfying the condition are assigned the classification given, and the distribution of
classifications is reported after testing:

Note that a test case may fall into more than one classification.

### Collecting Data Values

A property may take the form `collect <expression> <property>`

For example:

```fsharp
let insertCollect (x:int) xs =
  ordered xs ==> (ordered (insert x xs))
      |> Prop.collect (List.length xs)
Check.Quick insertCollect
```

[lang=csharp,file=../examples/FsCheck.Docs.CSharpSnippets/Properties.cs,key=insertCollect]

The argument of collect is evaluated in each test case, and the distribution of
values is reported. The type of this argument is printed using `sprintf "%A"`:

### Combining Observations

The observations described here may be combined in any way. All the observations
of each test case are combined, and the distribution of these combinations is
reported. For example:

```fsharp
let insertCombined (x:int) xs =
    ordered xs ==> (ordered (insert x xs))
    |> Prop.classify (ordered (x::xs)) "at-head"
    |> Prop.classify (ordered (xs @ [x])) "at-tail"
    |> Prop.collect (List.length xs)
Check.Quick insertCombined
```

[lang=csharp,file=../examples/FsCheck.Docs.CSharpSnippets/Properties.cs,key=insertCombined]

## And, Or and Labels

Properties may take the form

* `<property> .&. <property>` succeeds if both succeed, fails if one of the properties fails, and is rejected when both are rejected.
* `<property> .|. <property>`succeeds if either property succeeds, fails if both properties fail, and is rejected when both are rejected.

The `.&.` combinator is most commonly used to write complex properties which share a generator.
In that case, it might be difficult upon failure to know excactly which sub-property has caused the failure.
That's why you can label sub-properties, and FsCheck shows the labels of the failed subproperties when
it finds a counter-example using `Prop.label`.

For example:

```fsharp
let complex (m: int) (n: int) =
  let res = n + m
  (res >= m)    |> Prop.label "result > #1" .&.
  (res >= n)    |> Prop.label "result > #2" .&.
  (res < m + n) |> Prop.label "result not sum"
Check.Quick complex
```

[lang=csharp,file=../examples/FsCheck.Docs.CSharpSnippets/Properties.cs,key=complexProperty]

It's perfectly fine to apply more than one label to a property; FsCheck displays all the applicable labels.
This is useful for displaying intermediate results, for example:

```fsharp
let multiply (n: int, m: int) =
    let res = n*m
    Prop.label (sprintf "evidence = %i" res) (
      Prop.label "div1" (m <> 0 ==> lazy (res / m = n)) .&.
      Prop.label "div2" (n <> 0 ==> lazy (res / n = m)) .&.
      Prop.label "lt1"  (res > m) .&.
      Prop.label "lt2"  (res > n))
Check.Quick multiply
```

[lang=csharp,file=../examples/FsCheck.Docs.CSharpSnippets/Properties.cs,key=multipleLabels]

```fsharp
#r @"FsCheck"
open FsCheck
open FsCheck.FSharp
open System
```

# Test data: generators, shrinkers and Arbitrary instances

Test data is produced by test data generators. FsCheck defines default
generators for some often used types, but you can use your own, and
will need to define your own generators for any new types you introduce.

Generators have types of the form `Gen<'a>`; this is a generator for values
of type a. To build your own generators in F#, a computation expression
called `gen` is provided by FsCheck, and all the functions in the `Gen` module are at your disposal.
For C#, there are some LINQ methods you can use (select, where) and a number of methods on the `Gen` class.
The name for the methods in F# and C# are largely the same except for casing.

Shrinkers have types of the form `'a -> seq<'a>` aka `Func<T,IEnumerable<T>>`; given a value, a shrinker
produces a sequence of values that are (in some way) smaller than the given value.
If FsCheck finds a set of values that falsify a given property, it will try
to make those values smaller than the original (random) values by getting the
shrinks for the value and trying each one in turn to check that the property
is still false. If it is, the smaller value becomes the new counterexample
and the shrinking process continues with that value.

Shrinkers have no special support from FsCheck - this is not needed,
since you have all you need in `seq` computation expressions and the `Seq` module, or in LINQ and IEnumerable.

Finally, an `Arbitrary<'a>` instance packages a generator and shrinker together to be used in properties.
FsCheck also allows you to register Arbitrary instances in a `Type` to `Arbitrary` dictionary.
This dictionary is used to find an arbitrary instance for properties that have arguments,
based on the argument's type.

Arbitrary instances have some helper functions in `Arb`.

## Generators

Generators are built from the function `choose`,  which makes a random choice of
a value from an interval, with a uniform distribution. For example, to make
a random choice between the elements of a list, use

```fsharp
let chooseFromList xs =
  gen { let! i = Gen.choose (0, List.length xs-1)
        return List.item i xs }
```

[lang=csharp,file=../examples/FsCheck.Docs.CSharpSnippets/TestData.cs,key=chooseFrom]

### Choosing between alternatives

A generator may take the form `Gen.oneof <sequence of generators>`
which chooses among the generators in the list with equal probability. For example,
this generates a random boolean which is true with probability one half:

```fsharp
Gen.oneof [ gen { return true }; gen { return false } ]
```

[lang=csharp,file=../examples/FsCheck.Docs.CSharpSnippets/TestData.cs,key=chooseBool]

We can control the distribution of results using `frequency`
instead. `frequency` chooses a generator from the list randomly, but weighs the probability of
choosing each alternative by the factor given. For example, this generates true two thirds of the time.

```fsharp
Gen.frequency [ (2, gen { return true }); (1, gen { return false })]
```

[lang=csharp,file=../examples/FsCheck.Docs.CSharpSnippets/TestData.cs,key=chooseBool2]

### The size of test data

Test data generators have an implicit size parameter; FsCheck begins by
generating small test cases, and gradually increases the size as testing
progresses. Different test data generators interpret the size parameter
in different ways: some ignore it, while the list generator, for example,
interprets it as an upper bound on the length of generated lists. You are
free to use it as you wish to control your own test data generators.

You can obtain the value of the size parameter using `sized`. `sized g` calls `g`, passing it
the current size as a parameter. For example, to generate natural
 numbers in the range 0 to size, use

```fsharp
Gen.sized <| fun s -> Gen.choose (0,s)
```

[lang=csharp,file=../examples/FsCheck.Docs.CSharpSnippets/TestData.cs,key=sizedInt]

The purpose of size control is to ensure that test cases are large enough to reveal errors,
while remaining small enough to test fast. Sometimes the default size control does not achieve
this. For example, towards the end of a test run arbitrary lists may have up to 50 elements,
so arbitrary lists of lists may have up to 2500, which is too large for efficient testing. In
such cases it can be useful to modify the size parameter explicitly. You can do so using
`resize`.

`resize n g` invokes generator `g` with size parameter `n`. The size parameter should never be
negative. For example, to generate a random matrix it might be appropriate to take the square
root of the original size:

```fsharp
let matrix gen = Gen.sized <| fun s -> Gen.resize (s|>float|>sqrt|>int) gen
```

[lang=csharp,file=../examples/FsCheck.Docs.CSharpSnippets/TestData.cs,key=matrixGen]

### Generating recursive data types

Generators for recursive data types are easy to express using `oneof` or `frequency` to choose
between constructors, and F#'s computation expressions or C# LINQ to form a generator for each case.
There are also `map` functions for arity up to 6 to lift constructors and functions into the `Gen` type.
For example, if the type of trees is defined by

```fsharp
type Tree = Leaf of int | Branch of Tree * Tree
```

then a generator for trees might be defined by

```fsharp
let rec unsafeTree() =
  Gen.oneof [ ArbMap.defaults |> ArbMap.generate<int> |> Gen.map Leaf
              Gen.map2 (fun x y -> Branch (x,y)) (unsafeTree()) (unsafeTree())]
```

In C#, we elide the type because it is quite a bit more verbose than in F# - assume the typical composite
of having an abstract superclass Tree with two subclasses, one for Leaf and one for Branch. Basically this is
the code F# generates for the type definition above. Assuming that, `unsafeTree` in C# looks like:

    [lang=csharp,file=../examples/FsCheck.Docs.CSharpSnippets/TestData.cs,key=unsafeTree]

However, a recursive generator like this may fail to terminate with a
StackOverflowException, or produce very large results. To avoid this,
recursive generators should always use the size control mechanism:

```fsharp
let tree =
    let rec tree' s =
        match s with
        | 0 -> ArbMap.defaults |> ArbMap.generate<int> |> Gen.map Leaf
        | n when n>0 ->
            let subtree = tree' (n/2)
            Gen.oneof [ ArbMap.defaults |> ArbMap.generate<int> |> Gen.map Leaf
                        Gen.map2 (fun x y -> Branch (x,y)) subtree subtree]
        | _ -> invalidArg "s" "Only positive arguments are allowed"
    Gen.sized tree'
```

[lang=csharp,file=../examples/FsCheck.Docs.CSharpSnippets/TestData.cs,key=safeTree]

Note that

- We guarantee termination by forcing the result to be a leaf when the size is zero.
- We halve the size at each recursion, so that the size gives an upper bound on the number of nodes in the tree. We are free to interpret the size as we will.
- The fact that we share the subtree generator between the two branches of a Branch does not mean that we generate the same tree in each case.


### Useful Generator Combinators

If `g` is a generator for type `t`, then

- `two g` generates a pair of t's,
- `three g` generates a triple of t's,
- `four g` generates a quadruple of t's,
- If xs is a list, then `elements xs` generates an arbitrary element of xs.
- If xs is a list, then `growingElements xs` generates an arbitrary element among an initial segment of xs. The size of this initial segment increases with the size parameter.
- `listOfLength n g` generates a list of exactly n t's.
- `listOf g` generates a list of t's whose length is determined by the size parameter
- `nonEmptyListOf g` generates a non-empty list of t's whose length is determined by the size parameter.
- `constant v` generates the value v.
- `where p g` or `filter p g` generates t's that satisfy the predicate p. Make sure there is a high chance that the predicate is satisfied.
- `tryWhere p g` or `tryFilter p g` generates Some t's that satisfy the predicate p, and None if none are found. (After 'trying hard')
- If xs is a sequence, then `shuffle xs` generates a random permutation of xs.

All the generator combinators are functions on the Gen module. In C#, the names are the same just capitalized differently.

### Generator examples

The following examples use `Gen.sample` in order to show example output. In
general, you shouldn't use `Gen.sample` when writing properties, but it can be
helpful when developing or troubleshooting a useful custom generator.

Please be aware that due to the non-deterministic nature of FsCheck, the output
of calling `Gen.sample` will, in most cases, differ between calls.

The `Gen.sampleWithSize` function takes two arguments, in addition to the generator
from which it samples. The first argument is the [size](#The-size-of-test-data)
of the generated data. Some generators (like `Gen.constant` and `Gen.elements`)
don't use the `size` argument. For these generators, any integer value will do.

The second argument is the number of sample values to generate. Most examples
below use `Gen.sample` to generate a small list of example values, for example
a list of ten generated values.

#### Constant

The `Gen.constant` function is perhaps the simplest, and easiest, generator to
understand. Even though it's part of a system that generates random values,
this particular generator always returns the same value:

```fsharp
Gen.constant (1, "Foo") |> Gen.sampleWithSize 0 10
```

In this example, the constant is a complex value (a tuple); it can also be a
simple value, as for example a string or an integer. Since `Gen.constant`
doesn't rely on the `size` argument, it's `0` in this example, but any value
would do; it wouldn't change the result. As you can see from the return value,
all singular elements returned is the same tuple.

Since the purpose of FsCheck is to generate random values, you shouldn't
need to use `Gen.constant` often. Still, it can come in handy if you need to
keep the value of a particular type constant while you vary other values.

#### Choose

You can use the `Gen.choose` function to create a generator of singular integer
values between a minimum and maximum value, both inclusive:

```fsharp
Gen.choose (0, 9) |> Gen.sampleWithSize 0 10
```

This example generates a single integer value between 0 and 9. Since
`Gen.choose` doesn't rely on the `size` argument, it's `0` in this example,
but any value would do; it wouldn't change the result.

While `Gen.choose (0, 9)` generates a single integer value, `Gen.sample 0 10`
generates 10 sample values:

If you supply values in the 'wrong order', `Gen.choose` will follow
[Postel's law](https://en.wikipedia.org/wiki/Robustness_principle) and 'know
what you meant':

```fsharp
Gen.choose (99, 42) |> Gen.sampleWithSize 0 10
```

In this example, the first value is greater than the second value, but
`Gen.choose` will happily interpret this as a range, and produce values between
42 and 99, both included:

Since both values are included, if you set both to the same value, you'll
effectively constrain the generator to that single value, and it'll behave like
`Gen.constant`.

#### Elements

You can use the `Gen.elements` function to create a generator of singular
values drawn from a collection of possible values. The collection is inclusive,
which means that both the first and last element, as well as all elements
between, can be drawn.

In the following example, a list of arbitrary integers define the collection of
possible values. The result is a generator that creates `int` values guaranteed
to be one of these values. Since `Gen.elements` doesn't rely on the `size`
argument, it's `0` in this example, but any value would do; it wouldn't change
the result.

```fsharp
Gen.elements [42; 1337; 7; -100; 1453; -273] |> Gen.sampleWithSize 0 10
```

The result of this expression is a list of ten sample values. Each value is
a single integer drawn from the collection of numbers:

All elements are equally likely to be drawn from the collection; we say that
the random function has a uniform distribution. One easy way to affect the
distribution is to put more than one identical element into the collection:

```fsharp
Gen.elements ["foo"; "foo"; "bar"] |> Gen.sampleWithSize 0 10
```

In the above example, the value `"foo"` appears twice, so is twice as likely
to be drawn from the collection:

The above examples all use `list` values as input, but you can use any `seq`
expression, including `list` and `array` values, as long as the sequence is
finite.

#### GrowingElements

Essentially `Gen.growingElements` is like `Gen.elements` but also taking `size` into account.

You can use the `Gen.growingElements` function to create a generator of singular
values drawn *among an initial segment* of possible values. The size of this
initial segment increases with the `size` parameter.

In the following example, a list of ten characters define the collection of
possible values. The result is a generator that creates `char` values guaranteed
to be one of these values. Since `Gen.growingElements` relies on the `size`
argument, it's `3` in this example, which means only values from the segment
`['a'; 'b'; 'c']` will be returned.

```fsharp
Gen.growingElements ['a'; 'b'; 'c'; 'd'; 'e'; 'f'; 'g'; 'h'; 'i'; 'j'] |> Gen.sampleWithSize 3 10
```

The result of this expression is a list of ten sample values. Each value is
a single character drawn from the segment `['a'; 'b'; 'c']`:

Let's run `Gen.growingElements` again, with the same input but with size `7`:

```fsharp
Gen.growingElements ['a'; 'b'; 'c'; 'd'; 'e'; 'f'; 'g'; 'h'; 'i'; 'j'] |> Gen.sampleWithSize 7 10
```

The result of this expression is a list of ten sample values. Each value is
now a single character drawn from the segment `['a'; 'b'; 'c'; 'd'; 'e'; 'f'; 'g']`:

The above examples all use `list` values as input, but you can use any `seq`
expression, including `list` and `array` values, as long as the sequence is
finite.

#### Map

Sometimes, you need to use a generator of one type in order to create a
generator of another type. For instance, you may need a `byte` value between 0
and 127. That sounds just like a job for `Gen.choose`, but unfortunately,
`Gen.choose (0, 127)` is a `Gen<int>`, and not a `Gen<byte>`. One way to
produce a `Gen<byte>` from a `Gen<int>` is to use `Gen.map`:

```fsharp
Gen.choose (0, 127) |> Gen.map byte |> Gen.sampleWithSize 0 10
```

This example uses the `byte` _function_ to cast any `int` created by
`Gen.choose (0, 127)` to a `byte` value:

This is only a basic example of the concept of `Gen.map`. In this particular
example, you could also have used `Gen.elements [0uy..127uy]` to achieve the
same result without using `Gen.map`, so let's consider a second
example.

Assume that you need to create a date in a particular month; e.g. November
2019. You can do that by creating an integer for the day of the month, and then
combine `Gen.map` with an anonymous function to get the desired date:

```fsharp
Gen.choose (1, 30)
|> Gen.map (fun i -> DateTime(2019, 11, i).ToString "u")
|> Gen.sampleWithSize 0 10
```

In this example, the generated `DateTime` value is immediately formatted as
a `string`, so that the output is more readable:

This causes the resulting generator to have the type `Gen<string>`, but if
you omit calling `ToString "u"`, its type would have been `Gen<DateTime>`.

#### Lists

You can generate lists from individual value generators using `Gen.listOf`,
`Gen.listOfLength`, and `Gen.nonEmptyListOf`. These functions are
*combinators*, which means that they don't generate individual values
themselves, but rather use another generator to build values. For instance,
you can use `Gen.constant` to generate lists that all contain the same value:

```fsharp
Gen.constant 42 |> Gen.listOf |> Gen.sampleWithSize 1 10
```

This combination uses `Gen.constant 42` as an individual generator, and then
generates lists containing the number 42. While the value(s) in the list is
always 42, the length of the generated lists varies.

The length of the generated list is determined by the `size` argument. In
this example, the `size` argument is `1`, so the generated lists are short.
Note that while there's a correlation beteen `size` and the length of the
lists, you can't rely on a deterministic length. For that, there's
`Gen.listOfLength`:

```fsharp
Gen.choose (24, 42) |> Gen.listOfLength 5 |> Gen.sampleWithSize 0 10
```

This example uses `Gen.choose (24, 42)` in order to generate individual
integer values between 24 and 42. It then pipes this generator into
`Gen.listOfLength 5` in order to generate lists with exactly five elements:

Notice that all sample lists have exactly five elements.

You can also use `Gen.nonEmptyListOf` to create lists that are guaranteed to
have at least one element. Like the other list generators, it uses a
single-value generator to generate its elements:

```fsharp
Gen.elements ["foo"; "bar"; "baz"] |> Gen.nonEmptyListOf |> Gen.sampleWithSize 20 4
```

Like `Gen.listOf`, `Gen.nonEmptyListOf` uses `size` to control the length
of the generated lists. They may still be small, but the larger the `size`
argument, the larger the lists may become.

In this example, each element is drawn from the small set "foo", "bar", and
"baz". The lists are guaranteed to have at least a single element, but may be
longer.

#### Shuffle

You can use the `Gen.shuffle` function to create a generator that generates a
random permutation of a given finite sequence.

In the following example, the
[metasyntactic variables](https://en.wikipedia.org/wiki/Metasyntactic_variable)
"foo", "bar", "baz", and "qux" define the input sequence:

```fsharp
Gen.shuffle ["foo"; "bar"; "baz"; "qux"] |> Gen.sampleWithSize 0 6
```

Since `Gen.shuffle` doesn't rely on the `size` argument, it's `0` in this
example, but any value would do; it wouldn't change the result.

The result of this expression is a list of lists, where each list contains
the original input list, but shuffled:

The above example uses a `list` value as input, but you can use any `seq`
expression, including `list` and `array` values, as long as the sequence is
finite.

All shuffles are equally likely; the input order isn't excluded, so the
output may be the same as the input. Due to the nature of combinatorics, this
is more likely to happen the smaller the input list is.

#### Tuples

Sometimes you need to generate tuples of values. You can use the functions
`Gen.two`, `Gen.three`, and `Gen.four` to turn a single-value generator into a
generator of tuples.

Imagine that you need to generate two-dimensional points; you may, for
instance, be implementing
[Conway's Game of Life](https://en.wikipedia.org/wiki/Conway%27s_Game_of_Life).
Points can be modelled as tuples of numbers. If you're modelling a grid, you
can use integers:

```fsharp
Gen.choose (-100, 100) |> Gen.two |> Gen.sampleWithSize 0 10
```

`Gen.two` uses a single-value generator to create a generator of two-element
tuples. This example generates 10 sample points, where each coordinate is
between -100 and 100:

If you want to model a coordinate system in three-dimensional space, you may
decide to use floating points instead:

```fsharp
Gen.elements [-10.0..0.01..10.0] |> Gen.three |> Gen.sampleWithSize 0 10
```

In this example, you first use `Gen.elements` to draw a floating point value
from between -10 and 10, with two decimals; that defines a `Gen<float>`.
Second, `Gen.three` takes that `Gen<float>` and turns it into a
`Gen<float * float * float>`:

Finally, `Gen.four` transforms a single-value generator into a generator of
four-element tuples. As all the other *combinators* in the `Gen` module, you
can combine it with other functions to define more specific values. Imagine,
for instance, that you need to create `System.Version` values. This type, which
captures a version of something, for example an operating system, or a library,
models version numbers as a composite of four numbers: *major*, *minor*,
*build*, and *revision* - all integers. One of the constructor overloads of
this class takes all four numbers, so you can combine `Gen.four` with `Gen.map`
to create Version values:

```fsharp
Gen.choose (0, 9)
|> Gen.four
|> Gen.map (System.Version >> string)
|> Gen.sampleWithSize 0 10
```

This example starts with `Gen.choose (0, 9)` to define a `Gen<int>` that
creates integer values betwen 0 and 9 (both included). Second, you pipe the
`Gen<int>` value into `Gen.four`, which returns a `Gen<int * int * int * int>`.
Third, you can pipe that generator into `Gen.map`, using the constructor
overload of `Version` that takes four integers; in F# 4, constructors can be
treated as functions, and a constructor with four arguments can be treated as a
function that takes a four-element tuple.

This example composes the `Version` constructor with the `string` function,
in order to produce a more readable output. The resulting generator has the
type `Gen<string>`, but if you remove the `string` composition, the type would
be `Gen<Version>.`

#### Filter

While you can use the above generators and combinators to define various custom
rules for generating values, occasionally you have a requirement where the
easiest solution is to throw away some generated candidates. `Gen.filter` gives
you that opportunity.

Imagine, for example, that you have to create lists with two elements, but with
the restriction that the two elements must be different. One way to do that
could be to first generate a pair of values, and then use `Gen.filter` to
remove all pairs where the elements are equal. Subsequently, you can use
`Gen.map` to convert the pair to a list:

```fsharp
Gen.choose (1, 100)
|> Gen.two
|> Gen.filter (fun (x, y) -> x <> y)
|> Gen.map (fun (x, y) -> [x; y])
|> Gen.sampleWithSize 0 10
```

This expression generates 10 sample lists, each containing two different
numbers:

When using `Gen.filter`, be sure to provide a predicate with a high chance
of returning `true`. If the predicate discards 'too many' candidates, it may
cause tests to run slower, or to not terminate at all. If your filter is
aggressive, consider using `Gen.tryFilter` instead of `Gen.filter`.

## Default Generators and Shrinkers based on type

FsCheck defines default test data generators and shrinkers for some often used types, for example
unit, bool, byte, int, float, char, string, DateTime, lists, array 1D and 2D, Set, Map, objects and
functions from and to any of the above. Furthermore, by using reflection, FsCheck can derive
default implementations of record types, discriminated unions, tuples, enums and basic classes in terms
of any primitive types that are defined (either in FsCheck or by you).

You do not need to define these explicity for every property: FsCheck can provide a property with
appropriate generators and shrinkers for all of the property's arguments, if it knows them or
can derive them. Usually you can let type inference do the job of finding out these types
based on your properties. However if you want to coerce FsCheck to use a particular generator
and shrinker, you can do so by providing the appropriate type annotations.

FsCheck packages a generator and shrinker for a particular type in an `Arbitrary` type. You can
provide FsCheck with an Arbitrary instance for your own types, by defining static members that
return an instance of a subclass of `Arbitrary<'a>`:

```fsharp
type MyGenerators =
  static member Tree() =
      {new Arbitrary<Tree>() with
          override _.Generator = tree
          override _.Shrinker _ = Seq.empty }
```

[lang=csharp,file=../examples/FsCheck.Docs.CSharpSnippets/TestData.cs,key=MyGenerators]

Replace the `'a` by the particular type you are defining an Arbitrary instance for.
Only the `Generator` method needs to be defined; `Shrinker` by default returns the empty
sequence which means no shrinking will be done for this type).

As the F# code shows, you can create your own subclass of `Arbitrary` and return it, or construct one from a generator
using `Arb.fromGen` or `Arb.fromGenShrink`. To retrieve an existing Arbitrary instance, use `ArbMap.arbitrary` with an
`IArbMap`, as shown below.

Now, to make FsCheck aware of all Arbitrary instances in this class, you can add it to the Config:

```fsharp
let myConfig = Config.Quick.WithArbitrary([ typeof<MyGenerators> ])
```

[lang=csharp,file=../examples/FsCheck.Docs.CSharpSnippets/TestData.cs,key=register]

If you use this config, FsCheck now knows about `Tree` types, and can not only generate Tree values, but also e.g. lists, tuples and
option values containing Trees:

```fsharp
let revRevTree (xs:list<Tree>) =
  List.rev(List.rev xs) = xs
Check.One(myConfig, revRevTree)
```

To generate types with a generic type argument, e.g.

```fsharp
type Box<'a> = Whitebox of 'a | Blackbox of 'a
```

you can use the same principle - except to write the generator and shrinker you now need an instance for whatever the generic parameter(s) will be
when building the generator. A factory method can take an argument of type `Arbitrary<'T>`; FsCheck supplies the instance
for the requested type from the configured `IArbMap`. For example, the class `MyGenerators` can be extended as follows:

```fsharp
let boxGen<'a> (contents:Arbitrary<'a>) : Gen<Box<'a>> =
    gen { let! a = contents.Generator
          return! Gen.elements [ Whitebox a; Blackbox a] }

type MyTreeGenerator =
    static member Tree() =
        {new Arbitrary<Tree>() with
            override x.Generator = tree
            override x.Shrinker t = Seq.empty }
    static member Box(contents:Arbitrary<'a>) = contents |> boxGen |> Arb.fromGen
```

Now, when FsCheck examines the static methods on `MyTreeGenerator`, it injects the necessary `Arbitrary` instance. For example,
if we request to generate a `Box<int>`, FsCheck first finds the `Arbitrary` instance for `int`, and then calls `MyTreeGenerator.Box` with
that instance to get an `Arbitrary` instance for `Box<int>`. You can think of this as a parameter-driven dependency injection.

If the factory needs to look up more than one type, it can take the whole `IArbMap` instead and use `ArbMap.generate` or
`ArbMap.arbitrary` to retrieve the needed instances. For example, this factory uses the configured map to generate the
elements of a generic, non-empty list:

```fsharp
type NonEmptyList<'a> = NonEmptyList of 'a list

type NonEmptyListGenerators =
    static member NonEmptyList<'a>(map:IArbMap) : Arbitrary<NonEmptyList<'a>> =
        map
        |> ArbMap.generate<'a>
        |> Gen.nonEmptyListOf
        |> Gen.map NonEmptyList
        |> Arb.fromGen
```

The factory receives the map for the current test configuration, so element types can use either their default
Arbitrary instances or ones registered by the caller. `Arb.fromGen` does not provide shrinking; use `Arb.fromGenShrink`
if the custom type needs a shrinker.

Register the factory type with the configuration to use it for properties:

```fsharp
let nonEmptyListsAreNonEmpty (NonEmptyList (values:list<int>)) = not (List.isEmpty values)
Check.One(Config.Quick.WithArbitrary([typeof<NonEmptyListGenerators>]), nonEmptyListsAreNonEmpty)
```

This factory approach also supports recursively defined generic generators. Have a look at the FsCheck source for examples
of default Arbitrary implementations. The `Arb` module provides helpers for constructing and transforming instances.

Now, the following property can be checked:

```fsharp
let revRevBox (xs:list<Box<int>>) =
  List.rev(List.rev xs) = xs
Check.One(Config.Quick.WithArbitrary([typeof<MyTreeGenerator>]), revRevBox)
```

Note that the class needs not be tagged with attributes in any way. FsCheck determines the type of
the generator by the return type of each static member.

Also note that in this case we actually didn't need to write a generator or shrinker: FsCheck can
derive suitable instances using reflection for discriminated unions, record types and enums.

### Notes about the default Generators and Shrinkers

Most of the default Arbitrary instances are documented with xml comments that can be discovered via IntelliSense.
Here are some important things not mentioned in the xml comments to avoid duplication..

- Most of the default sized generators of the number-like types produce uniformly distributed values in size-dependent ranges specified in the comments.
- The DoNotSize generators of the number-like types except Decimal produce uniformly distributed values in the full range of the type.
- Most of the collection type generators are wrappers around F# list. You can assume that they are generated and shrunk the same way.
- The generators for reference types like string do not produce null by default. If that is desired, generate the `NullableRef<T>` type instead - it generates null 1/8 of the time.

## Useful functions in the Arb and ArbMap modules

- `Arb.fromGen gen` creates an `Arbitrary` instance from a generator. Its shrinker returns an empty sequence.
- `Arb.fromGenShrink (gen, shrinker)` creates an `Arbitrary` instance from a generator and shrinker.
- `Arb.convert to from arb` converts an `Arbitrary<'a>` instance to an `Arbitrary<'b>` using the supplied conversion functions.
- `Arb.filter predicate arb` filters the generator and shrinker of an `Arbitrary` instance to values that satisfy the predicate.
- `Arb.mapFilter mapper predicate arb` maps the generated values and filters them, and filters the shrinks using the predicate. Mapping can be more efficient than filtering alone; for example, a positive integer can be generated by taking the absolute value rather than rejecting negative values.
- `ArbMap.arbitrary<'a> arbMap` returns the `Arbitrary<'a>` instance from `arbMap`.
- `ArbMap.generate<'a> arbMap` returns the generator from the `Arbitrary<'a>` instance in `arbMap`.
- `ArbMap.defaults` is the immutable map of FsCheck's default Arbitrary instances. For example, `ArbMap.defaults |> ArbMap.arbitrary<int>` retrieves the default `Arbitrary<int>`. Use this when deriving a custom Arbitrary from a default one.

```fsharp
open FsCheck.FSharp
#r @"nuget: xunit.core"
#r @"nuget: NUnit"
#r "FsCheck"
#r "FsCheck.Xunit"
#r "FsCheck.NUnit"

open FsCheck
open System
open FsCheck.FSharp
```

# Running tests

This section describes the various ways in which you can run FsCheck tests:

* FsCheck has a built-in test runner that is easy to invoke from F#/C# Interactive, commandline program or any test framework.
It writes the result of tests to standard output, and you can configure the FsCheck runner to throw an exception on test failure
to signal the failure to whichever test runner you use.

* FsCheck.Xunit integrates FsCheck with xUnit.net to allow you to specify properties in a terse way. Tests written
this way look like native xUnit.net tests, except they can take arguments.

* FsCheck.NUnit integrates FsCheck with NUnit to allow you to specify properties in a terse way. Tests written
this way look like native NUnit tests, except they can take arguments.

* FsCheck allows you to register an IRunner implementation that it calls on each outcome and each individual test it runs. This allows
a tighter integration with a specific test framework, and offers more control over printing of results.

## Using the built-in test runner

### Running a single property from an fsx/csx file or a command line runner

From F# the preferred way of running a property is to use the methods on `Check`; for C# the preferred way is to use the extension
methods on the `Property` type.

`Check.One` or `<property.Check>` runs the tests for a single property. It takes as argument an instance of the `Config` type
or `Configuration` type respectively, which allows you to configure many aspects of how the FsCheck test runner works,
among others the size of the test data and the random seed used (so you can reproduce a run). The `Config` type is an F#
record type so is the preferred way to use from F#; for other languages `Configuration` is a mutable
version of it so is easier to use.

Most of the methods on `Check` and the extension methods like `QuickCheck()` are a short-hand for running a test with a particular configuration. For example, `Check.Quick`
is equivalent to `Check.One(Config.Quick, <property>)`; respectively `<property>.QuickCheck()` is a shorthand for `<property>.Check(Configuration.Quick)`.

Take note of `Config(uration).Verbose` and `Check.Verbose`/`VerboseCheck`. These will print the arguments for each test, and are useful for example if
your test loops infinitely on some inputs.

Also take note of `Check.QuickThrowOnFailure`/`QuickCheckThrowOnFailure()` and `Check.VerboseThrowOnFailure`/`VerboseThrowOnFailure()`.
These are intended to be used from unit tests executed through an existing test runner. They'll call the FsCheck runner
and configure it such that is throws on failure; in all frameworks we are aware of this signals that the test has failed
and so is an easy way to integrate FsCheck tests with unit tests you may already have.

Here is an example of how to run a test with a similar configuration to Quick, but that runs 1000 tests and does not print to
the output on success:

```fsharp
Check.One(Config.Quick.WithMaxTest(1000).WithQuietOnSuccess(true), fun _ -> true)
```

[lang=csharp, file=../examples/FsCheck.Docs.CSharpSnippets/RunningTests.cs,key=configuration]

### Running many properties at once with Check.All

Usually, you'll write more than one property to test. FsCheck allows you to group together properties as static members of a class:

```fsharp
type ListProperties =
  static member ``reverse of reverse is original`` (xs:list<int>) = List.rev(List.rev xs) = xs
  static member ``reverse is original`` (xs:list<int>) = List.rev xs = xs
```

These can be checked at once using:

```fsharp
Check.QuickAll<ListProperties>()
```

FsCheck now also prints the name of each test:

Since all top level functions of a module are also compiled as static members of a class with the name of the module,
you can also use Check.QuickAll to test all the top level functions in a certain module.
However, the type of a module is not directly accessible via F#, so you can use the following trick:

```fsharp
Check.QuickAll typeof<ListProperties>.DeclaringType
```

Notice also the counterpart of `Check.Verbose`: `Check.VerboseAll`.

### Running tests using only modules

Arbitrary instances are given as static members of classes, and properties can be grouped together
as static members of classes. Top level let functions are compiled as static members of their
enclosing module (which is compiled as a class), and so you can simply define your properties and generators as
top level let-bound functions, and then register all generators and all properties at once using the following trick:

```fsharp
let myprop (i:int) = i >= 0
let mygen = ArbMap.defaults |> ArbMap.arbitrary<int> |> Arb.mapFilter (fun i -> Math.Abs i) (fun i -> i >= 0)
let helper = "a string"
let private helper' = true

type Marker = class end
let config = Config.QuickThrowOnFailure.WithArbitrary([typeof<Marker>.DeclaringType])
Check.All(config, typeof<Marker>.DeclaringType)
```

The Marker type is just any type defined in the module, to be able to get to the module's Type. F# offers no way
to get to a module's Type directly.

FsCheck determines the intent of the function based on its return type:

* Properties: public functions that return unit, bool, Property or function of any arguments to those types
or Lazy value of any of those types. So `myprop` is the only property that is run; `helper'` also returns bool but is private.
* Arbitrary instances: return Arbitrary<_>

All other functions are ignored. If you have top level functions that return types that FsCheck will
do something with, but do not want them checked or registered, just make them private. FsCheck will ignore those functions.

## Using FsCheck.Xunit

To use the integration install the FsCheck.Xunit nuget package. Then:

```fsharp
open FsCheck
open FsCheck.Xunit
```

You can now attribute tests with `PropertyAttribute` (a subclass of xUnit.net's `FactAttribute`). Unlike xUnit.net's facts, these
methods can take arguments and should return a property. FsCheck will be used to generate and shrink the arguments based on the
type and the currently registered generators.

An FsCheck test fails from xUnit.net's perspective if it finds a counter-example, or if the arguments are exhausted. It
passes when FsCheck can execute 100 tests (or whatever the configured number of tests is) successfully.

The `PropertyAttribute` allows you to customize how FsCheck will run for that
method, similar to how you would use the `Config` type otherwise. For example:

```fsharp
[<Property>]
let ``abs(v) % k equals abs(v % k)`` v (NonZeroInt k) =
    (abs v) % k = abs(v % k)
```

Likely one of the most useful configuration options of `PropertyAttribute` is the ability to register or override an `Arbitrary`
instance just for that test method. You can also use the `PropertiesAttribute` (note the plural form) to set custom configuration
options per class, per module, or per assembly. For example:

```fsharp
type Positive =
    static member Double() =
        ArbMap.defaults
        |> ArbMap.arbitrary<float>
        |> Arb.mapFilter abs (fun t -> t > 0.0)

type Negative =
    static member Double() =
        ArbMap.defaults
        |> ArbMap.arbitrary<float>
        |> Arb.mapFilter (abs >> ((-) 0.0)) (fun t -> t < 0.0)

type Zero =
    static member Double() =
        0.0
        |> Gen.constant
        |> Arb.fromGen

[<assembly: Properties( Arbitrary = [| typeof<Zero> |] )>] do()

module ModuleWithoutProperties =

    [<Property>]
    let ``should use Arb instances from assembly``(underTest:float) =
        underTest = 0.0

    [<Property( Arbitrary=[| typeof<Positive> |] )>]
    let ``should use Arb instance on method``(underTest:float) =
        underTest > 0.0

[<Properties( Arbitrary=[| typeof<Negative> |] )>]
module ModuleWithProperties =

    [<Property>]
    let ``should use Arb instances from enclosing module``(underTest:float) =
        underTest < 0.0

    [<Property( Arbitrary=[| typeof<Positive> |] )>]
    let ``should use Arb instance on method``(underTest:float) =
        underTest > 0.0
```

Using `PropertiesAttribute` and `PropertyAttribute` you can set any configuration. For example in following module:

* property 1 would use default config + overridden MaxTest = 10 and EndSize = 10 from `Properties` attribute
* property 2 would use default config + overridden EndSize = 10 from `Properties` attribute and MaxTest = 500 from `Property` attribute
* property 3 would use default config + overridden MaxTest = 10 and EndSize = 10 from `Properties` attribute and Replay = "123,456" from `Property` attribute

```fsharp
[<Properties(MaxTest = 10, EndSize = 10)>]
module Properties =

    [<Property>]
    let ``property 1`` input =
        true

    [<Property(MaxTest = 500)>]
    let ``property 2`` input =
        true

    [<Property(Replay = "123,456")>]
    let ``property 3`` input =
        true
```

### Using FsCheck.Xunit with TestDriven.Net

[TestDriven.Net](http://testdriven.net) is a Visual Studio add-in that enables you to easily run a variety of tests
while working with code in the IDE. Out of the box, TestDriven.Net can run tests written with FsCheck.Xunit.

However, the user experience may, by default, be slightly less than optimal. TestDriven.Net outputs the state of the
test run in an unobtrusive manner, but if test failures occur, it outputs the result of the failing tests to Visual
Studio's Output window. If you have Visual Studio configured in such a way that the Output window only appears if there
actually *is* any output, you may be used to interpret the appearance of the Output window as a test failure.

Since the Output window also appears if anything is written to the console in general, this can produce false
positives. If you're accustomed to interpret the appearance of the Output window as a sign of a test failure, it can be
a little jarring that FsCheck by default always reports a bit of output on success.

If, for that, or other reasons, you want to disable output on success, you can do so:

```fsharp
[<Property(QuietOnSuccess = true)>]
let ``abs(v) % k equals abs(v % k) `` v (NonZeroInt k) =
    (abs v) % k = abs(v % k)
```

Setting `QuietOnSuccess = true` only suppresses the output in case of success; in the case of test failures, output
appears as normal.

### Capturing output when using `FactAttribute`

xUnit 2 doesn't capture messages written to the console but instead provides `ITestOutputHelper` to [capture output](https://xunit.github.io/docs/capturing-output.html).
`ITestOutputHelper` has a single method `WriteLine` and xUnit will automatically pass it in as a constructor argument.
FsCheck.Xunit provides overloads for `Property.QuickCheck`, `Property.QuickCheckThrowOnFailure`, `Property.VerboseCheck` and `Property.VerboseCheckThrowOnFailure`
that you can pass an `ITestOutputHelper` so that xUnit captures FsCheck messages:

```
using System;
using FsCheck;
using FsCheck.Xunit;
using Xunit;
using Xunit.Abstractions;

public class Test
{
    private readonly ITestOutputHelper _TestOutputHelper;
    public Test(ITestOutputHelper testOutputHelper)
    {
        _TestOutputHelper = testOutputHelper;
    }

    [Fact]
    public void Test1()
    {
        Prop
            .ForAll(...)
            .VerboseCheckThrowOnFailure(_TestOutputHelper);
    }
}
```

## Using FsCheck.Xunit.v3

For xUnit v3, install the `FsCheck.Xunit.v3` NuGet package instead of `FsCheck.Xunit`.
For example, run `dotnet add package FsCheck.Xunit.v3` in your test project. The package
uses the `FsCheck.Xunit` namespace and provides a `PropertyAttribute` that runs FsCheck
properties as xUnit v3 tests:

```csharp
using System.Linq;
using FsCheck.Xunit;
using Xunit;

public class ListProperties
{
    [Property]
    public void ReverseOfReverseIsIdentity(int[] xs)
    {
        Assert.Equal(xs, xs.Reverse().Reverse());
    }
}
```

The attribute supports FsCheck settings such as `MaxTest`, `StartSize`, `EndSize`, and `Arbitrary`.
The inherited xUnit v3 `Timeout` setting also applies to the complete property run:

```csharp
[Property(MaxTest = 1000, Timeout = 5000)]
public void PropertyWithConfiguration(int[] xs)
{
    Assert.Equal(xs, xs.Reverse().Reverse());
}
```

## Using FsCheck.NUnit

FsCheck.NUnit integrates FsCheck with NUnit 4. Install the FsCheck.NUnit NuGet package
and target .NET 6 or later, then open `FsCheck.NUnit`.

You can now attribute tests with `PropertyAttribute` (a subclass of NUnit's `TestAttribute`). Unlike NUnit tests, these
methods can take arguments and should return a property. FsCheck will be used to generate and shrink the arguments based on the
type and the currently registered generators.

An FsCheck test fails from NUnit's perspective if it finds a counter-example, or if the arguments are exhausted. It
passes when FsCheck can execute 100 tests (or whatever the configured number of tests is) successfully.

The `PropertyAttribute` allows you to customize how FsCheck will run for that
method, similar to how you would use the `Config` type otherwise.

```fsharp
open FsCheck.NUnit

[<Property>]
let ``Reverse of reverse of a list is the original list ``(xs:list<int>) =
  List.rev(List.rev xs) = xs
```

Use `PropertiesAttribute` to configure Arbitrary instances for a class, module, or assembly, and `PropertyAttribute` to
configure an individual property. An individual property's settings take precedence over settings from its containing
class or assembly. For example:

```fsharp
type PositiveIntegers =
    static member Int() =
        ArbMap.defaults
        |> ArbMap.arbitrary<int>
        |> Arb.filter (fun value -> value > 0)

type NegativeIntegers =
    static member Int() =
        ArbMap.defaults
        |> ArbMap.arbitrary<int>
        |> Arb.filter (fun value -> value < 0)

[<Properties(Arbitrary = [| typeof<PositiveIntegers> |])>]
module NUnitPropertiesWithCustomArbitraries =

    [<Property>]
    let ``uses the class or module Arbitrary`` (value:int) = value > 0

    [<Property(Arbitrary = [| typeof<NegativeIntegers> |])>]
    let ``uses the property Arbitrary`` (value:int) = value < 0
```

The NUnit integration is similar to FsCheck.Xunit for per-property and shared Arbitrary configuration.

## Implementing IRunner

### Example 1: to integrate FsCheck with other unit testing frameworks

The `Config` type that can be passed to the `Check.One` or `Check.All` methods takes an `IRunner` as argument. This interface has the following methods:

* `OnStartFixture` is called when FsCheck is testing all the methods on a type, before starting any tests.
* `OnArguments` is called after every test, passing the test number, the arguments, and the `every` function to the implementation.
* `OnShrink` is called at every successful shrink.
* `OnFinished` is called with the name of the test and the outcome of the overall test run. This is used in the example below
to call Assert statements from a particular unit testing framework - allowing FsCheck to integrate easily. You can leverage
another unit testing framework's ability to setup and tear down tests, have a nice graphical runner etc.

```fsharp
let testRunner =
  { new IRunner with
      member __.OnStartFixture t = ()
      member __.OnArguments (ntest,args, every) = ()
      member __.OnShrink(args, everyShrink) = ()
      member __.OnFinished(name,testResult) =
          match testResult with
          | TestResult.Passed _ -> () //let the test runner know that the test passed
          | _ -> () // test failed, or other problem. Notify test runner. Runner.onFinishedToString name testResult
  }

let withxUnitConfig = Config.Default.WithRunner(testRunner)
```

### Example 2: to customize printing of generated arguments

By default, FsCheck prints generated arguments using `sprintf "%A"`, or structured formatting. This usually does what you expect,
i.e. for primitive types the value, for objects the ToString override and so on. If it does not (A motivating case is
testing with COM objects - overriding ToString is not an option and structured formatting does not do anything useful with it),
you can use the `label` combinator to solve this on a per property basis, but a more structured solution can be achieved by
implementing `IRunner`. For example:

```fsharp
let formatterRunner formatter =
  { new IRunner with
      member x.OnStartFixture t =
          printf "%s" (Runner.onStartFixtureToString t)
      member x.OnArguments (ntest,args, every) =
          printf "%s" (every ntest (args |> List.map formatter))
      member x.OnShrink(args, everyShrink) =
          printf "%s" (everyShrink (args |> List.map formatter))
      member x.OnFinished(name,testResult) =
          let testResult' = match testResult with
                              | TestResult.Failed (testData,origArgs,shrunkArgs,outCome,seed, seed2, size) ->
                                  TestResult.Failed (testData,origArgs |> List.map formatter, shrunkArgs |> List.map formatter,outCome,seed, seed2, size)
                              | t -> t
          printf "%s" (Runner.onFinishedToString name testResult')
  }
```

### Using FsCheck.NUnit with TestDriven.Net

[TestDriven.Net](http://testdriven.net) is a Visual Studio add-in that enables you to easily run a variety of tests
while working with code in the IDE. Out of the box, TestDriven.Net can run tests written with FsCheck.NUnit.

However, the user experience may, by default, be slightly less than optimal. TestDriven.Net outputs the state of the
test run in an unobtrusive manner, but if test failures occur, it outputs the result of the failing tests to Visual
Studio's Output window. If you have Visual Studio configured in such a way that the Output window only appears if there
actually *is* any output, you may be used to interpret the appearance of the Output window as a test failure.

Since the Output window also appears if anything is written to the console in general, this can produce false
positives. If you're accustomed to interpret the appearance of the Output window as a sign of a test failure, it can be
a little jarring that FsCheck by default always reports a bit of output on success.

If, for that, or other reasons, you want to disable output on success, you can do so:

```fsharp
[<Property(QuietOnSuccess = true)>]
let revUnit (x:char) =
    List.rev [x] = [x]
```

Setting `QuietOnSuccess = true` only suppresses the output in case of success; in the case of test failures, output
appears as normal.

```fsharp
#r @"../src/FsCheck/bin/Release/netstandard2.0/FsCheck.dll"
open FsCheck
open FsCheck.FSharp
open FsCheck.Experimental
open System
```

# Model-based Testing (Experimental)

*Caveat: since this is in the FsCheck.Experimental namespace, the rules of semantic versioning do
not apply to this particular part of the API. In other words, minor version releases may break your code.*

Let's look at the following simple class, which has an artificial bug:

```fsharp
type Counter(?initial:int) =
    let mutable n = defaultArg initial 0
    member __.Inc() =
        //silly bug
        if n <= 3  then n <- n + 1 else n <- n + 2
        n
    member __.Dec() = if n <= 0 then failwithf "Precondition fail" else n <- n - 1; n
    member __.Reset() = n <- 0
    override __.ToString() = sprintf "Counter = %i" n
```

In C#:

    [lang=csharp,file=../examples/FsCheck.Docs.CSharpSnippets/StatefulTesting.cs,key=Counter]

As a model to test this class we can use an `int` value which is an abstraction of the object's internal state. The
idea is that each operation on the class (in this case, `Inc`, `Dec` and `Reset`) affects both the model object and the actual object, and
after each such operation, the model and the actual instance should still be equivalent.

With this idea in mind, you can write a specification of the `Counter` class using an int model as follows:

```fsharp
let spec =
    let inc =
        { new Operation<Counter,int>() with
            member __.Run m = m + 1
            member __.Check (c,m) =
                let res = c.Inc()
                m = res
                |> Prop.label (sprintf "Inc: model = %i, actual = %i" m res)
            override __.ToString() = "inc"}
    let dec =
        { new Operation<Counter,int>() with
            member __.Run m = m - 1
            override __.Pre m =
                m > 0
            member __.Check (c,m) =
                let res = c.Dec()
                m = res
                |> Prop.label (sprintf "Dec: model = %i, actual = %i" m res)
            override __.ToString() = "dec"}
    let create initialValue =
        { new Setup<Counter,int>() with
            member __.Actual() = new Counter(initialValue)
            member __.Model() = initialValue }
    { new Machine<Counter,int>() with
        member __.Setup = Gen.choose (0,3) |> Gen.map create |> Arb.fromGen
        member __.Next _ = Gen.elements [ inc; dec ] }
```

In C#:

    [lang=csharp,file=../examples/FsCheck.Docs.CSharpSnippets/StatefulTesting.cs,key=Specification]


Let's break this down a bit. A specification is put together as a subtype of the abstract class `Machine<'TypeUnderTest,'ModelType>`.
What you're actually defining is a state machine which can simultaneously apply operations, or state transitions, to the actual system
under test (in this case, a simple object) and a model of the system under test.

The methods you override on `Machine` are `Setup`, `Next`, and optionally `TearDown`.

`Machine.Setup` is a property that returns an `Arbitrary` instance that generates (and optionally shrinks) a `Setup<'TypeUnderTest, 'ModelType>` object. This in turn has two methods
to override: `Actual()` which should return a new, fresh instance of the system under test every time it is called, and `Model()` which should return the corresponding
instance of the model object each time it is called. In the example, there is only one subclass of `Setup<'Counter,int>` (in more complex cases, there might be more). Our
`Setup` instance takes as argument the initial counter value, and returns a fresh `Counter` as the SUT. The model is in this case simply the initial value.

`Machine.Next` is a method that takes a model and generates the next operations that are possible given the current model state. Each operation
is represented by an `Operation` subclass.

`Operation` has three methods to override: `Run`, `Check` and optionally `Pre`. `Pre` takes a model and returns true
if and only if this operation can execute on a model in that state - in other words it checks if the precondition for the operation is satisfied.
`Machine.Next` can also return a reduced set of operations based on the model, which is more efficient, but the preconditions are checked regardless for each
operation `Next` generates.

`Run` returns the model that is the result of applying this operation to the given model. `Check` then takes the new model (as returned from `Run`),
applies the operation to the actual system under test, and checks whether the result of the SUT matches the model. The return type of `Check` is Property so
you can use the usual FsCheck `Prop` methods to implement this method.

In the example above there are only two operations that we're checking: `Inc` and `Dec`. The `Run` methods respectively increase and decrease the model. `Check`
calls `Inc()` or `Dec()` on the `Counter` instance, and checks that after that the model counter is equal to the real `Counter`. `Dec` in addition has a (quite
silly, for demonstration purposes) precondition that the value should be strictly greater than 0 - if we run this machine our `Counter` throws if we call `Dec`
so when we run this specification we can check that FsCheck does the right thing here (testing the test library, very meta...)

We also override `ToString` in each `Operation` so that counter-examples can be printed.

A specification can be checked as follows:

```fsharp
Check.Quick (StateMachine.toProperty spec)
```

Notice that not only has FsCheck found our 'bug', it has also produced the minimal sequence of operations that leads to it.

But what has actually happened? Using the generators from the `Machine` methods, FsCheck tries to generate a random sequence of operations, for example:

```
{Setup = (0, Setup Counter);
 Operations =
  [(inc, 1); (dec, 0); (inc, 1); (inc, 2); (inc, 3); (inc, 4); (inc, 5);
   (dec, 4); (dec, 3)];
 TearDown = TearDown Counter;}
```

You can read this as a trace of the operations: the counter started off in state `0`, then using operation `inc` when to state `1`, then using operation `dec`
went to state `0` and so on.

This sequence is first generated using the model only, i.e. no operations are actually applied to any `Counter` objects. After generating a full trace, the operations
are applied to the system under test, using the `Operation.Check` methods of the various `Operation` objects.

If a failing test is found, FsCheck will attempt to remove operations from the trace, as long as the test still fails. So in the example above,
although the original sequence contains a few superfluous operations, FsCheck normally finds a shorter if not the shortest sequence that leads to the failure.

Final tip: make the model class immutable. This makes it easier to reason about the model and the operations on it, and also makes it easier to write the `Check` methods.
If the model is mutable, you MUST make sure that the result of `Run` is a new instance of the model that you don't modify later on. FsCheck captures these results
during the test run and during shrinking, and relies on them not changing.

```fsharp
#r @"FsCheck"
open FsCheck
open FsCheck.FSharp
open System
```

# Tips and Tricks

## Properties of functions

Perhaps surprisingly, FsCheck can generate random functions, `Func` and `Action`s. As a result, it can check properties of
functions. For example, we can check associativity of function composition as follows:

```fsharp
let associativity (x:int) (f:int->float,g:float->char,h:char->int) = ((f >> g) >> h) x = (f >> (g >> h)) x
Check.Quick associativity
```

FsCheck can generate all functions with a target type that it can generate. In addition, the functions are pure and total -
the former means that if you give a generated function the same value as input, it will keep returning that same value as output,
no matter how many times you call it. The latter means that the function does not throw any exceptions and always terminates.

If a counter-example is found, function values will be displayed as `<func>`. However, FsCheck can show
you the generated function in more detail, if you ask it to generate a `Function` type, which has an embedded "real" function.
FsCheck can even shrink `Function`s. For example:

```fsharp
let mapRec (Fun f) (l:list<int>) =
  not l.IsEmpty ==>
      lazy (List.map f l = ((*f <|*) List.head l) :: List.map f (List.tail l))
Check.Quick mapRec
```

The type `Function<'a,'b>` - here deconstructed using the single case active pattern `Fun` -
records a map of all the arguments it was called with, and the result it produced.
In your properties, you can extract the actual function by pattern matching as in the example.
`Function` is used to print the function, and also to shrink it.

## Use pattern matching instead of forAll to use custom generators

To define a generator that generates a subset of the normal range of values for an existing type,
say all the even ints, it makes properties more readable if you define a single-case union
case, and register a generator for the new type:

```fsharp
type EvenInt = EvenInt of int with
  static member op_Explicit(EvenInt i) = i

type ArbitraryModifiers =
    static member EvenInt() =
        ArbMap.defaults
        |> ArbMap.arbitrary<int>
        |> Arb.filter (fun i -> i % 2 = 0)
        |> Arb.convert EvenInt int

let ``generated even ints should be even`` (EvenInt i) = i % 2 = 0
Check.One(Config.Quick.WithArbitrary([typeof<ArbitraryModifiers>]), ``generated even ints should be even``)
```

This example builds on the default `int` Arbitrary instance in three steps:

1. `ArbMap.defaults |> ArbMap.arbitrary<int>` retrieves the default instance.
2. `Arb.filter` keeps only even values, filtering both generated values and shrinks.
3. `Arb.convert` wraps the values in `EvenInt`, preserving the mapped shrink behavior.

The static member returns `Arbitrary<EvenInt>`. Passing its containing type to
`Config.WithArbitrary` registers it for this check; FsCheck discovers the instance from the member's return type.

It's now easy to define custom shrink functions as well.

FsCheck uses this pattern frequently, e.g. `NonNegativeInt`, `PositiveInt`, `StringWithoutNullChars` etc. The default
Arbitrary instances are available through `ArbMap.defaults`; for example,
`ArbMap.defaults |> ArbMap.arbitrary<int>` retrieves the default `Arbitrary<int>`.

Also, for these kinds of generators, the `Arb.filter`, `Arb.convert` and `Arb.mapFilter` functions will come in handy.

## An equality comparison that prints the left and right sides of the equality

Properties commonly check for equality. If a test case fails, FsCheck prints the counterexample, but
sometimes it is useful to print the left and right side of the comparison, especially if you
do some complicated calculations with the generated arguments first. To make this easier, you can
define your own labelling equality combinator:

```fsharp
let (.=.) left right = left = right |> Prop.label (sprintf "%A = %A" left right)

let testCompare (i:int) (j:int) = 2*i+1  .=. 2*j-1
Check.Quick testCompare
```

Of course, you can do this for any operator or function that you often use.

## Some ways to run FsCheck tests

* By adding properties and generators to an fsx file in your project. It's easy to execute, just press
ctrl-a and alt-enter, and the results are displayed in F# Interactive. Be careful when referencing dlls
that are built in your solution; Versions of F# Interactive earlier than 3.1.2 will lock those for the remainder of the session,
and you won't be able to build until you quit the session. One solution is to include the source files
instead of the dlls, but that makes the process slower. Useful for smaller projects. Difficult to debug though.
* By making a separate console application. Easy to debug, and no annoying locks on assemblies. Your best option
if you use only FsCheck for testing and your properties span multiple assemblies.
* By using another unit testing framework. Useful if you have a mixed FsCheck/unit testing approach
(some things are easier to check using unit tests, and vice versa), and you like a graphical runner.
Depending on what unit testing framework you use, you may get good integration with Visual Studio for free. Also have a look
at some of the existing integrations with test runners like Xunit.NET, NUnit, Fuchu.

## Testing mutable types without using Command or StateMachine

For some relatively simple mutable types you might feel more comfortable just writing straightforward FsCheck properties without
using the `Command` or `StateMachine` API. This is certainly possible, but for shrinking FsCheck assumes that it can
re-execute the same test multiple times without the inputs changing. If you call methods or set properties on a generated object
that affect its state, this assumption does not hold and you'll see some weird results.

The simplest way to work around this is not to write a generator for your mutable object at all, but instead write an FsCheck property
that takes all the values necessary to construct the object, and then simply construct the object in the beginning of your test. For example, suppose we want to test
a mutable list:

```fsharp
let testMutableList =
    Prop.forAll (Arb.fromGen(Gen.choose (1,10))) (fun capacity ->
        let underTest = new System.Collections.Generic.List<int>(capacity)
        Prop.forAll (ArbMap.defaults |> ArbMap.arbitrary<int[]>) (fun itemsToAdd ->
            underTest.AddRange(itemsToAdd)
            underTest.Count = itemsToAdd.Length))
```

[lang=csharp,file=../examples/FsCheck.Docs.CSharpSnippets/TipsAndTricks.cs,key=testMutableList]

This works, as a bonus you get shrinking for free.

If you do want to write a generator for your mutable type, this can be made to work but if
you mutate a generated object during a test, either:

* Disable shrinking, typically by wrapping all types into `DontShrink`; or
* Clone or otherwise 'reset' the generated mutable object at the beginning or end of every test.

## Replaying a failed test

When you have a failed test, it's often useful for debugging to be able to replay exactly those inputs. For this reason, FsCheck displays the
seed of its pseudo-random number generator when a test fails. Look for the bit of text that looks like: `(StdGen (1145655947,296144285))`.

To replay this test, which should have the exact same output, use the `Replay` field on `Config`:

```fsharp
Check.One(Config.Quick.WithReplay(1145655947UL,296144285UL), fun x -> abs x >= 0)
```

In C#:

    [lang=csharp,file=../examples/FsCheck.Docs.CSharpSnippets/TipsAndTricks.cs,key=replay]

## Checking properties in parallel

FsCheck can evaluate properties in parallel.
This feature may be useful to speed-up your cpu-heavy properties and custom arbitraries.
Also this is invaluable for running asynchronous propertiess, i.e. when you are doing asynchronous IO inside prop.
Don't forget to wrap your property in `Task` or `Async` in that case.

To run a property in parallel, use the `ParallelRunConfig` field on `Config`:

```fsharp
Check.One(
    Config.Quick.WithParallelRunConfig({ MaxDegreeOfParallelism = System.Environment.ProcessorCount }),
     fun x -> abs x >= 0
)
```

`System.Environment.ProcessorCount` is a good default for cpu-bound work.
For io-bound work it's usually enough to set `ParallelRunConfig` to 1.

```fsharp
Check.One(
    Config.Verbose.WithParallelRunConfig({ MaxDegreeOfParallelism = 1 } ),
    fun (x:int) ->
        async {
            do! Async.Sleep (abs x)
            return true
        }
)
```

## API reference

All public types, functions and members, read from the published package.

### FsCheck.ConfigExtensions

```fsharp
namespace FsCheck
[<AbstractClass; Sealed; System.Runtime.CompilerServices.Extension>]
type ConfigExtensions =
  static member WithEvery: config: Config * every: System.Func<int,obj array,string> -> Config
  static member WithEveryShrink: config: Config * everyShrink: System.Func<obj array,string> -> Config
  static member WithNoParallelRunConfig: config: Config -> Config
  static member WithNoReplay: config: Config -> Config
  static member WithParallelRunConfig: config: Config * parallelRunConfig: ParallelRunConfig -> Config
  static member WithReplay: config: Config * seed: uint64 * gamma: uint64 -> Config
  static member WithReplay: config: Config * seed: uint64 * gamma: uint64 * size: int -> Config

```

### FsCheck.CheckExtensions

```fsharp
namespace FsCheck
[<AbstractClass; Sealed; System.Runtime.CompilerServices.Extension>]
type CheckExtensions =
  static member Check: property: Property * config: Config -> unit
  static member QuickCheck: property: Property -> unit
  static member QuickCheck: property: Property * testName: string -> unit
  static member QuickCheckThrowOnFailure: property: Property -> unit
  static member VerboseCheck: property: Property -> unit
  static member VerboseCheck: property: Property * testName: string -> unit
  static member VerboseCheckThrowOnFailure: property: Property -> unit

```

### FsCheck.TestData

```fsharp
namespace FsCheck
[<NoEquality; NoComparison>]
type TestData =
  {
    NumberOfTests: int
    NumberOfShrinks: int
    Stamps: (int * string list) seq
    Labels: Set<string>
  }

```

### FsCheck.TestResult

```fsharp
namespace FsCheck
[<NoEquality; NoComparison; RequireQualifiedAccess>]
type TestResult =
  | Passed of TestData * bool
  | Failed of TestData * obj list * obj list * Outcome * Rnd * Rnd * int
  | Exhausted of TestData

```

### FsCheck.IRunner

```fsharp
namespace FsCheck
///<summary>
///For implementing your own test runner.
type IRunner =
  ///<summary>
  ///Called whenever arguments are generated and after the test is run.
  abstract OnArguments: int * obj list * (int -> obj list -> string) -> unit
  ///<summary>
  ///Called whenever all tests are done, either Passed, Failed or Exhausted.
  abstract OnFinished: string * TestResult -> unit
  ///<summary>
  ///Called on a successful shrink.
  abstract OnShrink: obj list * (obj list -> string) -> unit
  ///<summary>
  ///Called before a group of properties on a type are checked.
  abstract OnStartFixture: System.Type -> unit

```

### FsCheck.Replay

```fsharp
namespace FsCheck
type Replay =
  {
    Rnd: Rnd
    Size: int option
  }

```

### FsCheck.ParallelRunConfig

```fsharp
namespace FsCheck
type ParallelRunConfig =
  { 
    ///<summary>
    /// For I/O bound work 1 would be fine, for cpu intensive tasks Environment.ProcessorCount appears to be fastest option
    MaxDegreeOfParallelism: int }

```

### FsCheck.Config

```fsharp
namespace FsCheck
///<summary>
///For configuring a run.
[<NoEquality; NoComparison>]
type Config =
  private | Config of {| ArbMap: IArbMap; EndSize: int; Every: (int -> obj list -> string); EveryShrink: (obj list -> string); MaxRejected: int; MaxTest: int; Name: string; ParallelRunConfig: ParallelRunConfig option; QuietOnSuccess: bool; Replay: Replay option; Runner: IRunner; StartSize: int |}
  ///<summary>
  ///Returns a new Config with specified Arbitrary
  member WithArbitrary: arbitrary: #System.Type seq -> Config
  ///<summary>
  ///Returns a new Config with specified EndSize
  member WithEndSize: endSize: int -> Config
  ///<summary>
  ///Returns a new Config with specified Every function
  member WithEvery: every: (int -> obj list -> string) -> Config
  ///<summary>
  ///Returns a new Config with specified EveryShrink function
  member WithEveryShrink: everyShrink: (obj list -> string) -> Config
  ///<summary>
  ///Returns a new Config with specified MaxRejected
  member WithMaxRejected: maxRejected: int -> Config
  ///<summary>
  ///Returns a new Config with specified MaxTest
  member WithMaxTest: maxTest: int -> Config
  ///<summary>
  ///Returns a new Config with specified Name
  member WithName: name: string -> Config
  ///<summary>
  ///Returns a new Config with specified ParallelRunConfig
  member WithParallelRunConfig: config: ParallelRunConfig option -> Config
  ///<summary>
  ///Returns a new Config with specified QuietOnSuccess
  member WithQuietOnSuccess: quietOnSuccess: bool -> Config
  ///<summary>
  ///Returns a new Config with specified Replay option
  member WithReplay: replay: Replay option -> Config
  ///<summary>
  ///Returns a new Config with specified Runner
  member WithRunner: runner: IRunner -> Config
  ///<summary>
  ///Returns a new Config with specified StartSize
  member WithStartSize: startSize: int -> Config
  member ArbMap: IArbMap
  ///<summary>
  ///The size to use for the last test, when all the tests are passing. The size increases linearly between Start- and EndSize.
  member EndSize: int
  ///<summary>
  ///What to print when new arguments args are generated in test n
  member Every: (int -> obj list -> string)
  ///<summary>
  ///What to print every time a counter-example is successfully shrunk
  member EveryShrink: (obj list -> string)
  ///<summary>
  ///The maximum number of tests where values are rejected, e.g. as the result of ==&gt;
  member MaxRejected: int
  ///<summary>
  ///The maximum number of tests that are run.
  member MaxTest: int
  ///<summary>
  ///Name of the test.
  member Name: string
  ///<summary>
  ///If set, inputs for property generation and property evaluation will be run in parallel. 
  member ParallelRunConfig: ParallelRunConfig option
  ///<summary>
  ///If set, suppresses the output from the test if the test is successful.
  member QuietOnSuccess: bool
  ///<summary>
  ///If set, the seed to use to start testing. Allows reproduction of previous runs.
  member Replay: Replay option
  ///<summary>
  ///A custom test runner, e.g. to integrate with a test framework like xUnit or NUnit. 
  member Runner: IRunner
  ///<summary>
  ///The size to use for the first test.
  member StartSize: int
  ///<summary>
  ///The default configuration is the quick configuration.
  static member Default: Config
  ///<summary>
  ///The quick configuration only prints a summary result at the end of the test.
  static member Quick: Config
  ///<summary>
  ///Like the Quick configuration, only throws an exception with the error message if the test fails or is exhausted.
  ///Useful for use within other unit testing frameworks that usually adopt this methodology to signal failure.
  static member QuickThrowOnFailure: Config
  ///<summary>
  ///The verbose configuration prints each generated argument.
  static member Verbose: Config
  ///<summary>
  ///Like the Verbose configuration, only throws an exception with the error message if the test fails or is exhausted.
  ///Useful for use within other unit testing frameworks that usually adopt this methodology to signal failure.
  static member VerboseThrowOnFailure: Config
```

### FsCheck.Runner

```fsharp
namespace FsCheck
module Runner =
  val argumentsToString: args: 'a list -> string
  ///<summary>
  /// Formats generated arguments using the supplied value formatter.
  val argumentsToStringWithFormatter: formatValue: (obj -> string) -> args: 'a list -> string
  ///<summary>
  ///A runner that prints results to the standard output.
  val consoleRunner: IRunner
  val onArgumentsToString: n: int -> args: 'a list -> string
  ///<summary>
  /// Formats the generated arguments for a test step using the supplied value formatter.
  val onArgumentsToStringWithFormatter: formatValue: (obj -> string) -> n: int -> args: 'a list -> string
  val onFailureToString: name: string -> data: TestData -> originalArgs: 'a list -> args: 'b list -> usedSeed: 'c -> lastSeed: Rnd -> lastSize: int -> string
  val onFinishedToString: name: string -> testResult: TestResult -> string
  ///<summary>
  ///A function that returns the default string that is printed as a result of the test.
  ///Uses the supplied value formatter for original and shrunk arguments.
  val onFinishedToStringWithFormatter: formatValue: (obj -> string) -> name: string -> testResult: TestResult -> string
  val onShrinkToString: args: 'a list -> string
  ///<summary>
  /// Formats shrunk arguments using the supplied value formatter.
  val onShrinkToStringWithFormatter: formatValue: (obj -> string) -> args: 'a list -> string
  val onStartFixtureToString: t: System.Type -> string
  val stepsSeq: resize: ('a -> 'a) -> ('a * Rnd -> ('a * Rnd) seq)
```

### FsCheck.Check

```fsharp
namespace FsCheck
[<AbstractClass; Sealed>]
type Check =
  ///<summary>
  ///Check all public static methods on the given type that have a testable return type with the given configuration.
  ///This includes let-bound functions in a module.
  static member All: config: Config -> unit
  ///<summary>
  ///Check all public static methods on the given type that have a testable return type with the given configuration.
  ///This includes let-bound functions in a module.
  static member All: config: Config * test: System.Type -> unit
  ///<summary>
  ///Check the given property identified by the given MethodInfo.
  static member Method: config: Config * methodInfo: System.Reflection.MethodInfo * ?target: obj -> unit
  ///<summary>
  ///Check the given property using the given config.
  static member One: config: Config * property: 'Testable -> unit
  ///<summary>
  ///Check the given property using the given config, and the given test name.
  static member One: name: string * config: Config * property: 'Testable -> unit
  ///<summary>
  ///Check one property with the quick configuration.
  static member Quick: property: 'Testable -> unit
  ///<summary>
  ///Check one property with the quick configuration, and using the given name.
  static member Quick: name: string * property: 'Testable -> unit
  ///<summary>
  ///Check all public static methods on the given type that have a testable return type with quick configuration
  static member QuickAll: unit -> unit
  ///<summary>
  ///Check all public static methods on the given type that have a testable return type with quick configuration
  static member QuickAll: test: System.Type -> unit
  ///<summary>
  ///Check one property with the quick configuration, and throw an exception if it fails or is exhausted.
  static member QuickThrowOnFailure: property: 'Testable -> unit
  ///<summary>
  ///Check all public static methods on the given type that have a testable return type with quick configuration
  static member QuickThrowOnFailureAll: unit -> unit
  ///<summary>
  ///Check all public static methods on the given type that have a testable return type with quick configuration, 
  ///and throw on failure or exhaustion.
  static member QuickThrowOnFailureAll: test: System.Type -> unit
  ///<summary>
  ///Check one property with the verbose configuration.
  static member Verbose: property: 'Testable -> unit
  ///<summary>
  ///Check one property with the verbose configuration, and using the given name.
  static member Verbose: name: string * property: 'Testable -> unit
  ///<summary>
  /// Check all public static methods on the given type that have a testable return type with the verbose configuration
  static member VerboseAll: unit -> unit
  ///<summary>
  /// Check all public static methods on the given type that have a testable return type with the verbose configuration
  static member VerboseAll: test: System.Type -> unit
  ///<summary>
  ///Check one property with the verbose configuration, and throw an exception if it fails or is exhausted.
  static member VerboseThrowOnFailure: property: 'Testable -> unit
  ///<summary>
  /// Check all public static methods on the given type that have a testable return type with the verbose configuration,
  ///and throws on failure or exhaustion.
  static member VerboseThrowOnFailureAll: unit -> unit
  ///<summary>
  /// Check all public static methods on the given type that have a testable return type with the verbose configuration,
  ///and throws on failure or exhaustion.
  static member VerboseThrowOnFailureAll: test: System.Type -> unit

```

### FsCheck.Experimental.Setup

```fsharp
namespace FsCheck.Experimental
[<AbstractClass>]
type Setup<'Actual,'Model> =
  new: unit -> Setup<'Actual,'Model>
  ///<summary>
  ///Randomly generate the initial state of the actual object. Should still correspond to the 
  ///initial state of model object; so you should only randomly generate parameters to the instance
  ///that don't affect the model.
  ///Note:make sure that each value is truly a new instance if the commands change the state
  ///of the object. Gen.connstant in particular is a bad idea - use Gen.fresh instead.
  abstract Actual: unit -> 'Actual
  ///<summary>
  ///Initial state of model object. Must correspond to initial state of actual object.
  abstract Model: unit -> 'Model
  override ToString: unit -> string

```

### FsCheck.Experimental.IOperation

```fsharp
namespace FsCheck.Experimental
type IOperation =
  abstract ClearDependencies: unit -> unit
  abstract Gets: IOperationResult -> unit
  abstract Sets: IOperationResult -> unit
  abstract Needs: System.Collections.Generic.ISet<IOperationResult>
  abstract Provides: System.Collections.Generic.ISet<IOperationResult>

```

### FsCheck.Experimental.IOperationResult

```fsharp
namespace FsCheck.Experimental
type IOperationResult =
  abstract Reset: unit -> unit

```

### FsCheck.Experimental.OperationResult

```fsharp
namespace FsCheck.Experimental
type OperationResult<'a> =
  interface IOperationResult
  new: ?name: string -> OperationResult<'a>
  override ToString: unit -> string
  member Counter: int
  member V: operation: IOperation -> 'a with get
  member V: operation: IOperation -> 'a with set

```

### FsCheck.Experimental.Operation

```fsharp
namespace FsCheck.Experimental
///<summary>
///An operation describes pre and post conditions and the model for a single operation under test.
///The post-conditions are the invariants that will be checked; when these do not hold the test fails.
[<AbstractClass>]
type Operation<'Actual,'Model> =
  interface IOperation
  new: unit -> Operation<'Actual,'Model>
  ///<summary>
  ///Executes the command on the object under test, and returns a property that must hold.
  ///This property typically compares the state of the model with the state of the object after
  ///execution of the command.
  abstract Check: 'Actual * 'Model -> FsCheck.Property
  ///<summary>
  ///The default precondition is true.
  abstract Pre: 'Model -> bool
  ///<summary>
  ///The default precondition is true.
  override Pre: 'Model -> bool
  ///<summary>
  ///Executes the command on the model of the object.
  abstract Run: 'Model -> 'Model

```

### FsCheck.Experimental.StopOperation

```fsharp
namespace FsCheck.Experimental
type StopOperation<'Actual,'Model> =
  inherit Operation<'Actual,'Model>
  new: unit -> StopOperation<'Actual,'Model>
  override Check: 'Actual * 'Model -> FsCheck.Property
  override Run: m: 'Model -> 'Model
  override ToString: unit -> string

```

### FsCheck.Experimental.TearDown

```fsharp
namespace FsCheck.Experimental
type TearDown<'Actual> =
  new: unit -> TearDown<'Actual>
  abstract Actual: 'Actual -> unit
  override Actual: 'Actual -> unit
  override ToString: unit -> string

```

### FsCheck.Experimental.Machine

```fsharp
namespace FsCheck.Experimental
///<summary>
///Defines the initial state for actual and model object, and allows to define the generator to use
///for the next state, based on the model.
[<AbstractClass>]
type Machine<'Actual,'Model> =
  new: maxNumberOfCommands: int -> Machine<'Actual,'Model>
  new: unit -> Machine<'Actual,'Model>
  ///<summary>
  ///Generate a number of possible commands based on the current state of the model. 
  ///Preconditions are still checked, so even if a Command is returned, it is not chosen
  ///if its precondition does not hold.
  abstract Next: 'Model -> FsCheck.Gen<Operation<'Actual,'Model>>
  abstract ShrinkOperations: Operation<'Actual,'Model> list -> Operation<'Actual,'Model> list seq
  override ShrinkOperations: s: Operation<'Actual,'Model> list -> Operation<'Actual,'Model> list seq
  member MaxNumberOfCommands: int
  abstract Setup: FsCheck.Arbitrary<Setup<'Actual,'Model>>
  override TearDown: TearDown<'Actual>
  abstract TearDown: TearDown<'Actual>

```

### FsCheck.Experimental.MachineRun

```fsharp
namespace FsCheck.Experimental
[<StructuredFormatDisplay ("{StructuredToString}"); NoComparison>]
type MachineRun<'Actual,'Model> =
  {
    Setup: 'Model * Setup<'Actual,'Model>
    Operations: (Operation<'Actual,'Model> * 'Model) list
    TearDown: TearDown<'Actual>
    UsedSize: int
  }
  override ToString: unit -> string
  member StructuredToString: string

```

### ObjectMachineModel

```fsharp
namespace FsCheck.Experimental
type ObjectMachineModel = OperationResult<obj> * OperationResult<obj> * string

```

### FsCheck.Experimental.New

```fsharp
namespace FsCheck.Experimental
type New<'Actual> =
  inherit Setup<'Actual,ObjectMachineModel>
  new: ctor: System.Reflection.ConstructorInfo * parameters: obj array -> New<'Actual>
  override Actual: unit -> 'Actual
  override Model: unit -> ObjectMachineModel

```

### FsCheck.Experimental.MethodCall

```fsharp
namespace FsCheck.Experimental
type MethodCall<'Actual> =
  inherit Operation<'Actual,ObjectMachineModel>
  new: meth: System.Reflection.MethodInfo * parameters: obj array -> MethodCall<'Actual>
  override Check: actual: 'Actual * ObjectMachineModel -> FsCheck.Property
  override Run: ObjectMachineModel -> ObjectMachineModel
  override ToString: unit -> string

```

### FsCheck.Experimental.DisposeCall

```fsharp
namespace FsCheck.Experimental
type DisposeCall<'Actual> =
  inherit TearDown<'Actual>
  new: unit -> DisposeCall<'Actual>
  override Actual: actual: 'Actual -> unit
  override ToString: unit -> string

```

### FsCheck.Experimental.ObjectMachine

```fsharp
namespace FsCheck.Experimental
type ObjectMachine<'Actual> =
  inherit Machine<'Actual,ObjectMachineModel>
  new: arbMap: FsCheck.IArbMap * ?methodFilter: (System.Reflection.MethodInfo -> bool) -> ObjectMachine<'Actual>
  override Next: ObjectMachineModel -> FsCheck.Gen<Operation<'Actual,ObjectMachineModel>>
  override Setup: FsCheck.Arbitrary<Setup<'Actual,ObjectMachineModel>>
  override TearDown: TearDown<'Actual>

```

### FsCheck.Experimental.StateMachine

```fsharp
namespace FsCheck.Experimental
module StateMachine =
  ///<summary>
  ///Check all generated runs, i.e. create a property from an arbitrarily generated run.
  val forAll: arb: FsCheck.Arbitrary<MachineRun<'Actual,'Model>> -> FsCheck.Property
  ///<summary>
  /// Check one run, i.e. create a property from a single run.
  val forOne: MachineRun<'Actual,'Model> -> FsCheck.Property
  val generate: spec: Machine<'Actual,'Model> -> FsCheck.Gen<MachineRun<'Actual,'Model>>
  val operation: name: string -> runModel: ('Model -> 'Model) -> check: ('Actual * 'Model -> 'a) -> Operation<'Actual,'Model>
  val operationAction<'Actual,'Model> : name: string -> runModel: System.Func<'Model,'Model> -> check: System.Action<'Actual,'Model> -> Operation<'Actual,'Model>
  val operationBool<'Actual,'Model> : name: string -> runModel: System.Func<'Model,'Model> -> check: System.Func<'Actual,'Model,bool> -> Operation<'Actual,'Model>
  val operationProp<'Actual,'Model> : name: string -> runModel: System.Func<'Model,'Model> -> check: System.Func<'Actual,'Model,FsCheck.Property> -> Operation<'Actual,'Model>
  val operationWithPrecondition: name: string -> preCondition: ('Model -> bool) -> runModel: ('Model -> 'Model) -> check: ('Actual * 'Model -> 'a) -> Operation<'Actual,'Model>
  val setup: actual: (unit -> 'a) -> model: (unit -> 'b) -> Setup<'a,'b>
  val setupFunc: actual: System.Func<'a> -> model: System.Func<'b> -> Setup<'a,'b>
  val shrink: spec: Machine<'Actual,'Model> -> run: MachineRun<'Actual,'Model> -> MachineRun<'Actual,'Model> seq
  val tearDown: run: ('a -> unit) -> TearDown<'a>
  val tearDownAction: run: System.Action<'a> -> TearDown<'a>
  ///<summary>
  ///Turn a machine specification into a property.
  val toProperty: spec: Machine<'Actual,'Model> -> FsCheck.Property

```

### FsCheck.Experimental.StateMachineExtensions

```fsharp
namespace FsCheck.Experimental
[<AbstractClass; Sealed; System.Runtime.CompilerServices.Extension>]
type StateMachineExtensions =
  static member ToProperty: specification: Machine<'Actual,'Model> -> FsCheck.Property
  static member ToProperty: arbitraryRun: FsCheck.Arbitrary<MachineRun<'Actual,'Model>> -> FsCheck.Property
  static member ToProperty: run: MachineRun<'Actual,'Model> -> FsCheck.Property

```

### FsCheck.FSharp.Prop

```fsharp
namespace FsCheck.FSharp
///<summary>
///Combinators to build properties, which define the property to be tested, with some
///convenience methods to investigate the generated arguments and any found counter-examples.
[<RequireQualifiedAccess>]
module Prop =
  ///<summary>
  ///Classify test cases. Test cases satisfying the condition are assigned the classification given.
  val classify: b: bool -> name: string -> ('Testable -> FsCheck.Property)
  ///<summary>
  ///Collect data values. The argument of collect is evaluated in each test case, 
  ///and the distribution of values is reported, using sprintf "%A".
  val collect: v: 'CollectedValue -> ('Testable -> FsCheck.Property)
  val discard: unit -> 'a
  ///<summary>
  ///Conditional property combinator. Resulting property holds if the given property holds whenever the condition does. See also operator:  'assertion ==&gt; property'
  val filter: condition: bool -> assertion: 'Testable -> FsCheck.Property
  ///<summary>
  ///Quantified property combinator. Provide a custom test data generator to a property.
  val forAll: arb: FsCheck.Arbitrary<'Value> -> body: ('Value -> 'Testable) -> FsCheck.Property
  ///<summary>
  ///Depending on the condition, return the first testable if true and the second if false.
  val given: condition: bool -> iftrue: 'TestableIfTrue * ifFalse: 'TestableIfFalse -> FsCheck.Property
  ///<summary>
  ///Add the given label to the property. The labels of a failing sub-property are displayed when it fails.
  val label: l: string -> ('Testable -> FsCheck.Property)
  ///<summary>
  /// Turns a testable type into a property. Testables are unit, Boolean, Lazy testables, Gen testables,
  /// Async testables, Task testables, and functions from a type for which a generator is known to a testable.
  val ofTestable: testable: 'Testable -> FsCheck.Property
  ///<summary>
  ///Expect exception 't when executing p. So, results in success if an exception of the given type is thrown, 
  ///and a failure otherwise.
  val throws<'Exception,'Testable when 'Exception :> exn> : p: System.Lazy<'Testable> -> FsCheck.Property when 'Exception :> exn
  ///<summary>
  ///Count trivial cases. Test cases for which the condition is True are classified as trivial.
  val trivial: b: bool -> ('Testable -> FsCheck.Property)

```

### FsCheck.FSharp.PropOperators

```fsharp
namespace FsCheck.FSharp
///<summary>
///Operators for Prop.
[<AutoOpen>]
module PropOperators =
  ///<summary>
  ///Construct a property that succeeds if both succeed. (cfr 'and')
  val (.&.) : l: 'LeftTestable -> r: 'RightTestable -> FsCheck.Property
  ///<summary>
  ///Construct a property that fails if both fail. (cfr 'or')
  val (.|.) : l: 'LeftTestable -> r: 'RightTestable -> FsCheck.Property
  ///<summary>
  ///Conditional property combinator. Resulting property holds if the property after ==&gt; holds whenever the condition does.
  val (==>) : condition: bool -> assertion: 'Testable -> FsCheck.Property

```

### FsCheck.FSharp.ArbMap

```fsharp
namespace FsCheck.FSharp
[<RequireQualifiedAccess>]
module ArbMap =
  val arbitrary: arbMap: FsCheck.IArbMap -> FsCheck.Arbitrary<'T>
  ///<summary>
  /// The immutable default mapping from a type to Arbitrary for that type.
  val defaults: FsCheck.IArbMap
  val generate: arbMap: FsCheck.IArbMap -> FsCheck.Gen<'T>
  ///<summary>
  /// Return a new Type to Arbitrary map that merges the existing map with the provided Arbitrary&lt;'T&gt; instance.
  val mergeArb: arb: FsCheck.Arbitrary<'a> -> existingMap: FsCheck.IArbMap -> FsCheck.IArbMap
  ///<summary>
  /// Return a new Type to Arbitrary map that merges the existing map with the Arbitrary&lt;'T&gt; returned by the given function.
  val mergeArbFactory: factory: (FsCheck.Arbitrary<'a> -> FsCheck.Arbitrary<'b>) -> existingMap: FsCheck.IArbMap -> FsCheck.IArbMap
  ///<summary>
  /// Return a new Type to Arbitrary map that merges the existing map with the Arbitrary&lt;'T&gt; returned by the given function.
  val mergeFactory: factory: (unit -> FsCheck.Arbitrary<'b>) -> existingMap: FsCheck.IArbMap -> FsCheck.IArbMap
  ///<summary>
  /// Return a new Type to Arbitrary map that merges the existing map with the Arbitrary&lt;'T&gt; returned by the given function.
  val mergeMapFactory: factory: (FsCheck.IArbMap -> FsCheck.Arbitrary<'b>) -> existingMap: FsCheck.IArbMap -> FsCheck.IArbMap
  ///<summary>
  /// Return a new Type to Arbitrary map that merges the existing map with new Arbitrary&lt;'T&gt; instances
  /// discovered on the given type argument 'TArb.
  /// The new Arbitrary instances take precedence over the ones for the same type
  /// in the existing map.
  ///
  /// instancesType should have static methods or properties that return Arbitrary&lt;'T&gt;
  /// instances. The methods or properties can have any name, and there can be any number of them.
  ///
  /// A method may return Arbitrary instances for generic types, e.g. Arbitrary&lt;KeyValuePair&lt;'K,'V&gt;&gt;.
  /// In that case, the implementation needs to obtain an Arbitrary&lt;'Key&gt; and Arbitrary&lt;'Value&gt; - it can declare
  /// parameters of type Arbitrary&lt;'T&gt; to obtain them. Arbitrary instance of the correct type are automatically
  /// injected on construction of a particular type.
  val mergeWith<'TArb> : existingMap: FsCheck.IArbMap -> FsCheck.IArbMap
  ///<summary>
  /// Return a new Type to Arbitrary map that merges the existing map with new Arbitrary&lt;'T&gt; instances
  /// discovered on the given Type. See mergeWith&lt;'TArb&gt; for more info on what the shape of instancesType can be.
  val mergeWithType: instancesType: System.Type -> existingMap: FsCheck.IArbMap -> FsCheck.IArbMap

```

### FsCheck.FSharp.Arb

```fsharp
namespace FsCheck.FSharp
[<RequireQualifiedAccess>]
module Arb =
  ///<summary>
  /// Generates one-dimensional arrays. 
  /// The length of the generated array is between 0 and size.
  /// The sum of the sizes of the elements is equal to the size of the generated array.
  val array: elements: FsCheck.Arbitrary<'T> -> FsCheck.Arbitrary<'T array>
  ///<summary>
  /// Construct an Arbitrary instance for a type that can be mapped to and from another type (e.g. a wrapper),
  /// based on a Arbitrary instance for the source type and two mapping functions.
  val convert: convertTo: ('T -> 'U) -> convertFrom: ('U -> 'T) -> a: FsCheck.Arbitrary<'T> -> FsCheck.Arbitrary<'U>
  ///<summary>
  /// Return an Arbitrary instance that is a filtered version of an existing arbitrary instance.
  /// The generator uses Gen.where, and the shrinks are filtered using Seq.filter with the given predicate.
  val filter: pred: ('T -> bool) -> a: FsCheck.Arbitrary<'T> -> FsCheck.Arbitrary<'T>
  ///<summary>
  /// Construct an Arbitrary instance from a generator.
  /// Shrink is not supported for this type.
  val fromGen: gen: FsCheck.Gen<'Value> -> FsCheck.Arbitrary<'Value>
  ///<summary>
  /// Construct an Arbitrary instance from a generator and shrinker.
  val fromGenShrink: gen: FsCheck.Gen<'Value> * shrinker: ('Value -> 'Value seq) -> FsCheck.Arbitrary<'Value>
  ///<summary>
  /// Generates FSharp.Core list&lt;'T&gt; values. 
  /// The length of the generated list is between 0 and size. 
  /// The sum of the sizes of the elements is equal to the size of the generated list.
  val list: elements: FsCheck.Arbitrary<'T> -> FsCheck.Arbitrary<'T list>
  ///<summary>
  /// Return an Arbitrary instance that is a mapped and filtered version of an existing arbitrary instance.
  /// The generator uses Gen.map with the given mapper and then Gen.where with the given predicate,
  /// and the shrinks are filtered using Seq.filter with the given predicate.
  /// This is sometimes useful if using just a filter would reduce the chance of getting a good value
  /// from the generator - and you can map the value instead. E.g. PositiveInt.
  val mapFilter: mapper: ('T -> 'T) -> pred: ('T -> bool) -> a: FsCheck.Arbitrary<'T> -> FsCheck.Arbitrary<'T>
  ///<summary>
  /// Generates Map&lt;TKey,TValue&gt; values.
  /// Not named `map` because that has other meanings.
  val mapKV: keys: FsCheck.Arbitrary<'TKey> * values: FsCheck.Arbitrary<'TValue> -> FsCheck.Arbitrary<Map<'TKey,'TValue>> when 'TKey: comparison
  ///<summary>
  /// Generates nullable values that are null 1/8 of the time.
  val nullable: value: FsCheck.Arbitrary<'T> -> FsCheck.Arbitrary<System.Nullable<'T>> when 'T: (new: unit -> 'T) and 'T: struct and 'T :> System.ValueType
  ///<summary>
  /// Generates reference values that are null 1/8 of the time.
  val nullableRef: value: FsCheck.Arbitrary<'T> -> FsCheck.Arbitrary<FsCheck.NullableRef<'T>> when 'T: null
  ///<summary>
  /// Generates option values that are None 1/8 of the time.
  val option: value: FsCheck.Arbitrary<'T> -> FsCheck.Arbitrary<'T option>
  ///<summary>
  /// Generates pure functions that produce the given output values 'U. 
  /// There is no shrinking for functions.
  val pureFunction: target: FsCheck.Arbitrary<'U> -> FsCheck.Arbitrary<('T -> 'U)> when 'T: equality
  ///<summary>
  /// Generates Set&lt;'T&gt; values.
  val set: elements: FsCheck.Arbitrary<'T> -> FsCheck.Arbitrary<Set<'T>> when 'T: comparison
  ///<summary>
  /// Generates F# function values that generate an instance of the function result type about half the time. The other 
  /// times it generate one of the given exceptions.
  val throwingFunction: exceptions: System.Exception seq -> target: FsCheck.Arbitrary<'U> -> FsCheck.Arbitrary<('T -> 'U)> when 'T: equality
  ///<summary>
  /// Get the Gen from the given Arbitary.
  val toGen: arb: FsCheck.Arbitrary<'Value> -> FsCheck.Gen<'Value>
  ///<summary>
  /// Get the shrinker function from the given Arbitrary.
  val toShrink: arb: FsCheck.Arbitrary<'Value> -> ('Value -> 'Value seq)
  ///<summary>
  /// Generates 2-tuples.
  val zip: t1: FsCheck.Arbitrary<'T1> * t2: FsCheck.Arbitrary<'T2> -> FsCheck.Arbitrary<'T1 * 'T2>

```

### FsCheck.FSharp.ArbPatterns

```fsharp
namespace FsCheck.FSharp
[<AutoOpen>]
module ArbPatterns =
  val (|Fun|) : f: FsCheck.Function<'a,'b> -> ('a -> 'b) when 'a: comparison

```

### FsCheck.FSharp.GenBuilder

```fsharp
namespace FsCheck.FSharp
[<AutoOpen>]
module GenBuilder =
  type GenBuilder =
    member Bind: m: FsCheck.Gen<'T> * k: ('T -> FsCheck.Gen<'U>) -> FsCheck.Gen<'U>
    member Bind2: gen1: FsCheck.Gen<'T1> * gen2: FsCheck.Gen<'T2> * f: ('T1 * 'T2 -> FsCheck.Gen<'T3>) -> FsCheck.Gen<'T3>
    member Bind2Return: gen1: FsCheck.Gen<'T1> * gen2: FsCheck.Gen<'T2> * f: ('T1 * 'T2 -> 'T3) -> FsCheck.Gen<'T3>
    member Bind3: gen1: FsCheck.Gen<'T1> * gen2: FsCheck.Gen<'T2> * gen3: FsCheck.Gen<'T3> * f: ('T1 * 'T2 * 'T3 -> FsCheck.Gen<'T4>) -> FsCheck.Gen<'T4>
    member Bind3Return: gen1: FsCheck.Gen<'T1> * gen2: FsCheck.Gen<'T2> * gen3: FsCheck.Gen<'T3> * f: ('T1 * 'T2 * 'T3 -> 'T4) -> FsCheck.Gen<'T4>
    member BindReturn: x: FsCheck.Gen<'T> * f: ('T -> 'U) -> FsCheck.Gen<'U>
    member Combine: m1: FsCheck.Gen<unit> * m2: FsCheck.Gen<'T> -> FsCheck.Gen<'T>
    member Delay: f: (unit -> FsCheck.Gen<'T>) -> FsCheck.Gen<'T>
    member For: s: #seq<'T> * f: ('T -> FsCheck.Gen<'U>) -> FsCheck.Gen<unit>
    member MergeSources: gen1: FsCheck.Gen<'T1> * gen2: FsCheck.Gen<'T2> -> FsCheck.Gen<'T1 * 'T2>
    member MergeSources3: gen1: FsCheck.Gen<'T1> * gen2: FsCheck.Gen<'T2> * gen3: FsCheck.Gen<'T3> -> FsCheck.Gen<'T1 * 'T2 * 'T3>
    member Return: a: 'T -> FsCheck.Gen<'T>
    member ReturnFrom: g: FsCheck.Gen<'T> -> FsCheck.Gen<'T>
    member TryFinally: m: FsCheck.Gen<'T> * handler: (unit -> unit) -> FsCheck.Gen<'T>
    member TryWith: m: FsCheck.Gen<'T> * handler: (exn -> FsCheck.Gen<'T>) -> FsCheck.Gen<'T>
    member Using: a: 'Disposable * k: ('Disposable -> FsCheck.Gen<'T>) -> FsCheck.Gen<'T> when 'Disposable :> System.IDisposable
    member While: p: (unit -> bool) * m: FsCheck.Gen<'T> -> FsCheck.Gen<unit>
    member Zero: unit -> FsCheck.Gen<unit>
  member Bind: m: FsCheck.Gen<'T> * k: ('T -> FsCheck.Gen<'U>) -> FsCheck.Gen<'U>
  member Bind2: gen1: FsCheck.Gen<'T1> * gen2: FsCheck.Gen<'T2> * f: ('T1 * 'T2 -> FsCheck.Gen<'T3>) -> FsCheck.Gen<'T3>
  member Bind2Return: gen1: FsCheck.Gen<'T1> * gen2: FsCheck.Gen<'T2> * f: ('T1 * 'T2 -> 'T3) -> FsCheck.Gen<'T3>
  member Bind3: gen1: FsCheck.Gen<'T1> * gen2: FsCheck.Gen<'T2> * gen3: FsCheck.Gen<'T3> * f: ('T1 * 'T2 * 'T3 -> FsCheck.Gen<'T4>) -> FsCheck.Gen<'T4>
  member Bind3Return: gen1: FsCheck.Gen<'T1> * gen2: FsCheck.Gen<'T2> * gen3: FsCheck.Gen<'T3> * f: ('T1 * 'T2 * 'T3 -> 'T4) -> FsCheck.Gen<'T4>
  member BindReturn: x: FsCheck.Gen<'T> * f: ('T -> 'U) -> FsCheck.Gen<'U>
  member Combine: m1: FsCheck.Gen<unit> * m2: FsCheck.Gen<'T> -> FsCheck.Gen<'T>
  member Delay: f: (unit -> FsCheck.Gen<'T>) -> FsCheck.Gen<'T>
  member For: s: #seq<'T> * f: ('T -> FsCheck.Gen<'U>) -> FsCheck.Gen<unit>
  member MergeSources: gen1: FsCheck.Gen<'T1> * gen2: FsCheck.Gen<'T2> -> FsCheck.Gen<'T1 * 'T2>
  member MergeSources3: gen1: FsCheck.Gen<'T1> * gen2: FsCheck.Gen<'T2> * gen3: FsCheck.Gen<'T3> -> FsCheck.Gen<'T1 * 'T2 * 'T3>
  member Return: a: 'T -> FsCheck.Gen<'T>
  member ReturnFrom: g: FsCheck.Gen<'T> -> FsCheck.Gen<'T>
  member TryFinally: m: FsCheck.Gen<'T> * handler: (unit -> unit) -> FsCheck.Gen<'T>
  member TryWith: m: FsCheck.Gen<'T> * handler: (exn -> FsCheck.Gen<'T>) -> FsCheck.Gen<'T>
  member Using: a: 'Disposable * k: ('Disposable -> FsCheck.Gen<'T>) -> FsCheck.Gen<'T> when 'Disposable :> System.IDisposable
  member While: p: (unit -> bool) * m: FsCheck.Gen<'T> -> FsCheck.Gen<unit>
  member Zero: unit -> FsCheck.Gen<unit>
  ///<summary>
  /// The computation expressions for generators: gen { ... }
  val gen: GenBuilder
```

### FsCheck.FSharp.Gen

```fsharp
namespace FsCheck.FSharp
[<RequireQualifiedAccess>]
module Gen =
  ///<summary>
  /// Apply the functions f from the first generator to the values from the second generator pairwise,
  /// yielding a new generator that generates the results.
  val apply: FsCheck.Gen<('T -> 'U)> -> FsCheck.Gen<'T> -> FsCheck.Gen<'U>
  ///<summary>
  /// Generates a 2D array. The square root of the size is the maximum number of rows and columns.
  val array2DOf: gen: FsCheck.Gen<'T> -> FsCheck.Gen<'T array2d>
  ///<summary>
  /// Generates 2D arrays of the given dimensions.
  val array2DOfDim: rows: int -> cols: int -> gen: FsCheck.Gen<'T> -> FsCheck.Gen<'T array2d>
  ///<summary>
  /// Generates arrays of random length between zero and size.
  val arrayOf: gen: FsCheck.Gen<'T> -> FsCheck.Gen<'T array>
  ///<summary>
  /// Generates arrays of given length, containing values generated by the given generator.
  val arrayOfLength: length: int -> gen: FsCheck.Gen<'T> -> FsCheck.Gen<'T array>
  ///<summary>
  /// Creates a new generator that generates values from the source generator, 
  /// applies the function k to them, and generates values from the resulting generator.
  val bind: k: ('T -> FsCheck.Gen<'U>) -> FsCheck.Gen<'T> -> FsCheck.Gen<'U>
  ///<summary>
  /// Generates ints between l and h, inclusive.
  val choose: l: int * h: int -> FsCheck.Gen<int>
  ///<summary>
  /// Generates int64 between l and h, inclusive.
  val choose64: l: int64 * h: int64 -> FsCheck.Gen<int64>
  ///<summary>
  /// Traverse the given array into a generator of an array using the specified binder function to create generators.
  ///[category: Creating generators from generators]
  val collectToArray: f: ('T -> FsCheck.Gen<'U>) -> source: 'T seq -> FsCheck.Gen<'U array>
  ///<summary>
  /// Traverse the given enumerable into a generator of a list using the specified binder function to create generators.
  ///[category: Create generators from generators]
  val collectToList: f: ('T -> FsCheck.Gen<'U>) -> source: 'T seq -> FsCheck.Gen<'U list>
  ///<summary>
  /// Traverse the given enumerable into a generator of an enumerable using the specified binder function to create generators.
  /// Each seq generated by the resulting generator can be infinite, if the source seq is infinite.
  ///[category: Create generators from generators]
  val collectToSeq: f: ('T -> FsCheck.Gen<'U>) -> source: 'T seq -> FsCheck.Gen<'U seq>
  ///<summary>
  /// Always generate the same given value. See also fresh.
  val constant: value: 'T -> FsCheck.Gen<'T>
  ///<summary>
  /// Create a generator by deferring its construction until a value is generated.
  val delay: createGen: (unit -> FsCheck.Gen<'T>) -> FsCheck.Gen<'T>
  ///<summary>
  ///Build a generator that randomly generates one of the values in the given non-empty, finite seq.
  val elements: xs: 'T seq -> FsCheck.Gen<'T>
  ///<summary>
  ///Generates a value that satisfies a predicate. Contrary to tryFilter, this function keeps re-trying
  ///by increasing the size of the original generator ad infinitum.  Make sure there is a high probability that 
  ///the predicate is satisfied.
  ///
  ///The `filter` function is an alias for the `where` function. These two functions are identical, but co-exist
  ///so that you can choose the word that makes your code most readable in your given context.
  val filter: predicate: ('T -> bool) -> generator: FsCheck.Gen<'T> -> FsCheck.Gen<'T>
  ///<summary>
  ///Build a generator that generates a 4-tuple of the values generated by the given generator.
  val four: g: FsCheck.Gen<'T> -> FsCheck.Gen<'T * 'T * 'T * 'T>
  ///<summary>
  /// Build a generator that generates a value from one of the generators in the given non-empty seq, with
  /// given probabilities. The sum of the probabilities must be larger than zero.
  /// dist: Sequence of tuples where each tuple contains a weight and a generator.
  /// Raises System.ArgumentException: Thrown if the sum of the probabilities is less than or equal to 0.
  val frequency: dist: (int * FsCheck.Gen<'T>) seq -> FsCheck.Gen<'T>
  ///<summary>
  /// Generate fresh instances by calling create every time the generator 
  /// generates a new value. Useful for generating new instances of mutable
  /// objects.
  /// See also constant.
  val fresh: create: (unit -> 'T) -> FsCheck.Gen<'T>
  ///<summary>
  ///Build a generator that takes a non-empty sequence and randomly generates
  ///one of the values among an initial segment of that sequence. The size of
  ///this initial segment increases with the size parameter. Essentially this
  ///generator is Gen.elements but taking also the size into account.
  val growingElements: xs: 'T seq -> FsCheck.Gen<'T>
  ///<summary>
  /// Generates lists of random lengths between zero and size.
  val listOf: gen: FsCheck.Gen<'T> -> FsCheck.Gen<'T list>
  ///<summary>
  /// Generates lists of given length, containing values generated by the given generator.
  val listOfLength: length: int -> gen: FsCheck.Gen<'T> -> FsCheck.Gen<'T list>
  ///<summary>
  /// Create a new generator by applying f to each value in the given generator.
  val map: f: ('T -> 'U) -> FsCheck.Gen<'T> -> FsCheck.Gen<'U>
  ///<summary>
  /// Create a new generator by applying f to each value in the given generators.
  val map2: f: ('a -> 'b -> 'c) -> FsCheck.Gen<'a> -> FsCheck.Gen<'b> -> FsCheck.Gen<'c>
  ///<summary>
  /// Create a new generator by applying f to each value in the given generators.
  val map3: f: ('a -> 'b -> 'c -> 'd) -> FsCheck.Gen<'a> -> FsCheck.Gen<'b> -> FsCheck.Gen<'c> -> FsCheck.Gen<'d>
  ///<summary>
  /// Create a new generator by applying f to each value in the given generators.
  val map4: f: ('a -> 'b -> 'c -> 'd -> 'e) -> FsCheck.Gen<'a> -> FsCheck.Gen<'b> -> FsCheck.Gen<'c> -> FsCheck.Gen<'d> -> FsCheck.Gen<'e>
  ///<summary>
  /// Create a new generator by applying f to each value in the given generators.
  val map5: f: ('a -> 'b -> 'c -> 'd -> 'e -> 'f) -> FsCheck.Gen<'a> -> FsCheck.Gen<'b> -> FsCheck.Gen<'c> -> FsCheck.Gen<'d> -> FsCheck.Gen<'e> -> FsCheck.Gen<'f>
  ///<summary>
  /// Create a new generator by applying f to each value in the given generators.
  val map6: f: ('a -> 'b -> 'c -> 'd -> 'e -> 'f -> 'g) -> FsCheck.Gen<'a> -> FsCheck.Gen<'b> -> FsCheck.Gen<'c> -> FsCheck.Gen<'d> -> FsCheck.Gen<'e> -> FsCheck.Gen<'f> -> FsCheck.Gen<'g>
  ///<summary>
  /// Generates non-empty lists of random lengths between one and size.
  val nonEmptyListOf: gen: FsCheck.Gen<'T> -> FsCheck.Gen<'T list>
  ///<summary>
  ///Build a generator that generates a value from one of the generators in the given non-empty seq, with
  ///equal probability.
  val oneof: gens: FsCheck.Gen<'T> seq -> FsCheck.Gen<'T>
  ///<summary>
  ///Generates option values that are 'None' 1/8 of the time.
  val optionOf: g: FsCheck.Gen<'T> -> FsCheck.Gen<'T option>
  ///<summary>
  ///Applies the given chooser function to successive values generated by the given generator, 
  ///returning the first result where the function returns Some(x). Contrary to tryPick, this function 
  ///keeps re-trying by increasing the size of the original generator ad infinitum. Make sure there is 
  ///a high probability that the chooser function returns Some for some values.
  val pick: chooser: ('T -> 'U option) -> generator: FsCheck.Gen<'T> -> FsCheck.Gen<'U>
  ///<summary>
  /// Generates random arrays of given length where the sum of
  /// all elements equals the given sum.
  val piles: length: int -> sum: int -> FsCheck.Gen<int array>
  ///<summary>
  /// Override the current size of the test. resize n g invokes generator g with size parameter n.
  val resize: newSize: int -> FsCheck.Gen<'T> -> FsCheck.Gen<'T>
  ///<summary>
  /// Generates a given number of values with a new seed and a size of 50.
  val sample: nbSamples: int -> gen: FsCheck.Gen<'T> -> 'T array
  ///<summary>
  /// Generates n values of the given size and starting with the given seed.
  val sampleWithSeed: seed: FsCheck.Rnd -> size: int -> nbSamples: int -> FsCheck.Gen<'T> -> 'T array
  ///<summary>
  /// Generates a given number of values with a new seed and a given size.
  val sampleWithSize: size: int -> nbSamples: int -> gen: FsCheck.Gen<'T> -> 'T array
  ///<summary>
  /// Modify a size using the given function before passing it to the given Gen.
  val scaleSize: f: (int -> int) -> g: FsCheck.Gen<'T> -> FsCheck.Gen<'T>
  ///<summary>
  /// Sequence the given array of generators into a generator of an array.
  val sequenceToArray: source: FsCheck.Gen<'T> seq -> FsCheck.Gen<'T array>
  ///<summary>
  /// Sequence the given enumerable of generators into a generator of a list.
  val sequenceToList: source: FsCheck.Gen<'T> seq -> FsCheck.Gen<'T list>
  ///<summary>
  /// Sequence the given seq of generators into a generator of a seq.
  /// Each seq generated by the resulting generator can be infinite, if the source seq is infinite.
  val sequenceToSeq: source: FsCheck.Gen<'T> seq -> FsCheck.Gen<'T seq>
  ///<summary>
  ///Generates random permutations of the given sequence.
  val shuffle: xs: 'T seq -> FsCheck.Gen<'T array>
  ///<summary>
  /// Obtain the current size. sized g calls g, passing it the current size as a parameter.
  val sized: gen: (int -> FsCheck.Gen<'T>) -> FsCheck.Gen<'T>
  ///<summary>
  /// Generates sublists of the given seq. For a given list of length n,
  /// each sublist has between 0 and n elements, and the order of the 
  /// elements is the same as in the given seq.
  val subListOf: lst: 'T seq -> FsCheck.Gen<'T list>
  ///<summary>
  ///Build a generator that generates a 3-tuple of the values generated by the given generator.
  val three: g: FsCheck.Gen<'T> -> FsCheck.Gen<'T * 'T * 'T>
  ///<summary>
  ///Tries to generate a value that satisfies a predicate. This function 'gives up' by generating None
  ///if the given original generator did not generate any values that satisfied the predicate, after trying to
  ///get values by increasing its size.
  ///
  ///The `tryFilter` function is an alias for the `tryWhere` function. These two functions are identical, but co-exist
  ///so that you can choose the word that makes your code most readable in your given context.
  val tryFilter: predicate: ('T -> bool) -> generator: FsCheck.Gen<'T> -> FsCheck.Gen<'T option>
  ///<summary>
  ///Tries to apply the given chooser function to successive values generated by the given generator, 
  ///returning the first result where the function returns Some(x). This function 'gives up' by generating None
  ///if the given original generator did not generate any values for which the chooser function returned Some(x),
  ///after trying to get values by increasing its size.
  val tryPick: chooser: ('T -> 'U option) -> generator: FsCheck.Gen<'T> -> FsCheck.Gen<'U option>
  ///<summary>
  ///Tries to generate a value that satisfies a predicate. This function 'gives up' by generating None
  ///if the given original generator did not generate any values that satisfied the predicate, after trying to
  ///get values by increasing its size.
  ///
  ///The `tryWhere` function is also aliased as `tryFilter`. These two functions are identical, but co-exist
  ///so that you can choose the word that makes your code most readable in your given context.
  val tryWhere: predicate: ('T -> bool) -> generator: FsCheck.Gen<'T> -> FsCheck.Gen<'T option>
  ///<summary>
  ///Build a generator that generates a 2-tuple of the values generated by the given generator.
  val two: g: FsCheck.Gen<'T> -> FsCheck.Gen<'T * 'T>
  ///<summary>
  ///Generates a value that satisfies a predicate. Contrary to tryWhere, this function keeps re-trying
  ///by increasing the size of the original generator ad infinitum.  Make sure there is a high probability that 
  ///the predicate is satisfied.
  ///
  ///The `where` function is also aliased as `filter`. These two functions are identical, but co-exist
  ///so that you can choose the word that makes your code most readable in your given context.
  val where: predicate: ('T -> bool) -> generator: FsCheck.Gen<'T> -> FsCheck.Gen<'T>
  ///<summary>
  ///Combine two generators into a generator of pairs.
  val zip: f: FsCheck.Gen<'T1> -> g: FsCheck.Gen<'T2> -> FsCheck.Gen<'T1 * 'T2>
  ///<summary>
  ///Combine three generators into a generator of 3-tuples.
  val zip3: f: FsCheck.Gen<'T1> -> g: FsCheck.Gen<'T2> -> h: FsCheck.Gen<'T3> -> FsCheck.Gen<'T1 * 'T2 * 'T3>

```

### FsCheck.FSharp.GenOperators

```fsharp
namespace FsCheck.FSharp
[<AutoOpen>]
module GenOperators =
  val inline (<!>) : f: ('T -> 'U) -> gen: FsCheck.Gen<'T> -> FsCheck.Gen<'U>
  val inline (<*>) : f: FsCheck.Gen<('T -> 'U)> -> gen: FsCheck.Gen<'T> -> FsCheck.Gen<'U>
  val inline (>>=) : gen: FsCheck.Gen<'T> -> f: ('T -> FsCheck.Gen<'U>) -> FsCheck.Gen<'U>

```

### FsCheck.Outcome

```fsharp
namespace FsCheck
[<NoComparison; RequireQualifiedAccess>]
type Outcome =
  | Failed of exn
  | Passed
  | Rejected
```

### FsCheck.Result

```fsharp
namespace FsCheck
///<summary>
///The result of one execution of a property.
[<NoComparison>]
type Result =
  {
    Outcome: Outcome
    Stamp: string list
    Labels: Set<string>
    Arguments: obj list
  }
```

### FsCheck.ResultContainer

```fsharp
namespace FsCheck
[<NoComparison>]
type ResultContainer =
  | Value of Result
  | Future of System.Threading.Tasks.Task<Result>
  static member (&&&) : l: ResultContainer * r: ResultContainer -> ResultContainer
  static member (|||) : l: ResultContainer * r: ResultContainer -> ResultContainer
```

### FsCheck.Property

```fsharp
namespace FsCheck
///<summary>
///A Property can be checked by FsCheck.
[<NoEquality; NoComparison>]
type Property =
  private | Property of (IArbMap -> Gen<Internals.Shrink<ResultContainer>>)
```

### FsCheck.IArbMap

```fsharp
namespace FsCheck
///<summary>
/// Maps types to Arbitrary instances for that type.
/// Once constructed, the map is immutable.
type IArbMap =
  abstract ArbFor: unit -> Arbitrary<'T>
  abstract ArbFor: System.Type -> Arbitrary<obj>
  abstract MergeFactory: System.Func<'a,Arbitrary<'b>> -> IArbMap

```

### FsCheck.Arbitrary

```fsharp
namespace FsCheck
[<AbstractClass>]
type Arbitrary<'T> =
  interface IArbitrary
  new: unit -> Arbitrary<'T>
  ///<summary>
  ///Returns a sequence of the immediate shrinks of the given value. The immediate shrinks should not include
  ///doubles or the given value itself. The default implementation returns the empty sequence (i.e. no shrinking).
  abstract Shrinker: 'T -> 'T seq
  override Shrinker: 'T -> 'T seq
  ///<summary>
  ///Returns a generator for 'a.
  abstract Generator: Gen<'T>

```

### FsCheck.NegativeInt

```fsharp
namespace FsCheck
///<summary>
///Represents an int &lt; 0
type NegativeInt =
  | NegativeInt of int
  static member op_Explicit: NegativeInt -> int
  override ToString: unit -> string
  member Get: int

```

### FsCheck.NonNegativeInt

```fsharp
namespace FsCheck
///<summary>
///Represents an int &gt;= 0
type NonNegativeInt =
  | NonNegativeInt of int
  static member op_Explicit: NonNegativeInt -> int
  override ToString: unit -> string
  member Get: int

```

### FsCheck.PositiveInt

```fsharp
namespace FsCheck
///<summary>
///Represents an int &gt; 0
type PositiveInt =
  | PositiveInt of int
  static member op_Explicit: PositiveInt -> int
  override ToString: unit -> string
  member Get: int

```

### FsCheck.NonZeroInt

```fsharp
namespace FsCheck
///<summary>
///Represents an int &lt;&gt; 0
type NonZeroInt =
  | NonZeroInt of int
  static member op_Explicit: NonZeroInt -> int
  override ToString: unit -> string
  member Get: int

```

### FsCheck.NormalFloat

```fsharp
namespace FsCheck
///<summary>
///Represents a float that is not NaN or Infinity.
type NormalFloat =
  | NormalFloat of float
  static member op_Explicit: NormalFloat -> float
  override ToString: unit -> string
  member Get: float

```

### FsCheck.NonEmptyString

```fsharp
namespace FsCheck
///<summary>
///Represents a string that is not null or empty, and does not contain any null characters ('\000')
type NonEmptyString =
  | NonEmptyString of string
  override ToString: unit -> string
  member Get: string

```

### FsCheck.StringNoNullChar

```fsharp
namespace FsCheck
///<summary>
///Represents a string that does not contain null characters ('\000')
type StringNoNullChar =
  | StringNoNullChar of string
  override ToString: unit -> string
  member Get: string

```

### FsCheck.NonWhiteSpaceString

```fsharp
namespace FsCheck
type NonWhiteSpaceString =
  | NonWhiteSpaceString of string
  override ToString: unit -> string
  member Get: string

```

### FsCheck.XmlEncodedString

```fsharp
namespace FsCheck
///<summary>
///Represents a string that can be serializable as a XML value.
type XmlEncodedString =
  | XmlEncodedString of string
  override ToString: unit -> string
  member Get: string

```

### FsCheck.UnicodeChar

```fsharp
namespace FsCheck
///<summary>
///Represents a unicode char.
type UnicodeChar =
  | UnicodeChar of char
  static member op_Explicit: source: UnicodeChar -> char
  override ToString: unit -> string
  member Get: char

```

### FsCheck.UnicodeString

```fsharp
namespace FsCheck
///<summary>
///Represents a string that can contain unicode characters.
type UnicodeString =
  | UnicodeString of string
  override ToString: unit -> string
  member Get: string

```

### FsCheck.Interval

```fsharp
namespace FsCheck
///<summary>
///Represents an integer interval.
type Interval =
  | Interval of int * int
  member Left: int
  member Right: int

```

### FsCheck.IntWithMinMax

```fsharp
namespace FsCheck
///<summary>
///Represents an int that can include int.MinValue and int.MaxValue.
type IntWithMinMax =
  | IntWithMinMax of int
  static member op_Explicit: IntWithMinMax -> int
  override ToString: unit -> string
  member Get: int

```

### FsCheck.NonEmptySet

```fsharp
namespace FsCheck
///<summary>
///Represents a non-empty Set.
type NonEmptySet<'T when 'T: comparison> =
  | NonEmptySet of Set<'T>
  interface System.Collections.Generic.IEnumerable<'T>
  member Get: Set<'T>

```

### FsCheck.NonEmptyArray

```fsharp
namespace FsCheck
///<summary>
///Represents a non-empty array.
type NonEmptyArray<'T> =
  | NonEmptyArray of 'T array
  interface System.Collections.Generic.IEnumerable<'T>
  member Get: 'T array

```

### FsCheck.FixedLengthArray

```fsharp
namespace FsCheck
///<summary>
///Represents an array whose length does not change when shrinking.
type FixedLengthArray<'T> =
  | FixedLengthArray of 'T array
  interface System.Collections.Generic.IEnumerable<'T>
  member Get: 'T array

```

### FsCheck.NonNull

```fsharp
namespace FsCheck
///<summary>
///Wrap a type in NonNull to prevent null being generated for the wrapped type.
type NonNull<'a when 'a: null> =
  | NonNull of 'a
  member Get: 'a

```

### FsCheck.NullableRef

```fsharp
namespace FsCheck
///<summary>
///Wrap a reference type to generate null values as well as values of the wrapped type.
type NullableRef<'a when 'a: null> =
  | NullableRef of 'a
  member Value: 'a

```

### FsCheck.ThrowingFunction

```fsharp
namespace FsCheck
[<NoEquality; NoComparison>]
type ThrowingFunction<'a,'b> =
  | ThrowingFunction of ('a -> 'b)
  member Get: ('a -> 'b)

```

### FsCheck.Function

```fsharp
namespace FsCheck
///<summary>
///A function (F# function) that can be displayed and shrunk.
[<StructuredFormatDisplay ("{StructuredDisplayAsTable}"); NoEquality; NoComparison>]
type Function<'a,'b when 'a: comparison> =
  | F of ('a * 'b) list ref * ('a -> 'b)
  static member From<'a,'b when 'a: comparison> : f: ('a0 -> 'b1) -> Function<'a0,'b1> when 'a0: comparison
  override ToString: unit -> string
  member StructuredDisplayAsTable: string
  member Table: ('a * 'b) list
  member Value: ('a -> 'b)

```

### FsCheck.DoNotShrink

```fsharp
namespace FsCheck
///<summary>
///Use the generator for 'a, but don't shrink.
type DoNotShrink<'a> = | DoNotShrink of 'a

```

### FsCheck.DoNotSize

```fsharp
namespace FsCheck
///<summary>
///Whereas most types are restricted by a size that grows
///as the test gets further, by applying this type the underlying
///type will ignore this size and always generate from the full range.
///Note that this only makes a difference for types that have a range -
///currently integer types, TimeSpan and Decimal have DoNotSize Arbitrary instances.
///This is typically (and at least currently) only applicable for value types
///that are comparable, hence the type constraints.
type DoNotSize<'a when 'a: struct and 'a: comparison> =
  | DoNotSize of 'a
  static member Unwrap: DoNotSize<'a> -> 'a

```

### FsCheck.IPv4Address

```fsharp
namespace FsCheck
[<NoComparison>]
type IPv4Address = | IPv4Address of System.Net.IPAddress

```

### FsCheck.IPv6Address

```fsharp
namespace FsCheck
[<NoComparison>]
type IPv6Address = | IPv6Address of System.Net.IPAddress

```

### FsCheck.HostName

```fsharp
namespace FsCheck
type HostName =
  | HostName of string
  override ToString: unit -> string

```

### FsCheck.Gen

```fsharp
namespace FsCheck
///<summary>
/// Generator of a random value, based on a size parameter and a randomly generated int.
[<NoEquality; NoComparison>]
type Gen<'T> =
  private | Gen of (int -> Rnd -> struct ('T * Rnd))
  interface IGen

```

### FsCheck.Rnd

```fsharp
namespace FsCheck
[<Struct>]
type Rnd =
  ///<summary>
  /// Create a new random number generator with the given seed and gamma.
  /// Useful to faithfully reproduce a sequence or part of it. gamma must be odd,
  /// or this throws invalid argument exception. For good pseudo-random properties,
  /// please only use seeds and gamma that were generated as part of a sequence
  /// started with the default create function.
  new: seed: uint64 * gamma: uint64 -> Rnd
  ///<summary>
  /// Create a new Rnd value with the specified seed value and the 'golden' gamma.
  new: seed: uint64 -> Rnd
  ///<summary>
  /// Seed value for the random number generator.
  val Seed: uint64
  ///<summary>
  /// An odd integer
  val Gamma: uint64
  override ToString: unit -> string

```
