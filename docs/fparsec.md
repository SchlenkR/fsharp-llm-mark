# FParsec 1.1.1

Source: https://github.com/stephan-tolksdorf/fparsec at 1.1.1. License: CC BY-NC 3.0, Stephan Tolksdorf.

## Guide

# 4 Tutorial

This tutorial introduces you to the basic concepts of FParsec. Our goal is to give you an intuition for how you can build parser applications
using the FParsec library. We will only cover the basic ideas and only cursorily explore FParsec’s API, but hopefully we will cover enough ground
to enable you to further explore FParsec with the help of the user’s guide, the API reference and the sample parsers in the Samples folder.

*A Japanese translation of this tutorial by Gab_km is available here.*
*A Russian translation of this tutorial by Dmitry Vlasov is
available here.*

Contents

| 1 | Preliminaries |
| --- | --- |
| 2 | Parsing a single float |
| 3 | Parsing a float between brackets |
| 4 | Abstracting parsers |
| 5 | Parsing a list of floats |
| 6 | Handling whitespace |
| 7 | Parsing string data |
| 8 | Sequentially applying parsers |
| 9 | Parsing alternatives |
| 10 | F#’s value restriction |
| 11 | Parsing JSON |
| 12 | What now? |

## 4.1 Preliminaries

FParsec is built as two DLLs: FParsec.dll and FParsecCS.dll. To use FParsec in your project, you
can either let NuGet install one of the NuGet
packages, or you can build the two FParsec DLLs from source. The easiest way to build FParsec from source is using the Visual Studio
solution files in the Build/VS11 folder of the source code package. Any project that uses FParsec has to reference
both DLLs. See Download and Installation for more details.

All FParsec types and modules are declared in the `FParsec` namespace. This namespace contains
some basic classes (such as `CharStream`
and `Reply`) and four F# modules, namely

-
`Primitives`, containing basic type definitions and
parser combinators,

-
`CharParsers`, containing parsers for chars, strings
and numbers, and functions for applying parsers to input streams,

-
`Error`, containing types and helper
functions for creating, processing and formatting parser error messages,

-
`StaticMapping`, containing functions for
compiling static key‐value mappings into optimized functions.

All code snippets in this tutorial assume that you’ve opened the `FParsec` namespace:

```fsharp
open FParsec
```

Opening the `FParsec` namespace also automatically opens the `Primitives`, `CharParsers` and `Error`
modules.

Note

All code snippets in this tutorial are contained in the Samples/Tutorial project. Having this project open while
reading the tutorial can be quite helpful. For example, you can hover the mouse over an identifier to get an Intellisense popup with the
inferred type. And if you’re curious how a library function is implemented, you can click the Go to definition context
menu option to view its source code.

## 4.2 Parsing a single float

Parsing input with FParsec involves two steps:

- building a parser and

- applying the parser to the input.

Let’s start with a simple example: parsing a single floating‐point number in a string.

In this case the first step, building the parser, is trivial, because the `CharParsers` module already comes with a built‐in float parser:

```fsharp
val pfloat: Parser<float,'u>
```

The generic type `Parser<'Result,'UserState>` is the type of all parsers in FParsec. If you follow the hyperlink into the reference, you’ll see that `Parser` is a type abbreviation for a
function type. However, at this point we don’t need to go into the details of the `Parser` type. It’s enough to note that the first type argument
represents the type of the parser result. Thus, in the case of `pfloat` the type tells us that if the parser succeeds it returns a floating‐point number of type `float`. We won’t use a “user state” in this tutorial, so you can just ignore the
second type argument for the time being.

To apply the `pfloat` parser to a
string, we can use the `run` function
from the `CharParsers` module:

```fsharp
val run: Parser<'Result, unit> -> string -> ParserResult<'Result,unit>
```

`run` is the simplest function out of several provided by the `CharParsers` module for running parsers on input. Other functions allow you,
for example, to run parsers directly on the contents of a file or a `System.IO.Stream`.

`run` applies the parser passed as the
first argument to the string passed as the second argument and returns the return value of the parser in form of a `ParserResult` value. The `ParserResult` type is a discriminated union type with
the two cases: `Success` and `Failure`. In case the parser succeeds, the
`ParserResult` value contains
the result value, otherwise it contains an error message.

To simplify testing we write a little helper function that prints the result value or error message:

```fsharp
let test p str =
    match run p str with
    | Success(result, _, _)   -> printfn "Success: %A" result
    | Failure(errorMsg, _, _) -> printfn "Failure: %s" errorMsg
```

With this helper function in place, we can test `pfloat` by executing

```fsharp
test pfloat "1.25"
```

which produces the output

```fsharp
Success: 1.25
```

Testing `pfloat` with a number literal
that has an invalid exponent

```fsharp
test pfloat "1.25E 3"
```

yields the error message

```fsharp
Failure: Error in Ln: 1 Col: 6
1.25E 3
     ^
Expecting: decimal digit
```

## 4.3 Parsing a float between brackets

Implementing parsers with FParsec typically means combining higher‐level parsers from lower‐level ones. You start with the parser primitives
provided by the library and then successively combine these into higher‐level parsers until you finally have a single parser for the complete
input.

In the following sections we will illustrate this approach by discussing various sample parsers that build on each other. In this section we
will begin with a very simple parser for a floating‐point number between brackets:

```fsharp
let str s = pstring s
let floatBetweenBrackets = str "[" >>. pfloat .>> str "]"
```

Note

If you’re trying to compile this or another code snippet and you get a compiler error mentioning F#’s “value restriction”,
please see section 4.10.

The definition of `str` and `floatBetweenBrackets` involves three library functions that we haven’t yet introduced: `pstring`, `>>.` and `.>>`.

The function

```fsharp
val pstring: string -> Parser<string,'u>
```

takes a string as the argument and returns a parser for that string. When this parser is applied to an input stream it checks whether the
following chars in the input stream match the given string. If the chars match the complete string, the parser consumes them, i.e. skips over
them. Otherwise it fails without consuming any input. When the parser succeeds, it also returns the given string as the parser result, but since
the string is a constant, you’ll rarely make use of the result.

The `pstring` function isn’t named
`string` because otherwise it would hide the built‐in F# function `string`. In general, parser names in FParsec that would otherwise conflict with built‐in F# function names are prefixed
by a single p char. `pfloat` is
another example for this naming convention.

To save a few keystrokes we abbreviate `pstring` as `str`. So, for instance, `str "["` is a parser that skips over the char
`'['`.

The binary operators `>>.`
and `.>>` have the following
types:

```fsharp
val (>>.): Parser<'a,'u> -> Parser<'b,'u> -> Parser<'b,'u>
val (.>>): Parser<'a,'u> -> Parser<'b,'u> -> Parser<'a,'u>
```

As you can see from these signatures, both operators are parser combinators that construct a new parser from the two argument parsers. The
parser `p1 >>. p2` parses `p1` and `p2` in sequence and returns the result of `p2`.
The parser `p1 .>> p2` also parses `p1` and `p2` in sequence, but it returns the result of `p1` instead of `p2`. In each case the point points to the side of the
parser whose result is returned. By combining both operators in `p1 >>. p2 .>> p3` we obtain a parser
that parses `p1`, `p2` and `p3` in sequence and returns the result from `p2`.

Note

With the somewhat imprecise wording “parses `p1` and `p2` in sequence” we actually mean: The parser `p1` is
applied to the input and if `p1` succeeds then `p2` is applied to the remaining input; in case any of the two element parsers fails, the aggregate parser immediately
propagates the error message.

In the documentation for FParsec we often use expressions such as “parses `p`” or “parses an occurrence of `p`” instead
of the technically more accurate “applies the parser `p` to the remaining input and
if `p` succeeds …”, hoping that the exact meaning is obvious from the context.

The following tests show that `floatBetweenBrackets` parses valid input as expected and
produces informative error messages when it encounters invalid input:

```fsharp
> test floatBetweenBrackets "[1.0]";;
Success: 1.0

> test floatBetweenBrackets "[]";;
Failure: Error in Ln: 1 Col: 2
[]
 ^
Expecting: floating-point number

> test floatBetweenBrackets "[1.0";;
Failure: Error in Ln: 1 Col: 5
[1.0
    ^
Note: The error occurred at the end of the input stream.
Expecting: ']'
```

## 4.4 Abstracting parsers

One of FParsec’s greatest strengths is the ease with which you can define your own parser abstractions.

Take for instance the `floatBetweenBrackets` from the previous section. If you intend to also
parse other elements between strings, you could define your own specialized combinator for this purpose:

```fsharp
let betweenStrings s1 s2 p = str s1 >>. p .>> str s2
```

You could then define `floatInBrackets` and other parsers with the help of this combinator:

```fsharp
let floatBetweenBrackets = pfloat |> betweenStrings "[" "]"
let floatBetweenDoubleBrackets = pfloat |> betweenStrings "[[" "]]"
```

Note

In case you’re new to F#:
`pfloat |> betweenStrings "[" "]"`
is just another way to write `betweenStrings "[" "]" pfloat`.

Once you notice that you frequently need to apply a parser between two others, you could go a step further and factor `betweenStrings` as follows:

```fsharp
let between pBegin pEnd p  = pBegin >>. p .>> pEnd
let betweenStrings s1 s2 p = p |> between (str s1) (str s2)
```

Actually, you don’t need to define `between`, because this is already a built‐in FParsec combinator.

These are all trivial examples, of course. But since FParsec is merely an F# library and not some external parser generator tool, there are no
limits to the abstractions you can define. You can write functions that take whatever input you need, do some arbitrarily complex computations
on the input and then return a special purpose parser or parser combinator.

For example, you could write a function that takes a regular‐expression pattern as the input and returns a `Parser` for parsing input conforming to that pattern. This
function could use another parser to parse the pattern into an AST and then compile this AST into a special‐purpose parser function.
Alternatively, it could construct a .NET regular expression from the pattern and then return a parser function that uses FParsec’s `CharStream` API to directly apply the regex to
the input stream (which is what the built‐in `regex` parser actually does).

Another example are extensible parser applications. By storing parser functions in dictionaries or other data structures and defining an
appropriate extension protocol, you could allow plugins to dynamically register new parsers or modify existing ones.

The possibilities are really endless. But before you can fully exploit these possibilities, you first need to be familiar with the fundamentals
of FParsec.

## 4.5 Parsing a list of floats

We’ve already spent three sections on discussing how to parse a single floating‐point number, so it’s about time we try something more
ambitious: parsing a list of floating‐point numbers.

Let us first assume that we need to parse a sequence of floating‐point numbers in brackets, i.e. text in the following EBNF format: `("[" float "]")*`. Valid input strings in this format are for example: `""`, `"[1.0]"`, `"[2][3][4]"`.

Since we already have a parser for a float between brackets, we only need a way to repeatedly apply this parser to parse a sequence. This is
what the `many` combinator is for:

```fsharp
val many: Parser<'a,'u> -> Parser<'a list,'u>
```

The parser `many p` repeatedly applies the parser `p` until `p` fails, i.e. it “greedily” parses as many occurrences of `p` as possible. The results of `p` are returned as a list in the order
of occurrence.

Some simple tests show that `many floatInBrackets` works as expected:

```fsharp
> test (many floatBetweenBrackets) "";;
Success: []
> test (many floatBetweenBrackets) "[1.0]";;
Success: [1.0]
> test (many floatBetweenBrackets) "[2][3][4]";;
Success: [2.0; 3.0; 4.0]
```

If `floatBetweenBrackets` fails *after consuming input*, then the combined parser fails
too:

```fsharp
> test (many floatBetweenBrackets) "[1][2.0E]";;
Failure: Error in Ln: 1 Col: 9
[1][2.0E]
        ^
Expecting: decimal digit
```

Note that `many` also succeeds for an
empty sequence. If you want to require at least one element, you can use `many1` instead:

```fsharp
> test (many1 floatBetweenBrackets) "(1)";;
Failure: Error in Ln: 1 Col: 1
(1)
^
Expecting: '['
```

Tip

If you’d prefer the last error message to be worded in terms of the higher level `floatBetweenBrackets` parser instead of the lower level `str "["` parser, you could use the `<?>` operator as in the following example:

```fsharp
> test (many1 (floatBetweenBrackets <?> "float between brackets")) "(1)";;
Failure: Error in Ln: 1 Col: 1
(1)
^
Expecting: float between brackets
```

Please see section 5.8 of the user’s guide to learn more about customizing error
messages.

If you just want to skip over a sequence and don’t need the list of parser results, you could use the optimized combinators `skipMany` or `skipMany1` instead of `many` and `many1`.

Another frequently used combinator for parsing sequences is `sepBy`:

```fsharp
val sepBy: Parser<'a,'u> -> Parser<'b,'u> -> Parser<'a list, 'u>
```

`sepBy` takes an “element”
parser and a “separator” parser as the arguments and returns a parser for a list of elements separated by separators. In EBNF
notation `sepBy p pSep` could be written as `(p (pSep p)*)?`. Similar to `many`, there are several variants of `sepBy`.

With the help of `sepBy` we can parse a
more readable list format, where floating‐point numbers are separated by a comma:

```fsharp
floatList: "[" (float ("," float)*)? "]"
```

Valid input strings in this format are for example: `"[]"`, `"[1.0]"`, `"[2,3,4]"`.

The straightforward implementation of this format is

```fsharp
let floatList = str "[" >>. sepBy pfloat (str ",") .>> str "]"
```

Testing `floatList` with valid test strings yields the expected result:

```fsharp
> test floatList "[]";;
Success: []
> test floatList "[1.0]";;
Success: [1.0]
> test floatList "[4,5,6]";;
Success: [4.0; 5.0; 6.0]
```

Testing with invalid input shows that `floatList` produces helpful error messages:

```fsharp
> test floatList "[1.0,]";;
Failure: Error in Ln: 1 Col: 6
[1.0,]
     ^
Expecting: floating-point number

> test floatList "[1.0,2.0";;
Failure: Error in Ln: 1 Col: 9
[1.0,2.0
        ^
Note: The error occurred at the end of the input stream.
Expecting: ',' or ']'
```

## 4.6 Handling whitespace

FParsec treats whitespace (spaces, tabs, newlines, etc) just as any other input, so our `floatList` parser can’t yet deal with whitespace:

```fsharp
> test floatBetweenBrackets "[1.0, 2.0]";;
Failure: Error in Ln: 1 Col: 5
[1.0, 2.0]
    ^
Expecting: ']'
```

If we want the parser to ignore whitespace, we need to make this explicit in the parser definition.

First, we need to define what we want to accept as whitespace. For simplicity we will just use the built‐in `spaces` parser, which skips over any (possibly empty)
sequence of `' '`, `'\t'`, `'\r'` or `'\n'` chars.

```fsharp
let ws = spaces
```

Next, we need to insert the `ws` parser at every point where we want to ignore whitespace. In
general it’s best to skip whitespace *after* one parses elements, i.e. skip trailing instead of leading whitespace, because that reduces
the need for backtracking (which will be explained below). Hence, we insert `ws` at two places
to skip over any whitespace after brackets or numbers:

```fsharp
let str_ws s = pstring s .>> ws
let float_ws = pfloat .>> ws
let numberList = str_ws "[" >>. sepBy float_ws (str_ws ",") .>> str_ws "]"
```

A simple test shows that `numberList` ignores whitespace:

```fsharp
> test numberList @"[ 1 ,
                          2 ] ";;
Success: [1.0; 2.0]
```

If we introduce an error on the second line, we see that `FParsec` automatically keeps track
of the line count:

```fsharp
> test numberList @"[ 1,
                         2; 3]";;

Failure: Error in Ln: 2 Col: 27
                         2; 3]
                          ^
Expecting: ',' or ']'
```

Our `numberList` parser still doesn’t skip leading whitespace, because that’s not necessary
when we put it together with other parsers that skip all trailing whitespace. If we wanted to parse a whole input stream with only a list of
floating‐point numbers, we could use the following parser:

```fsharp
let numberListFile = ws >>. numberList .>> eof
```

The end‐of‐file parser `eof` will
generate an error if the end of the stream hasn’t been reached. This is useful for making sure that the complete input gets consumed. Without
the `eof` parser the following test
wouldn’t produce an error:

```fsharp
> test numberListFile " [1, 2, 3] [4]";;
Failure: Error in Ln: 1 Col: 12
 [1, 2, 3] [4]
           ^
Expecting: end of input
```

## 4.7 Parsing string data

FParsec contains various built‐in parsers for chars, strings, numbers and whitespace. In this section we will introduce a few of the char and
string parsers. For an overview of all available parsers please refer to the parser overview in the
reference.

You’ve already seen several applications of the `pstring` parser (abbreviated as `str`), which simply skips over a
constant string in the input. When the `pstring` parser succeeds, it also returns the skipped string as the parser result. The following example
demonstrates this:

```fsharp
> test (many (str "a" <|> str "b")) "abba";;
Success: ["a"; "b"; "b"; "a"]
```

In this example we also used the `<|>` combinator to combine two alternative parsers. We’ll discuss this combinator in more detail below.

Note

We refer to both `pstring` and
`pstring "a"` as “parsers”. Strictly speaking, `pstring` is function taking a string argument and
returning a `Parser`, but it’s more
convenient to just refer to it as a (parametric) parser.

When you don’t need the result of the `pstring` parser, you can alternatively use the `skipString`
parser, which returns the `unit` value `()`
instead of the argument string. In this case it doesn’t make any difference to performance whether you use `pstring` or `skipString`, since the returned string is a constant. However, for most other built‐in parsers and combinators you
should prefer the variants with the “skip” name prefix when you don’t need the parser result values, because these will generally
be faster. If you look at the parser overview, you’ll see “skip” variants for many of
the built‐in parsers and combinators.

If you want to parse a case insensitive string constant you can use `pstringCI` and `skipStringCI`. For example:

```fsharp
> test (skipStringCI "<float>" >>. pfloat) "<FLOAT>1.0";;
Success: 1.0
```

Frequently one needs to parse string variables whose chars have to satisfy certain criteria. For instance, identifiers in programming languages
often need to start with a letter or underscore and then need to continue with letters, digits or underscores. To parse such an identifier you
could use the following parser:

```fsharp
let identifier =
    let isIdentifierFirstChar c = isLetter c || c = '_'
    let isIdentifierChar c = isLetter c || isDigit c || c = '_'

    many1Satisfy2L isIdentifierFirstChar isIdentifierChar "identifier"
    .>> ws // skips trailing whitespace
```

Here we have used the `many1Satisfy2L` string parser, which is one of several primitives for parsing strings based on char predicates (i.e.
functions that take a char as input and return a boolean value). It parses any sequence of one or more chars (hence the “many1” in
the name) whose first char satisfies the first predicate function and whose remaining chars satisfy the second predicate (hence the
“Satisfy2”). The string label given as the third argument (hence the “L”) is used in error message to describe the
expected input.

The following tests show how this parser works:

```fsharp
> test identifier "_";;
Success: "_"
> test identifier "_test1=";;
Success: "_test1"
> test identifier "1";;
Failure: Error in Ln: 1 Col: 1
1
^
Expecting: identifier
```

Tip

If you want to parse identifiers based on the Unicode XID syntax, consider using the built‐in `identifier` parser.

Many string formats are complicated enough that you need to combine several char and string parser primitives. For example, consider the
following string literal format:

```fsharp
  stringLiteral: '"' (normalChar|escapedChar)* '"'
  normalChar:    any char except '\' and '"'
  escapedChar:   '\\' ('\\'|'"'|'n'|'r'|'t')
```

A straightforward translation of this grammar to FParsec looks like:

```fsharp
let stringLiteral =
    let normalChar = satisfy (fun c -> c <> '\\' && c <> '"')
    let unescape c = match c with
                     | 'n' -> '\n'
                     | 'r' -> '\r'
                     | 't' -> '\t'
                     | c   -> c
    let escapedChar = pstring "\\" >>. (anyOf "\\nrt\"" |>> unescape)
    between (pstring "\"") (pstring "\"")
            (manyChars (normalChar <|> escapedChar))
```

In this example we use several library functions that we haven’t yet introduced:

-
`satisfy` parses any char that
satisfies the given predicate function.

-
`anyOf` parses any char contained in
the argument string.

-
The pipeline combinator `|>>` applies the function on the right side (`unescape`) to
the result of the parser on the left side (`anyOf "\\nrt\""`).

-
The choice combinator `<|>` applies the parser on the right side if the parser on the left side fails, so that `normalChar <|> escapedChar` can parse both normal and escaped chars. (We will discuss this
operator in more detail two sections below.)

-
`manyChars` parses a sequence of
chars with the given char parser and returns it as a string.

Let’s test the `stringLiteral` parser with a few test inputs:

```fsharp
> test stringLiteral "\"abc\"";;
Success: "abc"
> test stringLiteral "\"abc\\\"def\\\\ghi\"";;
Success: "abc"def\ghi"
> test stringLiteral "\"abc\\def\"";;
Failure: Error in Ln: 1 Col: 6
"abc\def"
     ^
Expecting: any char in ‘\nrt"’
```

Instead of parsing the string literal char‐by‐char we could also parse it “snippet‐by‐snippet”:

```fsharp
let stringLiteral2 =
    let normalCharSnippet = many1Satisfy (fun c -> c <> '\\' && c <> '"')
    let escapedChar = pstring "\\" >>. (anyOf "\\nrt\"" |>> function
                                                            | 'n' -> "\n"
                                                            | 'r' -> "\r"
                                                            | 't' -> "\t"
                                                            | c   -> string c)
    between (pstring "\"") (pstring "\"")
            (manyStrings (normalCharSnippet <|> escapedChar))
```

Here we have used the `manyStrings` combinator, which parses a sequence of strings with the given string parser and returns the strings in
concatenated form.

Note

We have to require `normalCharSnippet` to consume at least one char, i.e. use `many1Satisfy` instead of `manySatisfy`. Otherwise `normalCharSnippet` would succeed even if doesn’t consume input, `escapedChar` would never be called and `manyStrings` would eventually throw an exception to
prevent an infinite loop.

Parsing a string chunk‐wise using an optimized parser like `many1Satisfy` is usually a bit faster than parsing it char‐wise using `manyChars` and `satisfy`. In this case we can optimize our parser even a bit
further – once we realize that two normal char snippets must be separated by at least one escaped char:

```fsharp
let stringLiteral3 =
    let normalCharSnippet = manySatisfy (fun c -> c <> '\\' && c <> '"')
    let escapedChar = (* like in stringLiteral2 *)
    between (pstring "\"") (pstring "\"")
            (stringsSepBy normalCharSnippet escapedChar)
```

The `stringsSepBy` combinator
parses a sequence of strings (with the first argument parser) separated by other strings (parsed with the second argument parser). It returns
all parsed strings, including the separator strings, as a single, concatenated string.

Note that `stringLiteral3` uses `manySatisfy` instead of `many1Satisfy` in its `normalCharSnippet` definition, so that it can parse escaped chars that are not separated by normal chars. This can’t
lead to an infinite loop because `escapedChar` can’t succeed without consuming input.

## 4.8 Sequentially applying parsers

Whenever you need to apply multiple parsers in sequence and only need the result of one of them, a suitable combination of `>>.` and `.>>` operators will do the job. However, these
combinators won’t suffice if you need the result of more than one of the involved parsers. In that case you can use the `pipe2`, …, `pipe5` combinators, which apply multiple parsers in sequence
and pass all the individual results to a function that computes the aggregate result.

For instance, with the `pipe2`
combinator

```fsharp
val pipe2: Parser<'a,'u> -> Parser<'b,'u> -> ('a -> b -> 'c) -> Parser<'c,'u>
```

you can construct a parser `pipe2 p1 p2 f` that sequentially applies the two parsers `p1` and `p2` and then returns the result of the
function application `f x1 x2`, where `x1` and `x2` are the results returned by `p1` and `p2`.

In the following example we use `pipe2`
to parse a product of two numbers:

```fsharp
let product = pipe2 float_ws (str_ws "*" >>. float_ws)
                    (fun x y -> x * y)
```

```fsharp
> test product "3 * 5";;
Success: 15.0
```

The `pipe2-5` combinators are particularly useful for constructing AST objects. In the following example we use `pipe3` to parse a string constant definition
into a `StringConstant` object:

```fsharp
type StringConstant = StringConstant of string * string

let stringConstant = pipe3 identifier (str_ws "=") stringLiteral
                           (fun id _ str -> StringConstant(id, str))
```

```fsharp
> test stringConstant "myString = \"stringValue\"";;
Success: StringConstant ("myString","stringValue")
```

If you just want to return the parsed values as a tuple, you can use the predefined `tuple2-5`
parsers. For instance, `tuple2 p1 p2` is equivalent to `pipe2 p1 p2 (fun x1 x2 -> (x1, x2))`.

The `tuple2` parser is also available
under the operator name `.>>.`, so that you can write `p1 .>>. p2` instead of `tuple2 p1 p2`. In the following example we parse a pair of comma separated numbers with this operator:

```fsharp
> test (float_ws .>>. (str_ws "," >>. float_ws)) "123, 456";;
Success: (123.0, 456.0)
```

Hopefully you find the `>>`‐with‐1‐or‐2‐dots‐notation intuitive
by now.

If you need a `pipe` or `tuple` parser with
more than 5 arguments, you can easily construct one using the existing ones. For example, do you have an idea how to define a `pipe7` parser? This footnote gives a possible solution: [1]

## 4.9 Parsing alternatives

In the section on `Parsing string data` we
already shortly introduced the choice combinator `<|>`:

```fsharp
val (<|>): Parser<'a,'u> -> Parser<'a,'u> -> Parser<'a,u>
```

This combinator allows you to support multiple alternative input formats at a given input position. For example, in the above section we used
`<|>` to combine a parser
for unescaped chars and a parser for escaped chars into a parser that supports both: `normalChar <|> escapedChar`.

Another example that shows how `<|>` works is the following parser for boolean variables:

```fsharp
let boolean =     (stringReturn "true"  true)
              <|> (stringReturn "false" false)
```

Here we have also used the `stringReturn` parser, which skips the string constant given as the first argument and, if successful, returns the
value given as the second argument.

Testing the `boolean` parser with some inputs yields:

```fsharp
> test boolean "false";;
Success: false
> test boolean "true";;
Success: true
> test boolean "tru";;
Failure: Error in Ln: 1 Col: 1
tru
^
Expecting: 'false' or 'true'
```

The behaviour of the `<|>`
combinator has two important characteristics:

-
`<|>` only tries the
parser on the right side if the parser on the left side fails. It does *not* implement a longest match rule.

- However, it only tries the right parser if the left parser fails *without consuming input*.

A consequence of the second point is that the following test fails because the parser on the left side of `<|>` consumes whitespace before it fails:

```fsharp
> test ((ws >>. str "a") <|> (ws >>. str "b")) " b";;
Failure: Error in Ln: 1 Col: 2
 b
 ^
Expecting: 'a'
```

Fortunately, we can easily fix this parser by factoring out `ws`:

```fsharp
> test (ws >>. (str "a" <|> str "b")) " b";;
Success: "b"
```

If you’re curious why `<|>` behaves this way and how you can handle situations where you need `<|>` to try the alternative parser even if the
first parser fails after consuming input, please see section 5.6 and section 5.7 in the user’s guide.

If you want to try more than two alternative parsers, you can chain multiple `<|>` operators, like in `p1 <|> p2 <|> p3 <|> ...`, or you can use the `choice` combinator, which accepts a sequence of parsers as the argument, like in `choice [p1; p2; p3; ...]`.

## 4.10 F#’s value restriction

When you start writing your own parsers with FParsec or try to compile some individual code snippets from above, you’ll come across a compiler
issue that often causes some head‐scratching among new users of F# and FParsec: the value restriction. In this section
we’ll explain the value restriction and how you can handle it in your FParsec programs.

Note

If you find the discussion in this section too technical for the moment, just skip to the next section and come back later when you actually
see a compiler message mentioning “value restriction” for the first time.

F#’s value restriction is the reason that the following code snippet does not compile

```fsharp
open FParsec
let p = pstring "test"
```

even though the following snippet compiles without a problem[2]:

```fsharp
open FParsec
let p = pstring "test"
run p "input"
```

The compiler error generated for the first sample is the following:

```fsharp
error FS0030: Value restriction.
The value 'p' has been inferred to have generic type
    val p : Parser<string,'_a>
Either make the arguments to 'p' explicit or,
if you do not intend for it to be generic, add a type annotation.
```

When you work with FParsec you’ll sooner or later see this or similar error messages, in particular if you work with the interactive console
prompt. Fortunately, this kind of error is usually easy to workaround.

The problem with the first snippet above is that the F# compiler infers the `p` value to have
an unresolved generic type, although F# doesn’t permit a generic value in this situation. The return type of the `pstring` function is `Parser<string,'u>`, where the type parameter `'u` represents the type of the `CharStream` user state. Since there is nothing in the first
snippet that constrains this type parameter, the compiler infers the type `Parser<string,'_a>` for the parser value `p`, with `'_a` representing an unresolved type
parameter.

In the second snippet this problem doesn’t occur, because the use of `p` as the first argument
to the `run` function constrains the user
state type. Since `run` only accepts
parsers of type `Parser<'t,unit>`, the
compiler infers the non‐generic type `Parser<string,unit>` for `p`.

This example suggests two ways to handle the value restriction in FParsec programs:

-
Either make sure that the type of a parser value is constrained to a non‐generic type by subsequent uses of this parser value *in the same
compilation unit*,

-
or provide an explicit type annotation to manually constrain the type of the parser value (usually, a few type annotations in key locations are
enough for a whole parser module).

Often it is convenient to define some type abbreviations like the following

```fsharp
type UserState = unit // doesn't have to be unit, of course
type Parser<'t> = Parser<'t, UserState>
```

With such an abbreviation in place, type annotations become as simple as

```fsharp
let p : Parser<_> = pstring "test"
```

Of course, constraining the type of a parser value to a non‐generic type is only a solution if you don’t actually need a generic type. If you do
need a generic value, you’ll have to apply other techniques, as they are for example explained in the F# reference or in a blog entry by Dmitry Lomov. However, FParsec `Parser` values (not parametric parser
functions) are usually only used in the context of a specific parser application with a fixed user state type. In that situation constraining
the type is indeed the appropriate measure to avoid a value restriction error.

## 4.11 Parsing JSON

Now that we have discussed the basics of FParsec we are well prepared to work through a real world parser example: a JSON parser.

JSON (JavaScript Object Notation) is a text‐based data interchange format with a simple and lightweight syntax. You can find descriptions of the
syntax on json.org and in RFC 4626.

In many applications one only has to deal with JSON files describing one particular kind of object. In such a context it sometimes can be
appropriate to write a specialized parser just for that specific kind of JSON file. In this tutorial, however, we will follow a more general
approach. We will implement a parser that can parse any general JSON file into an AST, i.e. an intermediate data structure describing the
contents of the file. Applications can then conveniently query this data structure and extract the information they need. This is an approach
comparable to that of XML parsers which build a data structure describing the document tree of an XML document. The great advantage of this
approach is that the JSON parser itself becomes reusable and the document specific parsing logic can be expressed in the form of simple
functions processing the AST of the JSON document.

The natural way to implement an AST in F# is with the help of a discriminated union type. If you look at the JSON
specification, you can see that a JSON value can be a string, a number, a boolean, null, a comma‐separated list of values in square
brackets, or an object with a sequence of key‐value pairs in curly brackets.

In our parser we will use the following union type to represent JSON values:

```fsharp
type Json = JString of string
          | JNumber of float
          | JBool   of bool
          | JNull
          | JList   of Json list
          | JObject of Map<string, Json>
```

Here we’ve chosen the F# `list` type to represent a sequence of values and the `Map` type to represent a sequence of key‐value pairs, because these types are particularly
convenient to process in F#.[3] Note that the `Json` type is recursive, since both `JList` and
`JObject` values can themselves contain `Json` values. Our parser will have to reflect this recursive structure.

Tip

If you’re new to FParsec and have a little time, it would be a good exercise to try to implement the JSON parser on your own (with the help
of the reference documentation). This tutorial already covered almost everything you need and the JSON grammar is simple enough that this
shouldn’t take too much time. Of course, you can always peek at the implementation below if you get stuck.

We start the actual parser implementation by covering the simple `null` and boolean cases:

```fsharp
let jnull  = stringReturn "null" JNull
let jtrue  = stringReturn "true"  (JBool true)
let jfalse = stringReturn "false" (JBool false)
```

Handling the number case is just as simple, because the JSON number format is based on the typical floating‐point number format used in many
programming languages and hence can be parsed with FParsec’s built‐in `pfloat` parser:

```fsharp
let jnumber = pfloat |>> JNumber
```

(Note that F# allows us to pass the object constructor `JNumber` as a function argument.)

If you compare the precise number format supported by `pfloat` with that in the JSON spec, you’ll see that `pfloat` supports a superset of the JSON format. In contrast
to the JSON format the `pfloat` parser
also recognizes `NaN` and `Infinity` values,
accepts a leading plus sign, accepts leading zeros and even supports the hexadecimal float format of Java and C99. Depending on the context this
behaviour can be considered a feature or a limitation of the parser. For most applications it probably doesn’t matter, and the JSON RFC clearly
states that a JSON parser may support a superset of the JSON syntax. However, if you’d rather only support the exact JSON number format, you can
implement such a float parser rather easily based on the configurable `numberLiteral` parser (just have a look at how this is
currently done in the `pfloat`
source).

The JSON string format takes a little more effort to implement, but we’ve already parsed a similar format with the `stringLiteral` parsers in section 4.7, so we can just adapt one of those parsers for
our purpose:

```fsharp
let str s = pstring s

let stringLiteral =
    let escape =  anyOf "\"\\/bfnrt"
                  |>> function
                      | 'b' -> "\b"
                      | 'f' -> "\u000C"
                      | 'n' -> "\n"
                      | 'r' -> "\r"
                      | 't' -> "\t"
                      | c   -> string c // every other char is mapped to itself

    let unicodeEscape =
    	/// converts a hex char ([0-9a-fA-F]) to its integer number (0-15)
        let hex2int c = (int c &&& 15) + (int c >>> 6)*9

        str "u" >>. pipe4 hex hex hex hex (fun h3 h2 h1 h0 ->
            (hex2int h3)*4096 + (hex2int h2)*256 + (hex2int h1)*16 + hex2int h0
            |> char |> string
        )

    let escapedCharSnippet = str "\\" >>. (escape <|> unicodeEscape)
    let normalCharSnippet  = manySatisfy (fun c -> c <> '"' && c <> '\\')

    between (str "\"") (str "\"")
            (stringsSepBy normalCharSnippet escapedCharSnippet)

let jstring = stringLiteral |>> JString
```

`stringLiteral` parses string literals as a sequence of normal char snippets separated by
escaped char snippets. A normal char snippet is any sequence of chars that does not contain the chars `'"'` and `'\\'`. An escaped char snippet consists of a backslash followed
by any of the chars `'\\'`, `'\"'`, `'/'`,
`'b'`, `'f'`, `'n'`, `'r'`, `'t'`,
or an Unicode escape. An Unicode escape consists of an `'u'` followed by four hex chars representing an UTF‐16 code point.

The grammar rules for JSON lists and objects are recursive, because
any list or object can contain itself any kind of JSON value. Hence, in order to write parsers for the list and object grammar rules, we need a
way to refer to the parser for any kind of JSON value, even though we haven’t yet constructed this parser. Like it is so often in computing, we
can solve this problem by introducing an extra indirection:

```fsharp
let jvalue, jvalueRef = createParserForwardedToRef<Json, unit>()
```

As you might have guessed from the name, `createParserForwardedToRef` creates a parser (`jvalue`) that
forwards all invocations to the parser in a reference cell (`jvalueRef`). Initially, the
reference cell holds a dummy parser, but since the reference cell is mutable, we can later replace the dummy parser with the actual value
parser, once we have finished constructing it.

The JSON RFC sensibly only permits spaces, (horizontal) tabs, line feeds and carriage returns as whitespace characters, which allows us to use
the built‐in `spaces` parser for
parsing whitespace:

```fsharp
let ws = spaces
```

Both JSON lists and objects are syntactically represented as a comma‐separated lists of “elements” between brackets, where
whitespace is allowed before and after any bracket, comma and list element. We can conveniently parse such lists with the following helper
function:

```fsharp
let listBetweenStrings sOpen sClose pElement f =
    between (str sOpen) (str sClose)
            (ws >>. sepBy (pElement .>> ws) (str "," >>. ws) |>> f)
```

This function takes four arguments: an opening string, a closing string, an element parser and a function that is applied to the parsed list of
elements.

With the help of this function we can define the parser for a JSON list as follows:

```fsharp
let jlist   = listBetweenStrings "[" "]" jvalue JList
```

JSON objects are lists of key‐value pairs, so we need a parser for a key‐value pair:

```fsharp
let keyValue = stringLiteral .>>. (ws >>. str ":" >>. ws >>. jvalue)
```

(Remember, the points on both sides of `.>>.` indicate that the results of the two parsers on both sides are returned as a tuple.)

By passing the `keyValue` parser to `listBetweenStrings` we obtain a parser for JSON objects:

```fsharp
let jobject = listBetweenStrings "{" "}" keyValue (Map.ofList >> JObject)
```

Having defined parsers for all the possible kind of JSON values, we can combine the
different cases with a `choice` parser
to obtain the finished parser for JSON values:

```fsharp
do jvalueRef := choice [jobject
                        jlist
                        jstring
                        jnumber
                        jtrue
                        jfalse
                        jnull]
```

The `jvalue` parser doesn’t accept leading or trailing whitespace, so we need to define our
parser for complete JSON documents as follows:

```fsharp
let json = ws >>. jvalue .>> ws .>> eof
```

This parser will try to consume a complete JSON input stream and, if successful, will return a `Json` AST of the input as the parser result

And that’s it, we’re finished with our JSON parser. If you want to try this parser out on some sample input, please take a look at the JSON
project in the Samples folder.

## 4.12 What now?

If this tutorial has whet your appetite for a more in‐depth introduction to FParsec, just head over to the user’s guide. If you can’t wait to write your own parser, then bookmark the parser overview page, maybe take a short look at the example parsers in the Samples folder and just start hacking. You can always consult the user’s guide at a later point should you get stuck
somewhere.

Footnotes:

| [1] | ```fsharp
let pipe7 p1 p2 p3 p4 p5 p6 p7 f =
    pipe4 p1 p2 p3 (tuple4 p4 p5 p6 p7)
          (fun x1 x2 x3 (x4, x5, x6, x7) -> f x1 x2 x3 x4 x5 x6 x7)
``` |
| --- | --- |
| [2] | Assuming you referenced the two FParsec DLLs. |
| [3] | If you need to parse huge sequences and objects, it might be more appropriate to use an array and dictionary for JList and JObject respectively. |

# 5.2 Running parsers on input

While it is not difficult to construct a `CharStream` instance yourself, then apply a parser function to the `CharStream`, then interpret the returned `Reply` value and finally dispose the `CharStream` again, it takes less effort to instead use one of
the several `runParser...` functions from the `CharParsers` module.

Among the `runParser...` functions `run` is the most convenient for simple testing purposes:

```fsharp
val run: Parser<'a, unit> -> string -> ParserResult<'a,unit>
```

`run` applies the parser given as the
first argument to a `CharStream`
constructed from the string argument and then captures the return value as `ParserResult` value. The `ParserResult` type is a simple discriminated union
that is a bit more convenient to interpret than the `Reply` values returned by `Parser` functions.

For example:

```fsharp
> run pint32 "0xff";;
val it : ParserResult<int32,unit> = Success: 255

> run pint32 "0xgf";;
val it : ParserResult<int32,unit> = Failure:
Error in Ln: 1 Col: 3
0xgf
  ^
Expecting: hexadecimal digit
```

The text messages displayed in these examples after the `=` signs are the default string
representations of the returned `ParserResult` values, just like they are printed in the F# Interactive console. The reference documentation describes the two union
cases `Success` and `Failure` of the `ParserResult` type in more detail.

`run` only supports parser functions
with no user state, i.e. with a `unit` user state. If you want to test parsers that depend on a
user state, you will need to use one of the other `runParser...`
functions, e.g. `runParserOnString`. Please see the reference for more details on the `runParser...` functions.

Note that the `runParser...` functions are primarily meant for the
“end‐users” of parsers, i.e. those users that apply an aggregate parser on the content of a complete input stream. This is a
situation different from the one where you implement a `Parser` function yourself. In the latter case you typically work directly with the input `CharStream` and output `Reply` values.

# 5.1 Parser functions

An FParsec parser is a function that reads input from a text stream. When it succeeds, it returns a result value (e.g. a parsed number or an AST node); when it fails, it returns error messages describing what went wrong.

The following type abbreviation from the `Primitives` module defines the basic type of parser function supported throughout the FParsec library:

```fsharp
type Parser<'Result,'UserState> = CharStream<'UserState> -> Reply<'Result>
```

As you can see from this definition, parser functions only accept a single argument: a `CharStream<'UserState>` instance. The `CharStream` class is FParsec’s specialized stream type for
“text” streams, i.e. streams of Unicode chars. A `CharStream` can either be created directly from a string or it can be created from a file path or `System.IO.Stream`. In the latter cases the `CharStream` will take care of decoding the
binary input into UTF‐16 chars, similar to what a `System.IO.StreamReader` does. What separates `CharStream` from the `StreamReader` and similar classes is that it comes with some advanced features that make it especially suitable for
backtracking parser applications.

We will discuss the purpose of the `'UserState` type in more detail in later chapters. For now
it’s enough to note that the user state is a user‐definable component of the `CharStream` state. If you don’t need a user state, you will
normally define `'UserState` to be `unit`.
To save some key strokes and screen real estate, we usually abbreviate `'UserState` as `'u`.

The `Reply<'Result>` value returned from a parser function is a a simple value type container for the
parser result and possible error messages. It contains a status field indicating whether the parser succeeded or not, a field for the result
value (of type `'Result`) and a field with a possibly empty list of error messages. We will
explain these fields in more details in section 5.3.

A very basic example of a parser is the `asciiLower` parser from the `CharParsers` module:

```fsharp
val asciiLower: Parser<char,'u>
```

It parses any lower case ASCII char, i.e. any char in the range `'a'` ‐ `'z'`,
and, if successful, returns the parsed char as part of its reply.

Many predefined parsers expect one or more parameter values as arguments. Take for instance the `skipString` function:

```fsharp
val skipString: string -> Parser<unit,'u>
```

It takes a string as an argument and returns a parser that skips over this (and only this) string in the input.

Note

Implementing parser grammars with FParsec usually means composing parsers for higher‐level grammar rules from parsers for lower‐level rules.
You start with simple parsers for the leaf nodes of your grammar and then work your way up step‐by‐step until you eventually obtain a parser
for the complete grammar. The simple representation of parsers as functions makes this composition particularly easy and allows for a
straightforward and intuitive implementation of the library primitives.

# 5.4 Applying parsers in sequence

Now that we have discussed how `Parser` functions work, we can start explaining how FParsec’s parser combinators work.

In this chapter we will discuss combinators that allow you to apply multiple parsers in sequence, i.e. parse the beginning of the input with the
first parser, then parse the following input with the second parser, and so on.

## 5.4.1 The definition of >>.

The simplest combinators for sequentially applying two parsers are

```fsharp
val (>>.):   Parser<'a,'u> -> Parser<'b,'u> -> Parser<'b,'u>
val (.>>):   Parser<'a,'u> -> Parser<'b,'u> -> Parser<'a,'u>
```

Both operators take two parsers as arguments and return a combined parser that applies the two parsers in sequence. As you can infer from the
type signatures, `p1 >>. p2` returns the result of `p2`
and `p1 .>> p2` the result of `p1`. In each
case the point points to the parser whose result is returned.

In order to explain exactly what it means to apply two parser in sequence, we give a full definition of the `>>.` operator:

```fsharp
let (>>.) (p1: Parser<'a,'u>) (p2: Parser<'b,'u>) =
    fun stream ->
        let reply1 = p1 stream
        if reply1.Status = Ok then
            let stateTag = stream.StateTag
            let mutable reply2 = p2 stream
            if stateTag = stream.StateTag then                        // (1)
                reply2.Error <- mergeErrors reply1.Error reply2.Error // (2)
            reply2
        else // reconstruct error reply with new result type
            Reply(reply1.Status, reply1.Error)
```

The implementation of `p1 >>. p2` should be quite self‐explanatory: First `p1` is applied to the input `stream`. If `p1` succeeds, i.e. if the status of `reply1` is `Ok`, `p2` is applied to stream and the reply of `p2` then becomes the reply
of the combined parser. However, if `p1` fails, its reply is immediately propagated as the
reply of the combined parser. Since `reply1` has type `Reply<'a,'u>` but `p1 >>. p2` needs to return a
`Reply<'b,'u>`, the error reply needs to be
reconstructed with a new result type before it can be returned.

## 5.4.2 Merging error messages

We mentioned earlier that the error messages returned in the `Reply.Error`
field implicitly refer to the state of the `CharStream` at the time the parser returns. In particular the error messages refer to the then current *stream
position*. Since the messages do not contain themselves a separate record of the error position they can only be interpreted together with
the `CharStream` state.

When `p2` does not change the parser state, the error messages from both replies refer to the
state of the `CharStream` as it is when
`p1 >>. p2` returns. Thus, the combinator needs to merge the (immutable) `ErrorMessageList`s from both replies, so that the
returned list contains all the relevant error messages (see the line marked with `(2)`).

In order to check whether the `CharStream` state has changed, the combinator does not compare the full states from before and after `p2` is invoked. Instead it only compares the `StateTag` values (see line `(1)`). This improves performance and — for most
practical purpose — is almost equivalent to comparing the full state, as we will discuss below.

Note

The way `(>>.)` handles errors and
merges error messages is a template for all combinators in FParsec that perform multiple sequential parser invocations.

You may wonder why the error messages get merged even though `p1` succeeded. The somewhat
counterintuitive reason is that parsers can return nonempty error message lists even when they don’t fail. For example, a parser that skips over
the *optional* string `"str"` will
return `Reply(Ok, (), expectedString "str")` if it doesn’t find the string in the input. In this case the error message describes what further input the parser
could have parsed at the current stream position. If subsequently a parser fails at the same position, all error messages for the same position
can be aggregated to give the user as much information as possible about what went wrong and what alternative inputs could have been parsed at
the given position.

The following sample demonstrates the helpful effect of this error handling behaviour:

```fsharp
let str s = pstring s

let oneOrTwoInts =
    str "(" >>. tuple2 pint32 (opt (str "," >>. spaces >>. pint32)) .>> str ")"
```

```fsharp
> run oneOrTwoInts "(1 2)";;
val it : ParserResult<(int32 * int32 option),unit> = Failure:
Error in Ln: 1 Col: 3
(1 2)
  ^
Expecting: ')' or ','
```

This error message wouldn’t mention the possibility of a missing comma if the `.>>` combinator did not merge error messages for
the same position when the left‐hand side parser succeeds.

## 5.4.3 The StateTag

Parser combinators often need to check whether a parser has changed the `CharStream` state. In a typical FParsec application these
checks are performed so frequently that an efficient implementation is important for the overall parser performance. Since a straightforward
comparison of the complete `CharStream`
states can be quite expensive, the `CharStream` class provides a shortcut for this purpose: the `StateTag`.

The `StateTag` is a
simple integer counter that is incremented every time a `CharStream` method changes the state. Thus, if the `StateTag` hasn’t changed, you can safely infer
that the state hasn’t changed either.[1] Except for some
special cases, the opposite is also true: if the `StateTag` has changed, the state has changed too.

In the following special cases checking whether the `StateTag` has changed is not equivalent to
checking whether the `CharStream` state
has changed, because the tag may change even though the state doesn’t:

-
A parser calls the basic `Skip` or `Read` methods with a 0 offset or an empty argument string.

-
A parser seeks the `CharStream` to the
current position or replaces the user state with the current value.

-
A parser makes several calls to `CharStream` methods and in later calls undoes the changes it made in earlier calls.

The first and second cases only have practical relevance for generic or parameterized parsers and can be simply avoided by checking the
arguments before calling the respective `CharStream` methods. The third case only arises in the context of backtracking and it too can be easily avoided,
either by using the `BacktrackTo` method for backtracking or by manually restoring the `StateTag` after the backtracking.

In practice these special cases are extremely rare, usually without consequences for the parser behaviour and always easily avoidable. Hence,
FParsec combinators make free use of the `StateTag` to check whether a parser has changed the `CharStream` state.

## 5.4.4 Generalizing >>.

The parsers `p1 .>> p2` and `p1 >>. p2` only return the
results of `p1` and `p2` respectively. If
you want to combine the results from both `p1` and `p2`, you could use the `pipe2` combinator instead:

```fsharp
val pipe2: Parser<'a,'u> -> Parser<'b,'u> -> ('a -> 'b -> 'c) -> Parser<'c,'u>
```

The parser `pipe2 p1 p2 f` will apply `p1` and `p2` in sequence, exactly like `>>.`, but instead of returning one of the result
values of `p1` and `p2` it will return the
result of the function application `f x1 x2`,
where `x1` and `x2` are the results returned
by `p1` and `p2`.

There are also `pipe3`, `pipe4` and `pipe5` combinators, in case you need more than two
arguments. Often these combinators are used to pass arguments to object constructors, like in the following example of a parser for a
comma‐separated list of XYZ coordinates:

```fsharp
type Data = Point of float*float*float

let ws = spaces
let str s = pstring s .>> ws
let number = pfloat .>> ws
let point = pipe3 number (str "," >>. number) (str "," >>. number)
                  (fun x y z -> Point(x, y, z))
```

```fsharp
> run point "1, 2, 3";;
val it : ParserResult<Data,unit> = Success: Point (1.0,2.0,3.0)
```

If you just want to return the parsed values as a tuple, you can use the predefined `tuple2-5`
parsers. For example, `tuple2 p1 p2` is equivalent to `pipe2 p1 p2 (fun x1 x2 -> (x1, x2)`.

`tuple2` is also available under the
operator name `.>>.`, so
that you can write `p1 .>>. p2` instead of `tuple2 p1 p2`.

There is no `pipe1` combinator, but there is an operator for the same purpose:

```fsharp
val (|>>): Parser<'a,'u> -> ('a -> 'b) -> Parser<'b, 'u>
```

This operator is used similarly to the F#’s ubiquitous pipeline operator `|>`:

```fsharp
type Expression = Number of int
                | Identifier of string

let number = pint32 |>> Number
```

```fsharp
> run number "123";;
val it : ParserResult<Expression,unit> = Success: Number 123
```

## 5.4.5 The >>= combinator

All the sequencing and piping combinators we have discussed so far could be implemented with the help of the “bind” combinator:

```fsharp
val (>>=): Parser<'a,'u> -> ('a -> Parser<'b,'u>) -> Parser<'b,'u>
```

Instead of two parsers this combinator takes a parser and a *function producing a parser* as arguments. The combined parser `p >>= f` first applies the parser `p` to the input, then it applies the
function `f` to the result returned by `p`
and finally it applies the parser returned by `f` to the input. If we knew in advance that
`p` returns `x` then `p >>= f` would be equivalent to `p >>. (f x)`.

The `>>=` combinator is
quite versatile. For example, the following code implements five of the previously discussed combinators in terms of `>>=` and the trivial `preturn` primitive:

```fsharp
let preturn x = fun stream -> Reply(x)

let (|>>) p  f    = p  >>= fun x -> preturn (f x)
let (.>>) p1 p2   = p1 >>= fun x -> p2 >>= fun _ -> preturn x
let (>>.) p1 p2   = p1 >>= fun _ -> p2 >>= fun y -> preturn y
let (.>>.) p1 p2  = p1 >>= fun x -> p2 >>= fun y -> preturn (x, y)
let pipe2 p1 p2 f = p1 >>= fun x -> p2 >>= fun y -> preturn (f x y)
```

In typical FParsec code `>>=` is only seldomly used, because in many situations where `>>=` could in principle be used one of the
other specialized operators is more convenient to use and faster. However, on a conceptual level this combinator is important, because its
generality allows us to define and test many combinators through their equivalence with a parser defined in terms of `>>=`. This combinator is also significant for
the role it plays in the monadic parser construction syntax, see section 5.10.

Footnotes:

| [1] | Of course, this doesn’t apply if you manually set back the `StateTag` to the old value. There is also the purely theoretical possibility that the `StateTag` has overflown and was incremented exactly 264 times (or 232 if you define the `SMALL_STATETAG` conditional compiler symbol). |
| --- | --- |

# 5.5 Parsing sequences

In the previous chapter we discussed various ways to sequentially apply two or more parsers. In this section we will explain how to repeatedly
apply the same parser in order to parse a sequence with an arbitrary number of elements.

## 5.5.1 The many parser

In regular expressions and many grammar formalisms a Kleene Star marks a parser rule
that can be repeatedly applied. For example, `number*` could represent
a sequence of zero or more numbers.

In FParsec the `many` combinator takes
the place of the Kleene Star:

```fsharp
val many: Parser<'a,'u> -> Parser<'a list, 'u>
```

With `many` the number example could
be translated into the following FParsec code:

```fsharp
let ws = spaces
let number = pint32 .>> ws
```

```fsharp
> run (many number) "1 2 3 4";;
val it : ParserResult<int32 list,unit> = Success: [1; 2; 3; 4]
```

The parser `many p` repeatedly applies the parser `p` until `p` fails, i.e. it “greedily” parses as many occurrences of `p` as possible. The results of `p` are returned as a list in the order
of occurrence.

At the end of a sequence parsed with `many p` the argument parser `p` must fail
without consuming input (or changing the parser state in any other way). When `p` fails after
consuming input, `many p` fails with the error returned by `p`.

The following example illustrates this behaviour:

```fsharp
let ws = spaces
let str s = pstring s
let numberInBrackets = str "[" >>. pint32 .>> str "]" .>> ws
```

The `many numberInBrackets` parser successfully parses the first two numbers in this test run:

```fsharp
> run (many numberInBrackets .>> str "(c)") "[1] [2] (c)";;
val it : ParserResult<int32 list,unit> = Success: [1; 2]
```

However, the same parser fails while trying to parse the 3rd number in this test run:

```fsharp
> run (many numberInBrackets >>. str "[c]") "[1] [2] [c]";;
val it : ParserResult<string,unit> = Failure:
Error in Ln: 1 Col: 10
[1] [2] [c]
         ^
Expecting: integer number (32-bit, signed)
```

The `many` parser failed here because
the `numberInBrackets` parser failed *after consuming input*. In the chapter on looking ahead and backtracking we’ll come back to this example and discuss how you can modify the
`numberInBrackets` parser such that it fails without consuming input if an opening bracket is
not followed by a number.[1]

Since `many p`
continues until `p` fails, you have to be a little careful not to supply an argument parser
`p` that can succeed without consuming input. The following example shows what happens if you
accidentally supply such an argument parser:

```fsharp
> run (many (many digit .>> ws)) "123 456";;
System.InvalidOperationException: (Ln: 1, Col: 8): The combinator 'many' was
applied to a parser that succeeds without consuming input and without changing
the parser state in any other way. (If no exception had been raised, the
combinator likely would have entered an infinite loop.)
   (... stack trace ...)
Stopped due to error
```

The problem here is that `many digit .>> ws` will succeed
without changing the parser state if it can’t parse any digits or trailing whitespace. Thus, if the combined parser hadn’t have thrown an
exception, it would have entered an infinite loop at the end of the input.

We can easily avoid the error in the last example by requiring the inner parser to consume at least one digit. Instead of `many digit`, which succeeds with an empty list if can’t parse
any digits, we can use `many1 digit`, which fails if it can’t parse at least one digit:

```fsharp
> run (many (many1 digit .>> ws)) "123 456";;
val it : ParserResult<char list list,unit> =
  Success: [['1'; '2'; '3']; ['4'; '5'; '6']]
```

Before we continue, we should point out that an example like `many1 digit` is somewhat
artificial, because you hardly ever want to parse digit chars into a list. If you want to parse numbers, one of the number parsers is usually the best way forward. If you actually need the individual
chars, you normally need them as a string, not as a list.

Tip

If you want to parse a sequence of chars, you should generally prefer one of the specialized string parsers.

If you just want to skip over a sequence and don’t need the list of parser results, you can use the optimized combinators `skipMany` or `skipMany1`.

## 5.5.2 sepBy and sepEndBy

Often the elements of a sequence are separated by some separator. A convenient way to parse such sequences are the `sepBy` and `sepEndBy` combinators.

`sepBy p sep` parses a sequence of `p` separated by `sep` and returns the results in a list. `sepEndBy` parses a sequence of `p` separated *and optionally ended* by `sep`.

With these combinators you could for example define the following two parsers for a semicolon‐separated list of numbers in brackets:

```fsharp
let str s = pstring s
let sepList    = between (str "[") (str "]") (sepBy    pint32 (str ";"))
let sepEndList = between (str "[") (str "]") (sepEndBy pint32 (str ";"))
```

The `sepList` parser only accepts lists where the semicolons only occur between two numbers:

```fsharp
> run sepList "[]";;
val it : ParserResult<int32 list,unit> = Success: []
> run sepList "[1;2;3]";;
val it : ParserResult<int32 list,unit> = Success: [1; 2; 3]
> run sepList "[1;2;3;]";;
val it : ParserResult<int32 list,unit> = Failure:
Error in Ln: 1 Col: 8
[1;2;3;]
       ^
Expecting: integer number (32-bit, signed)
```

The `sepEndList` parser also accepts a terminating semicolon:

```fsharp
> run sepEndList "[1;2;3]";;
val it : ParserResult<int32 list,unit> = Success: [1; 2; 3]
> run sepEndList "[1;2;3;]";;
val it : ParserResult<int32 list,unit> = Success: [1; 2; 3]
```

Like for the `many` combinator, there
are also variants of the `sepBy` and
`sepEndBy` parsers that require at
least one element in the sequence and/or skip over a sequence without returning the results. Have a look at the parser overview.

## 5.5.3 Parsing a sequence without creating a list

If you want to parse a sequence and you don’t need the results as an F# list, you can avoid the allocation of a temporary list by defing a
custom sequence parser using the inline helper methods `Inline.Many` and `Inline.SepBy`.

For example, if you wanted to define a variant of `many` that parses the elements directly into a `ResizeArray`, i.e.
a `System.Collections.Generic.List`, you could use the following definition:

```fsharp
let manyRA p =
  // the compiler expands the call to Inline.Many to an optimized sequence parser
  Inline.Many(elementParser = p,
              stateFromFirstElement = (fun x0 ->
                                         let ra = ResizeArray<_>()
                                         ra.Add(x0)
                                         ra),
              foldState = (fun ra x -> ra.Add(x); ra),
              resultFromState = (fun ra -> ra),
              resultForEmptySequence = (fun () -> ResizeArray<_>()))
```

A test run:

```fsharp
> run (manyRA (pint32 .>> spaces)) "1 2 3";;
val it : ParserResult<System.Collections.Generic.List<int32>,unit> =
  Success: seq [1; 2; 3]
```

The reference documentation for the `Inline` class contains some more examples.

Footnotes:

| [1] | `many` doesn’t automatically backtrack when the argument parser fails after changing the parser state for two reasons: In most situations automatic backtracking would only obscure error messages, because the reported input error was indeed severe and backtracking would only trigger secondary error messages that detract from the main error. In the few instances where you rely on backtracking behaviour you can easily introduce it using the combinators detailed in section 5.7. Marking the occasions where you rely on backtracking with these combinators makes your parser implementations easier to debug and optimize. |
| --- | --- |

# 5.6 Parsing alternatives

FParsec’s main operator for trying to parse input with alternative parsers is

```fsharp
val (<|>): Parser<'a,'u> -> Parser<'a,'u> -> Parser<'a,'u>
```

This operator implements a form of *prioritized choice*: it only tries to parse input with the second parser if the first parser fails.

The following example illustrates this behaviour:

```fsharp
type Char = AsciiChar of char
          | Char of char

let asciiLetter = asciiLetter |>> AsciiChar
let letter = letter |>> Char
```

```fsharp
> run (asciiLetter <|> letter) "a";;
val it : ParserResult<Char,unit> = Success: AsciiChar 'a'
> run (letter <|> asciiLetter) "a";;
val it : ParserResult<Char,unit> = Success: Char 'a'
> run (asciiLetter <|> letter) "ä";;
val it : ParserResult<Char,unit> = Success: Char 'ä'
```

The prioritized choice also implies that FParsec doesn’t enforce a longest‐match rule like in regular expressions:

```fsharp
> run (pstring "a" <|> pstring "ab") "ab";;
val it : ParserResult<string,unit> = Success: "a"
```

If you want to accept more than two alternatives, you can either chain multiple `<|>` operators, like in `p1 <|> p2 <|> p3`, or you can use the `choice` combinator, which accepts a sequence of parsers as
the argument, like in `choice [p1; p2; p3]`. In both cases the argument parsers are tried from left to right until a parser succeeds.

A good understanding of the `<|>` operator is important for productively working with FParsec, so let’s have a look at its implementation:

```fsharp
let (<|>) (p1: Parser<'a,'u>) (p2: Parser<'a,'u>) : Parser<'a,'u> =
    fun stream ->
        let stateTag = stream.StateTag
        let mutable reply = p1 stream
        if reply.Status = Error && stateTag = stream.StateTag then
            let error1 = reply.Error
            reply <- p2 stream
            if stateTag = stream.StateTag then
                reply.Error <- mergeErrors reply.Error error1
        reply
```

As you can see, the parser `p1 <|> p2` works as follows: First, it applies the parser `p1` to the input stream. If `p1` succeeds, the reply of `p1` is returned. If `p1` fails with a non‐fatal
error (i.e. with the status `Error`,
not `FatalError`) and *without
changing the parser state*, the parser `p2` is applied. If `p2` does not change the parser state, the error messages from both parsers are merged. (We compare the `StateTag` values instead of
the actual parser states for optimization reasons, see section 5.4.3.)

The most important point to note here is that `p1 <|> p2` will always
return with the reply of `p1` if `p1` changes
the parser state, even if `p1` eventually fails. Remember that the stream position is part of
the parser state, so if `p1` fails after consuming input, `p2` will not be applied. Since a parser usually consumes input as soon as it can accept at least one atomic token from
the input, this means that `p1 <|> p2` by default implements backtracking with only a “one token
look‐ahead”.

Consider the following example:

```fsharp
let parserA = spaces >>. pstring "a"
let parserB = spaces >>. pstring "b"
run (parserA <|> parserB) " b";;
```

```fsharp
> run (parserA <|> parserB) " b";;
val it : ParserResult<string,unit> = Failure:
Error in Ln: 1 Col: 2
 b
 ^
Expecting: 'a'
```

The combined parser fails because `parserA` fails after consuming the whitespace, so that `parserB` never gets tried.

Of course, this simple parser could be easily fixed by factoring out the common prefix:

```fsharp
> run (spaces >>. (pstring "a" <|> pstring "b")) " b";;
val it : ParserResult<string,unit> = Success: "b"
```

The restriction of the look‐ahead in `p1 <|> p2` may strike you
as odd at first, but it has two big advantages:

-
The error reporting is simplified and error messages are easier to understand because terminal errors can only occur at one position at a time.

-
Parser developers are guided towards more efficient grammar implementations because parsers requiring more than a one token look‐ahead need to
be explicitly annotated with the `attempt` or `>>?` combinators (see the next chapter).[1]

Footnotes:

| [1] | In case you’re wondering: No, we’re not trying to sell a design limitation as a feature here. In Parsec, the Haskell library on which FParsec’s design was originally based, the limited look‐ahead is essential for the library design, because it allows Parsec to exploit Haskell’s laziness in order to ensure space efficiency. FParsec has a different implementation in which the limited look‐ahead has no effect on space efficiency. We stick to the limited look‐ahead because we think it’s the appropriate default behaviour for a parser combinator library like FParsec. Now, admittedly, if FParsec could automatically optimize the implementation of a parser in a way that minimized backtracking, e.g. by automatically left‐factoring grammars, then backtracking would be less of a problem and a different default behaviour might become more attractive. |
| --- | --- |

# 5.7 Looking ahead and backtracking

## 5.7.1 Backtracking

Sometimes you need more than the default one token look‐ahead of `<|>`, either because it really can’t be
avoided or because avoiding it would be too inconvenient. In those instances you can use one of the combinators `attempt`, `>>?`, `.>>?` or `>>=?` to force a parser to backtrack after
an error.

The `attempt` combinator

```fsharp
val attempt: Parser<'a,'u> -> Parser<'a,'u>
```

takes a parser as the argument and returns a wrapped parser that behaves exactly like the argument, except that if the argument parser fails
with an output state different from the input state or with a fatal error, the wrapped parser will backtrack to the original input state and
report a non‐fatal error.

You can observe the effect of the `attempt` combinator in the following error message:

```fsharp
> run (attempt (pstring "a" >>. pstring "b")) "ac";;
val it : ParserResult<string,unit> = Failure:
Error in Ln: 1 Col: 1
ac
^

The parser backtracked after:
  Error in Ln: 1 Col: 2
  ac
   ^
  Expecting: 'b'
```

The next example demonstrates the effect of `attempt` on the choice combinator.

```fsharp
let str s = pstring s
let ab = str "a" .>>. str "b"
let ac = str "a" .>>. str "c"
```

Without `attempt` the following
test produces an error:

```fsharp
> run (ab <|> ac) "ac";;
val it : ParserResult<(string * string),unit> = Failure:
Error in Ln: 1 Col: 2
ac
 ^
Expecting: 'b'
```

By introducing `attempt` we allow
the `<|>` combinator to
recover from the error in the first branch:

```fsharp
> run ((attempt ab) <|> ac) "ac";;
val it : ParserResult<(string * string),unit> = Success: ("a", "c")
```

Sometimes it can be a disadvantage that `attempt` will trigger backtracking after any error returned by the argument parser, no matter how much content the
parser has consumed. Consider for example a parser like `prefix >>. expr`, where `expr` is a parser for a potentially large and deeply nested expression. If you wrap this parser
with `attempt` then the wrapped
parser will not only backtrack if an error occurs within the prefix or directly after the prefix, but also if it occurs anywhere in the
expression. However, in most cases you only want the parser to backtrack if the error occurs directly after the prefix, not if the error occurs
deeply inside the expression parser. For situations like this FParsec defines the `>>?`, `.>>?`, `.>>.?` and `>>=?` operators.

The `>>?` combinator

```fsharp
val (>>?):  Parser<'a,'u> -> Parser<'b,'u> -> Parser<'b,'u>
```

behaves like the `>>.`
operator, except that `p1 >>? p2` will backtrack to the beginning if `p2` fails with a non‐fatal error and without changing the parser state, even if `p1` has changed the parser state. Similarly, `.>>?`, `.>>.?` and `>>=?` behave like `.>>`, `.>>.` and `>>=`, except that they will backtrack to the
beginning if the second parser fails with a non‐fatal error and without changing the parser state

The following tests illustrate the differences between backtracking implemented via `attempt` and `.>>.?`.

```fsharp
let bInBrackets = str "[" >>. str "b" .>> str "]"
```

A test with `attempt` on the left
side of `<|>`:

```fsharp
> run ((attempt (str "a" .>>. bInBrackets)) <|> ac) "a[B]";;
val it : ParserResult<(string * string),unit> = Failure:
Error in Ln: 1 Col: 2
a[B]
 ^
Expecting: 'c'
```

A test with `attempt` on both sides
of `<|>`:

```fsharp
> run ((attempt (str "a" .>>. bInBrackets)) <|> attempt ac) "a[B]";;
val it : ParserResult<(string * string),unit> = Failure:
Error in Ln: 1 Col: 1
a[B]
^

The parser backtracked after:
  Error in Ln: 1 Col: 2
  a[B]
   ^
  Expecting: 'c'

The parser backtracked after:
  Error in Ln: 1 Col: 3
  a[B]
    ^
  Expecting: 'b'
```

A test with `.>>.?`
instead of `attempt` on the left
side of `<|>`:

```fsharp
> run (str "a" .>>.? bInBrackets <|> ac) "a[B]";;
val it : ParserResult<(string * string),unit> = Failure:
Error in Ln: 1 Col: 3
a[B]
  ^
Expecting: 'b'
```

You can of course chain multiple of the `>>?` and `.>>?` operators to backtrack longer distances, like in `prefix1 >>? prefix2 >>? p .>>? postfix`.

Note

When implementing backtracking parsers you should generally prefer the `>>?`, `.>>?` and `.>>.?` combinators to the `attempt` combinator, because the
former combinators offer finer control over the exact backtracking behaviour and hence will often lead to better error reporting. Note
however that neither can completely replace the other.

Backtracking combinators can also be useful when parsing sequences. In the chapter “Parsing sequences” we briefly discussed the
following example:

```fsharp
let ws = spaces
let str s = pstring s
let numberInBrackets = str "[" >>. pint32 .>> str "]" .>> ws
```

```fsharp
> run (many numberInBrackets >>. str "[c]") "[1] [2] [c]";;
val it : ParserResult<string,unit> = Failure:
Error in Ln: 1 Col: 10
[1] [2] [c]
         ^
Expecting: integer number (32-bit, signed)
```

The problem here is that the argument parser to `many` fails after consuming input if it encounters a bracket that is not followed by a digit. If we decided that
this is a defect of the parser as opposed to the grammar, we could fix it by simply replacing a `>>.` with `>>?`.

```fsharp
let numberInBrackets = str "[" >>? pint32 .>> str "]" .>> ws
```

```fsharp
> run (many numberInBrackets .>> str "[c]") "[1] [2] [c]";;
val it : ParserResult<int32 list,unit> = Success: [1; 2]
```

A similar example is the `sepEndBy1` combinator for parsing a sequence of one or more elements separated and optionally ended by a separator.
If FParsec didn’t provide this combinator, you could define it yourself using `many` and `>>?`:

```fsharp
let sepEndBy1_ p sep =
    pipe2 p (many (sep >>? p)) (fun hd tl -> hd::tl) .>> opt sep
```

The following tests show that our `sepEndBy1` replacement works as expected:

```fsharp
> run (sepEndBy1_ pint32 (str ";")) "1;2;3";;
val it : ParserResult<int32 list,unit> = Success: [1; 2; 3]
> run (sepEndBy1_ pint32 (str ";")) "1;2;3;";;
val it : ParserResult<int32 list,unit> = Success: [1; 2; 3]
```

Note however that in contrast to `sepEndBy1_` the version of `sepEndBy1` provided by FParsec doesn’t need to parse the
separator twice when it terminates a sequence.

## 5.7.2 Parser predicates

The backtracking combinators allow you to “look ahead” by tentatively parsing input and then backtracking if an error occurs.
However, they don’t allow you to conditionally parse the input with one parser depending on the success or failure of another parser. This is
what the following two combinators are for:

```fsharp
val followedBy:    Parser<'a,'u> -> Parser<unit,'u>
val notFollowedBy: Parser<'a,'u> -> Parser<unit,'u>
```

The parser `followedBy p` (`notFollowedBy p`) succeeds *without changing the parser state* if `p` succeeds (fails) when applied at the current position.

For example, both the following parser definitions only parse positive integer literals without a leeding zero:

```fsharp
let p1 = followedBy    (satisfy ((<>) '0')) >>. pint32
let p2 = notFollowedBy (pstring "0")        >>. pint32
```

Both definitions will correctly parse `"123"` and fail to parse `"01"`:

```fsharp
> run p1 "123";;
val it : ParserResult<int32,unit> = Success: 123
> run p1 "01";;
val it : ParserResult<int32,unit> =  Failure:
Error in Ln: 1 Col: 1
01
^
Unknown Error(s)
> run p2 "123";;
val it : ParserResult<int32,unit> = Success: 123
> run p2 "01";;
val it : ParserResult<int32,unit> = Failure:
Error in Ln: 1 Col: 1
01
^
Unknown Error(s)
```

While both parsers work as expected, the generated error messages aren’t very helpful. The problem is that `followedBy` and `notFollowedBy` can’t generate better error messages,
because they don’t know what kind of input their argument parsers accept.[1] To improve the error messages you can either use the “labeled” combinator variants
`followedByL` and `notFollowedByL` or you could use
the labelling operator `<?>` that we will discuss in the next chapter.

For example:

```fsharp
> run (followedByL (satisfy ((<>) '0')) "positive int w/o leading 0" >>. pint32)
      "01";;
val it : ParserResult<int32,unit> =  Failure:
Error in Ln: 1 Col: 1
01
^
Expecting: positive int w/o leading 0

> run (followedBy (satisfy ((<>) '0')) >>. pint32 <?> "positive int w/o leading 0")
      "01";;
val it : ParserResult<int32,unit> = Failure:
Error in Ln: 1 Col: 1
01
^
Expecting: positive int w/o leading 0

> run (notFollowedByL (pstring "0") "'0'" >>. pint32) "01";;
val it : ParserResult<int32,unit> = Failure:
Error in Ln: 1 Col: 1
01
^
Unexpected: '0'
```

The parser `notFollowedByL (pstring "0") "'0'"` from the last example could actually be simplified to `notFollowedByString "0"`, which uses the specialized parser predicate `notFollowedByString`. In table 6.1.9 you’ll find an overview of all available parser
predicates.

A frequent application for the `notFollowedBy` predicate are sequence parsers similar to `many (notFollowedBy pEnd >>. p) .>> pEnd`. If you are writing such a parser, you should check whether you can replace it with an application of one of the
`manyTill` parsers.
Please consult the reference for more details.

Before we conclude this chapter we want to emphasize that you’re not limited to the built‐in (backtracking) combinators of FParsec. A great
advantage of FParsec is the simplicity with which you can write custom combinators using the low‐level API.

For example, you could define a combinator that backtracks if the result of the argument parser doesn’t satisfy a predicate function:

```fsharp
let resultSatisfies predicate msg (p: Parser<_,_>) : Parser<_,_> =
    let error = messageError msg
    fun stream ->
      let state = stream.State
      let reply = p stream
      if reply.Status <> Ok || predicate reply.Result then reply
      else
          stream.BacktrackTo(state) // backtrack to beginning
          Reply(Error, error)
```

With this combinator you could conveniently define a parser for positive ints:

```fsharp
let positiveInt = pint32 |> resultSatisfies (fun x -> x > 0)
                                            "The integer must be positive."
```

```fsharp
> run positiveInt "1";;
val it : ParserResult<int32,unit> = Success: 1
> run positiveInt "-1";;
Error in Ln: 1 Col: 1
-1
^
The integer must be positive.
```

Footnotes:

| [1] | In the case of `notFollowedBy p` the problem is clear: `notFollowedBy p` fails if `p` succeeds and when `p` succeeds, `p` doesn’t generate an error message that `notFollowedBy` could reuse. In the case of `followedBy p` the situation is different: `followedBy p` fails if `p` fails, so `followedBy` could try to reuse the error messages generated by `p`. However, the error messages generated by the argument parser will in practice often not suffice to explain what kind of input is expected. So, for reasons of consistency and performance, `followedBy` doesn’t even try to reuse the error messages generated by the argument parser. |
| --- | --- |

# 5.8 Customizing error messages

Generating relevant and informative parser error messages is one of FParsec’s greatest strengths. The top‐down approach of recursive‐descent
parsing guarantees that there is always enough context to describe the exact cause of a parser error and how it could be avoided. FParsec
exploits this context to automatically generate descriptive error messages whenever possible. This chapter explains how you can ensure with
minimal efforts that your parser always produces understandable error messages.

As we already described in detail in section 5.4.2, error reporting in
FParsec is based on the following two principles:

-
Parsers that fail or could have consumed more input return as part of their `Reply` an `ErrorMessageList` describing the input they expected or the reason they failed.

-
Parser combinators aggregate all error messages that apply to the same input position and then propagate these error messages as appropriate.

The various error messages in the previous chapters demonstrate that the built‐in error reporting usually works quite well even without any
intervention by the parser author. However, sometimes FParsec lacks the information necessary to produce an informative error message by itself.

Consider for example the `many1Satisfy f` parser, which parses a string consisting of one or more chars satisfying the
predicate function `f`. If this parser fails to parse at least one char, the generated error is
not very helpful:

```fsharp
> run (many1Satisfy isLetter) "123";;
val it : ParserResult<string,unit> = Failure:
Error in Ln: 1 Col: 1
123
^
Unknown Error(s)
```

The problem here is that `many1Satisfy` can’t describe what chars the function predicate accepts. Hence, when you don’t use `many1Satisfy` as part of a combined
parser that takes care of a potential error, you better replace it with `many1SatisfyL`, which allows you to describe the
accepted input with a label (hence the “L”):

```fsharp
> run (many1SatisfyL isLetter "identifier") "123";;
val it : ParserResult<string,unit> = Failure:
Error in Ln: 1 Col: 1
123
^
Expecting: identifier
```

There are also labelled variants of other parsers and combinators, for example `choiceL` and `notFollowedByL`.

If there is no labelled parser variant or you want to replace a predefined error message, you can always use the labelling operator

```fsharp
val (<?>): Parser<'a,'u> -> string -> Parser<'a,'u>
```

The parser `p <?> label` behaves like `p`, except
that the error messages are replaced with `expectedError label` if
`p` does not change the parser state (usually because `p` failed).

For example, if FParsec didn’t provide `many1SatisfyL`, you could define it yourself as

```fsharp
let many1SatisfyL f label = many1Satisfy f <?> label
```

The labelling operator is particularly useful for producing error messages in terms of higher‐level grammar productions instead of error messages
in terms of lower‐level component parsers. Suppose you want to parse a string literal with the following parser

```fsharp
let literal_ = between (pstring "\"") (pstring "\"")
                       (manySatisfy ((<>) '"'))
```

If this parser encounters input that doesn’t start with a double quote it will fail with the error message produced by the parser for the opening
quote:

```fsharp
> run literal_ "123";;
val it : ParserResult<string,unit> = Failure:
Error in Ln: 1 Col: 1
123
^
Expecting: '"'
```

In situations like these an error message that mentions the aggregate thing you’re trying to parse will often be more helpful:

```fsharp
let literal = literal_ <?> "string literal in double quotes"
```

```fsharp
> run literal "123";;
val it : ParserResult<string,unit> = Failure:
Error in Ln: 1 Col: 1
123
^
Expecting: string literal in double quotes
```

Note that `<?>` only
replaces the error message if the parser doesn’t consume input. For example, our `literal`
parser won’t mention that we’re trying to parse a string literal if it fails after the initial double quote:

```fsharp
> run literal "\"abc def";;
val it : ParserResult<string,unit> = Failure:
Error in Ln: 1 Col: 9
"abc def
        ^
Note: The error occurred at the end of the input stream.
Expecting: '"'
```

With the compound labelling operator `<??>` you can make sure that the compound gets mentioned even if the parser fails after consuming input:

```fsharp
let literal = literal_ <??> "string literal in double quotes"
```

```fsharp
> run literal "\"abc def";;
val it : ParserResult<string,unit> = Failure:
Error in Ln: 1 Col: 1
"abc def
^
Expecting: string literal in double quotes

string literal in double quotes could not be parsed because:
  Error in Ln: 1 Col: 9
  "abc def
          ^
  Note: The error occurred at the end of the input stream.
  Expecting: '"'
```

Tip

If you don’t like the formatting of these error messages, you can write a custom formatter for your application. The data structure in which
error messages are stored is easy to query and process. See the reference for the `Error` module.

The parsers we discussed so far in this chapter only generated `Expected` error messages, but FParsec also supports other type of error messages. For example, the `notFollowedByL` parser generates
`Unexpected` error messages:

```fsharp
> run (notFollowedByL spaces "whitespace") " ";;
val it : ParserResult<unit,unit> = Failure:
Error in Ln: 1 Col: 1

^
Unexpected: whitespace
```

Error messages that don’t fit into the `Expected` and `Unexpected` categories can be produced with the `fail` and `failFatally` primitives:

```fsharp
let theory =
    charsTillString "3) " true System.Int32.MaxValue
     >>. (pstring "profit" <|> fail "So much about that theory ... ;-)")

let practice = "1) Write open source library 2) ??? 3) lot's of unpaid work"
```

```fsharp
> run theory practice;;
val it : ParserResult<string,unit> = Failure:
Error in Ln: 1 Col: 40
1) Write open source library 2) ??? 3) lot's of unpaid work
                                       ^
Expecting: 'profit'
Other error messages:
  So much about that theory... ;-)
```

If you can’t get the built‐in operators and parsers to produce the error message you need, you can always drop down one API level and write a
special‐purpose parser combinator.

The following example shows how you can define a custom `between` combinator that includes the position of the opening delimiter as part of the error message that gets
generated when the closing delimiter cannot be parsed.

```fsharp
let betweenL (popen: Parser<_,_>) (pclose: Parser<_,_>) (p: Parser<_,_>) label =
  let expectedLabel = expected label
  let notClosedError (pos: Position) =
     messageError (sprintf "The %s opened at %s was not closed."
                           label (pos.ToString()))
  fun (stream: CharStream<_>) ->
    // The following code might look a bit complicated, but that's mainly
    // because we manually apply three parsers in sequence and have to merge
    // the errors when they refer to the same parser state.
    let state0 = stream.State
    let reply1 = popen stream
    if reply1.Status = Ok then
      let stateTag1 = stream.StateTag
      let reply2 = p stream
      let error2 = if stateTag1 <> stream.StateTag then reply2.Error
                   else mergeErrors reply1.Error reply2.Error
      if reply2.Status = Ok then
        let stateTag2 = stream.StateTag
        let reply3 = pclose stream
        let error3 = if stateTag2 <> stream.StateTag then reply3.Error
                     else mergeErrors error2 reply3.Error
        if reply3.Status = Ok then
          Reply(Ok, reply2.Result, error3)
        else
          Reply(reply3.Status,
                mergeErrors error3 (notClosedError (state0.GetPosition(stream))))
      else
        Reply(reply2.Status, reply2.Error)
    else
      let error = if state0.Tag <> stream.StateTag then reply1.Error
                  else expectedLabel
      Reply(reply1.Status, error)
```

The behaviour of the `betweenL` combinator differs from that of the standard `between` combinator in two ways:

-
If `popen` fails without changing the parser state, `betweenL popen p pclose label` fails with `expected label`, just like `between popen p pclose <?> label` would have.

-
If `pclose` fails without changing the parser state, `betweenL` additionally prints the opening position of the compound.

The following tests demonstrate this behaviour:

```fsharp
let stringLiteral = betweenL (str "\"") (str "\"")
                             (manySatisfy ((<>) '"'))
                             "string literal in double quotes"
```

```fsharp
> run stringLiteral "\"test\"";;
val it : ParserResult<string,unit> = Success: "test"

> run stringLiteral "\"test";;
val it : ParserResult<string,unit> = Failure:
Error in Ln: 1 Col: 6
"test
     ^
Note: The error occurred at the end of the input stream.
Expecting: '"'
Other messages:
  The string literal in double quotes opened at (Ln: 1, Col: 1) was not closed.

> run stringLiteral "test";;
val it : ParserResult<string,unit> = Failure:
Error in Ln: 1 Col: 1
test
^
Expecting: string literal in double quotes
```

# 5.9 Parsing with user state

Each `CharStream<'u>` holds a value of the freely definable user state type `'u`. In previous chapters we just ignored the user state and always assumed `'u` to be `unit`. In this section we finally get to discuss the
purpose of the user state and how you can use it in your parsers.

## 5.9.1 Overview

The user state allows you to introduce additional variables into the state tracked by FParsec parsers. It has the following two important
properties:

-
The user state is stored in the `CharStream<'u>` instance and hence
associated with the input. It is not shared globally and not associated with particular parser instances. The same parser instances can be
concurrently applied to different `CharStream<'u>` instances with
different user state instances.

-
The user state is tracked by FParsec parsers together with the input stream position. This means in particular that a parser restores the
previous user state value when it backtracks.

Important

If you want changes to the user state to be undone during backtracking, you must change the user state by assigning a new value to the user
state, not by mutating an existing user state value.

With the help of the user state you can implement context sensitive parsers, i.e. parsers whose behaviour not only depends on the immediate
input but also on the context of the input. In general this works as follows:

- You establish a context by defining variables in the user state.

- You update the context depending on the input by letting parsers update the user state.

- You parse input depending on the context by making the parser behaviour dependent on the user state variables.

The user state is exposed through the `UserState` property of the `CharStream<'u>`. You can implement parsers using the low‐level API that directly access this property, or you can use the
following parser primitives from the `CharParsers`
module:

-
`getUserState`,

-
`setUserState`,

-
`updateUserState`,

-
`userStateSatisfies`.

The next section contains an example employing `updateUserState` to change the user state and `userStateSatisfies` to check for parser
preconditions.

## 5.9.2 Recursive grammars with nesting restrictions

An important area of application for context sensitive parsers are recursive grammars where certain grammar elements cannot nest within others
or where grammar elements need to be parsed differently depending on the nesting context.

Consider for example a textual markup languages like HTML. Many such markup languages support various “inline tags” to annotate
text in a paragraph. Usually these inline tags can nest arbitrarily, except for a few tags with special restrictions. One of these restrictions
often is that hyperlinks must not contain hyperlinks, even though they can contain any other inline content. Other restrictions may apply to
elements allowed in superscript text or footnotes. A convenient way to enforce such restrictions during parsing is to introduce variables into
the user state that keep track of the nesting context. The following example demonstrates this approach.[1]

The following parser for a tiny markup‐language employs the user state

- to ensure that nested hyperlinks are not accepted and

-
to parse potentially nested quotations between matching pairs of `'\''` or `'\"'` chars.

```fsharp
open FParsec

type Element = Text of string
             | Bold of Element list
             | Italic of Element list
             | Url of string * Element list
             | Quote of char * Element list

type UserState =
    {InLink: bool
     QuoteStack: char list}
    with
       static member Default = {InLink = false; QuoteStack = []}

let ws    = spaces
let ws1   = spaces1
let str s = pstring s

let elements, elementsR = createParserForwardedToRef()

let text = many1Satisfy (isNoneOf "<>'\"\\") |>> Text
let escape = str "\\" >>. (anyChar |>> (string >> Text))

let quote (q: char) =
  let pq = str (string q)

  let pushQuote =
      updateUserState (fun us -> {us with QuoteStack = q::us.QuoteStack})

  let popQuote =
      updateUserState (fun us -> {us with QuoteStack = List.tail us.QuoteStack})

  let isNotInQuote =
      userStateSatisfies (fun us -> match us.QuoteStack with
                                    | c::_ when c = q -> false
                                    | _ -> true)

  isNotInQuote >>. between pq pq
                           (between pushQuote popQuote
                                    (elements |>> fun ps -> Quote(q, ps)))

// helper functions for defining tags

let tagOpenBegin tag =
    str ("<" + tag)
    >>? nextCharSatisfiesNot isLetter // make sure tag name is complete
    <?> "<" + tag + "> tag"

let tagOpen tag = tagOpenBegin tag >>. str ">"
let tagClose tag = str ("</" + tag + ">")

let tag t p f =
    between (tagOpen t) (tagClose t)
            (p |>> f)

let attributeValue =
    ws >>. str "=" >>. ws
    >>. between (str "\"") (str "\"")
                (manySatisfy (isNoneOf "\n\""))

let attribute s = str s >>. attributeValue

let nonNestedTag tag pAttributesAndClose pBody f
                 isInTag setInTag setNotInTag =
    tagOpenBegin tag
    >>. ((fun stream ->
            if not (isInTag stream.UserState) then
                stream.UserState <- setInTag stream.UserState
                Reply(())
            else // generate error at start of tag
                stream.Skip(-tag.Length - 1)
                Reply(FatalError,
                      messageError ("Nested <" + tag + "> tags are not allowed.")))
         >>. pipe2 pAttributesAndClose pBody f
             .>> (tagClose tag >>. updateUserState setNotInTag))

// the tags

let bold   = tag "b" elements Bold
let italic = tag "i" elements Italic

let url = nonNestedTag "a" (ws >>. attribute "href" .>> (ws >>. str ">"))
                       elements
                       (fun url phrases -> Url(url, phrases))
                       (fun us -> us.InLink)
                       (fun us -> {us with InLink = true})
                       (fun us -> {us with InLink = false})


let element = choice [text
                      escape
                      quote '\''
                      quote '\"'
                      bold
                      italic
                      url]

do elementsR:= many element

let document = elements .>> eof
```

```fsharp
> runParserOnString document UserState.Default ""
    "A \"'text' with 'nested \"<b>quotes</b>\"'.\"";;
val it : ParserResult<Element list,UserState> = Success:
[Text "A ";
 Quote
   ('"',
    [Quote ('\'',[Text "text"]); Text " with ";
     Quote ('\'',[Text "nested "; Quote ('"',[Bold [Text "quotes"]])]); Text "."])]

> runParserOnString document UserState.Default ""
    @"<b>Text <i></i>with</b> <a href=""url"">'link' but no \<blink\></a>";;
val it : ParserResult<Element list,UserState> = Success:
[Bold [Text "Text "; Italic []; Text "with"]; Text " ";
 Url("url",
     [Quote ('\'',[Text "link"]); Text " but no "; Text "<"; Text "blink";
      Text ">"])]

> runParserOnString document UserState.Default ""
    "<a href=\"url\"><a href=\"nested\">test</a></a>";;
val it : ParserResult<Element list,UserState> = Failure:
Error in Ln: 1 Col: 15
<a href="url"><a href="nested">test</a></a>
              ^
Nested <a> tags are not allowed.
```

## 5.9.3 Parameterizing a parser through the user state

The user state is also a good place to store parser configuration data that is specific to a “parser job”. For example, a compiler
that processes multiple compilation units could put configuration data that is specific to the compilation unit, e.g. include paths, into the
user state and then parse different compilation units with the same `Parser` instance, like in the following code:

```fsharp
type CompilationUnitAST = (* ... *)

type UserState = {
    IncludePaths = string list
    (* ... *)
}

let parser : Parser<CompilationUnitAST, UserState> = (* ... *)

let parseCompilationUnit file encoding includePaths (* ... *) =
    let initialUserState = {IncludePaths = includePaths; (* ... *)}
    runParserOnFile parser initialUserState file encoding
```

Footnotes:

| [1] | An alternative way to handle such restrictions at the parser level would be to define separate instances of the parser for each possible combination of restrictions, e.g. separate parsers for inline elements at the top level, for inline elements within hyperlinks, for elements within hyperlinks within superscript text and so on. However, with an increasing number of restrictions this approach quickly falls victim to the combinatorial explosion caused by the recursive nature of the involved parsers. |
| --- | --- |

# 5.10 Where is the monad?

If you have previously used Haskell’s Parsec library or an early version of FParsec you’re probably wondering by now where the “monadic
syntax” has gone. There’s also a chance that you’ve stumbled upon FParsec while searching for a “monadic parser library” for
F#/.Net and you’re now wondering whether FParsec actually is one.

To answer these questions right away: FParsec supports a monadic parser construction syntax, but this syntax is only an optional feature, not the
foundation of the library design. FParsec doesn’t use the monadic syntax internally and we no longer recommend using it for new parser projects
when performance is a concern.

## 5.10.1 An example using the monadic syntax

With the monadic syntax you can, for example, write a parser for a pair of floating‐point numbers as follows:

```fsharp
open FParsec

let ws = spaces // whitespace parser

let str_ws str = parse {do! skipString str
                        do! ws
                        return ()}

let number_ws = parse {let! number = pfloat
                       do! ws
                       return number}

let pairOfNumbers = parse {do! str_ws "("
                           let! number1 = number_ws
                           let! number2 = number_ws
                           do! str_ws ")"
                           return (number1, number2)}
```

We’ll explain how the F# compiler handles the `parse {...}` expressions in the next
section. For now, just compare the previous implementation with the following one using the usual FParsec combinators:

```fsharp
open FParsec

let ws = spaces // whitespace parser

let str_ws str = skipString str >>. ws

let number_ws = pfloat .>> ws

let pairOfNumbers = between (str_ws "(") (str_ws ")")
                            (tuple2 number_ws number_ws)
```

The latter implementation is obviously more concise, but – at least for users without prior exposure to FParsec – the first implementation is
probably a bit more intuitive and self‐explanatory. What makes the first implementation so intuitive is that the syntax of the `parse {...}` expressions is a) very close to what developers are used to from their normal work with F#
and b) expressive enough that it obviates the need for many of FParsec’s basic combinators. Unfortunately, the intuitiveness of the monadic
syntax comes at the price of a large performance penalty.

## 5.10.2 How the monadic syntax works

To explain how the monadic syntax works, we need to take a look at how the F# compiler translates the `parse {...}` expressions.

The foundation for the monadic syntax is the `>>=` combinator introduced in section 5.4.5:

```fsharp
val (>>=): Parser<'a,'u> -> ('a -> Parser<'b,'u>) -> Parser<'b>
```

This operator takes a parser and a function returning a parser as arguments. The combined parser `p >>= f` first applies the parser `p` to the input, then it applies the
function `f` to the result returned by `p`
and finally it applies the parser returned by `f` to the input. As we exlained in section 5.4.5, this way to combine parsers is powerful enough that we can express
many other sequencing combinators in terms of `>>=` and `preturn`.

For example, we could implement the `pipe3` combinator for sequentially applying three parsers as follows:

```fsharp
let pipe3 p1 p2 p3 f =
    p1 >>= fun x1 ->
             p2 >>= fun x2 ->
                      p3 >>= fun x3 ->
                               preturn (f x1 x2 x3)
```

Directly using the `>>=`
and `preturn` combinators obviously
leads to somewhat unwieldy and unreadable expressions. Fortunately, F#’s computation expressions allow us to rewrite this expression in a more
intuitive way:

```fsharp
let pipe3 p1 p2 p3 f =
    parse {let! x1 = p1
           let! x2 = p2
           let! x3 = p3
           return f x1 x2 x3}
```

The `parse` object that we reference
in this and other code snippets of this chapter is a so‐called “builder” object for computation expressions. It is defined in
FParsec’s `Primitives` module. Using the methods of
this object, the F# compiler translates the computation expression in the curly braces to the following equivalent expression:

```fsharp
let pipe3 p1 p2 p3 f =
    parse.Delay(fun () ->
      parse.Bind(p1, fun x1 ->
        parse.Bind(p2, fun x2 ->
          parse.Bind(p3, fun x3 ->
            parse.Return(f (x1 x2 x3))))))
```

When we replace the `parse` object
method calls with the respective method bodies, we will see that this definition is equivalent to our original definition using `>>=` and `preturn`.

The `Bind`, `Return` and `Delay` methods of the `parse` object are defined as:

```fsharp
    member t.Bind(p, f) = p >>= f
    member t.Return(x) = preturn x
    member t.Delay(f:(unit -> Parser<'a,'u>)) = fun stream -> (f ()) stream
```

Substituting these method bodies into the previous expression yields an expression that is very similar to the original one (except for the
additional indirection introduced by the `Delay` method[1]):

```fsharp
let pipe3 p1 p2 p3 f =
    fun stream ->
      (p1 >>= fun x1 ->
                p2 >>= fun x2 ->
                         p3 >>= fun x3 ->
                                  preturn (f x1 x2 x3)) stream
```

In summary, the `parse {...}` syntax is syntactic sugar for defining parsers with the `>>=` operator. The
expressiveness of this syntax stems from the power of the `>>=` operator.

## 5.10.3 The term “monad”

A function with a signature like the one of the `>>=` operator is often called “bind”. The above examples make it obvious why: the `>>=` combinator binds the
result of the parser on the left‐hand side to the function argument on the right‐hand side.

The `Parser` type together with the
`>>=` and `preturn` operations constitute a monad, which is an abstraction in type theory that denotes this kind
of combination of a generic type with associated bind and return operations.

Discussing the theoretical background of monads would be outside the scope of this user’s guide. For our purposes it is enough to note that the
monad abstraction is so useful for certain applications that F# comes with built‐in syntax support for monadic expressions. FParsec utilizes
this language feature (computation expressions) to enable `parse {...}` expressions.

Be assured that you don’t need to know anything about monads in general in order to use FParsec’s `parse {...}` expressions. To fully understand this feature all you need to know to is how the F# compiler translates `parse {...}` expressions into normal code.

Besides `let!`, `do!` and `return` there are some more language constructs that are supported inside `parse {...}` expressions. Please refer to the reference documentation for
more information.

## 5.10.4 Why the monadic syntax is slow

Compared to parsers implemented with only the usual FParsec operators and functions, parsers implemented with `parse {...}` expressions can be up to several times slower.

The relatively bad performance can be directly attributed to the way `parse {...}` expressions are compiled. As you have seen above, a `parse {...}` expression is simply translated into a series of nested closures that are chained through calls to the `>>=` operator. *With the
current compiler technology and the current implementation of FParsec* this introduces some significant overhead.

*Every time* a `Parser`
function constructed with the `parse {...}` syntax is called:

-
Two function closures get newly instantiated for each invocation of the `>>=` operator: the closure that is passed as
the second argument to `>>=` and the closure that is returned by `>>=`.

-
Any parser created inside a `parse {...}` expression gets (re‐)created every time execution reaches that
point in the expression.

In principle, you can avoid the overhead described in the second point by moving the construction of parser functions out of the `parse {...}` expression.

For example, you can avoid the repeated construction of the `skipString` parsers in

```fsharp
let numberInParens = parse {do! skipString "("
                            let! number = pfloat
                            do! skipString ")"
                            return number}
```

by rewriting the code as

```fsharp
let parenOpen = skipString "("
let parenClose = skipString ")"
let numberInParens = parse {do! parenOpen
                            let! number = pfloat
                            do! parenClose
                            return number}
```

However, if you wanted to factor out any parser construction from a `parse {...}` expression, you’d also have to factor out any use of parser combinators, which would take away a lot from the
attractiveness of the syntax.

If performance is not that important for your application, you can just ignore that a parser like `skipString "("` is repeatedly constructed,
since its construction is relatively cheap. But if you do the same for parsers based on `regex` or `anyOf`, where the construction potentially involves some
relatively expensive compilation or runtime code generation, you might be surprised just how slow your parsers can become.

Because of the described performance issues, we recommend not to use `parse {...}` expressions and instead work with FParsec’s rich set of operators and other combinators. Not only does the
operator‐based notation (which is used everywhere else in FParsec’s documentation) lead to faster parsers, it also allows for more concise
parser code with a higher signal‐to‐noise ratio.

Footnotes:

| [1] | The computation expression specification does not require a `Delay` method. So, we could avoid the overhead associated with the additional indirection by removing the `Delay` method from the `ParserCombinator` class. However, this would make the behaviour of `parse` expressions somewhat counter‐intuitive, as the behaviour would differ from the behaviour of F#’s `seq` and `async` expressions. |
| --- | --- |

# 5.11 Debugging a parser

Debugging a parser implemented with the help of a combinator library has its special challenges. In particular, setting a breakpoint and stepping
through the code is not as straightforward as in a regular recursive descent parser. Furthermore, stack traces can be difficult to decipher
because of the ubiquitous use of anonymous functions.[1] However, with the help of
the techniques we explain in this chapter, working around these issues should be easy.

## 5.11.1 Setting a breakpoint

Suppose you have a combined parser like

```fsharp
let buggyParser = pipe2 parserA parserB (fun a b -> ...)
```

and you would like to break into the debugger whenever `buggyParser` calls `parserB`. One thing you could try is to set a breakpoint at the beginning of `parserB`. However, that’s only possible if `parserB` is not itself a combined parser, and even then you still have the problem that your breakpoint is also
triggered whenever `parserB` is called from any other place in your source. Similarly, a
breakpoint you set in `pipe2` will
probably be triggered by many other parsers besides `buggyParser`.

Fortunately there’s a simple workaround if you can modify and recompile the code. Just define a wrapper function like the following

```fsharp
let BP (p: Parser<_,_>) stream =
    p stream // set a breakpoint here
```

Then redefine the buggy parser as

```fsharp
let buggyParser = pipe2 parserA (BP parserB) (fun a b -> ...)
```

If you now set a breakpoint at the body of the BP function, it will be triggered whenever `parserB` is called from `buggyParser`.

With such a wrapper it’s also easy define a precise conditional breakpoint. For example, if you only want to break once the parser has reached
line 100 of the input file, you could use the breakpoint condition `stream.Line >= 100`.

By the way, you don’t need to set the breakpoint in the debugger. You can also write it directly into the code:

```fsharp
let BP (p: Parser<_,_>) (stream: CharStream<_>) =
    // this will execute much faster than a
    // conditional breakpoint set in the debugger
    if stream.Line >= 100L then
        System.Diagnostics.Debugger.Break()
    p stream
```

Note

There are some issues with setting breakpoints in or stepping into anonymous or curried F# functions in Visual Studio 2008. In Visual Studio
2010 many of these issues have been fixed.

If you’re using Visual Studio, don’t forget to switch on the “Suppress JIT optimization on module load” option in the Tools –
Options – Debugging – General dialog. And, when possible, use a debug build (of FParsec) for debugging.

## 5.11.2 Tracing a parser

Occasionally you have a parser that doesn’t work as expected and playing around with the input or staring at the code long enough just isn’t
enough for figuring out what’s wrong. In such cases the best way to proceed usually is to trace the execution of the parser. Unfortunately,
stepping through the parser under a debugger can be quite tedious, because it involves stepping through long sequences of nested invocations of
parser combinators. A more convenient approach often is to output tracing information to the console or a logging service.

A simple helper function for printing trace information to the console could like the following example:

```fsharp
let (<!>) (p: Parser<_,_>) label : Parser<_,_> =
    fun stream ->
        printfn "%A: Entering %s" stream.Position label
        let reply = p stream
        printfn "%A: Leaving %s (%A)" stream.Position label reply.Status
        reply
```

To demonstrate how you could use such a tracing operator, let’s try to debug the following buggy (and completely silly) parser:

```fsharp
let number = many1Satisfy isDigit

let emptyElement = pstring "[]" : Parser<_,unit>
let numberElement = pstring "[" >>. number .>> pstring "]"
let nanElement = pstring "[NaN]"

let element = choice [emptyElement
                      numberElement
                      nanElement] .>> spaces

let elements : Parser<_,unit> = many element
```

The following test run shows that the above parser is indeed buggy:

```fsharp
> run elements "[] [123] [NaN]";;
val it : ParserResult<string list,unit> = Failure:
Error in Ln: 1 Col: 11
[] [123] [NaN]
          ^
Unknown Error(s)
```

You probably don’t need trace information to figure out why the `"NaN"` bit of the string doesn’t get parsed, but let’s pretend you do. Obviously, there’s something wrong with the
`element` parser. To find out what’s wrong, let’s decorate the `element` parser and all subparsers with the `<!>` operator and
an appropriate label:

```fsharp
let number = many1Satisfy isDigit <!> "number"

let emptyElement  = pstring "[]"                           <!> "emptyElement"
let numberElement = pstring "[" >>. number .>> pstring "]" <!> "numberElement"
let nanElement    = pstring "[NaN]"                        <!> "nanElement"

let element = choice [emptyElement
                      numberElement
                      nanElement] .>> spaces <!> "element"

let elements  : Parser<_,unit> = many element
```

If you now run the parser on the same input as before, you get the following output:

```fsharp
> run elements "[] [123] [NaN]";;
(Ln: 1, Col: 1): Entering element
(Ln: 1, Col: 1): Entering emptyElement
(Ln: 1, Col: 3): Leaving emptyElement (Ok)
(Ln: 1, Col: 4): Leaving element (Ok)
(Ln: 1, Col: 4): Entering element
(Ln: 1, Col: 4): Entering emptyElement
(Ln: 1, Col: 4): Leaving emptyElement (Error)
(Ln: 1, Col: 4): Entering numberElement
(Ln: 1, Col: 5): Entering number
(Ln: 1, Col: 8): Leaving number (Ok)
(Ln: 1, Col: 9): Leaving numberElement (Ok)
(Ln: 1, Col: 10): Leaving element (Ok)
(Ln: 1, Col: 10): Entering element
(Ln: 1, Col: 10): Entering emptyElement
(Ln: 1, Col: 10): Leaving emptyElement (Error)
(Ln: 1, Col: 10): Entering numberElement
(Ln: 1, Col: 11): Entering number
(Ln: 1, Col: 11): Leaving number (Error)
(Ln: 1, Col: 11): Leaving numberElement (Error)
(Ln: 1, Col: 11): Leaving element (Error)
val it : ParserResult<string list,unit> = Failure:
Error in Ln: 1 Col: 11
[] [123] [NaN]
          ^
Unknown Error(s)
```

This trace log clearly reveals that the `element` parser failed because the `numberElement` parser failed after consuming the left bracket and thus the `choice` parser never got to try the the `nanElement` parser. Of course, this issue could be easily avoided by factoring out the bracket
parsers from the `emptyElement`, `numberElement` and `nanElement` parsers. Also, if we had used `many1SatisfyL` instead of `manySatisfy` for the `number` parser, we would have gotten an error message more descriptive than “Unknown
error(s)” (see the chapter on customizing error messages).

Footnotes:

| [1] | Although, debugging a parser written with a combinator library is often still easier than debugging one generated by an opaque parser generator tool. |
| --- | --- |

# 5.3 Internals of a simple Parser function

In the beginning of this user’s guide we noted that `asciiLower` “parses” a lower case ASCII char and that `skipString` “skips” over a string, but we haven’t yet explained what it actually means for a `Parser` function to “parse”
a letter or “skip” a string. That’s what we will do in this chapter. To explain how `Parser` functions work, we will discuss the implementation
of a simple string parser. This also gives us the opportunity to explain some important details about the `Reply` and `CharStream` types.

## 5.3.1 The code

The parser whose implementation we will discuss in this chapter is

```fsharp
val stringReturn: string -> 'a -> Parser<'a,'u>
```

Like `skipString str` the parser `stringReturn str result` skips over the string `str`, but it returns `result` as part of its reply value, instead of the `unit` value `()` that `skipString str` returns. This makes `stringReturn` a bit more general than `skipString`. Indeed, the two library parsers `pstring` and `skipString` are actually implemented with the help of `stringReturn`. For example, `skipString str` is defined as `stringReturn str ()`.

A simplified version[1] of the actual implementation of `stringReturn` in the library is

```fsharp
let stringReturn str result : Parser<_,_> =                                // 1
    checkStringContainsNoNewlineChar str "pstring/skipString/stringReturn" // 2
    let error = expectedString str                                         // 3
    fun stream ->                                                          // 4
        if stream.Skip(str) then                                           // 5
            Reply(result)                                                  // 6
        else                                                               // 7
            Reply(Error, error)                                            // 8
```

Let’s start with the general structure of this implementation: We define a function `stringReturn` with two parameters that returns a function closure. The type annotation `: Parser<_,_>` on line 1 fixes
the type of the returned function closure to `Parser<'a,'u>` and in particular constrains the type of its argument to `CharStream<'u>`. Remember, the type `Parser<'a,'u>` is simply an abbreviation for `CharStream<'u> -> Reply<'a>`, where `'a` represents the result type and `'u` the
user state type.

Implementing our parameterized parser as a function returning a parser closure allows us to factor out common setup work that only needs to be
done once for every parser.[2] In this case we only need to
check once (line 2) whether the string contains a newline char, i.e. `'\r'` or `'\n'`, (we’ll explain below why this is necessary) and in line 3 we preconstruct the error message that is later used whenever the parser is applied and doesn’t find `str` in the input (we’ll write more about error messages in later chapters).

The actual parsing logic is completely straightforward: On line 5 the parser calls the CharStream’s `Skip` method with the argument
`str`. If the next chars in the stream match `str`, `Skip` advances the stream’s position by the length of the passed string and returns `true`; otherwise, it doesn’t change the position of the stream and returns `false`. Thus, if the string is skipped, the parser returns with a `Reply` value containing the result (line 6). Otherwise,
it returns a `Reply` with the preconstructed error
message (line 8).

## 5.3.2 The Reply type

This is a good time to discuss the `Reply` type in a
little more detail.

```fsharp
type Reply<'TResult> = struct
  new: 'TResult -> Reply<'TResult>
  new: ReplyStatus * ErrorMessageList -> Reply<'TResult>
  new: ReplyStatus * 'TResult * ErrorMessageList -> Reply<'TResult>

  val mutable Status: ReplyStatus
  /// If Status <> Ok then the Result value is undefined and may be null.
  val mutable Result: 'TResult
  val mutable Error: ErrorMessageList
end
```

Similar to a tuple, a `Reply` can be seen as an
aggregate of it three fields: `Status`,
`Result` and `Error`. The `Status` field contains a `ReplyStatus` enum value indicating whether the parser succeeded (`Ok`) or failed (`Error` or `FatalError`). By returning a `FatalError` instead of an `Error` a parser can signal that no error recovery should be
tried (except through backtracking mechanisms, which we explain later). If the `Status` is `Ok`, the `Result` field contains the parser result; otherwise, its value
is undefined (and `null`). The `Error` field holds a list of error messages in the form of
an `ErrorMessageList` value. An empty `ErrorMessageList` is represented as a `null` value.

The 1‐argument constructor we use in line 6 sets the status to `Ok` and the result value to `result`. The 2‐argument constructor we use in line 8 sets the status to `Error` and the error message to `error`. The `Reply` type also
defines a 3‐argument constructor, which simply sets the fields to the respective argument values. The default valuetype constructor with 0
arguments initializes the `Reply` value to `Reply(Error, null)`.

The error messages returned in the `Reply` value
implicitly refer to the current stream position. Since the `ErrorMessage` values stored in the `ErrorMessageList` do not themselves contain an
error position, they can only be interpreted together with the position of the `CharStream` as it is when the parser returns.

## 5.3.3 The parser state and the line and column count

Usually one `CharStream<'u>` instance is created per input file and all parser functions
involved in parsing elements of the same file are passed the same `CharStream` instance. Since calling the methods of a `CharStream` may change its state, parser functions have to be
careful about when and how they change the `CharStream` state, because it obviously may affect all parsers subsequently called.

In the example above, `stringReturn` only advances the stream position when it succeeds. This makes it an *atomic* string parser,
because it does not consume input if only the beginning of the argument string matches the input. Whether or not a parser consumes input before
it fails has important implications for the error handling, as we will discuss later in this user’s guide.

Except for the freely customizable `UserState`, all the mutable state information in the `CharStream<'u>` instance pertains to the location of the next char in the text stream. The most
important element of the state is the char `Index`, which uniquely identifies the UTF‐16 char in the stream. In addition to the index of the next char, the
`CharStream` also keeps track of char’s
`Line` number and the index
of the first char in the line, the `LineBegin`. By combining the `Index` and `LineBegin` we can calculate a `Column`. The `CharStream`’s `Name` serves as a description or identifier for
the stream.

Only the char index is strictly necessary for the core stream functionality. We also store the other pieces of state information in a `CharStream<'u>` instance because having all parser state information in one place reduces complexity
and allows us to expose a more convenient API to `Parser` functions.

Note

The `CharStream<'u>.State` property returns a snapshot of all
the mutable state components in the form of a `CharStreamState<'u>` value.

The state information that is exposed through the `CharStream<'u>.State` property is
*all* the state that is tracked by `FParsec` parsers, which is why we also refer to
it as *the parser state*.[3]

Ideally, the `CharStream` class would
keep track of the column and line count in a completely automated fashion. Ideally, the `CharStream` class would give the user a way to freely specify
the recognized set of newline character sequences and all `CharStream` methods then would automatically detect such newlines in the input. Unfortunately, such a configuration
option would be difficult to implement efficiently and would likely have a severe impact on performance (at least in comparison to the
hard‐coded alternative, and with the current language and compiler support).

Since the `CharStream` can’t provide
automatic support for all possible notions of a newline, it exposes two sets of methods in its interface. One set provides the basic stream
operations, such as skipping a certain number of UTF‐16 chars or matching a string with the stream content. These methods come without any
automatic newline detection, but they offer optimal performance and give the user complete freedom to manually register any kind of newline. The
other set of methods provides some frequently needed higher‐level text operations, such as skipping over a sequence of whitespace chars or
reading a sequence of chars satisfying a given predicate function. These other methods automatically detect any of the 3 standard newline char
sequences `"\n"`,
`"\r\n"` and `"\r"`, because that’s the notion of a newline used by most text applications. In combination both sets of methods
cover the needs of a majority of text parsers in a convenient and efficient manner.

Note

Maybe you wonder why we don’t just leave the line and column count completely to the user instead of complicating the `CharStream` API. The reason we keep track of a line count in
the `CharStream` class is that most
non‐trivial text‐parsing applications require a line count for error reporting purposes. Implementing it at a relatively low API level brings
significant performance advantages and relieves higher‐level API users from constantly having to code around the special case of newline
chars.

If you have a look at the reference documentation for `CharStream`, you’ll see that the `CharStream` methods that automatically detect newlines are easily discernible by their name. The `Skip` method we used in the
above example does *not* belong to these methods, which is why we have to make sure in line 2 that the string
doen’t contain any newlines. In practice one hardly ever uses a parser like `stringReturn` with a string containing a newline,
hence lifting this restriction wouldn’t be worth the effort, especially since simple workarounds are available.[4]

Footnotes:

| [1] | The library version is a bit more complicated because it contains optimized paths for argument strings with only 1 or 2 chars. |
| --- | --- |
| [2] | Even parsers without a parameter, like e.g. `asciiLower`, are actually compiled as properties returning a new function object every time they are called. This is because the user state type variable makes `asciiLower` generic, while function values can only have a non‐generic type. |
| [3] | Strictly speaking, a `CharStream<'a>` instance has a little more publically observable mutable state than the one that is also exposed through the `State` property. For example, the `MinRegexSpace` configuration parameter is not tracked in the `State` parameter. Another example is the value of the `IndexOfLastCharPlus1` property which changes once the last char of the stream is detected. However, there shouldn’t be a reason that a parser needs to restore the old values of these properties upon backtracking, so we just treat these properties as constant and ignore them when we discuss the mutable `CharStream` state. |
| [4] | For example, `stringReturn "str1\nstr2" result` can be replaced with `attempt (skipString "str1" >>. newline >>. stringReturn "str2" result)`. |

# 5.12 Performance optimizations

In the past, the relatively poor performance of parser combinator libraries has often been cited as the primary impediment to their more
widespread adoption. For this reason optimal performance stood front and center as a design goal during the development of FParsec and a lot of
effort has been spent on optimizing parsing speed. As a result, FParsec has become so fast that parsers implemented with FParsec often
significantly outperform parsers created by parser generator tools like fslex & fsyacc.

In general, a parser implemented in FParsec can get close to the performance of a hand‐optimized recursive‐descent parser written in C#. Due to
the multi‐layered architecture of the FParsec API, you always have the option to fall back to the lower‐level API should a particular parser
component implemented with the high‐level API turn out to be too slow. Hence, if you choose FParsec for implementing your parsers, you don’t have
to worry that performance will become a reason for switching away from FParsec.

## 5.12.1 Performance guidelines

If you strive for optimal performance in your parser applications, try to adhere to the following guidelines:

Avoid backtracking

Try to avoid backtracking where possible. Sometimes it’s already enough to factor out a common prefix from a parser expression to avoid
backtracking, e.g. by transforming `(prefix >>? p1) <|> (prefix >>? p2)` to `prefix >>. (p1 <|> p2)`. Some simple backtracking can also be avoided by
parsing whitespace as trailing whitespace instead of leading whitespace.

If you’re designing a programming or markup language, you should try to minimize the need for backtracking, both to simplify parsing and to
avoid exponential worst‐case behaviour.

Prefer specialized parsers

FParsec provides a number of specialized parsers and combinators for various purposes. Using more specialized primitives instead of
reimplementing them with generic combinators will often safe you time and improve parsing speed.

In particular:

-
Prefer the `skip...` variants of parsers and combinators if you
don’t need the parser results.

- Parse whitespace with the built‐in whitespace parsers.

- Parse numbers with the built‐in number parsers.

-
Prefer to parse strings with the `many[1]Satisfy[2][L]` parsers.

-
Consider parsing unicode identifiers with the `identifier` parser.

Construct parsers once

Constructing a parser can be relatively expensive in comparison to a single invocation of the parser. Hence, if you repeatedly apply the
same parser, you should make sure that you construct the parser only once, either by preconstructing it at the beginning or by lazily
constructing the parser and then caching it.

Usually the place where parsers get inadvertently constructed more than once is inside closures.

For example, if you have a local function like

```fsharp
fun stream ->
    let reply = (parser1 >>. parser2) stream
    if reply.Status = Ok then // ...
    else // ...
```

you should avoid the repeated construction of `parser1 >>. parser2` every
time the closure is called by moving the construction outside of the closure, as in

```fsharp
let parser = parser1 >>. parser2
fun stream ->
    let reply = parser stream
    if reply.Status = Ok then //...
    else // ...
```

Also, you shouldn’t wrap a parser expression inside a function just to avoid F#’s value restriction if you can achieve the same goal with a
type annotation. For example, you should **not** try to fix the compiler error in the first example of the tutorial chapter on F#’s value restriction by replacing

```fsharp
let p = pstring "test"
```

with

```fsharp
let p stream = pstring "test" stream
```

Avoid `parse {...}` expressions

See Why the monadic syntax is slow.

Avoid `regex` parsers

The `regex` parser parses a
string by applying a .NET regular expression to the input. Since .NET regular expressions are relatively slow, you should reserve the use of
the `regex` parser for patterns
that you can’t easily express with other FParsec parsers and combinators.

Consider optimizing large `choice`
parsers

Formal grammars for programming languages or DSLs often have one or two grammar rules at their core that essentially just enumerate a long
list of possible ways to form a statement or expression in that language. A straightforward FParsec implementation of such a grammar rule
typically uses the `choice`
combinator to combine a list of parsers for all the alternatives.

Usually such an implementation with a large `choice`‐based parser will do just fine. However, if parsing performance is critical for your application,
replacing a large `choice`
parser with a custom‐made combinator can be an optimization with a high benefit‐cost ratio. The next section explains this optimization in
more detail.

## 5.12.2 Low‐level parser implementations

FParsec’s high‐level API consists of its built‐in parsers and combinators in the `Primitives` and `CharParsers` module. The high‐level API allows you to easily construct
parsers in a concise and rather declarative way. Usually you will author most of your parsers using the high‐level API, because that’s the most
productive way to do it.

However, sometimes you might find that a specific piece of parser functionality is a bit inconvenient to express through the high‐level API or
that the high‐level implementation isn’t as fast as you had hoped for. In those situations it’s a great advantage that FParsec allows you to
drop down to the low‐level API, so that you can implement your own special‐purpose parser and combinator primitives.

We have already covered the basics of the low‐level API in the chapters on the internals of
a simple parser function and applying parsers in sequence. In this section we will discuss
some examples that demonstrate how you can use low‐level parser implementations for optimization purposes.

One example of a parser implemented using the low‐level API is contained in the samples folder of the FParsec distribution in samples/FSharpParsingSample/FParsecVersion/parser.fs. It is a parser for an identifier string that is not identical with a
keyword.

The low‐level implementation uses another parser, `identifierString`, to parse an identifier
string and then backtracks when the parsed string is a keyword:

```fsharp
let identifier : Parser<string, unit> =
    let expectedIdentifier = expected "identifier"
    fun stream ->
        let state = stream.State
        let reply = identifierString stream
        if reply.Status <> Ok || not (isKeyword reply.Result) then reply
        else // result is keyword, so backtrack to before the string
            stream.BacktrackTo(state)
            Reply(Error, expectedIdentifier)
```

The same parser could also be implemented with the high‐level API:

```fsharp
let identifier =
    attempt (identifierString
             >>= fun str ->
                     if not (isKeyword str) then preturn str
                     else pzero) <?> "identifier"
```

The high‐level version is a bit more concise, but whether it is also easier to understand is debatable. The low‐level version seems at least a
bit more self‐explanatory and hence is probably more accessible to new FParsec users. Since the low‐level implementation is also significantly
faster than the high‐level one, this is a good example for a parser that can be improved through a low‐level implementation.

If you wanted to optimize the performance of the identifier parser even more, you could replace the `identifierString` parser invocation with direct calls to `CharStream` methods. However, whether the potential performance
gain would be worth the loss in code modularity and maintainability is questionable. A more promising optimization often is to integrate the
identifier parser into a higher‐level `choice`‐based parser, like it is done below in the last example of this section.

`choice` parsers with long list of
argument parsers are performance‐wise one of the weakest spots of FParsec’s high‐level API. As we noted in the previous section, formal grammars
for programming languages or DSLs often have one or two grammar rules at their core that essentially just enumerate a long list of possible ways
to form a statement or expression in that language. A straightforward implementation of such a grammar rule using the `choice` combinator yields only sub‐optimal performance,
since the `choice` parser has no
knowledge about its argument parsers and has to try one parser after another.

This makes large `choice`‐based
parsers an excellent optimization opportunity. With your knowledge about the parser grammar you can often narrow down the set of possible
parsers just by peeking at the following one or two chars in the input. Having identified the set of possible parsers (often only consisting of
one parser), you can then considerably speed up the dispatch to the right subparser.

For example, take a look at the JSON‐value parser from the tutorial:

```fsharp
choice [jobject
        jlist
        jstring
        jnumber
        jtrue
        jfalse
        jnull]
```

If you look at the definitions for the argument parsers, you’ll see that in almost all cases one can decide which parser should handle the input
just based on the next char in the input. Hence, we could replace the `choice`‐based parser with the following low‐level
implementation:

```fsharp
let error = expected "JSON value"
fun (stream: CharStream<_>) ->
    match stream.Peek() with
    | '{' -> jobject stream
    | '[' -> jlist stream
    | '"' -> jstring stream
    | 't' when stream.Skip("true")  -> Reply(JBool true)
    | 'f' when stream.Skip("false") -> Reply(JBool false)
    | 'n' when stream.Skip("null")  -> Reply(JNull)
    | _ ->
        let stateTag = stream.StateTag
        let mutable reply = jnumber stream
        if reply.Status = Error && stateTag = stream.StateTag then
           reply.Error <- error
        reply
```

A drawback of such a low‐level implementation is that you have to be a bit careful not to overlook any of the possible grammar cases. This is
why we applied the `jnumber` parser in the “catch‐all” case, so that we don’t
depend on the precise grammar rules for numbers.

You also need to consider how the low‐level implementation affects error messages. When a `choice` parser fails, it will generate an error message
with the error messages from all the argument parsers it tried. This gives a human reader usually enough context to understand the error. For a
low‐level implementation it can take a little more effort to ensure that the error messages for every case contain enough information about the
grammar context. For example, in our implementation above we had to replace the default error message by `jnumber` with a custom one, so that the error message generated by the catch‐all case doesn’t create the impression that
a JSON value can only be a number.

By now it is probably obvious that a low‐level parser implementation can actually be quite simple to write, but that it also comes at a certain
cost in terms of code modularity and maintainability. Having the option of a low‐level implementation can certainly be what saves a project in
certain situations and should give you some peace of mind with regard to parser performance, but generally you should only consider it as a
backup option for those cases where you really need it.

The following example shows again how you can replace a `choice`‐based parser with a low‐level implementation, this time with a grammar that is a bit more representative of
a typical programming language:

```fsharp
type Expr = Number float
          | LetBinding ...
          | IfThenElse ...
          | ...

type UserState = //...

type Parser<'result> = Parser<'result, UserState>

type Keyword = None = 0
             | If   = 1
             | Let  = 2
             // ...

let stringToKeyword = createStaticStringMapping
                          Keyword.None
                          ["if", Keyword.If
                           "let", Keyword.Let
                           // ...
                          ]

let str s = pstring s

let identifierString : Parser<string> = // ...

let identifierRest (id: string) : Parser<Expr> = ...

let number : Parser<Expr> = // ... (parser for floating-point number)

let ifThenElseRest   : Parser<Expr> = // ...
let letBindingRest   : Parser<Expr> = // ...
let exprInParensRest : Parser<Expr> = // ...

// The parser after this comment is a replacement for
//     let identifierStringButNoKeyword =
//         (* implementation like identifier parser in the first example above *)
//
//     let identifier   : Parser<Expr> = identifierStringButNoKeyword
//                                       >>= identifierRest
//
//     let ifThenElse   : Parser<Expr> = str "if"  >>. ifThenElseRest
//     let letBinding   : Parser<Expr> = str "let" >>. letBindingRest
//     let exprInParens : Parser<Expr> = str "("   >>. exprInParensRest
//
//     let expr = choice [identifierStringNoKeyword
//                        number
//                        ifThenElse
//                        exprInParens
//                        // ...
//                       ]
//
let expr : Parser<Expr> =
  fun stream ->
    let stateTag = stream.StateTag
    let reply = identifierString stream
    if reply.Status = Ok then
      match stringToKeyword reply.Result with
      | Keyword.None -> identifierRest reply.Result stream
      | Keyword.If   -> ifThenElseRest stream
      | Keyword.Let  -> letBindingRest stream
      // ...
    elif reply.Status = Error && stateTag = stream.StateTag then // no identifier
      match stream.Peek() with
      | '(' -> stream.Skip(); exprInParensRest stream
      | c when isDigit c -> number stream
      // ...
    else // error within identifier string
      Reply(reply.Status, reply.Error)
```

# 5.13 Tips and tricks

Contents

| 1 | Parallel parsing |
| --- | --- |
| 2 | Dispatching parsers through a dictionary |
| 3 | Memoizing parsers |
| 4 | Parsing F# infix operators |

## 5.13.1 Parallel parsing

If your parser grammar is suitable for parallel parsing, parallelizing the parser has the potential to dramatically accelerate parsing on
multi‐core machines. In the following we will shortly discuss requirements and strategies for parallelizing an FParsec parser.

For a parser grammar to be well suited for parallel parsing, the grammar and the typical input must satisfy the following two criteria:

- Parts of the input must be independently parseable, i.e. parts must be parseable without knowlege about the other parts.

- These parts must be large enough and easily enough identifiable within the total input.

Often, the easiest and most beneficial way to parallelize the parsing stage of an application is to parse multiple input files in parallel. In
the simplest case you have multiple independent “compilation units” that can be parsed in parallel. This works even for C/C++,
where a badly designed preprocesser generally makes efficient parsing quite hard. In many programming languages and markup languages you can
also parse in parallel files that are “included”, “opened” or “imported” within source files. However,
this usually only works if the language allows such includes only at well‐defined points in the grammar. In languages like C/C++, where the
unstructured text content of other files can be included at essentially arbitrary positions in the source, parsing the included files in
parallel is generally quite hard. (In C/C++ it’s even hard to avoid parsing the same file multiple times when it is included multiple times).

If you’re dealing with large input files or very slow parsers, it might also be worth trying to parse multiple sections within a single file in
parallel. For this to be efficient there must be a fast way to find the start and end points of such sections. For example, if you are parsing a
large serialized data structure, the format might allow you to easily skip over segments within the file, so that you can chop up the input into
multiple independent parts that can be parsed in parallel. Another example could be a programming languages whose grammar makes it easy to skip
over a complete class or function definition, e.g. by finding the closing brace or by interpreting the indentation. In this case it
*might* be worth not to parse the definitions directly when they are encountered, but instead to skip over them, push their text content
into a queue and then to process that queue in parallel.

Here are some tips for parallel parsing with FParsec:

-
All FParsec parsers are thread‐safe and can be safely applied concurrently to different `CharStream` instances, as long as you don’t introduce mutable
shared state yourself.

-
`CharStream` instances are not
thread‐safe and a single instance must not be accessed concurrently.

-
However, you can call the `CreateSubstream` method to create a substream for a `CharStream`. A `CharStream` and its substreams can be safely accessed
concurrently.

-
If you want to parse multiple files in parallel, you should also create the `CharStream` instances in parallel, because the `CharStream` constructors that accept file
paths or binary streams perform I/O operations that benefit from parallelization.

-
If you parallelize your parser, consider introducing an option for switching off parallel execution, since debugging a multi‐threaded parser is
harder than debugging a single‐threaded one.

## 5.13.2 Dispatching parsers through a dictionary

A technique that is often useful for making a parser modular and easily extensible is to store `Parser` functions in dictionaries and then to delegate
parsing to one of the `Parser`
functions in the dictionary based on the input.

For example, a parser for a markup language could be implemented by defining a generic tag parser that delegates the parsing of the tagged
content to a specific parser for the respective tag name. The following code shows how this could be done:

```fsharp
open FParsec
open System.Collections.Generic

// For simplicity we don't define a full-blown markup language here,
// just a parser for two simple non-recursive "tags" in square brackets.
// The chapter on "parsing with user state" contains a slightly more developed
// sample for a markup language, though without a dictionary-based tag parser.

type Tag = Bold of string
         | Url of string * string

// We store the tag parser dictionary in the user state, so that we can
// concurrently parse multiple input streams with the same parser instance
// but differerent tag dictionaries.

type TagParserMap = Dictionary<string,Parser<Tag,UserState>>

and UserState = {
        TagParsers: TagParserMap
     }

let defaultTagParsers = TagParserMap()

let isTagNameChar1 = fun c -> isLetter c || c = '_'
let isTagNameChar = fun c -> isTagNameChar1 c || isDigit c
let expectedTag = expected "tag starting with '['"

let tag : Parser<Tag, UserState> =
  fun stream ->
    if stream.Skip('[') then
        let name = stream.ReadCharsOrNewlinesWhile(isTagNameChar1, isTagNameChar,
                                                   false)
        if name.Length <> 0 then
            let mutable p = Unchecked.defaultof<_>
            if stream.UserState.TagParsers.TryGetValue(name, &p) then p stream
            else
                stream.Skip(-name.Length)
                Reply(Error, messageError ("unknown tag name '" + name + "'"))
        else Reply(Error, expected "tag name")
    else Reply(Error, expectedTag)

let str s = pstring s
let ws = spaces
let text = manySatisfy (function '['|']' -> false | _ -> true)

defaultTagParsers.Add("b", str "]" >>. text .>> str "[/b]" |>> Bold)

defaultTagParsers.Add("url",      (str "=" >>. manySatisfy ((<>)']') .>> str "]")
                             .>>. (text .>> str "[/url]")
                             |>> Url)

let parseTagString str =
    runParserOnString tag {TagParsers = TagParserMap(defaultTagParsers)} "" str
```

```fsharp
> parseTagString "[b]bold text[/b]";;
val it : ParserResult<Tag,UserState> = Success: Bold "bold text"

> parseTagString "[url=http://tryfsharp.org]try F#[/url]";;
val it : ParserResult<Tag,UserState> =
  Success: Url ("http://tryfsharp.org","try F#")

> parseTagString "[bold]test[/bold]";;
val it : ParserResult<Tag,UserState> = Failure:
Error in Ln: 1 Col: 2
[bold]test[/bold]
 ^
unknown tag name 'bold'
```

## 5.13.3 Memoizing parsers

If your parser implementation backtracks a lot when parsing typical inputs and as a result repeatedly applies some `Parser` functions at the same input position, it can be
beneficial to memoize these `Parser`
functions, i.e. cache their results for each input position.

In the extreme case, memoization can mean the difference between linear and exponential
execution times. In practice, FParsec is typically used for formal grammars that hardly require any extensive backtracking, so that memoization
would usually only have a negative affect on performance.

In situation where you really do need to memoize parsers, you can work with a generic `memoize` combinator like the one in the following example:

```fsharp
open FParsec
open System.Collections.Generic

// We need a place to store the cached parser results. Since we want parser
// instances to be able to concurrently access different caches for different
// input streams, we will use a user state variable for this purpose. Since we
// don't want the backtracking to undo changes to the cache,  we will use a
// mutable dictionary for this purpose.

type UserState = {
        MemoCache: Dictionary<MemoKey, obj>
        // ...
    }

// An entry in the MemoCache must be uniquely identified by its MemoKey. In this
// example the MemoKey includes the stream index value and a reference to the
// memoized parser instance. Should the result of a memoized Parser function in
// your implementation also depend on the UserState value, you will have to
// extend the MemoKey with a UserState member. Similarly, if you want to cache
// results for more than one stream in the MemoCache, you'll have to extend the
// MemoKey with an identifier for the stream.

and [<CustomEquality; NoComparison>]
    MemoKey = struct
        new (parser: obj, stream: CharStream) =
            {Parser = parser; Index = stream.Index}

        val Parser: obj
        val Index: int64

        interface System.IEquatable<MemoKey> with
            member t.Equals(other: MemoKey) =
                t.Index = other.Index && t.Parser = other.Parser

        override t.Equals(otherObj: obj) =
            match otherObj with
            | :? MemoKey as other ->
                t.Index = other.Index && t.Parser = other.Parser
            | _ -> false

        override t.GetHashCode() = int32 t.Index
end

/// Returns a memoized version of the argument parser
let memoize (p: Parser<'a,UserState>) : Parser<'a,UserState> =
    fun stream ->
        let key = MemoKey(p, stream)
        let memoCache = stream.UserState.MemoCache
        let mutable boxedReply = null
        if memoCache.TryGetValue(key, &boxedReply) then
            boxedReply :?> Reply<'a>
        else
            let reply = p stream
            memoCache.Add(key, box reply)
            reply
```

## 5.13.4 Parsing F# infix operators

F# supports user‐definable infix operators whose precedence and associativity depend on the first chars of the operator name. For example, the
F# spec states that operators that start with `*` are left‐associative, while operators that start with `**` are right associative and have a higher precedence, so that `1*2*.3**4**.5` is parsed as `((1*2)*.(3**(4 **.5)))`.

Since the precedence and associativity rules are fixed, you can parse F# expressions with a static operator precedence grammar, i.e. without
having to reconfigure the parser when a new operator is defined in the parsed source code. However, it’s probably not immediately obvious how to
do this with FParsec’s `OperatorPrecedenceParser` class (OPP), since the OPP normally expects all possible operators to be (individually)
specified before they are used.

The trick to supporting whole classes of operator names without having to reconfigure the OPP at run‐time is to shift part of the operator
parsing to the after‐string‐parser, like in the following example:

```fsharp
open FParsec

type Expr = InfixOpExpr of string * Expr * Expr
          | Number of int

let ws  = spaces  // whitespace parser

let isSymbolicOperatorChar = isAnyOf "!%&*+-./<=>@^|~?"
let remainingOpChars_ws = manySatisfy isSymbolicOperatorChar .>> ws

let opp = new OperatorPrecedenceParser<Expr, string, unit>()
opp.TermParser <- pint32 .>> ws |>> Number

// a helper function for adding infix operators to opp
let addSymbolicInfixOperators prefix precedence associativity =
    let op = InfixOperator(prefix, remainingOpChars_ws,
                           precedence, associativity, (),
                           fun remOpChars expr1 expr2 ->
                               InfixOpExpr(prefix + remOpChars, expr1, expr2))
    opp.AddOperator(op)

// the operator definitions:
addSymbolicInfixOperators "*"  10 Associativity.Left
addSymbolicInfixOperators "**" 20 Associativity.Right
// ...
```

```fsharp
> run opp.ExpressionParser "1*2*.3**4**.5";;
val it : ParserResult<Expr,unit> = Success
InfixOpExpr
  ("*.", InfixOpExpr ("*", Number 1, Number 2),
         InfixOpExpr ("**", Number 3, InfixOpExpr ("**.", Number 4, Number 5)))
```

If you use the after‐string‐parser in this manner for operators that can lead to operator conflicts in the input, e.g. non‐associative
operators, then you also need to replace the default `OperatorConflictErrorFormatter`, since otherwise the default formatter may print truncated operator names:

```fsharp
addSymbolicInfixOperators "<"  1 Associativity.None
```

```fsharp
> run opp.ExpressionParser "1 <= 2 <=. 3";;
val it : ParserResult<Expr,unit> = Failure:
Error in Ln: 1 Col: 9
1 <= 2 <=. 3
        ^
The infix operator '<' (precedence: 1, non-associative) conflicts with the
infix operator '<' (precedence: 1, non-associative) on the same line at column 3.
```

An error formatter that prints the full operator names could look like the following:

```fsharp
opp.OperatorConflictErrorFormatter <-
  fun (pos1, op1, afterString1) (pos2, op2, afterString2) ->
    let msg = sprintf "The operator '%s' conflicts with the previous operator '%s' at %A."
                       (op2.String + afterString2)
                       (op1.String + afterString1) pos1
    messageError msg
```

```fsharp
> run opp.ExpressionParser "1 <= 2 <=. 3";;
val it : ParserResult<Expr,unit> = Failure:
Error in Ln: 1 Col: 9
1 <= 2 <=. 3
        ^
The operator '<=.' conflicts with the previous operator '<=' at (Ln: 1, Col: 3).
```

# 6.1 Parser overview

- Parsing single chars

- Parsing strings directly

- Parsing strings with the help of other parsers

- Parsing numbers

- Parsing whitespace

- Chaining and piping parsers

- Parsing sequences

- Parsing alternatives and recovering from errors

- Conditional parsing and looking ahead

- Customizing error messages

-
User state handling and getting the input stream position

| Parser | Description |
| --- | --- |
| **`pchar c`** (variants: `skipChar`, `charReturn`) | Parses the char `c`. |
| **`anyChar`** (variant: `skipAnyChar`) | Parses any one char. |
| **`satisfy f`** (variants: `(skipS|s)atisfy[L]`) | Parses any one char for which the predicate function `f` returns `true`. |
| **`anyOf str`** (variant: `skipAnyOf`) | Parses any one char in the string `str`. |
| **`noneOf str`** (variant: `skipNoneOf`) | Parses any one char not in the string `str`. |
| **`letter`** (variants: `lower`, `upper`) | Parses any one unicode letter char identified by `System.Char.IsLetter`. |
| **`asciiLetter`** (variants: `asciiLower`, `asciiUpper`) | Parses any one char in the range `'a'` ‐ `'z'` and `'A'` ‐ `'Z'`. |
| **`digit`** (variants: `hex`, `octal`) | Parses any one char in the range `'0'` ‐ `'9'`. |

| Parser | Description |
| --- | --- |
| **`pstring str`** (variants: `skipString`, `stringReturn`) | Parses the string `str`. |
| **`pstringCI str`** (variants: `skipStringCI`, `stringCIReturn`) | Parses any string that case‐insensitively matches the string `str`. |
| **`anyString n`** (variants: `skipAnyString`) | Parses any sequence of `n` chars. |
| **`restOfLine skipNewline`** (variant: `skipRestOfLine`) | Parses any chars before the end of the line and, if `skipNewline` is `true`, skips to the beginning of the next line (if there is one). |
| **`charsTillString str skipString nMax`** (variants: `charsTillStringCI`, `skipCharsTillString[CI]`) | Parses all chars before the first occurance of the string `str` and, if `skipString` is `true`, skips over `str`. Fails if more than `nMax` chars come before `str`. |
| **`manySatisfy f`** (variant: `skipManySatisfy`) | Parses a sequence of *zero* or more chars that satisfy the predicate function `f` (i.e. chars for which `f` returns `true`). |
| **`manySatisfy2 f1 f`** (variant: `skipManySatisfy2`) | Parses a sequence of *zero* or more chars, where the first char must satisfy the predicate function `f1` and the remaining chars must satisfy `f`. |
| **`many1Satisfy f`** (variants: `(skipM|m)any1Satisfy[2][L]`) | Parses a sequence of *one* or more chars that satisfy the predicate function `f`. |
| **`manyMinMaxSatisfy nMin nMax f`** (variants: `(skipM|m)anyMinMaxSatisfy[2][L]`) | Parses a sequence of `nMin` or more chars that satisfy the predicate function `f`, but not more than `nMax` chars. |
| **`regex pattern`** | Parses a sequence of *one* or more chars matched by the .NET regular expression string `pattern`. |
| **`identifier options`** | Parses a Unicode identifier. |

| Parser | Description |
| --- | --- |
| **`manyChars cp`** (variants: `manyChars2`) | Parses a sequence of *zero* or more chars with the char parser `cp`. |
| **`many1Chars cp`** (variants: `many1Chars2`) | Parses a sequence of *one* or more chars with the char parser `cp`. |
| **`manyCharsTill cp endp`** (variants: `manyCharsTill[Apply][2]`) | Parses chars with the char parser `cp` until the parser `endp` succeeds. Stops after `endp`. |
| **`manyStrings sp`** (variant: `many[1]Strings[2]`) | Parses a sequence of *zero* or more strings with the parser `sp`. Returns the parsed strings in concatenated form. |
| **`stringsSepBy sp sep`** | Parses a sequence of *zero* or more occurrences of `sp` separated by `sep`. Returns the strings parsed with `sp` *and* `sep` in concatenated form. |
| **`skipped p`** | Applies the parser `p`. Returns the chars skipped over by `p` as a string. |
| **`p |> withSkippedString f`** | Applies the parser `p`. Returns `f str x`, where `str` is the string skipped over by `p` and `x` is the result returned by `p`. |

| Parser | Description |
| --- | --- |
| **`pfloat`** | Parses a double‐precision floating‐point number. |
| **`pint64`**(variants: `pint(8|16|32)`) | Parses a 64‐bit signed integer. |
| **`puint64`**(variants: `puint(8|16|32)`) | Parses a 64‐bit unsigned integer. |
| **`numberLiteral options label`** | Parses a number literal and returns the result in form of a `NumberLiteral` value. |

| Parser | Description |
| --- | --- |
| **`newline`** (variants: `skipNewline`, `newlineReturn`, `unicodeNewline`) | Parses a newline (`"\n"`, `"\r\n"` or `"\r"`). Returns `'\n'`. |
| **`unicodeNewline`** (variants: `skipUnicodeNewline`, `unicodeNewlineReturn`) | Parses a Unicode newline (`"\n"`, `"\r\n"`, `"\r"`, `"\u0085"`, `"\u2028"` or `"\u2029"`). Returns `'\n'`. |
| **`spaces`** (variant: `spaces1`) | Skips over any sequence of whitespace chars (`' '`, `'\t'` or a newline). |
| **`unicodeSpaces`** (variant: `unicodeSpaces1`) | Skips over any sequence of Unicode whitespace chars and recognizes (`"\n"`, `"\r\n"`, `"\r"`, `"\u0085"`, `"\u2028"` and `"\u2029"`) as newlines. |
| **`eof`** | Only succeeds at the end of the input. |

| Parser | Description |
| --- | --- |
| **`preturn x`** | Returns `x`. |
| **`p >>% x`** | Applies the parser `p`. Returns `x`. |
| **`p |>> f`** | Applies the parser `p`. Returns `f x`, where `x` is the result returned by `p`. |
| **`p1 >>. p2`** | Applies the parsers `p1` and `p2` in sequence. Returns the result of `p2`. |
| **`p1 .>> p2`** | Applies the parsers `p1` and `p2` in sequence. Returns the result of `p1`. |
| **`p1 .>>. p2`** | Applies the parsers `p1` and `p2` in sequence. Returns the results in a tuple. |
| **`between pBegin pEnd p`** | Applies the parsers `pBegin`, `p` and `pEnd` in sequence. Returns the result of `p`. |
| **`pipe2 p1 p2 f`** (variants: `pipe(3|4|5)` | Applies the parsers `p1` and `p2` in sequence. Returns `f x1 x2`, where `x1` and `x2` are the results returned by `p1` and `p2`. |
| **`p >>= f`** | First applies the parser `p`, then applies the function `f` to the result returned by `p` and finally applies the parser returned by `f`. |

| Parser | PEG | Description |
| --- | --- | --- |
| **`tuple2 p1 p2`** (variants: `tuple(3|4|5)`) | `p1 p2` | Applies the parsers `p1` and `p2` in sequence. Returns the results in a tuple. |
| **`parray n p`** (variants: `skipArray`) |  | Parses `n` occurrences of `p`. Returns the results in an array. |
| **`many p`** (variant: `skipMany`) | `p*` | Parses *zero* or more occurrences of `p`. Returns the results in a list. |
| **`many1 p`** (variant: `skipMany1`) | `p+` | Parses *one* or more occurrences of `p`. Returns the results in a list. |
| **`sepBy p sep`** (variants: `sepBy1`, `skipSepBy[1]`) | `(p (sep p)*)?` | Parses *zero* or more occurrences of `p`, separated by `sep`. Returns the results in a list. |
| **`sepEndBy p sep`** (variants: `sepEndBy1`, `skipSepEndBy[1]`) | `(p (sep p)* sep?)?` | Parses *zero* or more occurrences of `p`, separated and optionally ended by `sep`. Returns the results in a list. |
| **`manyTill p endp`** (variants: `many1Till`, `skipMany[1]Till`) | `(!endp p)* endp` | Parses *zero* or more occurrences of `p` for as long as `endp` does not succeed. Stops after `endp` succeeded. Returns the results returned by `p` in a list. |
| **`chainl1 p op`** (variants: `chain(l|r)[1]`) | `p (op p)*` | Parses *one* or more occurrences of `p`, separated by `sep`. Returns `f_n (... (f_2 (f_1 x_1 x_2) x_3) ...) x_n+1`, where `f_1` to `f_n` are the functions returned by the parser `op` and `x_1` to `x_n+1` are the values returned by `p`. |

| Parser | Description |
| --- | --- |
| **`p1 <|> p2`** | Parses `p1` or `p2`. The parser `p2` is only tried if `p1` fails with a non‐fatal error and *without changing the parser state*. The stream position is part of the parser state, so *if `p1` fails after consuming input, `p2` will not be tried*. |
| **`choice ps`** (variant: `choiceL`) | Is equivalent to `p1 <|> p2 <|> ... <|> pn <|> pzero`, where `p1` … `pn` are the parsers in the sequence `ps`. |
| **`p <|>% x`** | Parses `p` or returns `x`. Is equivalent to `p1 <|> preturn x`. |
| **`opt p`** (variant: `optional`) | Parses an optional occurrence of `p` as an option value. Is equivalent to `(p |>> Some) <|>% None` |
| **`attempt p`** | Parses `p`. If `p` fails after changing the parser state, `attempt p` will *backtrack* to the original parser state before reporting a (non‐fatal) error. Thus, `attempt p1 <|> p2` will continue to try to parse `p2` even if `p1` fails after consuming input. |
| **`p1 >>? p2`** (variants: `.>>?`, `.>>.?`, `>>=?`) | Behaves like `p1 >>. p2`, but will *backtrack* to the beginning if `p2` fails with a non‐fatal error and with an unchanged parser state, even if `p1` has changed the parser state. |

| Parser | Description |
| --- | --- |
| **`notEmpty p`** | Behaves like `p`, but fails when `p` succeeds without consuming input or changing the parser state in any other way. |
| **`followedBy p`** (variant: `notFollowedBy`) | Succeeds without changing the parser state if the parser `p` succeeds at the current position. |
| **`followedByL p label`** (variant: `notFollowedByL`) | Behaves like `followedBy p`, but uses the string `label` to generate a more descriptive error message in case `p` fails. The string `label` should describe `p`. |
| **`notFollowedByEof`** | Is an optimized version of `notFollowedByL eof "end of input"`. |
| **`followedByString str`** (variants: `(notF|f)ollowedByString[CI]`) | Is an optimized version of `followedByL (pstring str) ("'" + str + "'")`. |
| **`nextCharSatisfies f`** (variants: `next2CharsSatisfy`, `previousCharSatisfies`) | Is an optimized version of `followedBy (satisfy f)`. |
| **`nextCharSatisfiesNot f`** (variants: `next2CharsSatisfyNot`, `previousCharSatisfiesNot`) | Is an optimized version of `notFollowedBy (satisfy f)`. |
| **`lookAhead p`** | Parses `p` and restores the original parser state afterwards. |

| Parser | Description |
| --- | --- |
| **`p <?> label`** | Applies the parser `p`. If `p` does not change the parser state (usually because `p` failed), the error messages are replaced with `expectedError label`. The string `label` should describe `p`. |
| **`p <??> label`** | Behaves like `p <?> label`, but when `p` fails after changing the parser state, a `CompoundError` message is generated with both the given `label` and the error messages generated by `p`. |
| **`fail msg`** | Always fails with a `messageError msg`. The string `msg` will be displayed together with other error messages generated for the same input position. |
| **`failFatally msg`** | Always fails with a `messageError msg`. Returns with a `FatalError`, so that no error recovery is attempted (except via backtracking constructs). |

| Parser | Description |
| --- | --- |
| **`getUserState`** | Returns the current user state. |
| **`setUserState u`** | Sets the user state to `u`. |
| **`updateUserState f`** | Sets the user state to `f u`, where `u` is the current user state. |
| **`userStateSatisfies f`** | Succeeds if the current user state satisfies the predicate function `f`. |
| **`getPosition`** | Returns the current position in the input stream. |

# 6.2 FParsec.Primitives

## 6.2.1 Interface

```fsharp
// FParsec.dll

[<AutoOpen>] // module is automatically opened when FParsec namespace is opened
module FParsec.Primitives

[<Literal>] val Ok:         ReplyStatus = ReplyStatus.Ok
[<Literal>] val Error:      ReplyStatus = ReplyStatus.Error
[<Literal>] val FatalError: ReplyStatus = ReplyStatus.FatalError


type Parser<'TResult, 'TUserState> = CharStream<'TUserState> -> Reply<'TResult>


// Two basic primitives that are only seldomly directly used in user code:
val preturn: 'a -> Parser<'a,'u>
val pzero: Parser<'a,'u>


// Chaining and piping parsers
// ==============================
val (>>=):  Parser<'a,'u> -> ('a -> Parser<'b,'u>) -> Parser<'b,'u>

val (>>%):   Parser<'a,'u> -> 'b -> Parser<'b,'u>
val (>>.):   Parser<'a,'u> -> Parser<'b,'u> -> Parser<'b,'u>
val (.>>):   Parser<'a,'u> -> Parser<'b,'u> -> Parser<'a,'u>
val (.>>.):  Parser<'a,'u> -> Parser<'b,'u> -> Parser<('a * 'b),'u>
val between: Parser<'a,'u> -> Parser<'b,'u> -> Parser<'c,'u> -> Parser<'c,'u>

val (|>>): Parser<'a,'u> -> ('a -> 'b) -> Parser<'b,'u>

val pipe2: Parser<'a,'u> -> Parser<'b,'u> -> ('a -> 'b -> 'c) -> Parser<'c,'u>

val pipe3: Parser<'a,'u> -> Parser<'b,'u> -> Parser<'c,'u>
           -> ('a -> 'b -> 'c -> 'd) -> Parser<'d,'u>

val pipe4: Parser<'a,'u> -> Parser<'b,'u> -> Parser<'c,'u> -> Parser<'d,'u>
           -> ('a -> 'b -> 'c -> 'd -> 'e) -> Parser<'e,'u>

val pipe5: Parser<'a,'u> -> Parser<'b,'u> -> Parser<'c,'u> -> Parser<'d,'u>
           -> Parser<'e,'u>
           -> ('a -> 'b -> 'c -> 'd -> 'e -> 'f) -> Parser<'f,'u>


// Parsing alternatives and recovering from errors
// ===============================================
val (<|>):       Parser<'a,'u>  -> Parser<'a,'u> -> Parser<'a,'u>
val choice:  seq<Parser<'a,'u>> -> Parser<'a,'u>
val choiceL: seq<Parser<'a,'u>> -> string -> Parser<'a,'u>

val (<|>%):   Parser<'a,'u> -> 'a -> Parser<'a,'u>
val opt:      Parser<'a,'u> -> Parser<'a option,'u>
val optional: Parser<'a,'u> -> Parser<unit,'u>

val attempt: Parser<'a,'u> -> Parser<'a,'u>

val (>>=?): Parser<'a,'u> -> ('a -> Parser<'b,'u>) -> Parser<'b,'u>
val (>>?):  Parser<'a,'u> -> Parser<'b,'u> -> Parser<'b,'u>
val (.>>?): Parser<'a,'u> -> Parser<'b,'u> -> Parser<'a,'u>
val (.>>.?): Parser<'a,'u> -> Parser<'b,'u> -> Parser<('a * 'b),'u>


// Conditional parsing and looking ahead
// =====================================
val notEmpty: Parser<'a,'u> -> Parser<'a,'u>

val followedBy:     Parser<'a,'u> -> Parser<unit,'u>
val followedByL:    Parser<'a,'u> -> string -> Parser<unit,'u>
val notFollowedBy:  Parser<'a,'u> -> Parser<unit,'u>
val notFollowedByL: Parser<'a,'u> -> string -> Parser<unit,'u>

val lookAhead: Parser<'a,'u> -> Parser<'a,'u>


// Customizing error messages
// ==========================
val (<?>):  Parser<'a,'u> -> string -> Parser<'a,'u>
val (<??>): Parser<'a,'u> -> string -> Parser<'a,'u>

val fail:        string -> Parser<'a,'u>
val failFatally: string -> Parser<'a,'u>


// Parsing sequences
// =================
val tuple2: Parser<'a,'u> -> Parser<'b,'u> -> Parser<('a * 'b),'u>
val tuple3: Parser<'a,'u> -> Parser<'b,'u> -> Parser<'c,'u>
            -> Parser<('a * 'b * 'c),'u>
val tuple4: Parser<'a,'u> -> Parser<'b,'u> -> Parser<'c,'u> -> Parser<'d,'u>
            -> Parser<('a * 'b * 'c * 'd),'u>
val tuple5: Parser<'a,'u> -> Parser<'b,'u> -> Parser<'c,'u> -> Parser<'d,'u>
            -> Parser<'e,'u> -> Parser<('a * 'b * 'c * 'd * 'e),'u>

val parray:    int -> Parser<'a,'u> -> Parser<'a[],'u>
val skipArray: int -> Parser<'a,'u> -> Parser<unit,'u>

val many:      Parser<'a,'u> -> Parser<'a list,'u>
val many1:     Parser<'a,'u> -> Parser<'a list,'u>
val skipMany:  Parser<'a,'u> -> Parser<unit,'u>
val skipMany1: Parser<'a,'u> -> Parser<unit,'u>

val sepBy:         Parser<'a,'u> -> Parser<'b,'u> -> Parser<'a list,'u>
val sepBy1:        Parser<'a,'u> -> Parser<'b,'u> -> Parser<'a list,'u>
val skipSepBy:     Parser<'a,'u> -> Parser<'b,'u> -> Parser<unit,'u>
val skipSepBy1:    Parser<'a,'u> -> Parser<'b,'u> -> Parser<unit,'u>

val sepEndBy:      Parser<'a,'u> -> Parser<'b,'u> -> Parser<'a list,'u>
val sepEndBy1:     Parser<'a,'u> -> Parser<'b,'u> -> Parser<'a list,'u>
val skipSepEndBy:  Parser<'a,'u> -> Parser<'b,'u> -> Parser<unit,'u>
val skipSepEndBy1: Parser<'a,'u> -> Parser<'b,'u> -> Parser<unit,'u>

val manyTill:      Parser<'a,'u> -> Parser<'b,'u> -> Parser<'a list,'u>
val many1Till:     Parser<'a,'u> -> Parser<'b,'u> -> Parser<'a list,'u>
val skipManyTill:  Parser<'a,'u> -> Parser<'b,'u> -> Parser<unit,'u>
val skipMany1Till: Parser<'a,'u> -> Parser<'b,'u> -> Parser<unit,'u>

[<CompilationRepresentationFlags.Static>]
type Inline =
  static member inline Many: stateFromFirstElement: ('T -> 'State)
                           * foldState: ('State -> 'T -> 'State)
                           * resultFromState: ('State -> 'Result)
                           * elementParser: Parser<'T,'U>
                           * ?firstElementParser: Parser<'T,'U>
                           * ?resultForEmptySequence: (unit -> 'Result)
                          -> Parser<'Result,'U>

  static member inline SepBy: stateFromFirstElement: ('T -> 'State)
                            * foldState: ('State -> 'Separator -> 'T -> 'State)
                            * resultFromState: ('State -> 'Result)
                            * elementParser: Parser<'T,'U>
                            * separatorParser: Parser<'Separator,'U>
                            * ?firstElementParser: Parser<'T,'U>
                            * ?resultForEmptySequence: (unit -> 'Result)
                            * ?separatorMayEndSequence: bool
                           -> Parser<'Result,'U>

  static member inline ManyTill: stateFromFirstElement: ('T -> 'State)
                               * foldState: ('State -> 'T -> 'State)
                               * resultFromStateAndEnd: ('State -> 'E -> 'Result)
                               * elementParser: Parser<'T,'U>
                               * endParser: Parser<'E,'U>
                               * ?firstElementParser: Parser<'T,'U>
                               * ?resultForEmptySequence: ('E -> 'Result)
                              -> Parser<'Result,'U>

val chainl1: Parser<'a,'u> -> Parser<('a -> 'a -> 'a),'u>       -> Parser<'a,'u>
val chainl:  Parser<'a,'u> -> Parser<('a -> 'a -> 'a),'u> -> 'a -> Parser<'a,'u>
val chainr1: Parser<'a,'u> -> Parser<('a -> 'a -> 'a),'u>       -> Parser<'a,'u>
val chainr:  Parser<'a,'u> -> Parser<('a -> 'a -> 'a),'u> -> 'a -> Parser<'a,'u>


// Building parsers using F#'s computation expression syntax
type ParserCombinator = // ...
val parse: ParserCombinator

// Building mutually recursive parser values
val createParserForwardedToRef: unit -> Parser<'a,'u> * Parser<'a,'u> ref
```

## 6.2.2 Members

```fsharp
[<Literal>] val Ok: ReplyStatus = ReplyStatus.Ok
```

This `ReplyStatus` value indicates that a
parser succeeded.

```fsharp
[<Literal>] val Error: ReplyStatus = ReplyStatus.Error
```

This `ReplyStatus` value indicates that a
parser failed.

```fsharp
[<Literal>] val FatalError: ReplyStatus = ReplyStatus.FatalError
```

This `ReplyStatus` value indicates that a
parser failed and no error recovery (except after backtracking) should be tried.

```fsharp
type Parser<'TResult, 'TUserState> = CharStream<'TUserState> -> Reply<'TResult>
```

The type of the parser functions supported throughout the FParsec library.

```fsharp
val preturn: 'a -> Parser<'a,'u>
```

The parser `preturn x` always succeeds with the result `x` (without changing the parser state).

`preturn x` is defined as `fun stream -> Reply(x)`.

```fsharp
val pzero: Parser<'a,'u>
```

The parser `pzero` always fails with an empty error message list, i.e. an unspecified
error.

`pzero x` is defined as `fun stream -> Reply(Error, NoErrorMessage)`.

```fsharp
val (>>=): Parser<'a,'u> -> ('a -> Parser<'b,'u>) -> Parser<'b,'u>
```

The parser `p >>= f` first applies
the parser `p` to the input, then applies the function `f` to the result returned by `p` and finally applies the parser
returned by `f` to the input.

Note

Please see the user’s guide chapter Applying parsers in sequence for an
in‐depth discussion of the behaviour of this and other sequencing combinators.

The `>>=` combinator is the conceptual foundation for all combinators that
consecutively apply multiple parsers to the input. In order to precisely define its behaviour we give an equivalent definition:

```fsharp
let (>>=) (p: Parser<'a,'u>) (f: 'a -> Parser<'b,'u>) =
    fun stream ->
        let reply1 = p stream
        if reply1.Status = Ok then
            let p2 = f reply1.Result
            let stateTag = stream.StateTag
            let mutable reply2 = p2 stream
            if stateTag = stream.StateTag then
                reply2.Error <- mergeErrors reply1.Error reply2.Error
            reply2
        else
            Reply(reply1.Status, reply1.Error)
```

```fsharp
val (>>%): Parser<'a,'u> -> 'b -> Parser<'b,'u>
```

The parser `p >>% x` applies the
parser `p` and returns the result `x`.

`p >>% x` is an optimized
implementation of `p >>= fun _ -> preturn x`.

```fsharp
val (>>.): Parser<'a,'u> -> Parser<'b,'u> -> Parser<'b,'u>
```

The parser `p1 >>. p2` applies the
parsers `p1` and `p2` in sequence and
returns the result of `p2`.

`p1 >>. p2` is an optimized
implementation of `p1 >>= fun _ -> p2`.

```fsharp
val (.>>): Parser<'a,'u> -> Parser<'b,'u> -> Parser<'a,'u>
```

The parser `p1 .>> p2` applies the
parsers `p1` and `p2` in sequence and
returns the result of `p1`.

`p1 .>> p2` is an optimized
implementation of `p1 >>= fun x -> p2 >>% x`.

```fsharp
val (.>>.): Parser<'a,'u> -> Parser<'b,'u> -> Parser<('a * 'b),'u>
```

The parser `p1 .>>. p2` applies the
parsers `p1` and `p2` in sequence and
returns the results in a tuple.

`p1 .>>. p2` is an optimized
implementation of

```fsharp
p1 >>= fun a ->
p2 >>= fun b -> preturn (a, b)
```

```fsharp
val between: Parser<'a,'u> -> Parser<'b,'u> -> Parser<'c,'u> -> Parser<'c,'u>
```

The parser `between popen pclose p` applies the parsers `pOpen`, `p` and `pEnd` in sequence. It returns the result of `p`.

`between popen pclose p` is an optimized implementation of `popen >>. p .>> pclose`.

```fsharp
val (|>>): Parser<'a,'u> -> ('a -> 'b) -> Parser<'b,'u>
```

The parser `p |>> f` applies the
parser `p` and returns the result of the function application `f x`, where `x` is the result returned by
`p`.

`p |>> f` is an optimized
implementation of `p >>= fun x -> preturn (f x)`.

```fsharp
val pipe2: Parser<'a,'u> -> Parser<'b,'u> -> ('a -> 'b -> 'c) -> Parser<'c,'u>
```

The parser `pipe2 p1 p2 f` applies the parsers `p1` and `p2` in sequence. It returns the result of the function application `f a b`, where `a`
and `b` are the results returned by `p1`
and `p2`.

`pipe2 p1 p2 f` is
an optimized implementation of

```fsharp
p1 >>= fun a ->
p2 >>= fun b -> preturn (f a b)
```

```fsharp
val pipe3: Parser<'a,'u> -> Parser<'b,'u> -> Parser<'c,'u>
           -> ('a -> 'b -> 'c -> 'd) -> Parser<'d,'u>
```

The parser `pipe3 p1 p2 p3 f` applies the parsers `p1`, `p2` and `p3` in sequence. It returns the
result of the function application `f a b c`, where `a`, `b` and `c` are the results returned by `p1`, `p2` and `p3`.

`pipe3 p1 p2 p3 f` is an optimized implementation of

```fsharp
p1 >>= fun a ->
p2 >>= fun b ->
p3 >>= fun c -> preturn (f a b c)
```

```fsharp
val pipe4: Parser<'a,'u> -> Parser<'b,'u> -> Parser<'c,'u> -> Parser<'d,'u>
           -> ('a -> 'b -> 'c -> 'd -> 'e) -> Parser<'e,'u>
```

The parser `pipe4 p1 p2 p3 p4 f` applies the parsers `p1`, `p2`, `p3`
and `p4` in sequence. It returns the result of the function application `f a b c d`, where `a`, `b`, `c` and `d`
are the results returned by `p1`, `p2`,
`p3` and `p4`.

`pipe4 p1 p2 p3 p4 f` is an optimized implementation of

```fsharp
p1 >>= fun a ->
p2 >>= fun b ->
p3 >>= fun c ->
p4 >>= fun d -> preturn (f a b c d)
```

```fsharp
val pipe5: Parser<'a,'u> -> Parser<'b,'u> -> Parser<'c,'u> -> Parser<'d,'u>
           -> Parser<'e,'u>
           -> ('a -> 'b -> 'c -> 'd -> 'e -> 'f) -> Parser<'f,'u>
```

The parser `pipe5 p1 p2 p3 p4 p5 f` applies the parsers `p1`, `p2`, `p3`, `p4` and `p5` in sequence. It returns the result of the function application `f a b c d e`, where `a`, `b`, `c`, `d` and
`e` are the results returned by `p1`,
`p2`, `p3`, `p4` and `p5`.

`pipe5 p1 p2 p3 p4 p5 f` is an optimized implementation of

```fsharp
p1 >>= fun a ->
p2 >>= fun b ->
p3 >>= fun c ->
p4 >>= fun d ->
p5 >>= fun e -> preturn (f a b c d e)
```

```fsharp
val (<|>): Parser<'a,'u> -> Parser<'a,'u> -> Parser<'a,'u>
```

The parser `p1 <|> p2` first applies
the parser `p1`. If `p1` succeeds, the
result of `p1` is returned. If `p1`
fails with a non‐fatal error and *without changing the parser state*, the parser `p2` is applied. Note: The stream position is part of the parser state, so if `p1` fails after consuming input, `p2` will not be applied.

The `choice` combinator is a generalization of `<|>` to more than two parsers.

Note

Please see the user’s guide chapter on Parsing alternatives for an in‐depth
discussion of the behaviour of this combinator.

```fsharp
val choice: seq<Parser<'a,'u>> -> Parser<'a,'u>
```

The parser `choice ps` is an optimized implementation of `p1 <|> p2 <|> ... <|> pn `, where `p1` … `pn` are the parsers in the sequence `ps`.

`choice [p]` is
equivalent to `p`.
`choice []` is equivalent to `pzero`.

```fsharp
val choiceL: seq<Parser<'a,'u>> -> string -> Parser<'a,'u>
```

The parser `choiceL ps label` is an
optimized implementation of `choice ps <?> label`.

`choiceL` is slightly faster than `choice`, because it doesn’t have to aggregate error messages.

```fsharp
val (<|>%): Parser<'a,'u> -> 'a -> Parser<'a,'u>
```

The parser `p <|>% x` is an
optimized implementation of `p <|> preturn x`.

```fsharp
val opt: Parser<'a,'u> -> Parser<'a option,'u>
```

The parser `opt p` parses an optional occurrence of `p` as an option value.

`opt p` is an optimized implementation of `(p |>> Some) <|>% None`.

```fsharp
val optional: Parser<'a,'u> -> Parser<unit,'u>
```

The parser `optional p` skips over an optional occurrence of `p`.

`optional p` is an optimized implementation of `(p >>% ()) <|>% ()`.

```fsharp
val attempt: Parser<'a,'u> -> Parser<'a,'u>
```

The parser `attempt p` applies the parser `p`. If `p` fails after changing the parser
state or with a fatal error, `attempt p` will backtrack to the
original parser state and report a non‐fatal error.

```fsharp
val (>>=?): Parser<'a,'u> -> ('a -> Parser<'b,'u>) -> Parser<'b,'u>
```

The parser `p >>=? f` behaves like
`p >>= f`, except that it will backtrack to the beginning if the parser returned by `f` fails with a non‐fatal error and without changing the parser state, even if `p1` has changed the parser state.

```fsharp
val (>>?): Parser<'a,'u> -> Parser<'b,'u> -> Parser<'b,'u>
```

The parser `p1 >>? p2` behaves like
`p1 >>. p2`, except that it will backtrack to the beginning if `p2` fails
with a non‐fatal error and without changing the parser state, even if `p1` has changed the
parser state.

```fsharp
val (.>>?): Parser<'a,'u> -> Parser<'b,'u> -> Parser<'a,'u>
```

The parser `p1 .>>? p2` behaves like
`p1 .>> p2`, except that it will backtrack to the beginning if `p2` fails
with a non‐fatal error and without changing the parser state, even if `p1` has changed the
parser state.

```fsharp
val (.>>.?): Parser<'a,'u> -> Parser<'b,'u> -> Parser<('a * 'b),'u>
```

The parser `p1 .>>.? p2` behaves
like `p1 .>>. p2`, except that it will backtrack to the beginning if `p2` fails
with a non‐fatal error and without changing the parser state, even if `p1` has changed the
parser state.

```fsharp
val notEmpty: Parser<'a,'u> -> Parser<'a,'u>
```

The parser `notEmpty p` behaves like `p`, except that it fails when `p` succeeds without consuming input
or changing the parser state in any other way.

`notEmpty` is useful for forcing sequence parsers to consume input. For example, `notEmpty (manySatisfy f)` behaves like `many1Satisfy f`.

```fsharp
val followedBy: Parser<'a,'u> -> Parser<unit,'u>
```

The parser `followedBy p` succeeds if the parser `p` succeeds at the current position. Otherwise it fails with a non‐fatal error. This parser
never changes the parser state.

If the parser `followedBy p` fails, it returns no descriptive
error message. Hence it should only be used together with other parsers that take care of a potential error. Alternatively, `followedByL p label` can be used to ensure a more descriptive error message.

```fsharp
val followedByL: Parser<'a,'u> -> string -> Parser<unit,'u>
```

The parser `followedByL p` behaves like `followedBy p`, except that it returns an `Expected label` error
message when the parser `p` fails.

```fsharp
val notFollowedBy: Parser<'a,'u> -> Parser<unit,'u>
```

The parser `notFollowedBy p` succeeds if the parser `p` fails to parse at the current position. Otherwise it fails with a non‐fatal error. This
parser never changes the parser state.

If the parser `notFollowedBy p` fails, it returns no descriptive
error message. Hence it should only be used together with other parsers that take care of a potential error. Alternatively, `notFollowedByL p label` can be used to ensure a more descriptive error message.

```fsharp
val notFollowedByL: Parser<'a,'u> -> string -> Parser<unit,'u>
```

The parser `notFollowedByL p` behaves like `notFollowedBy p`, except that it returns an `Unexpected label` error
message when the parser `p` fails.

```fsharp
val lookAhead: Parser<'a,'u> -> Parser<'a,'u>
```

The parser `lookAhead p` parses `p` and restores the original parser state afterwards. If `p` fails
after changing the parser state, the error messages are wrapped in a `NestedError`. If it succeeds, any error messages are discarded. Fatal errors are turned into normal errors.

```fsharp
val (<?>): Parser<'a,'u> -> string -> Parser<'a,'u>
```

The parser `p <?> label` applies the
parser `p`. If `p` does not change the
parser state (usually because `p` failed), the error messages are replaced with `expected label`.

Please also see the user’s guide chapter on customizing error messages.

```fsharp
val (<??>): Parser<'a,'u> -> string -> Parser<'a,'u>
```

The parser `p <??> label` behaves
like `p <?> label`, except that when `p` fails after changing the parser state
(for example, because `p` consumes input before it fails), a `CompoundError` message is generated with both the given string
`label` and the error messages generated by `p`.

Please also see the user’s guide chapter on customizing error messages.

```fsharp
val fail: string -> Parser<'a,'u>
```

The parser `fail msg` always fails with a `messageError msg`. The string `msg` will be displayed together with other error messages generated for the same input
position.

`fail msg` is equivalent to `fun stream -> Reply(Error, messageError msg)`.

```fsharp
val failFatally: string -> Parser<'a,'u>
```

The parser `failFatally msg` always fails with a `messageError msg`. It
returns with a `FatalError`, so that no error recovery
is attempted (except via backtracking constructs).

`failFatally msg` is equivalent to `fun stream -> Reply(FatalError, messageError msg)`.

```fsharp
val tuple2: Parser<'a,'u> -> Parser<'b,'u> -> Parser<('a * 'b),'u>
```

The parser `tuple2 p1 p2` applies the
parsers `p1` and `p2` in sequence and
returns the results in a tuple.

`tuple2 p1 p2` is defined as `p1 .>>. p2` and is equivalent to `pipe2 p1 p2 (fun a b -> (a, b))`.

```fsharp
val tuple3: Parser<'a,'u> -> Parser<'b,'u> -> Parser<'c,'u>
            -> Parser<('a * 'b * 'c),'u>
```

The parser `tuple3 p1 p2 p3` applies the parsers `p1`, `p2` and `p3` in sequence and returns the results in a tuple.

`tuple3 p1 p2 p3`
is equivalent to `pipe3 p1 p2 p3 (fun a b c -> (a, b, c))`.

```fsharp
val tuple4: Parser<'a,'u> -> Parser<'b,'u> -> Parser<'c,'u> -> Parser<'d,'u>
            -> Parser<('a * 'b * 'c * 'd),'u>
```

The parser `tuple4 p1 p2 p3 p4` applies the parsers `p1`, `p2`, `p3` and `p4` in sequence and returns the results in a tuple.

`tuple4 p1 p2 p3 p4` is equivalent to `pipe4 p1 p2 p3 p4 (fun a b c d -> (a, b, c, d))`.

```fsharp
val tuple5: Parser<'a,'u> -> Parser<'b,'u> -> Parser<'c,'u> -> Parser<'d,'u>
            -> Parser<'e,'u> -> Parser<('a * 'b * 'c * 'd * 'e),'u>
```

The parser `tuple5 p1 p2 p3 p4 p5` applies the parsers `p1`, `p2`, `p3`,
`p4` and `p5` in sequence and returns
the results in a tuple.

`tuple5 p1 p2 p3 p4 p5` is equivalent to `pipe5 p1 p2 p3 p4 p5 (fun a b c d e -> (a, b, c, d, e))`.

```fsharp
val parray: int -> Parser<'a,'u> -> Parser<'a[],'u>
```

The parser `parray n p` parses `n` occurrences of `p` and returns the results
in an array.

For example, `parray 3 p` is equivalent to
`pipe3 p p p (fun a b c -> [|a;b;c|])`.

```fsharp
val skipArray: int -> Parser<'a,'u> -> Parser<unit,'u>
```

The parser `skipArray n p` is an optimized
implementation of `parray n p |>> ignore`.

```fsharp
val many: Parser<'a,'u> -> Parser<'a list,'u>
```

The parser `many p` repeatedly applies the parser `p` until `p` fails. It returns a list of the
results returned by `p`. At the end of the sequence `p` must fail without changing the parser state and without signalling a `FatalError`, otherwise `many p` will fail with the error reported by `p`.

`many p` tries to guard against an infinite loop by raising an
exception if `p` succeeds without changing the parser state.

Ignoring efficiency issues, stack space usage and the infinite recursion case, `many`
could be defined as follows:

```fsharp
let rec many p =
    (p >>= fun hd ->
               many p
               |>> fun tl -> hd::tl)
    <|>% []
```

```fsharp
val many1: Parser<'a,'u> -> Parser<'a list,'u>
```

The parser `many1 p` behaves like `many p`, except that it requires `p` to succeed at least one time.

`many1 p` is equivalent to `pipe2 p (many p) (fun hd tl -> hd::tl)`.

```fsharp
val skipMany: Parser<'a,'u> -> Parser<unit,'u>
```

The parser `skipMany p` is an optimized implementation of `many p |>> ignore`.

```fsharp
val skipMany1: Parser<'a,'u> -> Parser<unit,'u>
```

The parser `skipMany1 p` is an optimized implementation of `many1 p |>> ignore`.

```fsharp
val sepBy: Parser<'a,'u> -> Parser<'b,'u> -> Parser<'a list,'u>
```

The parser `sepBy p sep` parses
*zero* or more occurrences of `p` separated by `sep` (in EBNF: `(p (sep p)*)?`). It returns a list of the results returned by `p`.

`sepBy p sep` is almost equivalent to
`pipe2 p (many (sep >>. p)) (fun hd tl -> hd::tl) <|>% []`, except with regard to a case
rarely encountered in practice: If `sep` succeeds without changing the parser state and
`p` then fails without changing the state, then `sepBy p sep` fails too, while the parser given by the almost
equivalent definition would succeed.

```fsharp
val sepBy1: Parser<'a,'u> -> Parser<'b,'u> -> Parser<'a list,'u>
```

The parser `sepBy1 p sep` parses
*one* or more occurrences of `p` separated by `sep` (in EBNF: `p (sep p)*`).

The parser `sepBy1 p` behaves like `sepBy p`, except that it requires `p` to succeed at least one time. Hence, if `sepBy1` succeeds, the
returned list always contains at least one value.

```fsharp
val skipSepBy: Parser<'a,'u> -> Parser<'b,'u> -> Parser<unit,'u>
```

The parser `skipSepBy p sep` is an
optimized implementation of `sepBy p sep |>> ignore`.

```fsharp
val skipSepBy1: Parser<'a,'u> -> Parser<'b,'u> -> Parser<unit,'u>
```

The parser `skipSepBy1 p sep` is an
optimized implementation of `sepBy1 p sep |>> ignore`.

```fsharp
val sepEndBy: Parser<'a,'u> -> Parser<'b,'u> -> Parser<'a list,'u>
```

The parser `sepEndBy p sep` parses
*zero* or more occurrences of `p` separated and optionally ended by `sep` (in EBNF: `(p (sep p)* sep?)?`). It returns a list of the results
returned by `p`.

`sepEndBy p sep` tries to guard against an
infinite loop by raising an exception if `p` and `sep` succeed without changing the parser state.

Ignoring efficiency issues, stack space usage and the infinite recursion case, `sepEndBy`
could be defined as follows:

```fsharp
let rec sepEndBy p sep =
    (p >>= fun hd ->
               sep >>. sepEndBy p sep <|>% []
               |>> fun tl -> hd::tl)
    <|>% []
```

```fsharp
val sepEndBy1: Parser<'a,'u> -> Parser<'b,'u> -> Parser<'a list,'u>
```

The parser `sepEndBy1 p sep` parses
*one* or more occurrences of `p` separated and optionally ended by `sep` (in EBNF: `p (sep p)* sep?`). It returns a list of the results
returned by `p`.

The parser `sepEndBy1 p` behaves like `sepEndBy p`, except that it requires `p` to succeed at least one time. Hence, if `sepEndBy1` succeeds, the returned list always contains at least one value.

```fsharp
val skipSepEndBy: Parser<'a,'u> -> Parser<'b,'u> -> Parser<unit,'u>
```

The parser `skipSepEndBy p sep` is an
optimized implementation of `sepEndBy p sep |>> ignore`.

```fsharp
val skipSepEndBy1: Parser<'a,'u> -> Parser<'b,'u> -> Parser<unit,'u>
```

The parser `skipSepEndBy1 p sep` is an
optimized implementation of `sepEndBy1 p sep |>> ignore`.

```fsharp
val manyTill: Parser<'a,'u> -> Parser<'b,'u> -> Parser<'a list,'u>
```

The parser `manyTill p endp` repeatedly
applies the parser `p` for as long as `endp` fails (without changing the parser state). It returns a list of the results returned by `p`.

`manyTill p endp` is an optimized variant
of `many (notFollowedBy endp >>. p) .>> endp` that doesn’t have to apply `endp` twice at the end of the sequence and that fails with the error reported by `endp` if `endp` fails after changing the parser state.

```fsharp
val many1Till: Parser<'a,'u> -> Parser<'b,'u> -> Parser<'a list,'u>
```

The parser `many1Till p endp` behaves like
`manyTill p endp`, except that it requires `p` to succeed at least one time.

`many1Till p endp` is an optimized
implementation of `pipe2 p (manyTill p endp) (fun hd tl -> hd::tl)`.

```fsharp
val skipManyTill: Parser<'a,'u> -> Parser<'b,'u> -> Parser<unit,'u>
```

The parser `skipManyTill p endp` is an
optimized implementation of `manyTill p endp |>> ignore`.

```fsharp
val skipMany1Till: Parser<'a,'u> -> Parser<'b,'u> -> Parser<unit,'u>
```

The parser `skipMany1Till p endp` is an
optimized implementation of `many1Till p endp |>> ignore`.

```fsharp
[<CompilationRepresentationFlags.Static>]
type Inline =
```

`Inline` is a static class that contains the following inline helper methods for defining
optimized sequence parsers:

-
`Inline.Many`

-
`Inline.SepBy`

-
`Inline.ManyTill`

```fsharp
static member inline Many: stateFromFirstElement: ('T -> 'State)
                         * foldState: ('State -> 'T -> 'State)
                         * resultFromState: ('State -> 'Result)
                         * elementParser: Parser<'T,'U>
                         * ?firstElementParser: Parser<'T,'U>
                         * ?resultForEmptySequence: (unit -> 'Result)
                        -> Parser<'Result,'U>
```

`Inline.Many` is an inline helper method
for defining optimized sequence parsers.

`Inline.Many(stateFromFirstElement, foldState, resultFromState, elementParser)` expands to
an optimized implementation of

```fsharp
many1 elementParser // requires at least 1 element
|>> function hd::tl ->
    resultFromState (List.fold foldState (stateFromFirstElement hd) tl)
```

Note

The `'State` argument to the `foldState` function is completely independent of FParsec’s usual parser state. The term
“accumulator” would be a more accurate name for the argument, but that is just too unwieldy to use in the method signature.

If you pass a value for the optional argument **`resultForEmptySequence`**,
the parser expands to an optimized implementation of

```fsharp
many elementParser // accepts empty sequence
|>> function
    | [] -> resultForEmptySequence()
    | hd::tl -> resultFromState (List.fold foldState (stateFromFirstElement hd) tl)
```

If you pass a value for the optional argument **`firstElementParser`**, the
first element of the sequence will be parsed with `firstElementParser` instead of `elementParser`.

The following example shows how you can use `Inline.Many` to define an optimized parser that behaves like `many1 p |>> List.reduce f` but avoids the temporary
allocation of a list:

```fsharp
let many1Reduce p f =
    Inline.Many(elementParser = p,
                stateFromFirstElement = (fun x0 -> x0),
                foldState = (fun acc y -> f acc y),
                resultFromState = (fun acc -> acc))
```

A simple test run:

```fsharp
> run (many1Reduce (pint32 .>> spaces) (+)) "1 2 3";;
val it : ParserResult<int32,unit> = Success: 6
```

The following example shows how you can use `Inline.Many` to create an optimized sequence parser that returns an array instead of a list:

```fsharp
let manyA2 p1 p =
    Inline.Many(firstElementParser = p1,
                elementParser = p,
                stateFromFirstElement = (fun x0 ->
                                             let ra = ResizeArray<_>()
                                             ra.Add(x0)
                                             ra),
                foldState = (fun ra x -> ra.Add(x); ra),
                resultFromState = (fun ra -> ra.ToArray()),
                resultForEmptySequence = (fun () -> [||]))

let manyA p = manyA2 p p
```

Two simple test runs:

```fsharp
> run (manyA (pint32 .>> spaces)) "";;
val it : ParserResult<int32 [],unit> = Success: [||]
> run (manyA (pint32 .>> spaces)) "1 2 3";;
val it : ParserResult<int32 [],unit> = Success: [|1; 2; 3|]
```

```fsharp
static member inline SepBy: stateFromFirstElement: ('T -> 'State)
                          * foldState: ('State -> 'Separator -> 'T -> 'State)
                          * resultFromState: ('State -> 'Result)
                          * elementParser: Parser<'T,'U>
                          * separatorParser: Parser<'Separator,'U>
                          * ?firstElementParser: Parser<'T,'U>
                          * ?resultForEmptySequence: (unit -> 'Result)
                          * ?separatorMayEndSequence: bool
                         -> Parser<'Result,'U>
```

`Inline.SepBy` is an inline helper method
for defining optimized sequence parsers. By default, parsers defined with `Inline.SepBy` parse sequences of the form (in EBNF): `element (separator element)*`

`Inline.SepBy(stateFromFirstElement, foldState, resultFromState, elementParser,` `separatorParser)` expands to an optimized implementation of

```fsharp
pipe2 elementParser (many (separatorParser .>>. elementParser))
      (fun elem0 sepsAndElems ->
          sepsAndElems
          |> List.fold (fun acc (sep, e) -> foldState acc sep e)
                       (stateFromFirstElement elem0)
          |> resultFromState)
```

For most practical purposes the behaviour of the expanded `Inline.SepBy` parser and the above definition based on `many` can be considered equivalent, but there is a fringe case where the behaviour
differs: If `separatorParser` succeeds without changing the parser state and `elementParser` then fails without changing the parser state, then the `Inline.SepBy` parser fails too, while the
parser given by the definition based on `many` would
succeed.

Note

The `'State` argument to the `foldState` function is completely independent of FParsec’s usual parser state. The term
“accumulator” would be a more accurate name for the argument, but that is just too unwieldy to use in the method signature.

If you pass `true` as the value for the optional argument `separatorMayEndSequence`, a separator may also end the sequence, i.e. the parser will accept sequences of the
following form (in EBNF):

```fsharp
element (separator element)* separator?
```

Note that `foldState` is not called with the value of an ending separator.

If you pass a value for the optional argument `resultForEmptySequence`, the parser
returned by `Inline.SepBy` will call `resultForEmptySequence` to create the parser result when it encounters an empty sequence. If
you don’t pass a `resultForEmptySequence` function, the parser will fail for an empty
sequence.

If you pass a value for the optional argument `firstElementParser`, the first element of a
sequence will be parsed with `firstElementParser` instead of `elementParser`.

The following example shows how you can use `Inline.SepBy` to define an optimized parser that behaves like `sepBy1 p sep |>> List.reduce f` but avoids the temporary allocation of a list:

```fsharp
let sepBy1Reduce p sep f =
    Inline.SepBy(elementParser = p,
                 separatorParser = sep,
                 stateFromFirstElement = (fun x0 -> x0),
                 foldState = (fun acc _ y -> f acc y),
                 resultFromState = (fun acc -> acc))
```

A simple test run:

```fsharp
> run (sepBy1Reduce pint32 (pstring "," >>. spaces) (+)) "1, 2, 3";;
val it : ParserResult<int32,unit> = Success: 6
```

The following example shows how one could define `CharParsers.stringsSepBy` using `Inline.SepBy`:

```fsharp
let stringsSepBy p sep =
    Inline.SepBy(elementParser = p,
                 separatorParser = sep,
                 stateFromFirstElement =
                     (fun str -> let sb = System.Text.StringBuilder()
                                 sb.Append(str : string)),
                                 // sb.Append returns sb
                 foldState =
                     (fun sb sep str -> sb.Append(sep : string)
                                          .Append(str : string)),
                 resultFromState = (fun sb -> sb.ToString()))

let testParser : Parser<string,unit> =
    stringsSepBy (manySatisfy isLetter) (pstring @"\\" >>% @"\")
```

```fsharp
> run testParser "";;
val it : ParserResult<string,unit> = Success: ""
> run testParser @"abc\\def\\\\";;
val it : ParserResult<string,unit> = Success: "abc\def\\"
```

```fsharp
static member inline ManyTill: stateFromFirstElement: ('T -> 'State)
                             * foldState: ('State -> 'T -> 'State)
                             * resultFromStateAndEnd: ('State -> 'E -> 'Result)
                             * elementParser: Parser<'T,'U>
                             * endParser: Parser<'E,'U>
                             * ?firstElementParser: Parser<'T,'U>
                             * ?resultForEmptySequence: ('E -> 'Result)
                            -> Parser<'Result,'U>
```

`Inline.ManyTill` is an inline helper
method for defining optimized sequence parsers.

`Inline.ManyTill(stateFromFirstElement, foldState, resultFromState, elementParser,` `endParser)` expands to an optimized implementation of

```fsharp
many1Till elementParser endParser // requires at least 1 element
|>> function hd::tl ->
    resultFromState (List.fold foldState (stateFromFirstElement hd) tl)
```

Note

The `'State` argument to the `foldState` function is completely independent of FParsec’s usual parser state. The term
“accumulator” would be a more accurate name for the argument, but that is just too unwieldy to use in the method signature.

If you pass a value for the optional argument **`resultForEmptySequence`**,
the parser expands to an optimized implementation of

```fsharp
manyTill elementParser endParser // accepts empty sequence
|>> function
    | [] -> resultForEmptySequence()
    | hd::tl -> resultFromState (List.fold foldState (stateFromFirstElement hd) tl)
```

If you pass a value for the optional argument **`firstElementParser`**, the
first element of the sequence will be parsed with `firstElementParser` instead of `elementParser`.

The following example shows how one could define `CharParsers.manyCharsTill2` using `Inline.ManyTill`:

```fsharp
let myManyCharsTillApply2 cp1 cp endp f =
    Inline.ManyTill(firstElementParser = cp1,
                    elementParser = cp,
                    endParser = endp,
                    stateFromFirstElement =
                        (fun c -> let sb = System.Text.StringBuilder()
                                  sb.Append(c : char)),
                                  // sb.Append returns sb
                    foldState = (fun sb c -> sb.Append(c : char)),
                    resultFromStateAndEnd = (fun sb e -> f (sb.ToString()) e),
                    resultForEmptySequence = (fun e -> f "" e))

let myManyCharsTillApply cp endp f = myManyCharsTillApply2 cp cp endp f

let myRestOfLine : Parser<string,unit> =
    myManyCharsTillApply anyChar ((newline >>% "\\n") <|> (eof >>% ""))
                         (fun str nl -> str + nl)
```

```fsharp
> run myRestOfLine "";;
val it : ParserResult<string,unit> = Success: ""
> run myRestOfLine "abc\r\ndef";;
val it : ParserResult<string,unit> = Success: "abc\n"
```

```fsharp
val chainl1: Parser<'a,'u> -> Parser<('a -> 'a -> 'a),'u> -> Parser<'a,'u>
```

The parser `chainl1 p op` parses one or
more occurrences of `p` separated by `op` (in EBNF: `p (op p)*`). It returns the value obtained by
*left* associative application of all functions returned by `op` to the results
returned by `p`, i.e. `f_n (...(f_2 (f_1 x_1 x_2) x_3) ...) x_n+1`, where `f_1` to `f_n` are the functions returned by theparser `op` and `x_1` to `x_n+1` are the values returned by `p`. If only a single occurance of
`p` and no occurance of `op` is parsed,
the result of `p` is returned directly.

The `chainl1` implementation uses constant stack space.

```fsharp
val chainl: Parser<'a,'u> -> Parser<('a -> 'a -> 'a),'u> -> 'a -> Parser<'a,'u>
```

The parser `chainl p op defVal` is equivalent to `chainl1 p op <|>% defVal`.

```fsharp
val chainr1: Parser<'a,'u> -> Parser<('a -> 'a -> 'a),'u> -> Parser<'a,'u>
```

The parser `chainr1 p op` parses one or
more occurrences of `p` separated by `op` (in EBNF: `p (op p)*`). It returns the value obtained by
*right* associative application of all functions returned by `op` to the results
returned by `p`, i.e. `f1 x_1 (f_2 x_2 (... (f_n x_n x_n+1) ...))`, where `f_1` to `f_n` are the functions returned by the parser `op` and `x_1` to `x_n+1` are the values returned by `p`. If only a single occurance of
`p` and no occurance of `op` is parsed,
the result of `p` is returned directly.

The `chainr1` implementation uses constant stack space.

```fsharp
val chainr: Parser<'a,'u> -> Parser<('a -> 'a -> 'a),'u> -> 'a -> Parser<'a,'u>
```

The parser `chainr p op defVal` is equivalent to `chainr1 p op <|>% defVal`.

```fsharp
type ParserCombinator =
```

This class is defined as

```fsharp
[<Sealed>]
type ParserCombinator() =
  member t.Delay(f)   = fun state -> (f ()) state
  member t.Return(x)  = preturn x
  member t.Bind(p, f) = p >>= f
  member t.Zero()     = pzero
  member t.ReturnFrom(p) = p
  member t.TryWith(p, cf) = fun state -> try p state
                                         with e -> (cf e) state
  member t.TryFinally(p, ff) = fun state -> try p state
                                            finally ff ()
```

Instances of this class can be used to build parsers using F#’s computation
expression syntax. The default instance for this purpose is `parse`.

Please see the user’s guide chapter “Where is the monad?” for an
introduction to the `parse {...}` syntax.

Some constructs supported by `parse` and their translations
are

```fsharp
let! pat = expr in pexpr   ==>   expr >>= (fun pat -> pexpr)

let pat = expr in pexpr    ==>   let pat = expr in pexpr

do! expr in pexpr          ==>   expr >>= (fun  () -> pexpr)

do expr in pexpr           ==>   expr; pexpr

if expr then pexpr1        ==>   if expr then pexpr1
else pexpr2                      else pexpr2

if expr then pexpr         ==>   if expr then pexpr1 else pzero

return exp                 ==>   preturn rexpr

return! expr               ==>   expr
```

where `expr` is any F# expression and `pexpr` is an expression of type `Parser<_,_>`. You need to use the `!`‐constructs whenever you have a
right hand side expression that evaluates to a parser.

```fsharp
val parse: ParserCombinator
```

A builder object of type `ParserCombinator` for
building parsers using F#’s computation expression syntax.

```fsharp
val createParserForwardedToRef: unit -> Parser<'a,'u> * Parser<'a,'u> ref
```

`let p, pRef = createParserForwardedToRef()` creates a parser `p` that forwards all calls to the parser in the reference cell `pRef`. Initially, `pRef` holds a reference to a dummy parser that
raises an exception on any invocation.

The JSON parser example in the tutorial shows how you can use
`createParserForwardedToRef` to define a parser for a recursive grammar.

# 6.3 FParsec.CharParsers

## 6.3.1 Interface

```fsharp
// FParsec.dll

[<AutoOpen>] // module is automatically opened when FParsec namespace is opened
module FParsec.CharParsers

open FParsec.Error
open FParsec.Primitives

// Running parsers on input
// ========================
type ParserResult<'Result,'UserState>=
     | Success of 'Result * 'UserState * Position
     | Failure of string * ParserError * 'UserState

val runParserOnString:
         Parser<'a,'u> -> 'u -> streamName: string -> string
      -> ParserResult<'a,'u>

val runParserOnSubstring:
        Parser<'a,'u> -> 'u -> streamName: string -> string -> int -> int
     -> ParserResult<'a,'u>

val runParserOnStream:
        Parser<'a,'u> -> 'u -> streamName: string
     -> System.IO.Stream -> System.Text.Encoding
     -> ParserResult<'a,'u>

val runParserOnFile:
        Parser<'a,'u> -> 'u -> path: string -> System.Text.Encoding
     -> ParserResult<'a,'u>

val run: Parser<'a, unit> -> string -> ParserResult<'a,unit>

// Reading the input stream position and handling the user state
// =============================================================
val getPosition: Parser<Position,'u>

val getUserState: Parser<'u,'u>
val setUserState: 'u -> Parser<unit,'u>
val updateUserState: ('u -> 'u) -> Parser<unit,'u>

val userStateSatisfies: ('u -> bool) -> Parser<unit,'u>

// Parsing single chars
// ====================
val pchar:      char ->       Parser<char,'u>
val skipChar:   char ->       Parser<unit,'u>
val charReturn: char -> 'a -> Parser<'a,'u>

val anyChar:     Parser<char,'u>
val skipAnyChar: Parser<unit,'u>

val satisfy:      (char -> bool)           -> Parser<char,'u>
val skipSatisfy:  (char -> bool)           -> Parser<unit,'u>
val satisfyL:     (char -> bool) -> string -> Parser<char,'u>
val skipSatisfyL: (char -> bool) -> string -> Parser<unit,'u>

val anyOf:      seq<char> -> Parser<char,'u>
val skipAnyOf:  seq<char> -> Parser<unit,'u>
val noneOf:     seq<char> -> Parser<char,'u>
val skipNoneOf: seq<char> -> Parser<unit,'u>

val asciiLower:  Parser<char,'u>
val asciiUpper:  Parser<char,'u>
val asciiLetter: Parser<char,'u>

val lower:  Parser<char,'u>
val upper:  Parser<char,'u>
val letter: Parser<char,'u>

val digit: Parser<char,'u> // parses '0'-'9'
val hex:   Parser<char,'u> // parses '0'-'9', 'a'-'f', 'A'-'F'
val octal: Parser<char,'u> // parses '0'-'7'

// predicate functions corresponding to the above parsers
val isAnyOf:  seq<char> ->  (char -> bool)
val isNoneOf: seq<char> ->  (char -> bool)
val inline isAsciiUpper:  char -> bool
val inline isAsciiLower:  char -> bool
val inline isAsciiLetter: char -> bool
val inline isUpper:       char -> bool
val inline isLower:       char -> bool
val inline isLetter:      char -> bool
val inline isDigit:       char -> bool
val inline isHex:         char -> bool
val inline isOctal:       char -> bool

// Parsing whitespace
// ==================
val tab:                 Parser<char,'U>

val newline:             Parser<char,'u>
val skipNewline:         Parser<unit,'u>
val newlineReturn: 'a -> Parser<'a,'u>

val unicodeNewline:             Parser<char,'u>
val skipUnicodeNewline:         Parser<unit,'u>
val unicodeNewlineReturn: 'a -> Parser<'a,'u>

val spaces:  Parser<unit,'u>
val spaces1: Parser<unit,'u>

val unicodeSpaces:  Parser<unit,'u>
val unicodeSpaces1: Parser<unit,'u>

val eof: Parser<unit,'u>

// Parsing strings directly
// ========================
val pstring:      string ->       Parser<string,'u>
val skipString:   string ->       Parser<unit,'u>
val stringReturn: string -> 'a -> Parser<'a,'u>

val pstringCI:      string ->       Parser<string,'u>
val skipStringCI:   string ->       Parser<unit,'u>
val stringCIReturn: string -> 'a -> Parser<'a,'u>

val anyString:     int32 -> Parser<string,'u>
val skipAnyString: int32 -> Parser<unit,'u>

val restOfLine:     skipNewline: bool -> Parser<string,'u>
val skipRestOfLine: skipNewline: bool -> Parser<unit,'u>

val charsTillString:
    string -> skipString: bool -> maxCount: int -> Parser<string,'u>
val skipCharsTillString:
    string -> skipString: bool -> maxCount: int -> Parser<unit,'u>

val charsTillStringCI:
    string -> skipString: bool -> maxCount: int -> Parser<string,'u>
val skipCharsTillStringCI:
    string -> skipString: bool -> maxCount: int -> Parser<unit,'u>

val manySatisfy:       (char -> bool)                   -> Parser<string,'u>
val manySatisfy2:      (char -> bool) -> (char -> bool) -> Parser<string,'u>
val skipManySatisfy:   (char -> bool)                   -> Parser<unit,'u>
val skipManySatisfy2:  (char -> bool) -> (char -> bool) -> Parser<unit,'u>

val many1Satisfy:      (char -> bool)                   -> Parser<string,'u>
val many1Satisfy2:     (char -> bool) -> (char -> bool) -> Parser<string,'u>
val skipMany1Satisfy:  (char -> bool)                   -> Parser<unit,'u>
val skipMany1Satisfy2: (char -> bool) -> (char -> bool) -> Parser<unit,'u>

val many1SatisfyL:
    (char -> bool)                   -> string -> Parser<string,'u>
val many1Satisfy2L:
    (char -> bool) -> (char -> bool) -> string -> Parser<string,'u>
val skipMany1SatisfyL:
    (char -> bool)                   -> string -> Parser<unit,'u>
val skipMany1Satisfy2L:
    (char -> bool) -> (char -> bool) -> string -> Parser<unit,'u>

val manyMinMaxSatisfy:
    int -> int -> (char -> bool)                   -> Parser<string,'u>
val manyMinMaxSatisfy2:
    int -> int -> (char -> bool) -> (char -> bool) -> Parser<string,'u>
val skipManyMinMaxSatisfy:
    int -> int -> (char -> bool)                   -> Parser<unit,'u>
val skipManyMinMaxSatisfy2:
    int -> int -> (char -> bool) -> (char -> bool) -> Parser<unit,'u>
val manyMinMaxSatisfyL:
    int -> int -> (char -> bool)                   -> string -> Parser<string,'u>
val manyMinMaxSatisfy2L:
    int -> int -> (char -> bool) -> (char -> bool) -> string -> Parser<string,'u>
val skipManyMinMaxSatisfyL:
    int -> int -> (char -> bool)                   -> string -> Parser<unit,'u>
val skipManyMinMaxSatisfy2L:
    int -> int -> (char -> bool) -> (char -> bool) -> string -> Parser<unit,'u>

val regex:  string -> Parser<string,'u>

type IdentifierOptions =
    new: ?isAsciiIdStart: (char -> bool) *
         ?isAsciiIdContinue: (char -> bool) *
         ?normalization: System.Text.NormalizationForm *
         ?normalizeBeforeValidation: bool *
         ?allowJoinControlChars: bool *
         ?preCheckStart: (char -> bool) *
         ?preCheckContinue: (char -> bool) *
         ?allowAllNonAsciiCharsInPreCheck: bool *
         ?label: string *
         ?invalidCharMessage: string -> IdentifierOptions

val identifier: IdentifierOptions -> Parser<string, 'u>

// Parsing strings with the help of other parsers
// ==============================================

val manyChars:   Parser<char,'u>                    -> Parser<string,'u>
val manyChars2:  Parser<char,'u> -> Parser<char,'u> -> Parser<string,'u>

val many1Chars:  Parser<char,'u>                    -> Parser<string,'u>
val many1Chars2: Parser<char,'u> -> Parser<char,'u> -> Parser<string,'u>

val manyCharsTill:
       Parser<char,'u>                    -> Parser<'b,'u> -> Parser<string,'u>
val manyCharsTill2:
       Parser<char,'u> -> Parser<char,'u> -> Parser<'b,'u> -> Parser<string,'u>
val manyCharsTillApply:
       Parser<char,'u>                    -> Parser<'b,'u> -> (string -> 'b -> 'c)
    -> Parser<'c,'u>
val manyCharsTillApply2:
       Parser<char,'u> -> Parser<char,'u> -> Parser<'b,'u> -> (string -> 'b -> 'c)
    -> Parser<'c,'u>

val many1CharsTill:
       Parser<char,'u>                    -> Parser<'b,'u> -> Parser<string,'u>
val many1CharsTill2:
       Parser<char,'u> -> Parser<char,'u> -> Parser<'b,'u> -> Parser<string,'u>
val many1CharsTillApply:
       Parser<char,'u>                    -> Parser<'b,'u> -> (string -> 'b -> 'c)
    -> Parser<'c,'u>
val many1CharsTillApply2:
       Parser<char,'u> -> Parser<char,'u> -> Parser<'b,'u> -> (string -> 'b -> 'c)
    -> Parser<'c,'u>

val manyStrings:   Parser<string,'u>                      -> Parser<string,'u>
val manyStrings2:  Parser<string,'u> -> Parser<string,'u> -> Parser<string,'u>
val many1Strings:  Parser<string,'u>                      -> Parser<string,'u>
val many1Strings2: Parser<string,'u> -> Parser<string,'u> -> Parser<string,'u>

val stringsSepBy:  Parser<string,'u> -> Parser<string,'u> -> Parser<string,'u>
val stringsSepBy1: Parser<string,'u> -> Parser<string,'u> -> Parser<string,'u>

val skipped: Parser<unit,'u> -> Parser<string,'u>

val withSkippedString: (string -> 'a -> 'b) -> Parser<'a,'u> -> Parser<'b,'u>

// Parsing numbers
// ===============
type NumberLiteralOptions = //...

type NumberLiteral = //...

val numberLiteral:  NumberLiteralOptions -> string -> Parser<NumberLiteral,'u>
val numberLiteralE:
       NumberLiteralOptions -> errorInCaseNoLiteralFound: ErrorMessageList
    -> CharStream<'u> -> Reply<NumberLiteral>

val pfloat: Parser<float,'u>

val pint64: Parser<int64,'u>
val pint32: Parser<int32,'u>
val pint16: Parser<int16,'u>
val pint8:  Parser<int8,'u>

val puint64: Parser<uint64,'u>
val puint32: Parser<uint32,'u>
val puint16: Parser<uint16,'u>
val puint8:  Parser<uint8,'u>

// Conditional parsing
// ===================

val notFollowedByEof: Parser<unit,'u>

val followedByNewline: Parser<unit,'u>
val notFollowedByNewline: Parser<unit,'u>

val followedByString:      string -> Parser<unit,'u>
val followedByStringCI:    string -> Parser<unit,'u>
val notFollowedByString:   string -> Parser<unit,'u>
val notFollowedByStringCI: string -> Parser<unit,'u>

val nextCharSatisfies:        (char -> bool)         -> Parser<unit,'u>
val nextCharSatisfiesNot:     (char -> bool)         -> Parser<unit,'u>
val next2CharsSatisfy:        (char -> char -> bool) -> Parser<unit,'u>
val next2CharsSatisfyNot:     (char -> char -> bool) -> Parser<unit,'u>
val previousCharSatisfies:    (char -> bool)         -> Parser<unit,'u>
val previousCharSatisfiesNot: (char -> bool)         -> Parser<unit,'u>

// Helper functions
// ================
[<Literal>]
val EOS: char = CharStream.Iterator.EndOfStreamChar

val foldCase: string -> string

val normalizeNewlines: string -> string

val floatToHexString:   float -> string
val floatOfHexString:   string -> float
val float32ToHexString: float32 -> string
val float32OfHexString: string -> float32
```

## 6.3.2 Members

```fsharp
type ParserResult<'Result,'UserState>
```

Values of this union type are returned by the runParser functions (not by `Parser<_,_>` functions).

```fsharp
| Success of 'Result * 'UserState * Position
```

`Success(result, userState, endPos)` holds the result and the user state returned by a successful parser, together with the position where the
parser stopped.

```fsharp
| Failure of string * ParserError * 'UserState
```

`Failure(errorAsString, error, userState)` holds the parser error and the user state returned by a failing parser, together with the string
representation of the parser error. The `ParserError` value `error` contains an `ErrorMessageList` and the position and user state value
associated with the error.

```fsharp
val runParserOnString:
         Parser<'a,'u> -> 'u -> streamName: string -> string
      -> ParserResult<'a,'u>
```

`runParserOnString p ustate streamName str` runs the parser `p` on the
content of the string `str`, starting with the initial user state `ustate`. The `streamName` is used in error
messages to describe the source of the input (e.g. a file path) and may be empty. The parser’s `Reply` is captured and returned as a `ParserResult` value.

```fsharp
val runParserOnSubstring:
        Parser<'a,'u> -> 'u -> streamName: string -> string -> int -> int
     -> ParserResult<'a,'u>
```

`runParserOnSubstring p ustate streamName str index count` runs the parser
`p` directly on the content of the string `str` between the indices `index` (inclusive) and `index + count` (exclusive), starting with the
initial user state `ustate`. The `streamName` is used in error messages to describe the source of the input (e.g. a file path) and may be empty. The
parser’s `Reply` is captured and returned as a `ParserResult` value.

```fsharp
val runParserOnStream:
        Parser<'a,'u> -> 'u -> streamName: string
     -> System.IO.Stream -> System.Text.Encoding
     -> ParserResult<'a,'u>
```

`runParserOnStream p ustate streamName stream encoding` runs the parser `p` on the content of the `System.IO.Stream` `stream`, starting with the initial user state `ustate`. The `streamName` is used in error messages to describe the source of the input (e.g. a file path)
and may be empty. In case no Unicode byte order mark is found, the stream data is assumed to be encoded with the given `encoding`. The parser’s `Reply` is captured and returned as a `ParserResult` value.

```fsharp
val runParserOnFile:
        Parser<'a,'u> -> 'u -> path: string -> System.Text.Encoding
     -> ParserResult<'a,'u>
```

`runParserOnFile p ustate path encoding` runs the parser `p` on the
content of the file at the given `path`, starting with the initial user state `ustate`. In case no Unicode byte order mark is found, the file data is assumed to be encoded
with the given `encoding`. The parser’s `Reply` is captured and returned as a `ParserResult` value.

```fsharp
val run: Parser<'a, unit> -> string -> ParserResult<'a,unit>
```

`run parser str` is a convenient
abbreviation for `runParserOnString parser () "" str`.

```fsharp
val getPosition: Parser<Position,'u>
```

The parser `getPosition` returns the current position in the input stream.

`getPosition` is defined as `fun stream -> Reply(stream.Position)`.

```fsharp
val getUserState: Parser<'u,'u>
```

The parser `getUserState` returns the current user state.

`getUserState` is defined as `fun stream -> Reply(stream.UserState)`.

```fsharp
val setUserState: 'u -> Parser<unit,'u>
```

The parser `setUserState u` sets the user state to `u`.

`setUserState u` is defined as

```fsharp
fun stream ->
    stream.UserState <- u
    Reply(())
```

```fsharp
val updateUserState: ('u -> 'u) -> Parser<unit,'u>
```

`updateUserState f` is defined as

```fsharp
fun stream ->
    stream.UserState <- f stream.UserState
    Reply(())
```

```fsharp
val userStateSatisfies: ('u -> bool) -> Parser<unit,'u>
```

The parser `userStateSatisfies f` succeeds if the predicate
function `f` returns `true` when applied
to the current `UserState`, otherwise it fails.

Note

If the parser `userStateSatisfies f` fails, it returns no
descriptive error message; hence it should only be used together with other parsers that take care of a potential error.

```fsharp
val pchar: char -> Parser<char,'u>
```

`pchar c` parses the char `c` and returns `c`. If `c = '\r'` or `c = '\n'` then `pchar c` will parse any one newline (`"\n"`, `"\r\n"` or `"\r"`) and return
`c`.

```fsharp
val skipChar: char -> Parser<unit,'u>
```

`skipChar c` is an optimized implementation of `pchar c |>> ignore`.

```fsharp
val charReturn: char -> 'a -> Parser<'a,'u>
```

`charReturn c result` is an optimized
implementation of `pchar c >>% result`.

```fsharp
val anyChar: Parser<char,'u>
```

`anyChar` parses any single char or newline (`"\n"`, `"\r\n"` or `"\r"`). Returns the
parsed char, or `'\n'` in case a newline was parsed.

```fsharp
val skipAnyChar: Parser<unit,'u>
```

`skipAnyChar` is an optimized implementation of `anyChar |>> ignore`.

```fsharp
val satisfy: (char -> bool) -> Parser<char,'u>
```

`satisfy f` parses any one char or newline for which the predicate
function `f` returns `true`. It returns
the parsed char. Any newline (`"\n"`, `"\r\n"` or `"\r"`) is converted to the single char `'\n'`. Thus, to accept a newline `f '\n'` must
return `true`. `f` will never be called
with `'\r'` and
`satisfy f` will never return the result `'\r'`.

For example, `satisfy (fun  c -> '0' <= c && c <= '9')` parses
any decimal digit.

Note

If the parser `satisfy f` fails, it returns no descriptive
error message (because it does not know what chars `f` accepts); hence it should only
be used together with other parsers that take care of a potential error. Alternatively, `satisfyL f label` can be used
to ensure a more descriptive error message.

```fsharp
val skipSatisfy: (char -> bool) -> Parser<unit,'u>
```

`skipSatisfy f` is an optimized implementation of `satisfy f |>> ignore`.

```fsharp
val satisfyL: (char -> bool) -> string -> Parser<char,'u>
```

`satisfy f label` is an optimized implementation of `satisfy f <?> label`.

```fsharp
val skipSatisfyL: (char -> bool) -> string -> Parser<unit,'u>
```

`skipSatisfyL f label` is an optimized
implementation of `skipSatisfy f <?> label`.

```fsharp
val anyOf: seq<char> -> Parser<char,'u>
```

`anyOf str` parses any char contained in the char sequence `chars`. It returns the parsed char. If `chars` contains the char `'\n'`, `anyOf chars` parses any newline (`"\n"`, `"\r\n"` or `"\r"`) and returns it as `'\n'`. (Note that it does not make a
difference whether or not `chars` contains `'\r'` and that `anyOf chars` will never return `'\r'`.)

For example, `anyOf ". \t\n"` will parse any of the chars `'.'`, `' '`, `'\t'` or any newline.

`anyOf chars` is defined as `satisfy (isAnyOf chars)`.

For performance critical parsers it might be worth replacing instances of `anyOf` in loops
with a `manySatisfy`‐based parser. For example, `manyChars (anyOf ". \t\n")` could be replaced with `manySatisfy (function '.'|' '|'\t'|'\n' -> true | _ -> false)`.

This function is affected by the `USE_STATIC_MAPPING_FOR_IS_ANY_OF` compilation option.

```fsharp
val skipAnyOf: seq<char> -> Parser<unit,'u>
```

`skipAnyOf chars` is an optimized implementation of `anyOf chars |>> ignore`.

This function is affected by the `USE_STATIC_MAPPING_FOR_IS_ANY_OF` compilation option.

```fsharp
val noneOf: seq<char> -> Parser<char,'u>
```

`noneOf chars` parses any char not contained in the char sequence
`chars`. It returns the parsed char. If `chars` does not contain the char `'\n'`, `noneOf chars` parses any newline (`"\n"`, `"\r\n"` or `"\r"`) and returns it as as `'\n'`. (Note that it does not make a
difference whether or not `chars` contains `'\r'` and that `noneOf chars` will never return `'\r'`.)

For example, `noneOf ". \t\n"` will parse any char other than `'.'`, `' '`, `'\t'`, `'\r'` or `'\n'`.

`noneOf chars` is defined as `satisfy (isNoneOf chars)`.

For performance critical parsers it might be worth replacing instances of `noneOf` in
loops with a `manySatisfy`‐based parser. For example,
`manyChars (noneOf ". \t\n")` could be replaced with `manySatisfy (function '.'|' '|'\t'|'\n' -> false | _ -> true)`.

This function is affected by the `USE_STATIC_MAPPING_FOR_IS_ANY_OF` compilation option.

```fsharp
val skipNoneOf: seq<char> -> Parser<unit,'u>
```

`skipNoneOf chars` is an optimized implementation of `noneOf chars |>> ignore`.

This function is affected by the `USE_STATIC_MAPPING_FOR_IS_ANY_OF` compilation option.

```fsharp
val asciiLower: Parser<char,'u>
```

Parses any char in the range `'a'` ‐
`'z'`. Returns the parsed char.

```fsharp
val asciiUpper: Parser<char,'u>
```

Parses any char in the range `'A'` ‐
`'Z'`. Returns the parsed char.

```fsharp
val asciiLetter: Parser<char,'u>
```

Parses any char in the range `'a'` ‐
`'z'` and `'A'` ‐ `'Z'`. Returns the parsed char.

```fsharp
val lower: Parser<char,'u>
```

Parses any UTF‐16 lowercase letter char identified by `System.Char.IsLower`. Returns the parsed char.

```fsharp
val upper: Parser<char,'u>
```

Parses any UTF‐16 uppercase letter char identified by `System.Char.IsUpper`. Returns the parsed char.

```fsharp
val letter: Parser<char,'u>
```

Parses any UTF‐16 letter char identified by `System.Char.IsLetter`. Returns the parsed char.

```fsharp
val digit: Parser<char,'u>
```

Parses any char in the range `'0'` ‐
`'9'`. Returns the parsed char.

```fsharp
val hex: Parser<char,'u>
```

Parses any char in the range `'0'` ‐
`'9'`, `'a'` ‐ `'f'` and `'A'` ‐ `'F'`. Returns the parsed char.

```fsharp
val octal: Parser<char,'u>
```

Parses any char in the range `'0'` ‐
`'7'`. Returns the parsed char.

```fsharp
val isAnyOf: seq<char> -> (char -> bool)
```

`isAnyOf chars` returns a predicate function. When this predicate
function is applied to a char, it returns `true` if and only if the char is contained in
the char sequence `chars`.

For example, the function `isAnyOf ".,;"` returns `true` when applied to the chars `'.'`, `','` or `';'`, and `false` for all other
chars.

This function is affected by the `USE_STATIC_MAPPING_FOR_IS_ANY_OF` compilation option.

```fsharp
val isNoneOf: seq<char> -> (char -> bool)
```

`isNoneOf chars` returns a predicate function. When this predicate
function is applied to a char, it returns `true` if and only if the char is not contained
in char sequence `chars`.

For example, the function `isNoneOf ".,;"` returns `false` when applied to the chars `'.'`, `','` or `';'`, and `true` for all other
chars.

This function is affected by the `USE_STATIC_MAPPING_FOR_IS_ANY_OF` compilation option.

```fsharp
val inline isAsciiUpper: char -> bool
```

Returns `true` for any char in the range `'A'` ‐ `'Z'` and `false` for all other chars.

```fsharp
val inline isAsciiLower: char -> bool
```

Returns `true` for any char in the range `'a'` ‐ `'z'` and `false` for all other chars.

```fsharp
val inline isAsciiLetter: char -> bool
```

Returns `true` for any char in the range `'a'` ‐ `'z'`, `'A'` ‐ `'Z'` and `false` for all other chars.

```fsharp
val inline isUpper: char -> bool
```

`isUpper` is equivalent to `System.Char.IsUpper`.

```fsharp
val inline isLower: char -> bool
```

`isLower` is equivalent to `System.Char.IsLower`.

```fsharp
val inline isLetter: char -> bool
```

`isLetter` is equivalent to `System.Char.IsLetter`.

```fsharp
val inline isDigit: char -> bool
```

Returns `true` for any char in the range `'0'` ‐ `'9'` and `false` for all other chars.

```fsharp
val inline isHex: char -> bool
```

Returns `true` for any char in the range `'0'` ‐ `'9'`, `'a'` ‐ `'f'`, `'A'` ‐ `'F'` and `false` for all other chars.

```fsharp
val inline isOctal: char -> bool
```

Returns `true` for any char in the range `'0'` ‐ `'7'` and `false` for all other chars.

```fsharp
val tab: Parser<char,'U>
```

Parses the tab char `'\t'` and returns `'\t'`.

Note

A tab char is treated like any other non‐newline char: the column number is incremented by (only) 1.

```fsharp
val newline: Parser<char,'u>
```

Parses a newline (`"\n"`, `"\r\n"` or `"\r"`). Returns `'\n'`. Is equivalent to `pchar '\n'`.

```fsharp
val skipNewline: Parser<unit,'u>
```

`skipNewline` is an optimized implementation of `newline |>> ignore`.

```fsharp
val newlineReturn: 'a -> Parser<'a,'u>
```

`newlineReturn result` is an optimized implementation of `newline >>% result`.

```fsharp
val unicodeNewline: Parser<char,'u>
```

Parses a Unicode newline (`"\n"`, `"\r\n"`, `"\r"`, `"\u0085"`, `"\u2028"`, or `"\u2029"`). Returns `'\n'`. In contrast to all other parsers in FParsec except
`unicodeWhitespace` this parser also increments the internal line count for Unicode
newline characters other than `'\n'` and `'\r'`.

Note

This method does not recognize the form feed char `'\f'` (`'\u000C'`) as a newline character.

Note

This parser is included only for the sake of completeness. If you design your own parser grammar, we recommend not to accept any
character sequence other than `"\n"`, `"\r\n"` or `"\r"` for a newline. The three usual newline representations already make text
parsing complicated enough.

```fsharp
val skipUnicodeNewline: Parser<unit,'u>
```

`skipUnicodeNewline` is an optimized implementation of `newline |>> ignore`.

```fsharp
val unicodeNewlineReturn: 'a -> Parser<'a,'u>
```

`unicodeNewlineReturn result` is an optimized implementation of
`newline >>% result`.

```fsharp
val spaces: Parser<unit,'u>
```

Skips over any sequence of *zero* or more whitespaces (space (`' '`), tab (`'\t'`) or newline (`"\n"`, `"\r\n"` or `"\r"`)).

```fsharp
val spaces1: Parser<unit,'u>
```

Skips over any sequence of *one* or more whitespaces (space (`' '`), tab(`'\t'`) or newline (`"\n"`, `"\r\n"` or `"\r"`)).

```fsharp
val unicodeSpaces: Parser<unit,'u>
```

Skips over any sequence of *zero* or more Unicode whitespace chars and registers any Unicode newline (`"\n"`, `"\r\n"`, `"\r"`, `"\u0085"`, `"\u2028"`or `"\u2029"`) as a
newline.

Note

This method does not recognize the form feed char `'\f'` (`'\u000C'`) as a newline character.

Note

This parser is included only for the sake of completeness. If you design your own parser grammar, we recommend not to accept any
whitespace character other than `' '`, `'\t'`, `'\r'` and `'\n'`. There is no need to make whitespace parsing unnecessary complicated and slow.

```fsharp
val unicodeSpaces1: Parser<unit,'u>
```

Skips over any sequence of *one* or more Unicode whitespace char and registers any Unicode newline (`"\n"`, `"\r\n"`, `"\r"`, `"\u0085"`, `"\u2028"`or `"\u2029"`) as a
newline.

See also the notes above for `unicodeSpaces`.

```fsharp
val eof: Parser<unit,'u>
```

The parser `eof` only succeeds at the end of the input. It never consumes input.

```fsharp
val pstring: string -> Parser<string,'u>
```

`pstring str` parses the string `str` and returns `str`. It is an atomic parser: either it succeeds
or it fails without consuming any input.

`str` may not contain newline chars (`'\n'` or `'\r'`), otherwise `pstring str` raises an `ArgumentException`.

```fsharp
val skipString: string -> Parser<unit,'u>
```

`skipString str` is an optimized implementation of `pstring str |>> ignore`.

```fsharp
val stringReturn: string -> 'a -> Parser<'a,'u>
```

`stringReturn str result` is an optimized
implementation of `pstring str >>% result`.

```fsharp
val pstringCI: string -> Parser<string,'u>
```

`pstringCI str` parses any string that case‐insensitively matches
the string `str`. It returns the *parsed* string. `pstringCI str` is an atomic parser: either it succeeds or it fails without consuming any
input.

`str` may not contain newline chars (`'\n'` or `'\r'`), otherwise `pstringCI str` raises an `ArgumentException`.

```fsharp
val skipStringCI: string -> Parser<unit,'u>
```

`skipStringCI str` is an optimized implementation of `pstringCI str |>> ignore`.

```fsharp
val stringCIReturn: string -> 'a -> Parser<'a,'u>
```

`stringCIReturn str result` is an
optimized implementation of `pstringCI str >>% result`.

```fsharp
val anyString: int32 -> Parser<string,'u>
```

`anyString n` parses any sequence of `n` chars or newlines (`"\n"`, `"\r\n"` or `"\r"`). It returns the parsed string. In the returned
string all newlines are normalized to `"\n"`. `anyString n` is an atomic
parser: either it succeeds or it fails without consuming any input.

```fsharp
val skipAnyString: int32 -> Parser<unit,'u>
```

`skipAnyString n` is an optimized implementation of `anyString n |>> ignore`.

```fsharp
val restOfLine: skipNewline: bool -> Parser<string,'u>
```

`restOfLine skipNewline` parses any chars before the end of the
line and, if `skipNewline` is `true`,
skips to the beginning of the next line (if there is one). It returns the parsed chars before the end of the line as a string (without a
newline). A line is terminated by a newline (`"\n"`, `"\r\n"` or `"\r"`) or the end of the input stream.

For example, `sepBy (restOfLine false) newline` will parse an input file and split it into lines:

```fsharp
> run (sepBy (restOfLine false) newline) "line1\nline2\n";;
val it : ParserResult<string list,unit> = Success: ["line1"; "line2"; ""]
```

Note that you could not use `many (restOfLine true)` in this example, because
at the end of the input `restOfLine` succeeds without consuming input, which would cause
`many` to throw an exception.

```fsharp
val skipRestOfLine: skipNewline: bool -> Parser<unit,'u>
```

`skipRestOfLine skipNewline` is an optimized implementation of
`restOfLine skipNewline |>> ignore`.

```fsharp
val charsTillString:
    string -> skipString: bool -> maxCount: int -> Parser<string,'u>
```

`charsTillString skipString maxCount`
parses all chars before the first occurance of the string `str` and, if `skipString` is `true`, skips over `str`. It returns the parsed chars before the string. If more than `maxCount` chars come before the first occurance of `str`, the
parser *fails after consuming* `maxCount` chars.

Newlines (`"\n"`, `"\r\n"` or `"\r"`) are counted as single chars and in the returned string all newlines are
normalized to `"\n"`, but `str` may not contain any newline.

`charsTillString str maxCount` raises

-
an `ArgumentException`, if `str` contains a newline char (`'\n'` or `'\r'`),

-
an `ArgumentOutOfRangeException`, if `maxCount` is negative.

```fsharp
val skipCharsTillString:
    string -> skipString: bool -> maxCount: int -> Parser<unit,'u>
```

`skipCharsTillString str maxCount` is an
optimized implementation of `charsTillString str maxCount |>> ignore`.

```fsharp
val charsTillStringCI:
    string -> skipString: bool -> maxCount: int -> Parser<string,'u>
```

`charsTillStringCI str maxCount` parses
all chars before the first case‐insensitive occurance of the string `str` and, if `skipString` is `true`, skips over it. It
returns the parsed chars before the string. If more than `maxCount` chars come before the
first case‐insensitive occurance of `str` the parser *fails after consuming* `maxCount` chars.

Newlines (`"\n"`, `"\r\n"` or `"\r"`) are counted as single chars, but `str` may not contain any newline.

`charsTillStringCI str maxCount` raises

-
an `ArgumentException`, if `str` contains a newline char (`'\n'` or `'\r'`),

-
an `ArgumentOutOfRangeException`, if `maxCount` is negative.

```fsharp
val skipCharsTillStringCI:
    string -> skipString: bool -> maxCount: int -> Parser<unit,'u>
```

`skipCharsTillStringCI str maxCount` is an
optimized implementation of `charsTillStringCI str maxCount |>> ignore`.

```fsharp
val manySatisfy: (char -> bool) -> Parser<string,'u>
```

`manySatisfy f` parses a sequence of *zero* or more chars
that satisfy the predicate function `f` (i.e. chars for which `f` returns `true`). It returns the parsed chars as a string.

Any newline (`"\n"`, `"\r\n"` or `"\r"`) is converted to the single char `'\n'`. Thus, to accept a newline `f '\n'` must
return `true`. `f` will never be called
with `'\r'` and
the string returned by `manySatisfy f` will never contain an `'\r'`.

For example, `manySatisfy (function ' '|'\t'|'\n' -> true | _ -> false)` parses zero or more whitespaces and returns them as a string.

Caution

The function predicate `f` must not access the currently used `CharStream` itself, because `manySatisfy` relies on `f` not having any side‐effect on the
internal state of the stream.

```fsharp
val manySatisfy2: (char -> bool) -> (char -> bool) -> Parser<string,'u>
```

`manySatisfy2 f1 f` behaves like `manySatisfy f`, except that the
first char of the parsed string must satisfy `f1` instead of `f`.

For example, `manySatisfy ((=) '.') isDigit` will parse a dot
followed by zero or more decimal digits. If there is no dot, the parser succeeds with an empty string.

```fsharp
val skipManySatisfy: (char -> bool) -> Parser<unit,'u>
```

`skipManySatisfy f` is an optimized implementation of `manySatisfy f |>> ignore`.

```fsharp
val skipManySatisfy2: (char -> bool) -> (char -> bool) -> Parser<unit,'u>
```

`skipManySatisfy2 f1 f` is an optimized
implementation of `manySatisfy2 f1 f |>> ignore`.

```fsharp
val many1Satisfy: (char -> bool) -> Parser<string,'u>
```

`many1Satisfy f` parses a sequence of *one* or more chars
that satisfy the predicate function `f` (i.e. chars for which `f` returns `true`). It returns the parsed chars as a string. If
the first char does not satisfy `f`, this parser fails without consuming input.

Any newline (`"\n"`, `"\r\n"` or `"\r"`) is converted to the single char `'\n'`. Thus, to accept a newline `f '\n'` must
return `true`. `f` will never be called
with `'\r'` and
the string returned by `many1Satisfy f` will never contain an
`'\r'`.

For example, `many1Satisfy isDigit`
parses a number consisting of one or more decimal digits and returns it as a string.

Caution

The function predicate `f` must not access the currently used `CharStream` itself, because `many1Satisfy` relies on `f` not having any side‐effect on the
internal state of the stream.

Note

If the parser `many1Satisfy f` fails, it returns no descriptive
error message (because it does not know what chars `f` accepts); hence it should only
be used together with other parsers that take care of a potential error. Alternatively, `many1SatisfyL f label`
can be used to ensure a more descriptive error message.

```fsharp
val many1Satisfy2: (char -> bool) -> (char -> bool) -> Parser<string,'u>
```

`many1Satisfy2 f1 f` behaves like `many1Satisfy f`, except that the
first char of the parsed string must satisfy `f1` instead of `f`.

For example, `many1Satisfy2 isLetter (fun c -> isLetter c || isDigit c)` will parse any string consisting of one letter followed by zero or more letters or digits.

```fsharp
val skipMany1Satisfy: (char -> bool) -> Parser<unit,'u>
```

`skipMany1Satisfy f` is an optimized implementation of `many1Satisfy f |>> ignore`.

```fsharp
val skipMany1Satisfy2: (char -> bool) -> (char -> bool) -> Parser<unit,'u>
```

`skipMany1Satisfy2 f1 f` is an optimized
implementation of `many1Satisfy2 f1 f |>> ignore`.

```fsharp
val many1SatisfyL:
    (char -> bool) -> string -> Parser<string,'u>
```

`many1SatisfyL f label` is an optimized
implementation of `many1Satisfy f <?> label`.

```fsharp
val many1Satisfy2L:
    (char -> bool) -> (char -> bool) -> string -> Parser<string,'u>
```

`many1Satisfy2L f1 f label` is an optimized implementation of `many1Satisfy2 f1 f <?> label`.

```fsharp
val skipMany1SatisfyL:
    (char -> bool)     -> string -> Parser<unit,'u>
```

`skipMany1SatisfyL f label` is an
optimized implementation of `skipMany1Satisfy f <?> label`.

```fsharp
val skipMany1Satisfy2L:
    (char -> bool) -> (char -> bool) -> string -> Parser<unit,'u>
```

`skipMany1Satisfy2L f1 f label` is an optimized implementation of `skipMany1Satisfy2 f1 f <?> label`.

```fsharp
val manyMinMaxSatisfy:
    int -> int -> (char -> bool) -> Parser<string,'u>
```

`manyMinMaxSatisfy minCount maxCount f` parses a sequence of `minCount` or more chars that satisfy the
predicate function `f` (i.e. chars for which `f` returns `true`), but not more than `maxCount` chars. It returns the parsed chars as a string. This parser is atomic, i.e. if the first `minCount` chars do not all satisfy `f`, the
parser fails without consuming any input.

Any newline (`"\n"`, `"\r\n"` or `"\r"`) is converted to the single char `'\n'`. Thus, to accept a newline `f '\n'` must
return `true`. `f` will never be called
with `'\r'` and
the string returned by `manyMinMaxSatisfy minCount maxCount f` will never contain an `'\r'`.

`manyMinMaxSatisfy minCount maxCount f` raises an `ArgumentOutOfRangeException` if `maxCount` is negative.

For example, `manyMinMaxSatisfy 4 8 isHex` parses a string that consists of at least 4 hexadecimal digits. If there are
8 or more hex chars, this parser stops after the 8th.

Caution

The function predicate `f` must not access the currently used `CharStream` itself, because `manyMinMaxSatisfy` relies on `f` not having any side‐effect on
the internal state of the stream.

Note

If the parser `manyMinMaxSatisfy minCount maxCount f` fails, it returns no descriptive error message (because it does not know what
chars `f` accepts); hence it should only be used together with other parsers that take
care of a potential error. Alternatively, `manyMinMaxSatisfyL f label` can be used to ensure a more
descriptive error message.

```fsharp
val manyMinMaxSatisfy2:
    int -> int -> (char -> bool) -> (char -> bool) -> Parser<string,'u>
```

`manyMinMaxSatisfy2 minCount maxCount f1 f` behaves like `manyMinMaxSatisfy minCount maxCount f`,
except that the first char of the parsed string must satisfy `f1` instead of `f`.

For example, `manyMinMaxSatisfy2 3 5 ((=) '.') isDigit` parses a dot followed by 2‒4 decimal digits.

```fsharp
val skipManyMinMaxSatisfy:
    int -> int -> (char -> bool) -> Parser<unit,'u>
```

`skipManyMinMaxSatisfy minCount maxCount f` is an optimized implementation of `manyMinMaxSatisfy minCount maxCount f |>> ignore`.

```fsharp
val skipManyMinMaxSatisfy2:
    int -> int -> (char -> bool) -> (char -> bool) -> Parser<unit,'u>
```

`skipManyMinMaxSatisfy2 minCount maxCount f1 f` is an optimized implementation of `manyMinMaxSatisfy2 minCount maxCount f1 f |>> ignore`.

```fsharp
val manyMinMaxSatisfyL:
    int -> int -> (char -> bool) -> string -> Parser<string,'u>
```

`manyMinMaxSatisfyL minCount maxCount f label` is an optimized implementation of `manyMinMaxSatisfy minCount maxCount f <?> label`.

```fsharp
val manyMinMaxSatisfy2L:
    int -> int -> (char -> bool) -> (char -> bool) -> string -> Parser<string,'u>
```

`manyMinMaxSatisfy2L minCount maxCount f1 f label` is an optimized implementation of `manyMinMaxSatisfy2 minCount maxCount f1 f <?> label`.

```fsharp
val skipManyMinMaxSatisfyL:
    int -> int -> (char -> bool) -> string -> Parser<unit,'u>
```

`skipManyMinMaxSatisfyL minCount maxCount f label` is an optimized implementation of `skipManyMinMaxSatisfy minCount maxCount f <?> label`.

```fsharp
val skipManyMinMaxSatisfy2L:
    int -> int -> (char -> bool) -> (char -> bool) -> string -> Parser<unit,'u>
```

`skipManyMinMaxSatisfy2L minCount maxCount f1 f label` is an optimized implementation of `skipManyMinMaxSatisfy2 minCount maxCount f1 f <?> label`.

```fsharp
val regex: string -> Parser<string,'u>
```

`regex pattern` matches the .NET regular expression given by the string `pattern` on the chars beginning at the current index in the input stream. If the regular expression matches, the
parser skips the matched chars and returns them as a string. If the regular expression does not match, the parser fails without consuming
input.

The `System.Text.RegularExpressions.Regex` object that is internally used to
match the pattern is constructed with the `RegexOptions` `MultiLine` and `ExplicitCapture`. In order to ensure that the regular expression can only match at the beginning of a string, `"\\A"` is
automatically prepended to the pattern. You should avoid the use of greedy expressions like `".*"`, because these might trigger a scan of the complete input every time the
regex is matched.

Newline chars (`'\r'` and `'\n'`) in the pattern are interpreted literally. For example, an `'\n'` char in the pattern will only match `"\n"`, not `"\r"` or `"\r\n"`. However, in the returned string all newlines (`"\n"`, `"\r\n"` or `"\r"`) are normalized
to `"\n"`.

For large files the regular expression is *not* applied to a string containing *all* the remaining chars in the stream. The
number of chars that are guaranteed to be visible to the regular expression is specified during construction of the `CharStream`. If one of the runParser functions is used to run the parser, this number is 43690.

```fsharp
type IdentifierOptions =
    new: ?isAsciiIdStart: (char -> bool) *
         ?isAsciiIdContinue: (char -> bool) *
         ?normalization: System.Text.NormalizationForm *
         ?normalizeBeforeValidation: bool *
         ?allowJoinControlChars: bool *
         ?preCheckStart: (char -> bool) *
         ?preCheckContinue: (char -> bool) *
         ?allowAllNonAsciiCharsInPreCheck: bool *
         ?label: string *
         ?invalidCharMessage: string -> IdentifierOptions
```

The configuration options for the `identifier` parser.

`isAsciiIdStart`

Specifies the ASCII characters that are valid as the first character of an identifier. This predicate function is called once for each
char in the range `'\u0001'`–`'\u007f'` during construction of the `IdentifierOptions`
object. By default, the ASCII chars `'A'`–`'Z'` and `'a'`–`'z'` can start an identifier.

`isAsciiIdContinue`

Specifies the ASCII characters that are valid as non‐first characters of an identifier. This predicate function is called once for each
char in the range `'\u0001'`–`'\u007f'` during construction of the `IdentifierOptions`
object. Normally the chars for which `isAsciiIdContinue` returns `true` should include all chars for which `isAsciiIdStart` returns `true`. By default, the ASCII chars
`'A'`–`'Z'`, `'a'`–`'z'`, `'0'`–`'9'` and `'_'` are accepted at non‐start positions.

`normalization`

This option is not supported in the Silverlight version of FParsec.
The normalization form to which identifier strings are normalized. The value must be one of
the four enum values of `System.Text.NormalizationForm`. If no `normalization` parameter is
given, no normalization is performed.

The normalization is performed with the `System.String.Normalize` method provided by the Base Class Library.

`normalizeBeforeValidation`

This option is not supported in the Silverlight version of FParsec.
Indicates
whether the identifier string should be normalized before validation (but after the pre‐check). By default, identifiers are normalized
after they have been validated. Normalization before validation will only work properly with non‐default pre‐check options.

`allowJoinControlChars`

Indicates whether the two join control characters (zero‐width
non‐joiner and zero‐width joiner) are allowed at any non‐start
character position in the identifier.

`preCheckStart`, `preCheckContinue`

These two char predicates are used to identify potential identifier strings in the input. The first UTF‐16 char of an identifier must
satisfy `preCheckStart`, the following chars must satify `preCheckContinue`. Input chars that don’t pass the pre‐check aren’t included in the identifier string, while
characters that pass the pre‐check but not the identifier validation trigger a parser error. For the `identifier` parser to work properly, the pre‐check functions must accept a
superset of valid identifier characters.

If you specify no `preCheckStart` (`preCheckContinue`) parameter, a default function will be used that accepts all chars that satisfy `isAsciiIdStart` (`isAsciiIdContinue`) as
well as all non‐ASCII characters in the Basic Multilingual Plane with the XID_Start (XID_Continue) property and all surrogate chars. `preCheckContinue`
by default also accepts the two join control characters.

If you pass the option `allowAllNonAsciiCharsInPreCheck = true`, the pre‐check predicates are only called once for each char in the range `'\u0001'` ‐ `'\u007f'` during construction of the
`IdentifierOptions` object (in order to construct a lookup table).

`allowAllNonAsciiCharsInPreCheck`

Indicates whether all non‐ASCII chars should be accepted in the pre‐check, irrespective of whether the (default) pre‐check functions
return `true` for these chars.

`label`

The string label that is used in error messages if no identifier is found. The default is `"identifier"`.

`invalidCharMessage`

The error message that is reported when an invalid char is found during validation of an identifier (after the pre‐check). The default
is `"The identifier contains an invalid character at the indicated position."`.

The following example implements a parser for Python identifiers as described in PEP‐3131:

```fsharp
let pythonIdentifier =
    let isAsciiIdStart    = fun c -> isAsciiLetter c || c = '_'
    let isAsciiIdContinue = fun c -> isAsciiLetter c || isDigit c || c = '_'

    identifier (IdentifierOptions(
                    isAsciiIdStart = isAsciiIdStart,
                    isAsciiIdContinue = isAsciiIdContinue,
                    normalization = System.Text.NormalizationForm.FormKC,
                    normalizeBeforeValidation = true,
                    allowAllNonAsciiCharsInPreCheck = true))
```

```fsharp
val identifier: IdentifierOptions -> Parser<string, 'u>
```

The `identifier` parser is a configurable parser for the XID identifier syntax specified
in the Unicode Standard Annex #31.

By default, a valid identifier string must begin with a Unicode character with the XID_Start property and continue
with zero or more characters with the XID_Continue property. The specification of which characters have these
properties can be found in the DerivedCoreProperties file in
the Unicode Character Database. Currently FParsec implements the XID specification of Unicode
8.0.0.

Within the ASCII character range `'\u0001'`–`'\u007f'` you can customize the set of accepted characters through the `isAsciiIdStart` and `isAsciiIdContinue` parameters (the XID
default allows `'a'`–`'z'` and `'A'`–`'Z'` at any position and `'_'` and `'0'`–`'9'`
only in non‐start positions). For example, to accept the same ASCII characters that are valid in F# identifiers, you could use the following
`IdentifierOptions`:

```fsharp
let isAsciiIdStart c =
    isAsciiLetter c || c = '_'

let isAsciiIdContinue c =
    isAsciiLetter c || isDigit c || c = '_' || c = '\''

identifier (IdentifierOptions(isAsciiIdStart    = isAsciiIdStart,
                              isAsciiIdContinue = isAsciiIdContinue))
```

By default, identifiers cannot contain the two join control characters zero‐width non‐joiner and zero‐width joiner. While these characters can be abused to create distinct
identifiers that look confusingly similar or even identical, they are also necessary to create identifiers with the correct visual
appearance for common words or phrases in certain languages. Section 2.3 of the Unicode Standard Annex #31
recommends to accept join control characters if the identifier system is supposed to support “natural representations of terms in
modern, customary use”. However, in order to minimize the potential for abuse it also recommends accepting these characters only in
some very specific contexts.

Unfortunately, the proposed rules describing the contexts in which join control character should be allowed are rather difficult to
implement, especially with the limited Unicode support in .NET. For this reason the `identifier` parser currently only supports a simpler option: if you set the parameter `allowJoinControlChars` to `true`, the parser accepts the two join
control characters in any non‐start position. Whether this setting is a reasonable compromise between not supporting join control characters
at all and implementing the complicated rules proposed in Annex #31 obviously depends on the individual requirements of your project. An
example of a programming language that adopted the same
compromise is ECMAScript 5.

Apart from the joint control characters, no layout or format control characters are allowed in identifiers. This is in accordance to the
recommendation of the Unicode Standard Annex #31, but contrary to what Annex #15 recommended prior to Unicode version 4.1.
Programming languages whose identifier syntax is based on the recommendations of earlier versions of the Unicode standard may require that
layout and format control characters are ignored or filtered out, as for example is the case for C#. However, since the identifier syntax of
these languages isn’t based on the XID properties, one can’t parse their identifiers with this parser anyway.

By providing a value for the `normalization` parameter, you can ensure that identifiers
are returned in a particular Unicode normalization form. By default, an identifier is
normalized *after* it has been validated. Since XID identifiers are “closed under normalization”, a valid identifier is
guaranteed to stay valid after normalization. The reverse, however, is not true, since not all identifier strings that are valid after
normalization are also valid prior to normalization. If you want the identifier string to be normalized before validation, you have to set
the `normalizeBeforeValidation` parameter to `true` and specify appropriate `preCheckStart` and `preCheckContinue` parameters.

Silverlight does not support Unicode normalization, so the Silverlight version of FParsec does not support the `normalization` and `normalizeBeforeValidation` parameters.

The `identifier` parser uses the `preCheckStart` and `preCheckContinue` predicate functions to
identify potential identifier strings in the input. The first UTF‐16 char of the identifier must satisfy `preCheckStart`, the following chars must satifsy `preCheckContinue`. Input chars that don’t pass the pre‐check aren’t included in the identifier string, while
characters that pass the pre‐check but not the identifier validation trigger a parser error (`FatalError`). For the `identifier` parser to work properly, the `preCheck` functions must
accept a superset of valid identifier characters.

If you specify no `preCheckStart` (`preCheckContinue`) parameter, a default function will be used that accepts all chars that satisfy `isAsciiIdStart` (`isAsciiIdContinue`) as well
as all non‐ASCII characters in the Basic Multilingual Plane with the XID_Start (XID_Continue) property and all surrogate chars. `preCheckContinue` by
default also accepts the two join control characters. If you set the parameter `allowAllNonAsciiCharsInPreCheck` to `true`, all non‐ASCII chars
will be accepted in the pre‐check, irrespective of whether the (default) pre‐check functions return `true` for these chars.

By passing custom `preCheckStart` and `preCheckContinue` functions you can modify the error reporting behaviour and support identifier strings that are
only valid after normalization. You can also exclude specific UTF‐16 chars that would otherwise be valid in identifiers, though you’d have
to be careful to cover all (pre‐)normalization forms.

In the following examples we will demonstrate the effect of custom pre‐check functions on identifier parsing. For this we first set up two
identifier parsers, `ident` and `identP`, with differing sets of options. Both parsers accept the same ASCII chars in identifiers. In particular,
both do not accept the underscore char `'_'` in identifiers. However, only `identP` lets underscores
through the pre‐check.

```fsharp
// we don't allow underscores in identifiers ...
let isAsciiIdStart c    = isAsciiLetter c
let isAsciiIdContinue c = isAsciiLetter c || isDigit c

// ... but accept them in in the pre-check
let preCheckStart c    = isAsciiLetter c || c = '_'
let preCheckContinue c = isAsciiLetter c || isDigit c || c = '_'

type NF = System.Text.NormalizationForm

let opts = IdentifierOptions(isAsciiIdStart    = isAsciiIdStart,
                             isAsciiIdContinue = isAsciiIdContinue,
                             normalization = NF.FormKC,
                             // The following option isn't really useful without
                             // modified pre-check options. We only set the
                             // option here to prove this point in an example below.
                             normalizeBeforeValidation = true)

let optsWithPreCheck = IdentifierOptions(isAsciiIdStart = isAsciiIdStart,
                                         isAsciiIdContinue = isAsciiIdContinue,
                                         preCheckStart = preCheckStart,
                                         preCheckContinue = preCheckContinue,
                                         allowAllNonAsciiCharsInPreCheck = true,
                                         normalization = NF.FormKC,
                                         normalizeBeforeValidation = true)

let ident  : Parser<string, unit> = identifier opts
let identP : Parser<string, unit> = identifier optsWithPreCheck
```

Both `ident` and `identP` parse simple
identifiers without a problem:

```fsharp
> run (ident .>> eof) "täst1";;
val it : ParserResult<string,unit> = Success: "täst1"
> run (identP .>> eof) "täst2";;
val it : ParserResult<string,unit> = Success: "täst2"
```

The identifier parser with the default pre‐check functions will treat underscores just like whitespace or any other non‐identifier
character:

```fsharp
> run (ident .>> eof) "test_id";;
val it : ParserResult<string,unit> = Failure:
Error in Ln: 1 Col: 5
test_id
    ^
Expecting: end of input
```

Since `ident` only consumed the `"test"` part of the input string, the `eof` parser complained that it was expecting to be applied at the end of the input.

When we use `identP` instead, we get a different error message:

```fsharp
> run (identP .>> eof) "test_id";;
val it : ParserResult<string,unit> = Failure:
Error in Ln: 1 Col: 5
test_id
    ^
The identifier contains an invalid character at the indicated position.
```

This time the underscore passed the pre‐check, but not the identifier validation.

As mentioned above, a custom pre‐check is also neccessary to make the `normalizeBeforeValidation` option work properly. With the default pre‐check options the identifier parser doesn’t
accept `"MC²"` as an identifier, even
with the normalization set to NFKC:

```fsharp
> run (ident .>> eof) "MC²";;
val it : ParserResult<string,unit> = Failure:
Error in Ln: 1 Col: 3
MC²
  ^
Expecting: end of input
```

`identP` on the other hand doesn’t have this issue, because it accepts all non‐ASCII chars
in the pre‐check:

```fsharp
> run (identP .>> eof) "MC²";;
val it : ParserResult<string,unit> = Success: "MC2"
```

```fsharp
val manyChars: Parser<char,'u> -> Parser<string,'u>
```

`manyChars cp` parses a sequence of *zero* or more chars
with the char parser `cp`. It returns the parsed chars as a string.

`manyChars cp` is an optimized implementation of `many cp` that returns the
chars as a string instead of a char list.

Many string parsers can be conveniently implemented with both `manyChars` and `manySatisfy`. In these cases you should generally prefer the
faster `manySatisfy`. For example, the parser `manySatisfyL isHex "hex integer"` is more efficient than `manyChars hex`.

If you are using `manyChars` for a parser similar to `manyChars (notFollowedBy endp >>. p)`, you should check whether this use of `manyChars` can be replaced with the more specialized `manyCharsTill` parser.

```fsharp
val manyChars2: Parser<char,'u> -> Parser<char,'u> -> Parser<string,'u>
```

`manyChars2 cp1 cp` behaves like `manyChars2 cp`, except that it parses the first char with `cp1` instead of `cp`.

For example, `manyChars2 letter (letter <|> digit)` will parse a
letter followed by letters or digits and return the chars as a string. If the first char is not a letter, the parser succeeds with an empty
string. Note, however, that this parser could be more efficiently implemented using `manySatisfy2L`.

```fsharp
val many1Chars: Parser<char,'u> -> Parser<string,'u>
```

`many1Chars cp` parses a sequence of *one* or more chars
with the char parser `cp`. It returns the parsed chars as a string.

`many1Chars cp` is an optimized implementation of `many1 cp` that returns the
chars as a string instead of a char list.

Many string parsers can be conveniently implemented with both `many1Chars` and `many1Satisfy`. In these cases you should generally prefer
the faster `many1Satisfy`. For example, the parser
`many1SatisfyL isHex "hex integer"` is more efficient
than `many1Chars hex`.

```fsharp
val many1Chars2: Parser<char,'u> -> Parser<char,'u> -> Parser<string,'u>
```

`many1Chars2 cp1 cp` behaves like `many1Chars2 cp`, except that it parses the first char with `cp1` instead of `cp`.

For example, `many1Chars2 letter (letter <|> digit)` will parse a
letter followed by letters or digits and return the chars as a string. Note, however, that this parser could be more efficiently implemented
using `many1Satisfy2L`.

```fsharp
val manyCharsTill:
       Parser<char,'u> -> Parser<'b,'u> -> Parser<string,'u>
```

`manyCharsTill cp endp` parses chars with
the char parser `cp` until the parser `endp` succeeds. It stops after `endp` and returns the parsed chars
as a string.

`manyCharsTill cp endp` is an optimized
implementation of `manyTill cp endp` that returns the chars as a string instead of a char list.

```fsharp
val manyCharsTill2:
       Parser<char,'u> -> Parser<char,'u> -> Parser<'b,'u> -> Parser<string,'u>
```

`manyCharsTill2 cp1 cp endp` behaves like `manyCharsTill cp endp`, except that it parses the first char
with `cp1` instead of `cp`.

```fsharp
val manyCharsTillApply:
       Parser<char,'u>  -> Parser<'b,'u> -> (string -> 'b -> 'c)
    -> Parser<'c,'u>
```

`manyCharsTillApply cp endp f` behaves like `manyCharsTill cp endp`, except that it returns the result of the
function application `f str b`, where
`str` is the parsed string and `b` is
result returned by `endp`.

```fsharp
val manyCharsTillApply2:
       Parser<char,'u> -> Parser<char,'u> -> Parser<'b,'u> -> (string -> 'b -> 'c)
    -> Parser<'c,'u>
```

`manyCharsTillApply2 cp1 cp endp f` behaves like `manyCharsTillApply cp endp f`, except
that it parses the first char with `cp1` instead of `cp`.

```fsharp
val many1CharsTill:
       Parser<char,'u> -> Parser<'b,'u> -> Parser<string,'u>
```

`many1CharsTill cp endp` parses one char
with the char parser `cp`. Then it parses more chars with `cp` until the parser `endp` succeeds. It stops after `endp` and returns the parsed chars as a string.

`many1CharsTill cp endp` is an optimized
implementation of `many1Till cp endp` that returns the chars as a string instead of a char list.

```fsharp
val many1CharsTill2:
       Parser<char,'u> -> Parser<char,'u> -> Parser<'b,'u> -> Parser<string,'u>
```

`many1CharsTill2 cp1 cp endp` behaves like `many1CharsTill cp endp`, except that it parses the first char
with `cp1` instead of `cp`.

```fsharp
val many1CharsTillApply:
       Parser<char,'u>   -> Parser<'b,'u> -> (string -> 'b -> 'c)
    -> Parser<'c,'u>
```

`many1CharsTillApply cp endp f` behaves like `many1CharsTill cp endp`, except that it returns the result of
the function application `f str b`, where
`str` is the parsed string and `b` is
result returned by `endp`.

```fsharp
val many1CharsTillApply2:
       Parser<char,'u> -> Parser<char,'u> -> Parser<'b,'u> -> (string -> 'b -> 'c)
    -> Parser<'c,'u>
```

`many1CharsTillApply2 cp1 cp endp f` behaves like `many1CharsTillApply cp endp f`, except
that it parses the first char with `cp1` instead of `cp`.

```fsharp
val manyStrings: Parser<string,'u> -> Parser<string,'u>
```

`manyStrings sp` parses a sequence of *zero* or more
strings with the string parser `sp`. It returns the strings in concatenated form.

`manyStrings sp` is an optimized implementation of `many sp |>> List.fold (fun acc s -> acc + s) ""`.

```fsharp
val manyStrings2: Parser<string,'u> -> Parser<string,'u> -> Parser<string,'u>
```

`manyStrings2 sp1 sp` behaves like `manyStrings sp`, except that it
parses the first string with `sp1` instead of `sp`.

```fsharp
val many1Strings: Parser<string,'u> -> Parser<string,'u>
```

`many1Strings sp` parses a sequence of *one* or more
strings with the string parser `sp`. It returns the strings in concatenated form. Note
that `many1Strings sp` does not require the first string to be
non‐empty.

`many1Strings sp` is an optimized implementation of `many1 sp |>> List.reduce (+)`.

```fsharp
val many1Strings2: Parser<string,'u> -> Parser<string,'u> -> Parser<string,'u>
```

`many1Strings2 sp1 sp` behaves like `many1Strings sp`, except that it
parses the first string with `sp1` instead of `sp`.

```fsharp
val stringsSepBy: Parser<string,'u> -> Parser<string,'u> -> Parser<string,'u>
```

`stringsSepBy sp sep` parses *zero*
or more occurrences of the string parser `sp` separated by `sep` (in EBNF: `(sp (sep sp)*)?`). It returns the strings parsed by `sp` *and* `sep` in concatenated form.

`stringsSepBy` behaves like `sepBy`, except that instead of returning a list of the results of
only the first argument parser it returns a concatenated string of all strings returned by both argument parsers (in the sequence they
occurred).

With `stringsSepBy` you can for example implement an efficient parser for the following
string literal format:

```fsharp
  stringLiteral: '"' (normalChar|escapedChar)* '"'
  normalChar:    any char except '\' and '"'
  escapedChar:   '\\' ('\\'|'"'|'n'|'r'|'t')
```

The parser implementation exploits the fact that two (possibly empty) normal char snippets must be separated by an escaped char:

```fsharp
let stringLiteral =
    let str s = pstring s
    let normalCharSnippet = manySatisfy (fun c -> c <> '\\' && c <> '"')
    let escapedChar = str "\\" >>. (anyOf "\\\"nrt" |>> function
                                                        | 'n' -> "\n"
                                                        | 'r' -> "\r"
                                                        | 't' -> "\t"
                                                        | c   -> string c)
    between (str "\"") (str "\"")
            (stringsSepBy normalCharSnippet escapedChar)
```

```fsharp
val stringsSepBy1: Parser<string,'u> -> Parser<string,'u> -> Parser<string,'u>
```

`stringsSepBy1 sp sep` parses *one*
or more occurrences of the string parser `sp` separated by `sep` (in EBNF: `(sp (sep sp)*)`). It returns the strings parsed by `sp` *and* `sep` in concatenated form.

`stringsSepBy1` behaves like `stringsSepBy`, except that it fails without consuming input if `sp` does not succeed at least once.

```fsharp
val skipped: Parser<unit,'u> -> Parser<string,'u>
```

`skipped p` applies the parser `p` and returns the chars skipped over by `p` as a string. All
newlines (`"\r\n"`, `"\r"` or `"\n"`) are normalized to `"\n"`.

```fsharp
val withSkippedString: (string -> 'a -> 'b) -> Parser<'a,'u> -> Parser<'b,'u>
```

`p |> withSkippedString f` applies the parser `p` and returns the result `f str x`, where `str` is the string skipped over by `p` and `x` is the result returned by `p`.

```fsharp
type NumberLiteralOptions
```

An enum type that encodes the various options of the `numberLiteral` parser:

```fsharp
type NumberLiteralOptions =
| None                       = 0
| AllowSuffix                = 0b000000000001
| AllowMinusSign             = 0b000000000010
| AllowPlusSign              = 0b000000000100
| AllowFraction              = 0b000000001000
| AllowFractionWOIntegerPart = 0b000000010000
| AllowExponent              = 0b000000100000
| AllowHexadecimal           = 0b000001000000
| AllowBinary                = 0b000010000000
| AllowOctal                 = 0b000100000000
| AllowInfinity              = 0b001000000000
| AllowNaN                   = 0b010000000000

| IncludeSuffixCharsInString = 0b100000000000

| DefaultInteger             = 0b000111000110
| DefaultUnsignedInteger     = 0b000111000000
| DefaultFloat               = 0b011001101110
```

If all flags are set any literal matching the following regular expression is accepted:

```fsharp
[+-]?((([0-9]+(\.[0-9]*)?|\.[0-9]+)([eE][+-]?[0-9]+)?
      |0[xX]([0-9a-fA-F]+(\.[0-9a-fA-F]*)?|\.[0-9a-fA-F]+)([pP][+-]?[0-9]+)?
      |0[oO][0-7]+
      |0[bB][01]+
      )[a-zA-Z]?[a-zA-Z]?[a-zA-Z]?[a-zA-Z]?
     |[iI][nN][fF]([iI][nN][iI][tT][yY])?
     |[nN][aA][nN]
     )
```

Hexadecimal literals must begin with `0x` or `0X`, octal literals with `0o` or `0O` and binary literals with `0b` or `0B`. If the respective flags are set, hexadecimal *floating‐point* literals as supported by IEEE 754r, C99 and
Java are accepted.

Some remarks on the individual flags:

`AllowSuffix`

Allows up to 4 suffix chars. Such chars are used in many programming languages to determine the type of a number. For example, in F# the
literal `"123UL"` represents the
unsigned 64‐bit integer 123.

`AllowFraction`

Allows a fraction in decimal and hexadecimal literals.

`AllowFractionWOIntegerPart`

Allows number literals with a fraction but no integer part, e.g. `".123"` or `"0x.abc"`. This flag can only be used together with `AllowFraction`.

`AllowExponent`

Allows exponents in decimal literals (beginning with an `"e"` or `"E"`) and in hexadecimal literals (beginning with a `"p"` or `"P"`).

`AllowInfinity`

Allows `"Inf"` or `"Infinity"` literals (case‐insensitive).

`AllowNaN`

Allows `"NaN"` literals
(case‐insensitive).

`IncludeSuffixCharsInString`

Instructs the `numberLiteral` parser to include
any parsed suffix chars in the `NumberLiteral.String` member.

```fsharp
type NumberLiteral
```

The return type of the `numberLiteral` parser. An
instance contains the parsed number literal and various bits of information about it. Note that the `String` member contains the string literal *without* the suffix chars, except if the `NumberLiteralOptions` passed to the `numberLiteral` parser have the `IncludeSuffixCharsInString` flag set. Any parsed suffix chars are always available through the `SuffixChar1` ‐ `4` members.

```fsharp
type NumberLiteral =
    member String: string

    member SuffixLength: int
    member SuffixChar1: char // EOS if no suffix char was parsed
    member SuffixChar2: char // EOS if less than 2 suffix chars were parsed
    member SuffixChar3: char ...
    member SuffixChar4: char

    member Info: NumberLiteralResultFlags
    member HasMinusSign: bool
    member HasPlusSign: bool
    member HasIntegerPart: bool
    member HasFraction: bool
    member HasExponent: bool
    member IsInteger: bool // not (HasFraction || HasExponent)
    member IsDecimal: bool
    member IsHexadecimal: bool
    member IsBinary: bool
    member IsOctal: bool
    member IsNaN: bool
    member IsInfinity: bool

and NumberLiteralResultFlags =
    | None             = 0
    | SuffixLengthMask = 0b0000000000001111
    | HasMinusSign     = 0b0000000000010000
    | HasPlusSign      = 0b0000000000100000
    | HasIntegerPart   = 0b0000000001000000
    | HasFraction      = 0b0000000010000000
    | HasExponent      = 0b0000000100000000
    | IsDecimal        = 0b0000001000000000
    | IsHexadecimal    = 0b0000010000000000
    | IsBinary         = 0b0000100000000000
    | IsOctal          = 0b0001000000000000
    | BaseMask         = 0b0001111000000000
    | IsInfinity       = 0b0010000000000000
    | IsNaN            = 0b0100000000000000
```

```fsharp
val numberLiteral: NumberLiteralOptions -> string -> Parser<NumberLiteral,'u>
```

`numberLiteral options label` parses a
number literal and returns the result in form of a `NumberLiteral` value. The given `NumberLiteralOptions` argument determines the kind of number literals accepted. The string `label` is used in the `Expected` error message that is generated when the parser fails without consuming input.

The parser fails without consuming input if not at least one digit (including the 0 in the format specifiers `"0x"` etc.) can be parsed. It fails after
consuming input, if no decimal digit comes after an exponent marker or no valid digit comes after a format specifier.

The parser in the following example employs `numberLiteral` to parse decimal numbers as
either `integer` or `float` values:

```fsharp
open FParsec
open FParsec.Primitives
open FParsec.CharParsers

type Number = Int   of int64
            | Float of float

                    // -?[0-9]+(\.[0-9]*)?([eE][+-]?[0-9]+)?
let numberFormat =     NumberLiteralOptions.AllowMinusSign
                   ||| NumberLiteralOptions.AllowFraction
                   ||| NumberLiteralOptions.AllowExponent

let pnumber : Parser<Number, unit> =
    numberLiteral numberFormat "number"
    |>> fun nl ->
            if nl.IsInteger then Int (int64 nl.String)
            else Float (float nl.String)
```

Some test runs:

```fsharp
> run pnumber "123";;
val it : ParserResult<Number,unit> = Success: Int 123L

> run pnumber "-123.456E-7";;
val it : ParserResult<Number,unit> = Success: Float -1.23456e-05

> run pnumber "-";;
val it : ParserResult<Number,unit> = Failure:
Error in Ln: 1 Col: 1
-
^
Expecting: number

> run pnumber "123.456E-a";;
val it : ParserResult<Number,unit> = Failure:
Error in Ln: 1 Col: 10
123.456E-a
         ^
Expecting: decimal digit

> run pnumber "1E9999";;
System.OverflowException:
   Value was either too large or too small for a Double.
   at (... stack trace ...)
stopped due to error
```

The next example improves on the error reporting in case of overflows. It also demonstrates how to support hexadecimal numbers and a suffix
to indicate the integer format:

```fsharp
open FParsec
open FParsec.Error
open FParsec.Primitives
open FParsec.CharParsers

type Number = Int32 of int32
            | Int64 of int64
            | Float of float

// We want to support decimal or hexadecimal numbers with an optional minus
// sign. Integers may have an 'L' suffix to indicate that the number should
// be parsed as a 64-bit integer.
let numberFormat =     NumberLiteralOptions.AllowMinusSign
                   ||| NumberLiteralOptions.AllowFraction
                   ||| NumberLiteralOptions.AllowExponent
                   ||| NumberLiteralOptions.AllowHexadecimal
                   ||| NumberLiteralOptions.AllowSuffix

let pnumber : Parser<Number, unit> =
    let parser = numberLiteral numberFormat "number"
    fun stream ->
        let reply = parser stream
        if reply.Status = Ok then
            let nl = reply.Result // the parsed NumberLiteral
            if nl.SuffixLength = 0
               || (   nl.IsInteger
                   && nl.SuffixLength = 1 && nl.SuffixChar1 = 'L')
            then
                try
                    let result = if nl.IsInteger then
                                     if nl.SuffixLength = 0 then
                                         Int32 (int32 nl.String)
                                     else
                                         Int64 (int64 nl.String)
                                 else
                                     if nl.IsHexadecimal then
                                         Float (floatOfHexString nl.String)
                                     else
                                         Float (float nl.String)
                    Reply(result)
                with
                | :? System.OverflowException as e ->
                    stream.Skip(-nl.String.Length)
                    Reply(FatalError, messageError e.Message)
            else
                stream.Skip(-nl.SuffixLength)
                Reply(Error, messageError "invalid number suffix")
        else // reconstruct error reply
            Reply(reply.Status, reply.Error)
```

Some test runs:

```fsharp
> run pnumber "123";;
val it : ParserResult<Number,unit> = Success: Int32 123

> run pnumber "-0xffL";;
val it : ParserResult<Number,unit> = Success: Int64 -255L

> run pnumber "123.123";;
val it : ParserResult<Number,unit> = Success: Float 123.123

> run pnumber "0xabc.defP-4";;
val it : ParserResult<Number,unit> = Success: Float 171.8044281

> run pnumber "-0x";;
val it : ParserResult<Number,unit> = Failure:
Error in Ln: 1 Col: 4
-0x
   ^
Note: The error occurred at the end of the input stream.
Expecting: hexadecimal digit

> run pnumber "0x123UL";;
val it : ParserResult<Number,unit> = Failure:
Error in Ln: 1 Col: 6
0x123UL
     ^
invalid number suffix

> run pnumber "1E9999";;
val it : ParserResult<Number,unit> = Failure:
Error in Ln: 1 Col: 1
1E9999
^
Value was either too large or too small for a Double.
```

```fsharp
val numberLiteralE:
       NumberLiteralOptions -> errorInCaseNoLiteralFound: ErrorMessageList
    -> CharStream<'u> -> Reply<NumberLiteral>
```

`numberLiteralE` is an uncurried version of `numberLiteral` that can be used to implement number parsers without having
to construct a `numberLiteral` closure.

```fsharp
val pfloat: Parser<float,'u>
```

Parses a floating point number in the decimal format (in regular expression notation)

```fsharp
[0-9]+(\.[0-9]*)?([eE][+-]?[0-9]+)?
```

or the hexadecimal format

```fsharp
0[xX][0-9a-fA-F]+(\.[0-9a-fA-F]*)?([pP][+-]?[0-9]+)?
```

(as supported by IEEE 754r, C99 and Java, where e.g. `0x1f.cP-5` represents 31.75 * 2‒5).

The special values `NaN` and `Inf(inity)?` (case‐insensitive) are also recognized. All
recognized numbers may be prefixed with a plus or minus sign.

Fractions without a leading digit, as for example “.5”, are *not* supported.

The parser fails

-
without consuming input, if not at least one digit (including the `0` in `0x`) can be
parsed,

-
after consuming input, if no digit comes after an exponent marker or no hex digit comes after `0x`.

Note

Values that can’t be represented as a finite `float` after rounding are parsed as plus
or minus infinity. This behaviour changed between FParsec versions 1.0.3 and 1.0.10, following the respective
behaviour change of `System.Double.Parse` on .NET Core 3.

Note

The `pfloat` parser is based on the configurable `numberLiteral` parser. If you’d like to support a different
floating‐point format, there’s a good chance you can implement a parser for that format by some simple changes to a copy of the `pfloat` source.

```fsharp
val pint64: Parser<int64,'u>
```

Parses a 64‐bit signed integer number in the decimal, hexadecimal (`0[xX]`), octal (`0[oO]`) and binary (`0[bB]`) formats (in regular expression notation):

```fsharp
[+-]?([0-9]+
     |0[xX][0-9a-fA-F]+
     |0[oO][0-7]+
     |0[bB][01]+
     )
```

The parser fails

-
without consuming input, if not at least one digit (including the `0` in the format specifiers `0x` etc.) can be parsed,

- after consuming input, if no digit comes after an exponent marker or no digit comes after a format specifier,

-
after consuming input, if the value represented by the input string is greater than `System.Int64.MaxValue` or less than `System.Int64.MinValue`.

```fsharp
val pint32: Parser<int32,'u>
```

`pint32` parses a 32‐bit signed integer and behaves like `pint64`, except for the different return type and smaller integer range.

```fsharp
val pint16: Parser<int16,'u>
```

`pint16` parses a 16‐bit signed integer and behaves like `pint64`, except for the different return type and smaller integer range.

```fsharp
val pint8: Parser<int8,'u>
```

`pint8` parses an 8‐bit signed integer and behaves like `pint64`, except for the different return type and smaller integer range.

```fsharp
val puint64: Parser<uint64,'u>
```

Parses numbers in the decimal, hexadecimal (`0[xX]`), octal (`0[oO]`) and binary (`0[bB]`) formats (in regular expression notation):

```fsharp
[0-9]+
|0[xX][0-9a-fA-F]+
|0[oO][0-7]+
|0[bB][01]+
```

Note that the parser does not accept a leading plus sign.

The parser fails

-
without consuming input, if not at least one digit (including the `0` in the format specifiers `0x` etc.) can be parsed,

- after consuming input, if no digit comes after an exponent marker or no digit comes after a format specifier,

-
after consuming input, if the value represented by the input string is greater than `System.UInt64.MaxValue`.

```fsharp
val puint32: Parser<uint32,'u>
```

`puint32` parses a 32‐bit unsigned integer and behaves like `puint64`, except for the different return type and smaller integer range.

```fsharp
val puint16: Parser<uint16,'u>
```

`puint16` parses a 16‐bit unsigned integer and behaves like `puint64`, except for the different return type and smaller integer range.

```fsharp
val puint8: Parser<uint8,'u>
```

`puint8` parses an 8‐bit unsigned integer and behaves like `puint64`, except for the different return type and smaller integer range.

```fsharp
val notFollowedByEof: Parser<unit,'u>
```

`notFollowedByEof` is an optimized implementation of `notFollowedByL eof "end of input"`.

```fsharp
val followedByNewline: Parser<unit,'u>
```

`followedByNewline` is an optimized implementation of `followedByL newline "newline"`.

```fsharp
val notFollowedByNewline: Parser<unit,'u>
```

`notFollowedByNewline` is an optimized implementation of `notFollowedByL newline "newline"`.

```fsharp
val followedByString: string -> Parser<unit,'u>
```

`followedByString str` is an optimized implementation of `followedByL (pstring str) ("'" + str + "'")`.

```fsharp
val followedByStringCI: string -> Parser<unit,'u>
```

`followedByStringCI str` is an optimized implementation of `followedByL (pstringCI str) ("'" + str + "'")`.

```fsharp
val notFollowedByString: string -> Parser<unit,'u>
```

`notFollowedByString str` is an optimized implementation of `notFollowedByL (pstring str) ("'" + str + "'")`.

```fsharp
val notFollowedByStringCI: string -> Parser<unit,'u>
```

`notFollowedByStringCI str` is an optimized implementation of
`notFollowedByL (pstringCI str) ("'" + str + "'")`.

```fsharp
val nextCharSatisfies: (char -> bool) -> Parser<unit,'u>
```

`nextCharSatisfies f` is an optimized implementation of `followedBy (satisfy f)`.

Note

If this parser fails, it returns no descriptive error message; hence it should only be used together with parsers that take care of a
potential error.

```fsharp
val nextCharSatisfiesNot: (char -> bool) -> Parser<unit,'u>
```

`nextCharSatisfiesNot f` is an optimized implementation of `notFollowedBy (satisfy f)`.

Note

If this parser fails, it returns no descriptive error message; hence it should only be used together with parsers that take care of a
potential error.

```fsharp
val next2CharsSatisfy: (char -> char -> bool) -> Parser<unit,'u>
```

`next2CharsSatisfy f` succeeds if the predicate function `f` returns `true` when applied to the next 2
chars in the input stream, otherwise it fails. If there aren’t 2 chars remaining in the input stream, this parser fails (as opposed to `next2CharsSatisfyNot`). This parser never changes
the parser state. Any newline (`"\n"`, `"\r\n"` or `"\r"`) in the input is interpreted as a single char `'\n'`.

Note

If this parser fails, it returns no descriptive error message; hence it should only be used together with parsers that take care of a
potential error.

```fsharp
val next2CharsSatisfyNot: (char -> char -> bool) -> Parser<unit,'u>
```

`next2CharsSatisfy f`
succeeds if the predicate function `f` returns `false` when applied to the next 2 chars in the input stream, otherwise it fails. If there aren’t 2 chars remaining
in the input stream, this parser succeeds (as opposed to `next2CharsSatisfy`). This parser never changes the parser state. Any newline (`"\n"`, `"\r\n"` or `"\r"`) in the input
is interpreted as a single char `'\n'`.

Note

If this parser fails, it returns no descriptive error message; hence it should only be used together with parsers that take care of a
potential error.

```fsharp
val previousCharSatisfies: (char -> bool) -> Parser<unit,'u>
```

`previousCharSatisfies f` succeeds if the predicate function `f` returns `true` when applied to the
previous char in the stream, otherwise it fails. If there is no previous char (because the input stream is at the beginning), this parser
fails (as opposed to `previousCharSatisfiesNot`). This parser never changes the parser state. Any newline (`"\n"`, `"\r\n"` or `"\r"`) in the input
is interpreted as a single char `'\n'`.

Note

If this parser fails, it returns no descriptive error message; hence it should only be used together with parsers that take care of a
potential error.

```fsharp
val previousCharSatisfiesNot: (char -> bool) -> Parser<unit,'u>
```

`previousCharSatisfiesNot f` succeeds if the predicate function
`f` returns `false` when applied to the
previous char in the stream, otherwise it fails. If there is no previous char (because the stream is at the beginning),If this parser fails,
it returns no descriptive error message; hence it should only be used this parser succeeds (as opposed to `previousCharSatisfies`). This parser never changes the parser state.
Any newline (`"\n"`, `"\r\n"` or `"\r"`) in the input is interpreted as a single char `'\n'`.

Note

If this parser fails, it returns no descriptive error message; hence it should only be used together with parsers that take care of a
potential error.

```fsharp
val foldCase: string -> string
```

Forwards all calls to `FParsec.Text.FoldCase`.

```fsharp
val normalizeNewlines: string -> string
```

Forwards all calls to `FParsec.Text.NormalizeNewlines`.

```fsharp
val floatToHexString: float -> string
```

Returns a hexadecimal string representation of the `float` argument. The hexadecimal
format is the one supported by IEEE 754r, C99 and Java. This function produces the same output as the `Double.toHexString` method in Java.

```fsharp
val floatOfHexString: string -> float
```

Returns the float value represented by the given string in hexadecimal format. The supported input format is (in regular expression
notation):

```fsharp
[+-]?((0[xX])?([0-9a-fA-F]+(\.[0-9a-fA-F]*)?|\.[0-9a-fA-F]+)([pP][+-]?[0-9]+)?
     |[iI][nN][fF]([iI][nN][iI][tT][yY])?
     |[nN][aA][nN]
     )
```

Note that no leading or trailing whitespace is allowed, neither are trailing format specifiers such as `f` or `d`.

For example, a valid input string is `0x1f.cP-5`, which represents the value 31.75 * 2‒5.

The numerical value represented by the input string is conceptually converted to an “infinitely precise” binary value that is
then rounded to type `float` by the usual round‐to‐nearest (and ties‐to‐even) rule of IEEE
754 floating‐point arithmetic. The special values `NaN` and `Inf(inity)?` (case
insensitive) are also recognized. Signs of zero and Infinity values are preserved.

A `System.FormatException` is raised if
the string representation is invalid. A `System.OverflowException` is raised, if the value represented by the input string (after rounding) is greater than `System.Double.MaxValue` or less than `System.Double.MinValue`.

```fsharp
val float32ToHexString: float32 -> string
```

Returns a hexadecimal string representation of the `float32` argument. The hexadecimal
format is the one supported by IEEE 754r, C99 and Java. This function produces the same output as the `Float.toHexString ` method in Java.

```fsharp
val float32OfHexString: string -> float32
```

Returns the `float32` value represented by the given string in hexadecimal format. The
supported input format is (in regular expression notation):

```fsharp
[+-]?((0[xX])?([0-9a-fA-F]+(\.[0-9a-fA-F]*)?|\.[0-9a-fA-F]+)([pP][+-]?[0-9]+)?
     |[iI][nN][fF]([iI][nN][iI][tT][yY])?
     |[nN][aA][nN]
     )
```

Note that no leading or trailing whitespace is allowed, neither are trailing format specifiers such as `f` or `d`.

For example, a valid input string is `0x1f.cP-5`, which represents the value 31.75 * 2‒5.

The numerical value represented by the input string is conceptually converted to an “infinitely precise” binary value that is
then rounded to type `float32` by the usual round‐to‐nearest (and ties‐to‐even) rule of
IEEE 754 floating‐point arithmetic. The special values `NaN` and `Inf(inity)?` (case insensitive) are also recognized. Signs of zero and Infinity values are preserved.

Note that in general `float32OfHexString(str)` is *not* equivalent to `float32 (floatOfHexString(str))`, because the latter version rounds
twice.

A `System.FormatException` is raised if
the string representation is invalid. A `System.OverflowException` is raised, if the value represented by the input string (after rounding) is greater than `System.Float.MaxValue` or less than `System.Float.MinValue`.

# 6.4 FParsec.OperatorPrecedenceParser

## 6.4.1 Interface

```fsharp
// FParsecCS.dll

namespace FParsec

type Associativity  = None  = 0
                    | Left  = 1
                    | Right = 2

type OperatorType  = Infix   = 0
                   | Prefix  = 1
                   | Postfix = 2


type Operator<'TTerm, 'TAfterString, 'TUserState>=
  member Type: OperatorType
  member Associativity: Associativity
  member Precedence: int

  member IsAssociative: bool
  member IsTernary: bool

  member String: string
  member TernaryRightString: string // null for non-ternary operators

// the following four types inherit from Operator<_,_,_>
type InfixOperator<'TTerm, 'TAfterString, 'TUserState> = // ...
type PrefixOperator<'TTerm, 'TAfterString, 'TUserState> = // ...
type PostfixOperator<'TTerm, 'TAfterString, 'TUserState> = // ...
type TernaryOperator<'TTerm, 'TAfterString, 'TUserState> = // ...


type OperatorPrecedenceParser<'TTerm, 'TAfterString, 'TUserState> =
  member ExpressionParser: Parser<'TTerm,'TUserState>
  member TermParser: Parser<'TTerm,'TUserState> with get, set

  member AddOperator: Operator<'TTerm, 'TAfterString, 'TUserState> -> unit

  member RemoveOperator: Operator<'TTerm, 'TAfterString, 'TUserState> -> bool
  member RemoveInfixOperator: string -> bool
  member RemovePrefixOperator: string -> bool
  member RemovePostfixOperator: string -> bool
  member RemoveTernaryOperator: string * string -> bool
  member Operators: seq<PrecedenceParserOp<'a,'u>>

  member OperatorConflictErrorFormatter:
    (   Position * Operator<'TTerm, 'TAfterString, 'TUserState> * 'TAfterString
     -> Position * Operator<'TTerm, 'TAfterString, 'TUserState> * 'TAfterString
     -> ErrorMessageList)
    with get, set

  member MissingTernary2ndStringErrorFormatter:
    (   Position * Position
      * TernaryOperator<'TTerm, 'TAfterString, 'TUserState> * 'TAfterString
     -> ErrorMessageList)
    with get, set
```

## 6.4.2 Members

```fsharp
type Operator<'TTerm, 'TAfterString, 'TUserState>
```

The `Operator` type represents an immutable operator definition for the `OperatorPrecedenceParser<'TTerm, 'TAfterString, 'TUserState>` (OPP) class.

```fsharp
[<ReferenceEquality>]
type Operator<'TTerm, 'TAfterString, 'TUserState> =
  member Type: OperatorType
  member Associativity: Associativity
  member Precedence: int

  member IsAssociative: bool
  member IsTernary: bool

  member String: string
  member TernaryRightString: string // null for non-ternary operators
```

The `Operator` class is the abstract base class of the `InfixOperator`, `PrefixOperator`, `PostfixOperator` and `TernaryOperator` classes. With these four concrete classes you can define binary infix (e.g. “1 +
1”), unary prefix (e.g. “‒1”), unary postfix (e.g. “1++”) and C‐style ternary operators (e.g. “a ?
b : c”) for the `OperatorPrecedenceParser` (OPP) class.

If you have look at the constructors for the concrete operator classes, you’ll see that operators are constructed from an operator string,
an “after‐string‐parser”, a precedence level, an associativity value and a mapping function that is applied after the
expression is parsed.

Ternary operators are treated as special infix operators and require a string and associated after‐string‐parser parser for each of the two
operator parts.

Associativity and precedence

While infix operators can be left‐, right‐ and non‐associative (see the `Associativity` type), prefix and postfix operators can only be associative (`true`) or non‐associative (`false`). See below for details on
how precedence and associativity influence the operator precedence parser.

Textual representation of operators

The operator string and the after‐string‐parser determine the textual representation of an operator. Usually, the after‐string‐parser is
used for parsing the whitespace after an operator string.

OPP instances have separate “namespaces” for prefix operators on the one hand and infix, postfix or ternary operators on
the other hand. Hence, you can configure an OPP instance to recognize a prefix operator with the same string as the (first) string of an
infix, postfix or ternary operator. However, no two prefix operators and no two infix, postfix or ternary operators can have the same
(first) string. The second string of a ternary operator cannot be used for any other operator at the same time.

The OPP class parses operator strings greedily. This means, for example, that if you define a prefix operator with the string `"-"` and another prefix operator with the
string `"--"`, then the input `--` in a prefix location will always be parsed as a `--` operator, never as two successive `-` operators.

How the OPP applies the after‐string‐parser

If the OPP encounters the operator string in the input, it will apply the after‐string‐parser directly after the operator string. If the
after‐string‐parser succeeds, the operator will be accepted. If the after‐string‐parser fails without consuming input (or changing the
parser state any another way), the OPP will backtrack to before the operator string and will not try to parse any other operator at this
location. If the after‐string‐parser parser fails after consuming input, the OPP will itself fail with this error.

This backtracking behaviour can be exploited to conditionally accept an operator depending on the input following the operator string.
For example, the after‐string‐parser definition in `PrefixOperator("not", notFollowedBy letter >>. spaces, 1, true, (* ... *))` will ensure that the `"not"` in `"notAnOperator"` cannot be parsed as an operator.

The mapping function argument of the operator constructors

When an OPP instance has finished parsing a sub‐expresssion involving an operator, it uses the mapping function supplied as the last
argument to the operator constructor to map the parsed term(s) to a new term. Usually this mapping function constructs an AST node or
directly transforms the terminal values.

The operator classes `InfixOperator`, `PrefixOperator`, etc. all support two alternative
types of mapping functions. The simpler type of mapping function only gets passed the parsed term(s). The other type of mapping function
also gets passed the result(s) of the after‐string‐parser(s).

More uses of the after‐string‐parser

The combination of individually configurable after‐string‐parsers and mapping functions make the OPP class quite flexible in addressing
various practical parsing needs.

One use of the after‐string‐parser is discussed in the user’s guide section on parsing F# infix operators.

Another use is demonstrated in the following example. It shows how
you can use the after‐string‐parser to get hold of the precise text location of the parsed operator (which is often useful for
diagnostic purposes in your application):

```fsharp
open FParsec
open FParsec.Primitives
open FParsec.CharParsers

let opp = new OperatorPrecedenceParser<_,_,_>()

let ws = spaces

type Assoc = Associativity

let adjustPosition offset (pos: Position) =
    Position(pos.StreamName, pos.Index + int64 offset,
             pos.Line, pos.Column + int64 offset)

// To simplify infix operator definitions, we define a helper function.
let addInfixOperator str prec assoc mapping =
    let op = InfixOperator(str, getPosition .>> ws, prec, assoc, (),
                           fun opPos leftTerm rightTerm ->
                               mapping
                                   (adjustPosition -str.Length opPos)
                                   leftTerm rightTerm)
    opp.AddOperator(op)

// Of course, you can define similar functions for other operator types.

// With the helper function in place, you can define an operator with
// a mapping function that gets passed the text location of the
// parsed operator as the first argument.
addInfixOperator "+" 1 Assoc.Left (fun opPos leftTerm rightTerm -> (* ... *))
```

Members of `Operator<'TTerm, 'TAfterString, 'TUserState>`:

```fsharp
member Type: OperatorType
```

The operator’s type: `Infix`, `Prefix` or `Postfix`.

Ternary operators are treated as special infix operators.

```fsharp
member Associativity: Associativity
```

The operator’s associativity: `None`,
`Left` or `Right`.

For associative prefix operators this value is `Associativity.Right`, for associative postfix operators this
value is `Associativity.Left`.

```fsharp
member Precedence: int
```

The operator’s precedence value. The value is always greater than zero. Operators with a numerically higher precedence value take
precedence over operators with lower precedence values.

```fsharp
member IsAssociative: bool
```

Is equivalent to `Associativity != Associativity.None`.

```fsharp
member IsTernary: bool
```

Indicates whether the operator is a `TernaryOperator`.

```fsharp
member String: string
```

The operator’s string specified during construction.

For ternary operators this property returns the left string.

```fsharp
member TernaryRightString: string
```

The right string of a `TernaryOperator`.

For non‐ternary operators this property is null.

```fsharp
type InfixOperator<'TTerm, 'TAfterString, 'TUserState>
```

The `InfixOperator<'TTerm, 'TAfterString, 'TUserState>` type represents a binary infix operator definition (e.g. the `+` in `1 + 1`) for
the `OperatorPrecedenceParser` class.

```fsharp
type InfixOperator<'TTerm, 'TAfterString, 'TUserState> =
  inherit Operator<'TTerm, 'TAfterString, 'TUserState>

  new:   operatorString: string
       * afterStringParser: Parser<'TAfterString,'TUserState>
       * precedence: int
       * associativity: Associativity
       * mapping: 'TTerm -> 'TTerm -> 'TTerm
      -> InfixOperator<'TTerm, 'TAfterString, 'TUserState>

  new:   operatorString: string
       * afterStringParser: Parser<'TAfterString,'TUserState>
       * precedence: int
       * associativity: Associativity
       * dummy: unit // disambiguates overloads in F#
       * mapping: 'TAfterString -> 'TTerm -> 'TTerm -> 'TTerm
      -> InfixOperator<'TTerm, 'TAfterString, 'TUserState>
```

*The two constructors only differ in the type of the mapping they accept. To help F#’s type inference discern both constructors, the
second constructor accepts an additional dummy argument.*

Please see the documentation for the `Operator` base class
for more information.

```fsharp
type PrefixOperator<'TTerm, 'TAfterString, 'TUserState>
```

The `PrefixOperator<'TTerm, 'TAfterString, 'TUserState>` type represents a unary prefix operator definition (e.g. the `-` in `-1`) for the `OperatorPrecedenceParser` class.

```fsharp
type PrefixOperator<'TTerm, 'TAfterString, 'TUserState> =
  inherit Operator<'TTerm, 'TAfterString, 'TUserState>

  new:   operatorString: string
       * afterStringParser: Parser<'TAfterString,'TUserState>
       * precedence: int
       * isAssociative: bool
       * mapping: 'TTerm -> 'TTerm
      -> PrefixOperator<'TTerm, 'TAfterString, 'TUserState>

  new:   operatorString: string
       * afterStringParser: Parser<'TAfterString,'TUserState>
       * precedence: int
       * isAssociative: bool
       * dummy: unit // disambiguates overloads in F#
       * mapping: 'TAfterString -> 'TTerm -> 'TTerm
      -> PrefixOperator<'TTerm, 'TAfterString, 'TUserState>
```

*The two constructors only differ in the type of the mapping they accept. To help F#’s type inference discern both constructors, the
second constructor accepts an additional dummy argument.*

Please see the documentation for the `Operator` base class
for more information.

```fsharp
type PostfixOperator<'TTerm, 'TAfterString, 'TUserState>
```

The `PostfixOperator<'TTerm, 'TAfterString, 'TUserState>` type represents a unary postfix operator definition (e.g. the `++` in `1++`) for the `OperatorPrecedenceParser` class.

```fsharp
type PostfixOperator<'TTerm, 'TAfterString, 'TUserState> =
  inherit Operator<'TTerm, 'TAfterString, 'TUserState>

  new:   operatorString: string
       * afterStringParser: Parser<'TAfterString,'TUserState>
       * precedence: int
       * isAssociative: bool
       * mapping: 'TTerm -> 'TTerm
      -> PostfixOperator<'TTerm, 'TAfterString, 'TUserState>

  new:   operatorString: string
       * afterStringParser: Parser<'TAfterString,'TUserState>
       * precedence: int
       * isAssociative: bool
       * dummy: unit // disambiguates overloads in F#
       * mapping: 'TAfterString -> 'TTerm -> 'TTerm
      -> PostfixOperator<'TTerm, 'TAfterString, 'TUserState>
```

*The two constructors only differ in the type of the mapping they accept. To help F#’s type inference discern both constructors, the
second constructor accepts an additional dummy argument.*

Please see the documentation for the `Operator` base class
for more information.

```fsharp
type TernaryOperator<'TTerm, 'TAfterString, 'TUserState>
```

The `TernaryOperator<'TTerm, 'TAfterString, 'TUserState>` type represents a C‐style ternary operator definition (e.g. the `? :` in `a ? b : c`) for the `OperatorPrecedenceParser` class.

```fsharp
type TernaryOperator<'TTerm, 'TAfterString, 'TUserState> =
  inherit Operator<'TTerm, 'TAfterString, 'TUserState>

  new:   leftString: string
       * afterLeftStringParser: Parser<'TAfterString,'TUserState>
       * rightString: string
       * afterRightStringParser: Parser<'TAfterString,'TUserState>
       * precedence: int
       * associativity: Associativity
       * mapping: 'TTerm -> 'TTerm -> 'TTerm -> 'TTerm
      -> TernaryOperator<'TTerm, 'TAfterString, 'TUserState>

  new:   operatorString: string
       * afterStringParser: Parser<'TAfterString,'TUserState>
       * precedence: int
       * isAssociative: bool
       * dummy: unit // disambiguates overloads in F#
       * mapping:   'TAfterString -> 'TAfterString -> 'TTerm -> 'TTerm -> 'TTerm
                 -> 'TTerm
      -> TernaryOperator<'TTerm, 'TAfterString, 'TUserState>
```

*The two constructors only differ in the type of the mapping they accept. To help F#’s type inference discern both constructors, the
second constructor accepts an additional dummy argument.*

Please see the documentation for the `Operator` base class
for more information.

```fsharp
type OperatorPrecedenceParser<'TTerm, 'TAfterString, 'TUserState>
```

The `OperatorPrecedenceParser` class (OPP) represents a dynamically configurable parser
for parsing expression grammars involving binary infix (e.g. `1 + 1`), unary prefix (e.g. `-1`), unary
postfix (e.g. `1++`) and C‐style ternary operators (e.g. `a ? b : c`).

You can configure an OPP instance by adding and removing operator definitions in the form of **`Operator`** values. If you add an operator that conflicts with a previous
operator definition, `AddOperator` will raise an `ArgumentException`. The `Operators` property returns a snapshot of the currently defined set of operators. The `RemoveInfixOperator`, `RemovePrefixOperator`, etc. members remove operator definitions based
only on their text representation. All `Remove...` members return
`false` if no matching operator was previously defined, otherwise `true`.

The actual expression parser of the OPP is exposed through the `ExpressionParser` property. The `ExpressionParser` value is a constant closure that forwards all work to internal instance methods. This ensures
that the behaviour of the expression parser always reflects the latest configuration of the OPP instance. You can safely call the `ExpressionParser` concurrently from multiple threads,
as long as the configuration of the OPP instance is not changed at the same time.

Before you can call the `ExpressionParser` you
first need to set the `TermParser`. The
OPP instance uses the `TermParser` to parse the terms in
between the operators. Often the `TermParser` will not
just parse terminal values but will also recursively call the `ExpressionParser`, for example to parse an expression between parentheses. Note that the `TermParser` also needs to consume any trailing whitespace.

This example shows how to define a parser for very simple arithmetic expressions:

```fsharp
open FParsec
open FParsec.Primitives
open FParsec.CharParsers

let ws = spaces
let str_ws s = pstring s >>. ws

let opp = new OperatorPrecedenceParser<float,unit,unit>()
let expr = opp.ExpressionParser
let term = (pfloat .>> ws) <|> between (str_ws "(") (str_ws ")") expr
opp.TermParser <- term

type Assoc = Associativity

opp.AddOperator(InfixOperator("+", ws, 1, Assoc.Left, fun x y -> x + y))
opp.AddOperator(InfixOperator("*", ws, 2, Assoc.Left, fun x y -> x * y))
```

```fsharp
> run expr "1 + 2*(3 + 4)";;
val it : ParserResult<float,unit> = Success: 15.0
```

The following points explain *how expressions are parsed depending on
precedence and associativity* of the involved operators:

-
Operators with higher precedence bind tighter. For example, if the prefix operator “~” has a lower precedence than the infix
operator “&” then “~x&y” will be parsed as “~(x&y)”.

-
Ternary operators are treated as special infix operators. The middle expression (e.g. “expr2” in “expr1 ? expr2 :
expr3”) is parsed as a “fresh” expression that is not influenced by the precedence of the surrounding operators.

-

Operators with identical precedence are parsed as follows:

```fsharp
Here o1,   o2   are two infix operators,
     pre1, pre2 are two prefix operators,
     po1,  po2  are two postfix operators
and all operators have identical precedence.

pre1 x o1 y  ==>  (pre1 x) o1 y
x o1 y po1   ==>  x o1 (y po1)
x o1 y o2 z  ==>  (x o1 y) o2 z  if o1 and o2 are left-associative
x o1 y o2 z  ==>  x o1 (y o2 z)  if o1 and o2 are right-associative
pre1 x po1   ==>  (pre1 x) po1   if pre1 or po1  is associative
pre1 pre2 x  ==>  pre1 (pre2 x)  if pre1 or pre2 is associative
x po1 po2    ==>  (x po1) po2    if po1  or po2  is associative
```

-

If the parser encounters conflicting operators, e.g. if a right‐associative
infix operators follows a left‐associative operator with the same precedence level, the OPP fails and returns with an error generated
with the help of the `OperatorConflictErrorFormatter`.

In the following situations the OPP will fail with an operator conflict error:

```fsharp
[Same notation as above, all operators have identical precedence.]

x o1 y o2 z  if o1 and o2 have different associativity
             or o1 and o2 are non-associative
pre1 pre2 x  if pre1 and pre2 are non-associative
pre1 x po1   if pre1 and po1  are non-associative
x po1 po2    if po1  and po2  are non-associative
```

By giving all operators different precedence levels and making all operators associative, you can exclude any possible operator conflict.
A practical reason for defining operators that can lead to conflicts in the inputs (e.g. non‐associative operators) is to force the user
to explicitely parenthesize an expression involving such operators.

Members of `OperatorPrecedenceParser<'TTerm, 'TAfterString, 'TUserState>`:

```fsharp
member ExpressionParser: Parser<'TTerm,'TUserState>
```

The expression parser. This is a constant closure that forwards all work to internal instance methods, so that the behaviour of the
expression parser always reflects the latest configuration of the OPP instance.

You can safely call the `ExpressionParser` concurrently from multiple threads, as long
as the configuration of the `OperatorPrecedenceParser` instance is not changed at the
same time.

```fsharp
member TermParser: Parser<'TTerm,'TUserState> with get, set
```

This parser is called to parse the terms in between the operators. There is no default, so you must set this parser before you can call
the `ExpressionParser`. Note that the term
parser is also expected to parse any whitespace after a term.

```fsharp
member AddOperator: Operator<'TTerm, 'TAfterString, 'TUserState> -> unit
```

Adds an operator to the grammar. Raises an `ArgumentException` if
the operator definition conflicts with a previous definition.

```fsharp
member RemoveOperator: Operator<'TTerm, 'TAfterString, 'TUserState> -> bool
```

Removes the given `Operator` instance from the
grammar. Returns `false` if the `Operator` instance was not previously registered, otherwise `true`.

```fsharp
member RemoveInfixOperator: string -> bool
```

Removes the `InfixOperator` with the given string
from the grammar. Returns `false` if no infix operator with that string was previously
registered, otherwise `true`.

```fsharp
member RemovePrefixOperator: string -> bool
```

Removes the `PrefixOperator` with the given
string from the grammar. Returns `false` if no prefix operator with that string was
previously registered, otherwise `true`.

```fsharp
member RemovePostfixOperator: string -> bool
```

Removes the `PostfixOperator` with the given
string from the grammar. Returns `false` if no postfix operator with that string was
previously registered, otherwise `true`.

```fsharp
member RemoveTernaryOperator: string * string -> bool
```

Removes the `TernaryOperator` with the given
left and right strings from the grammar. Returns `false` if no ternary operator with
these strings was previously registered, otherwise `true`.

```fsharp
member Operators: seq<PrecedenceParserOp<'a,'u>>
```

Returns a sequence with a snapshot of the operators currently registered with the `OperatorPrecedenceParser`.

```fsharp
member OperatorConflictErrorFormatter:
  (   Position * Operator<'TTerm, 'TAfterString, 'TUserState> * 'TAfterString
   -> Position * Operator<'TTerm, 'TAfterString, 'TUserState> * 'TAfterString
   -> ErrorMessageList)
  with get, set
```

The `OperatorConflictErrorFormatter` function is called by the OPP instance when it
encounters conflicting operators in the input. The two passed tuples contain the stream
positions, operator definitions and the after‐string‐parser values for the two conflicting operators. The returned `ErrorMessageList` will become part of the error
messages returned by the OPP’s `ExpressionParser`.

You can set this formatter to customize the error messages generated when the OPP instance encounters conflicting operators in the
inputs. Of course, if your operator grammar doesn’t allow for conflicting operators in the input, the `OperatorConflictErrorFormatter` will never be called and there’s no need to customize it. The user’s guide
section on parsing F# infix operators contains an example
with a custom `OperatorConflictErrorFormatter`.

```fsharp
member MissingTernary2ndStringErrorFormatter:
  (   Position * Position
    * TernaryOperator<'TTerm, 'TAfterString, 'TUserState> * 'TAfterString
   -> ErrorMessageList)
  with get, set
```

The `MissingTernary2ndStringErrorFormatter` function is called by the OPP instance
when it can’t parse the second operator string of a C‐style ternary operator (e.g. the `:` in `a ? b : c`). The passed tuple contains (in order) the position of the first operator string, the position where the
the second string was expected, the operator definition and the after‐string‐parser value for the left operator part. The returned `ErrorMessageList` will become part of the error
messages returned by the OPP’s `ExpressionParser`.

# 6.6 FParsec.Reply

Represents the return value of a `Parser`
function.

## 6.6.1 Interface

```fsharp
// FParsecCS.dll

namespace FParsec

type ReplyStatus = Ok         =  1
                 | Error      =  0
                 | FatalError = -1


type Reply<'TResult> = struct
  new: 'TResult -> Reply<'TResult>
  new: ReplyStatus * ErrorMessageList -> Reply<'TResult>
  new: ReplyStatus * 'TResult * ErrorMessageList -> Reply<'TResult>

  val mutable Status: ReplyStatus
  /// If Status <> Ok then the Result value is undefined and may be null.
  val mutable Result: 'TResult
  val mutable Error: ErrorMessageList

  override Equals: obj -> bool
  override GetHashCode: unit -> int
  interface System.IEquatable<Reply<'TResult>>
end
```

## 6.6.2 Remarks

The `Reply` type is the return type of `Parser` functions. Similar to a tuple, a `Reply` value can be viewed as a simple aggregate of its three fields `Status`, `Result` and `Error`.

The value of the `Status` field indicates whether the parser
returning the reply succeeded (`ReplyStatus.Ok`) or failed (`ReplyStatus.Error` or `ReplyStatus.FatalError`). If the value of the `Status` field is `Ok`,
the `Result` field contains a parser result value; otherwise,
its value is undefined.

The `Equals` override ignores the `Result` value when it compares two `Reply` values with `Status <> Ok`.

Note

The `Reply` fields are mutable because that allows us to implement library primitives with
more compact code, for which the .NET JIT produces faster machine code.

Of course, if you object to mutable structs on religious
grounds or if you’re not familiar with the somewhat subtle behaviour of mutable structs in certain sitations, you can always treat the
`Reply` type as if it was immutable.

## 6.6.3 Members

```fsharp
new: 'TResult -> Reply<'TResult>
```

Constructs a `Reply` instance with the `Status` field set to `Ok`, the `Result` field set to the argument value and the `Error` field set to `null`.

```fsharp
new: ReplyStatus * ErrorMessageList -> Reply<'TResult>
```

Constructs a `Reply` instance with the `Status` and `Error` fields set to the respective argument values and the `Result` field initialized to `Unchecked.defaultof<'TResult>`.

This constructor is usually used for constructing an error reply, like in `Reply(Error, expected "something")`.

```fsharp
new: ReplyStatus * 'TResult * ErrorMessageList -> Reply<'TResult>
```

Constructs a `Reply` instance with the `Status`, `Result` and `Error` fields set to
the respective argument values.

```fsharp
val mutable Status: ReplyStatus
```

The `Status` field contains a `ReplyStatus` enum value indicating whether a parser succeeded (`Ok`) or failed (`Error` or `FatalError`). By returning a `FatalError` instead of an `Error` a parser can signal that no error recovery should be tried
(except through backtracking mechanisms).

```fsharp
val mutable Result: 'TResult
```

If the value of the `Status` field is `Ok`, the `Result` field contains a parser result value; otherwise, its value is undefined and may be equal to `Unchecked.defaultof<'TResult>`. (The result value in a `Reply` returned by an unsuccessful parser is generally an implementation detail of the parser that you should not
depend on.)

```fsharp
val mutable Error: ErrorMessageList
```

The `Error` field holds a list of error messages in the form of an `ErrorMessageList` value. An empty `ErrorMessageList` is represented as a `null` value.

The error messages returned by a parser in a `Reply` value implicitly refer to the state
of the `CharStream` as it is when the parser
returns. Since the `ErrorMessage`
values stored in the `ErrorMessageList` do not
themselves contain an error position, they can only be interpreted together with the position of the `CharStream` as it is when the parser returns.

# 6.7 FParsec.Error

## 6.7.1 Interface

```fsharp
// FParsec.dll

[<AutoOpen>] // module is automatically opened when FParsec namespace is opened
module FParsec.Error

// The following type abbreviations and active patterns allow you to
// treat the ErrorMessage type almost as if it was defined as:
//
// [<CustomEquality; NoComparison>]
// type ErrorMessage =
//      | Expected           of string
//      | ExpectedString     of string
//      | ExpectedStringCI   of string
//      | Unexpected         of string
//      | UnexpectedString   of string
//      | UnexpectedStringCI of string
//      | Message            of string
//      | NestedError        of Position * obj * ErrorMessageList
//      | CompoundError      of string * Position * obj * ErrorMessageList
//      | OtherErrorMessage  of obj

type Expected           = ErrorMessage.Expected
type ExpectedString     = ErrorMessage.ExpectedString
type ExpectedStringCI   = ErrorMessage.ExpectedCaseInsensitiveString
type Unexpected         = ErrorMessage.Unexpected
type UnexpectedString   = ErrorMessage.UnexpectedString
type UnexpectedStringCI = ErrorMessage.UnexpectedCaseInsensitiveString
type Message            = ErrorMessage.Message
type NestedError        = ErrorMessage.NestedError
type CompoundError      = ErrorMessage.CompoundError
type OtherErrorMessage  = ErrorMessage.Other

// Unfortunately, F# currently doesn't support active patterns with more
// than 7 cases, so we have to use partial patterns.

val (|Expected|_|):           ErrorMessage -> string option
val (|ExpectedString|_|):     ErrorMessage -> string option
val (|ExpectedStringCI|_|):   ErrorMessage -> string option
val (|Unexpected|_|):         ErrorMessage -> string option
val (|UnexpectedString|_|):   ErrorMessage -> string option
val (|UnexpectedStringCI|_|): ErrorMessage -> string option
val (|Message|_|):            ErrorMessage -> string option
val (|NestedError|_|):        ErrorMessage
                           -> (Position * obj * ErrorMessageList) option
val (|CompoundError|_|):      ErrorMessage
                           -> (string * Position * obj * ErrorMessageList) option
val (|OtherErrorMessage|_|):  ErrorMessage -> obj option


// The following literal definition and active pattern allow you to
// treat the ErrorMessageList type as if it was defined as:
//
// [<CompilationRepresentation(CompilationRepresentationFlags.UseNullAsTrueValue);
//   CustomEquality; NoComparison>]
// type ErrorMessageList =
//     | AddErrorMessage of ErrorMessage * ErrorMessageList
//     | NoErrorMessages
// with
//   static member Merge: ErrorMessageList * ErrorMessageList -> ErrorMessageList
//   static member ToHashSet: ErrorMessageList -> HashSet<ErrorMessage>
//   static member ToSortedArray: ErrorMessageList -> ErrorMessage[]

[<Literal>]
val NoErrorMessages: ErrorMessageList = null

val (|ErrorMessageList|NoErrorMessages|):
    ErrorMessageList -> Choice<ErrorMessage*ErrorMessageList,unit>


// Helper functions for creating an ErrorMessageList with a single ErrorMessage
val expected:                string -> ErrorMessageList
val expectedStringError:     string -> ErrorMessageList
val expectedStringCIError:   string -> ErrorMessageList
val unexpected:              string -> ErrorMessageList
val unexpectedStringError:   string -> ErrorMessageList
val unexpectedStringCIError: string -> ErrorMessageList
val messageError:            string -> ErrorMessageList
val otherError:              obj    -> ErrorMessageList
val nestedError:
              CharStream<_> -> ErrorMessageList -> ErrorMessageList
val compoundError:
    string -> CharStream<_> -> ErrorMessageList -> ErrorMessageList


// Two convenient helper functions
val mergeErrors: ErrorMessageList -> ErrorMessageList -> ErrorMessageList
val isSingleErrorMessageOfType: ErrorMessageType -> ErrorMessageList


// A simple container type for holding an ErrorMessageList
// together with its associated input stream position and user state
[<Sealed>]
type ParserError =
  new:   position: Position
       * userState: obj
       * messages: ErrorMessageList
      -> ParserError

  member Position:  Position
  member UserState: obj
  member Messages:  ErrorMessageList

  override ToString: unit -> string
  member   ToString: streamWhereErrorOccurred: CharStream -> string

  member WriteTo:
           textWriter: System.IO.TextWriter
         * streamWhereErrorOccurred: CharStream
         * ?tabSize: int
         * ?columnWidth: int
         * ?initialIndentation: string * ?indentationIncrement: string
         -> unit

  member WriteTo:
           textWriter: System.IO.TextWriter
         * getStream: (position -> CharStream)
         * ?tabSize: int
         * ?columnWidth: int
         * ?initialIndentation: string * ?indentationIncrement: string
         -> unit

  member WriteTo:
           textWriter: System.IO.TextWriter
         * ?positionPrinter:
             (System.IO.TextWriter -> Position -> string -> int -> unit)
         * ?columnWidth: int
         * ?initialIndentation: string * ?indentationIncrement: string
         -> unit

  override Equals: obj -> bool
  override GetHashCode: unit -> int
```

## 6.7.2 Members

```fsharp
val expected: string -> ErrorMessageList
```

`expected label` creates an `ErrorMessageList` with a single `Expected label` message.

```fsharp
val expectedStringError: string -> ErrorMessageList
```

`expectedStringError str` creates an `ErrorMessageList` with a single `ExpectedString str` message.

```fsharp
val expectedStringCIError: string -> ErrorMessageList
```

`expectedStringCIError str` creates an `ErrorMessageList` with a single `ExpectedStringCI str` message.

```fsharp
val unexpected: string -> ErrorMessageList
```

`unexpected label` creates an `ErrorMessageList` with a single `Unexpected label` message.

```fsharp
val unexpectedStringError: string -> ErrorMessageList
```

`unexpectedStringError str` creates an `ErrorMessageList` with a single `UnexpectedString str` message.

```fsharp
val unexpectedStringCIError: string -> ErrorMessageList
```

`unexpectedStringCIError str` creates an `ErrorMessageList` with a single `UnexpectedStringCI str` message.

```fsharp
val messageError: string -> ErrorMessageList
```

`messageError msg` creates an `ErrorMessageList` with a single `Message msg` message.

```fsharp
val otherError: obj -> ErrorMessageList
```

`otherError o` creates an `ErrorMessageList` with a single `OtherError o` message.

```fsharp
val nestedError:
              CharStream<_> -> ErrorMessageList -> ErrorMessageList
```

`nestedError stream msgs` creates an `ErrorMessageList` with a single `NestedError(stream.Position, stream.UserState, msgs)` message, except if `msgs` is
already an `ErrorMessageList` with a single `NestedError` message, in which case `msgs` is returned instead.

```fsharp
val compoundError:
    string -> CharStream<_> -> ErrorMessageList -> ErrorMessageList
```

`compoundError label stream msgs` creates an `ErrorMessageList` with a single `CompoundError(label, stream.Position, stream.UserState, msgs)` message, except if
`msgs` is an `ErrorMessageList` with a single `NestedError(pos2, ustate2, msgs2)` message, in which case an
`ErrorMessageList` with a single `CompoundError(label, pos2, ustate2, msgs2)` message is returned instead.

```fsharp
val mergeErrors: ErrorMessageList -> ErrorMessageList -> ErrorMessageList
```

`mergeErrors error1 error2` is an
abbreviation for `ErrorMessageList.Merge(error1, error2)`.

```fsharp
val isSingleErrorMessageOfType: ErrorMessageType -> ErrorMessageList
```

`isSingleErrorMessageOfType ty msgs`
returns `true` if and only if`msgs` is
an `ErrorMessageList` with a single `ErrorMessage` with the `ErrorMessageType` `ty`.

```fsharp
[<Sealed>]
type ParserError
```

`ParserError` is a simple container type for holding an `ErrorMessageList` together with its associated input stream position and user
state.

The `ParserError` class has the following members:

```fsharp
new:   position: Position
     * userState: obj
     * messages: ErrorMessageList
    -> ParserError
```

Constructs a `ParserError` from an `ErrorMessageList` and its associated position.

```fsharp
member Position: Position
```

The input stream position of the parser error.

```fsharp
member UserState: obj
```

The user state associated with the parser error.

```fsharp
member Messages: ErrorMessageList
```

The error messages of the parser error.

```fsharp
override ToString: unit -> string
```

Is equivalent to

```fsharp
use sw = new System.IO.StringWriter()
WriteTo(sw)
sw.ToString()
```

```fsharp
member ToString: streamWhereErrorOccurred: CharStream -> string
```

Is equivalent to

```fsharp
use sw = new System.IO.StringWriter()
WriteTo(sw, streamWhereErrorOccurred)
sw.ToString()
```

```fsharp
member WriteTo:
         textWriter: System.IO.TextWriter
       * streamWhereErrorOccurred: CharStream
       * ?tabSize: int
       * ?columnWidth: int
       * ?initialIndentation: string * ?indentationIncrement: string
       -> unit
```

Is equivalent to

```fsharp
let getStream (pos: Position) =
    if pos.StreamName = Position.StreamName then streamWhereErrorOccurred
    else null

WriteTo(textWriter,
        getStream,
        ?tabSize = tabSize,
        ?columWidth = columnWidth,
        ?initialIndentation = initialIndentation,
        ?indentationIncrement = indentationIncrement)
```

```fsharp
member WriteTo:
         textWriter: System.IO.TextWriter
       * getStream: (position -> CharStream)
       * ?tabSize: int
       * ?columnWidth: int
       * ?initialIndentation: string * ?indentationIncrement: string
       -> unit
```

Writes a string representation of the `ParserError` to the given `TextWriter` value.

For each error `getStream` is called with the error position. The returned `CharStream` must be `null` or contain the content of the `CharStream` for which the error was generated (at the original indices).

If `getStream` returns a non‐null `CharStream`, the printed error position information is augmented
with the line of text surrounding the error position, together with a ‘^’‐marker pointing to the exact location of the
error in the input stream.

The `tabSize` parameter (default value: 8) specifies the tab stop distance that this
method assumes when counting text columns. This parameter only has an effect for error positions where `getStream` returns a non‐null `CharStream`.

The `columnWidth` parameter (default value: 79) specifies the number of char columns
that this method should try to fit its output to.

```fsharp
member WriteTo:
         textWriter: System.IO.TextWriter
       * ?positionPrinter:
           (System.IO.TextWriter -> Position -> string -> int -> unit)
       * ?columnWidth: int
       * ?initialIndentation: string * ?indentationIncrement: string
       -> unit
```

Writes a string representation of the `ParserError` to the given `TextWriter` value.

The format of the position information can be customized by specifying the `positionPrinter` argument. The given function is expected to print a representation of the passed `Position` value to the passed `TextWriter` value. If
possible, it should indent text lines with the passed string and take into account the maximum column count (including indentation)
passed as the last argument.

# 6.8 FParsec.ErrorMessage

## 6.8.1 Interface

```fsharp
// FParsecCS.dll

namespace FParsec

type ErrorMessageType = Expected                        = 0
                      | ExpectedString                  = 1
                      | ExpectedCaseInsensitiveString   = 2
                      | Unexpected                      = 3
                      | UnexpectedString                = 4
                      | UnexpectedCaseInsensitiveString = 5
                      | Message                         = 6
                      | NestedError                     = 7
                      | CompoundError                   = 8
                      | Other                           = 9

type ErrorMessage =
  member Type: ErrorMessageType

  override Equals: obj -> bool
  override GetHashCode: unit -> int
  interface System.IEquatable<ErrorMessageList>

// nested types
type ErrorMessage.Expected =
  inherit ErrorMessage
  new: label: string -> ErrorMessage.Expected
  member Label: string

type ErrorMessage.ExpectedString =
  inherit ErrorMessage
  new: string -> ErrorMessage.ExpectedString
  member String: string

type ErrorMessage.ExpectedCaseInsensitiveString =
  inherit ErrorMessage
  new: string -> ErrorMessage.ExpectedCaseInsensitiveString
  member String: string

type ErrorMessage.Unexpected =
  inherit ErrorMessage
  new: label: string -> ErrorMessage.Unexpected
  member Label: string

type ErrorMessage.UnexpectedString =
  inherit ErrorMessage
  new: string -> ErrorMessage.UnexpectedString
  member String: string

type ErrorMessage.UnexpectedCaseInsensitiveString =
  inherit ErrorMessage
  new: string -> ErrorMessage.UnexpectedCaseInsensitiveString
  member String: string

type ErrorMessage.Message =
  inherit ErrorMessage
  new: string -> ErrorMessage.Message
  member String: string

type ErrorMessage.NestedError =
  inherit ErrorMessage

  new:   position: Position * userState: obj * messages: ErrorMessageList
      -> ErrorMessage.NestedError

  member Position:  Position
  member UserState: obj
  member Messages:  ErrorMessageList

type ErrorMessage.CompoundError =
  inherit ErrorMessage

  new:   labelOfCompound: string
       * nestedErrorPosition: Position
       * nestedErrorUserState: obj
       * nestedErrorMessages: ErrorMessageList
      -> ErrorMessage.CompoundError

  member LabelOfCompound: string
  member NestedErrorPosition: Position
  member NestedErrorUserState: obj
  member NestedErrorMessages: ErrorMessageList

type ErrorMessage.Other =
  inherit ErrorMessage
  new: data: obj -> ErrorMessage.Other
  member Data: obj
```

## 6.8.2 Remarks

`ErrorMessage` is the abstract base class for FParsec
error messages. `Parser` functions return `ErrorMessage` values within an `ErrorMessageList`.

There are several subtypes of `ErrorMessage` that represent specific kind of error messages. These subtypes are defined as nested classes within
`ErrorMessage`.

The active patterns and type abbreviations in the `FParsec.Error` module allow you to treat the
`ErrorMessage` type almost as if it was defined as an F#
discriminated union type.

## 6.8.3 Members

```fsharp
type ErrorMessage
```

`ErrorMessage` is the abstract base class for FParsec error messages.

```fsharp
type ErrorMessage =
  member Type: ErrorMessageType

  override Equals: obj -> bool
  override GetHashCode: unit -> int
  interface System.IEquatable<ErrorMessageList>
```

Please also see the remarks above.

```fsharp
type ErrorMessage.Expected
```

Parsers report this `ErrorMessage` when the input does
not match the expected input.

```fsharp
type ErrorMessage.Expected =
  inherit ErrorMessage
  new: label: string -> ErrorMessage.Expected
  member Label: string
```

The string label describes the expected input.

This error message can be generated with the labeling operator `<?>`.

```fsharp
type ErrorMessage.ExpectedString
```

Parsers report this `ErrorMessage` when the input does
not match an expected string constant.

```fsharp
type ErrorMessage.ExpectedString =
  inherit ErrorMessage
  new: string -> ErrorMessage.ExpectedString
  member String: string
```

This `ErrorMessage` is mainly generated by the `pstring` parser and its variants.

```fsharp
type ErrorMessage.ExpectedCaseInsensitiveString
```

Parsers report this `ErrorMessage` when the input does
not match an expected case‐insensitive string constant.

```fsharp
type ErrorMessage.ExpectedCaseInsensitiveString =
  inherit ErrorMessage
  new: string -> ErrorMessage.ExpectedCaseInsensitiveString
  member CaseInsensitiveString: string
```

This `ErrorMessage` is mainly generated by the `pstringCI` parsers and its variants.

```fsharp
type ErrorMessage.Unexpected
```

Parsers report this `ErrorMessage` when they encounter
some unexpected input.

```fsharp
type ErrorMessage.Unexpected =
  inherit ErrorMessage
  new: label: string -> ErrorMessage.Unexpected
  member Label: string
```

The string label describes the unexpected input.

This `ErrorMessage` is mainly generated by the `notFollowedByL` primitive.

```fsharp
type ErrorMessage.UnexpectedString
```

Parsers report this `ErrorMessage` when they encounter
an unexpected string constant.

```fsharp
type ErrorMessage.UnexpectedString =
  inherit ErrorMessage
  new: string -> ErrorMessage.UnexpectedString
  member String: string
```

This `ErrorMessage` is mainly generated by the `notFollowedByString` parser.

```fsharp
type ErrorMessage.UnexpectedCaseInsensitiveString
```

Parsers report this `ErrorMessage` when they encounter
an unexpected case‐insensitive string constant.

```fsharp
type ErrorMessage.UnexpectedCaseInsensitiveString =
  inherit ErrorMessage
  new: string -> ErrorMessage.UnexpectedCaseInsensitiveString
  member CaseInsensitiveString: string
```

This `ErrorMessage` is mainly generated by the `notFollowedByStringCI` parser.

```fsharp
type ErrorMessage.Message
```

Parsers report this `ErrorMessage` when an the error
does not fit the other `ErrorMessage` types.

```fsharp
type ErrorMessage.Message =
  inherit ErrorMessage
  new: string -> ErrorMessage.Message
  member String: string
```

This error message can be generated with the `fail` and `failFatally` primitives.

```fsharp
type ErrorMessage.NestedError
```

Parsers report this `ErrorMessage` when they
backtracked after an error occurred.

```fsharp
type ErrorMessage.NestedError =
  inherit ErrorMessage

  new:   position: Position * userState: obj * messages: ErrorMessageList
      -> ErrorMessage.NestedError

  member Position:  Position
  member UserState: obj
  member Messages:  ErrorMessageList
```

The `Position` property
describes the stream position where the original error occurred that triggered the backtracking. The `UserState` property contains the user state value from before the backtracking (upcasted to `obj`). The `Messages` property contains the
error messages of the original error.

This error message is mainly generated by the `attempt`, `>>?` and `.>>?` primitives.

```fsharp
type ErrorMessage.CompoundError
```

Parsers report this `ErrorMessage` when a
“compound” failed to parse.

```fsharp
type ErrorMessage.CompoundError =
  inherit ErrorMessage

  new:   labelOfCompound: string
       * nestedErrorPosition: Position
       * nestedErrorUserState: obj
       * nestedErrorMessages: ErrorMessageList
      -> ErrorMessage.CompoundError

  member LabelOfCompound: string
  member NestedErrorPosition: Position
  member NestedErrorUserState: obj
  member NestedErrorMessages: ErrorMessageList
```

This error message is mainly generated by the compound‐labelling operator `<??>`.

```fsharp
type ErrorMessage.Other
```

User‐defined parsers can return this `ErrorMessage` to
report application‐specific error data.

```fsharp
type ErrorMessage.Other =
  inherit ErrorMessage
  new: data: obj -> ErrorMessage.Other
  member Data: obj
```

To display `OtherError` values in error messages, you will have to define your own error
printer, as `ParserError.ToString/WriteTo` ignores them.

# 6.10 FParsec.Position

```fsharp
// FParsecCS.dll

namespace FParsec

type Position =
  new: streamName: string * index: int64 * line: int64 * column: int64 -> Position

  member StreamName: string
  member Index: int64
  member Line: int64
  member Column: int64

  override ToString: unit -> string

  interface System.IEquatable<Position>
  interface System.IComparable<Position>
  interface System.IComparable
```

# 6.11 FParsec.CharStream

Contents

| 1 | CharStream |
| --- | --- |
| 2 | CharStream&lt;TUserState&gt; |
| 3 | CharStreamIndexToken |
| 4 | CharStreamState |
| 5 | TwoChars |

## 6.11.1 CharStream

Provides read‐access to a sequence of UTF‐16 chars.

### 6.11.1.1 Interface

```fsharp
// FParsecCS.dll

namespace FParsec

type CharStream =
  interface System.IDisposable

  new:    chars: string * index: int * length: int
       -> CharStream
  new:    chars: string * index: int * length: int * streamBeginIndex: int64
       -> CharStream

  new:    chars: char[] * index: int * length: int
       -> CharStream
  new:    chars: char[] * index: int * length: int * streamBeginIndex: int64
       -> CharStream

  new:    chars: NativePtr<char> * length: int
       -> CharStream
  new:    chars: NativePtr<char> * length: int * streamBeginIndex: int64
       -> CharStream

  new:    path: string * encoding: System.Text.Encoding
       -> CharStream
  new:    path: string
        * encoding: System.Text.Encoding * detectEncodingFromByteOrderMarks: bool
       -> CharStream
  new:    path: string
        * encoding: System.Text.Encoding * detectEncodingFromByteOrderMarks: bool
        * blockSize: int * blockOverlap: int * minRegexSpace: int
        * byteBufferLength: int
       -> CharStream

  new:    stream: System.IO.Stream * encoding: System.Text.Encoding
       -> CharStream
  new:    stream: System.IO.Stream * leaveOpen: bool
        * encoding: System.Text.Encoding
       -> CharStream
  new:    stream: System.IO.Stream * leaveOpen: bool
        * encoding: System.Text.Encoding * detectEncodingFromByteOrderMarks: bool
       -> CharStream
  new:    stream: System.IO.Stream * leaveOpen: bool
        * encoding: System.Text.Encoding * detectEncodingFromByteOrderMarks: bool
        * blockSize: int * blockOverlap: int * minRegexSpace: int
        * byteBufferLength: int
       -> CharStream

  member Dispose: unit -> unit

  member BlockOverlap: int

  member IndexOfFirstChar: int64
  member IndexOfLastCharPlus1: int64

  member IsBeginOfStream: bool
  member IsEndOfStream: bool

  member Index: int64
  member IndexToken: CharStreamIndexToken
  member Line: int64
  member LineBegin: int64
  member Column: int64
  member Name: string with get, set
  member Position: Position

  val mutable StateTag: uint64

  member Seek: index: int64 -> unit
  member Seek: indexToken: CharStreamIndexToken -> unit

  static val EndOfStreamChar: char

  member Peek:  unit -> char
  member Peek2: unit -> TwoChars
  member Peek:  utf16Offset: int    -> char
  member Peek:  utf16Offset: uint32 -> char

  member PeekString: length: int -> string
  member PeekString: buffer: char[] * bufferIndex: int * length: int -> int
  member PeekString: buffer: NativePtr<char> * length: int -> int

  member Match: char -> bool
  member Match: chars: string -> bool
  member Match: chars: char[] * charsIndex: int * length: int -> bool
  member Match: chars: NativePtr<char> * length: int -> bool

  member MatchCaseFolded: caseFoldedChar: char -> bool
  member MatchCaseFolded: caseFoldedChars: string -> bool
  member MatchCaseFolded: caseFoldedChars: NativePtr<char> * length:int -> bool

  member Match: System.Text.RegularExpressions.Regex
                -> System.Text.RegularExpressions.Match
  member MinRegexSpace: int with get, set

  member RegisterNewline: unit -> bool
  member RegisterNewlines: lineOffset: int   -> newColumnMinus1: int   -> bool
  member RegisterNewlines: lineOffset: int64 -> newColumnMinus1: int64 -> bool

  // The following methods require manual registration of skipped newlines

  member Skip: unit -> unit
  member Skip: utf16Offset: int    -> unit
  member Skip: utf16Offset: uint32 -> unit
  member Skip: utf16Offset: int64  -> unit

  member SkipAndPeek: unit   -> char
  member SkipAndPeek: utf16Offset: int    -> char
  member SkipAndPeek: utf16Offset: uint32 -> char

  member Skip: char -> bool
  member Skip: TwoChars -> bool
  member Skip: chars: string -> bool
  member Skip: chars: char[] * charsIndex: int * length: int -> bool
  member Skip: chars: NativePtr<char> * length: int -> bool

  member SkipCaseFolded: caseFoldedChar: char -> bool
  member SkipCaseFolded: caseFoldedChars: string -> bool
  member SkipCaseFolded: caseFoldedChars: NativePtr<char> * length:int -> bool

  member Read: unit -> char
  member Read: length: int -> string
  member Read: buffer: char[] * bufferIndex: int * length: int -> int
  member Read: buffer: NativePtr<char> * length: int -> int

  member ReadFrom: indexOfFirstChar: CharStreamIndexToken -> string

  // The following methods automatically register skipped newlines

  member SkipWhitespace: unit -> bool
  member SkipUnicodeWhitespace: unit -> bool

  member SkipNewline: unit -> bool
  member SkipUnicodeNewline: unit -> bool

  member SkipNewlineThenWhitespace:
      powerOf2TabStopDistance: int * allowFormFeed: bool -> int

  member SkipRestOfLine: skipNewline: bool -> unit
  member ReadRestOfLine: skipNewline: bool -> string

  member ReadCharOrNewline: unit -> char

  member SkipCharsOrNewlines: maxCount: int -> int
  member ReadCharsOrNewlines: maxCount: int * normalizeNewlines: bool -> string

  member SkipCharsOrNewlinesWhile:
      predicate: (char -> bool) -> int
  member SkipCharsOrNewlinesWhile:
      predicateForFirstChar: (char -> bool) * predicate: (char -> bool) -> int
  member SkipCharsOrNewlinesWhile:
      predicate: (char -> bool) * minCount: int * maxCount: int -> int
  member SkipCharsOrNewlinesWhile:
      predicateForFirstChar: (char -> bool) * predicate: (char -> bool)
    * minCount: int * maxCount: int -> int

  member ReadCharsOrNewlinesWhile:
      predicate: (char -> bool)
    * normalizeNewlines: bool -> string
  member ReadCharsOrNewlinesWhile:
      predicateForFirstChar: (char -> bool) * predicate: (char -> bool)
    * normalizeNewlines: bool -> string
  member ReadCharsOrNewlinesWhile:
      predicate: (char -> bool)
    * minCount: int * maxCount: int * normalizeNewlines: bool -> string
  member ReadCharsOrNewlinesWhile:
      predicateForFirstChar: (char -> bool) * predicate: (char -> bool)
    * minCount: int * maxCount: int * normalizeNewlines: bool -> string

  member SkipCharsOrNewlinesUntilString:
      str: string * maxCount: int
    * foundString: out<bool> -> int
  member SkipCharsOrNewlinesUntilString:
      str: string * maxCount: int * normalizeNewlines: bool
    * skippedCharsIfStringFoundOtherwiseNull: out<string> -> int

  member SkipCharsOrNewlinesUntilCaseFoldedString:
      caseFoldedString: string * maxCount: int
    * foundString: out<bool> -> int
  member SkipCharsOrNewlinesUntilCaseFoldedString:
      caseFoldedString: string * maxCount: int * normalizeNewlines: bool
    * skippedCharsIfStringFoundOtherwiseNull: out<string> -> int
```

### 6.11.1.2 Remarks

The `CharStream` class provides a unified interface for efficiently reading UTF‐16 chars from
a binary stream or an in‐memory char buffer (e.g. a string). It is optimized for the use in backtracking parser applications and supports
arbitrary *char‐based* seeking, even for streams larger than the addressable memory (on 32‐bit platforms).

**The `CharStream` class is the base class of `CharStream<'TUserState>`**, which adds a user‐definable state component and some convenience methods for working with the state
of a `CharStream` instance.

A `CharStream` constructed from a `System.IO.Stream` or a file path reads the stream
block‐wise and only holds the most recently accessed block in memory. The blocks overlap in order to provide efficient access on the
boundary between blocks.

If the char content is already available as a string or a char array, a `CharStream` can be
directly constructed from the char buffer (without needing to copy the buffer). The overhead of accessing an in‐memory char buffer through a
`CharStream` is minimal.

Position information

The position of the next char in the stream is described by the following 4 properties:

-
`Index`, the index of the UTF‐16 char in the
stream,

-
`Line`, the line number for the next char,

-
`LineBegin`, the index of the first char of
the line that also contains the next char,

-
`Name`, a description or identifier for the
stream.

The `LineBegin` can be combined with the
`Index` to calculate a `Column` number.

Among these properties the char index is the most important one, as the `CharStream` uses
it to uniquely identify a UTF‐16 char in the stream.

The other 3 properties further describe the text location of the char identified by the index, but they are not necessary for the core
functionality of the `CharStream` class. The `CharStream` class keeps track of this additional position information to provide a more convenient interface to
higher‐level library functions, in particular to assist debugging and error reporting purposes.

Newlines

For performance reasons the most basic stream operations do *not* automatically recognize newlines (end‐of‐line markers) in the stream content. If you skip any newline with these
methods, you have to manually register the newline afterwards with one of the `RegisterNewline` methods (otherwise the line and column count becomes incorrect).

In order to provide a convenient interface for parser routines, the `CharStream` class
also provides some more advanced methods that automatically register any
skipped standard newline (`"\n"`, `"\r\n"` and `"\r"`). Additionally, it provides two methods that automatically register any
Unicode newline (`SkipUnicodeWhitespace` and `SkipUnicodeNewline`).

It should be obvious from the method names which methods automatically register newlines and which don’t.

Case‐insensitive matching

The `MatchCaseFolded` and `SkipCaseFolded` members match the content of
the stream “case‐insensitively” with a reference string. In this instance “case‐insensitive” means that before
the chars are matched with the reference string they are mapped to
a canonical form where case differences are erased. For performance reasons `MatchCaseFolded` only applies the (non‐Turkic) 1‐to‐1 case folding mappings (v. 8.0.0) for Unicode code points in the Basic
Multilingual Plane, i.e. code points below 0x10000. These mappings are sufficient for many case‐insensitive parser grammars encountered in
practice, but they are not appropriate for matching arbitrary natural language content. Please also note that the `CharStream` class performs no Unicode normalization.

Non‐sequential access

This note does not apply to the Low‐Trust version of
FParsec.
If you construct a `CharStream` from a `System.IO.Stream` or a file path and you
backtrack over a distance long enough to require the `CharStream` to reread a previous
block, then the underlying **byte stream needs to support seeking**, otherwise a `NotSupportedException`
is thrown. Furthermore, the **Decoder for the input
Encoding must be serializable** if you backtrack to
a block other than the first in the stream. Note that *file streams created for regular disk files are always seekable and all the .NET
standard decoders are serializable*. In order to support non‐seekable streams for applications which don’t require extensive
backtracking, no exception will be thrown before an operation actually requires backtracking and the necessary capabilities of the stream
or decoder are not available.

Decoder errors

A `CharStream` constructed from a binary input stream decodes the input data with the
help of a `Decoder` instance obtained via the `Encodings`’s `GetDecoder` method. Depending on the configuration of the encoding the decoder might throw an
exception if it encounters invalid byte sequences, usually a `System.Text.DecoderFallbackException` or a `System.IO.ArgumentException`. [1]

Disposable interface

This note does not apply to the Low‐Trust version of
FParsec.
A `CharStream` holds managed and unmanaged resources that
need to be explicitly released. Hence, it is very important that `CharStream` objects are
promptly disposed after use. Where possible `CharStream` objects should only be used
within a “using” block (C#), a “use” expression( F#) or similar constructs in other languages.

Thread safety

`CharStream` members are not thread‐safe.

Low‐Trust version

If you compile FParsec with the `LOW_TRUST` conditional compiler symbol, the `CharStream` class differs from the normal version as follows:

-
No unverifiable code involving pointers is used. *This allows
FParsec to be executed in an environment with reduced trust*, such as medium trust ASP.NET applications or Silverlight applications.

-
A `CharStream` that is constructed from a `System.IO.Stream` or a file path reads the complete file into a
single string during construction. *This severely limits the maximum practical stream size.*

-
Although the `CharStream` class still supports the `IDisposable` interface, disposing the `CharStream` instances is
no longer necessary, since no resources are hold that need to be explicitly released.

See also section 3.5.

### 6.11.1.3 I/O exceptions

If you construct a `CharStream` from a `System.IO.Stream` or a file path, the constructor and any `CharStream` operation that requires reading chars from the underlying byte stream may throw one of
the following exceptions.

In the Low‐Trust version, the constructor decodes the complete byte stream and hence only the
constructor may throw one of these exceptions.

Note

Doing actual work in a constructor and potentially throwing exceptions seems to be a somewhat controversial design. We think it’s the right
choice for the `CharStream` class, because this way you can a have a reasonable
expectation that the `CharStream` actually works after you’ve successfully constructed it.

In general it is *not* safe to continue to use a `CharStream` instance after one of
these exceptions was thrown, though calling `Dispose()` is always safe.

`NotSupportedException`

Seeking of the underlying byte stream is required, but the byte stream does not support seeking or the `Encoding`’s `Decoder` is
not serializable. See also the remarks above on non‐sequential access.

`IOException`

An I/O occurred while reading data from the underlying byte stream.

`ArgumentException`

The underlying byte stream contains invalid bytes and the `Encoding` was constructed with
the `throwOnInvalidBytes` option.

`DecoderFallbackException`

The underlying byte stream contains invalid bytes for which the decoder fallback threw this exception.

The byte index of the invalid bytes in the stream is stored as a boxed `System.Int64` in the `"Stream.Position"` entry of the `Data` member of the exception
instance. The precision of the index depends on the precision of the `DecoderFallbackException`’s `Index`
member. If the underlying `System.IO.Stream` is not seekable, the byte index only takes into account the bytes read by the `CharStream`, but not any bytes read before the `CharStream` was constructed.

### 6.11.1.4 Members

```fsharp
new:    chars: string * index: int * length: int
     -> CharStream
```

Is equivalent to `new CharStream(chars, index, length, 0L)`.

```fsharp
new:    chars: string * index: int * length: int * streamBeginIndex: int64
     -> CharStream
```

Constructs a `CharStream` from the chars in the string argument between the indices `index` (inclusive) and `index + length` (exclusive). By directly referencing the chars in the string this constructor
avoids any copy of the string content.

The first char in the stream is assigned the index `streamBeginIndex`. A positive `streamBeginIndex` allows you for example to create a substream of another `CharStream`, i.e. a `CharStream` instance
that only contains a sub‐segment of another char stream but is accessible through the same char indices.

`chars` must not be null. An `ArgumentOutOfRangeException` is thrown if the arguments do not satisfy the following conditions:

-
`index` ≥ 0, `length` ≥ 0, `index` + `length` ≤ `chars.Length` and

- 0 ≤ `streamBeginIndex` < 260.

Important

This note does not apply to the Low‐Trust version of
FParsec.
The given string is “pinned” until the `CharStream` is disposed. Pinning the string prevents the GC from moving it around in memory during garbage
collection. On .NET (at least in versions up to and including 4.0) the pinning has no effect if the string is large enough to be
allocated on the Large Object Heap, i.e. has a length of about 42500 chars or more. However, pinning smaller strings does constrain the
normal operations of the GC. Thus, **to minimize the negative impact on the GC, you should dispose `CharStream` instances constructed from small strings as soon as you’re done parsing it**. If you keep a
large number of `CharStream` instances constructed from small strings around for an
extended period of time, you risk fragmenting the heap.

```fsharp
new:    chars: char[] * index: int * length: int
     -> CharStream
```

This constructor is not available in the Low‐Trust version
of FParsec.

Is equivalent to `new CharStream(chars, index, length, 0L)`.

```fsharp
new:    chars: char[] * index: int * length: int * streamBeginIndex: int64
     -> CharStream
```

This constructor is not available in the Low‐Trust version
of FParsec.

Constructs a `CharStream` from the chars in the char array argument between the indices
`index` (inclusive) and `index + length` (exclusive). By directly referencing the chars in the char array this constructor
avoids any copy of the char array content.

The first char in the stream is assigned the index `streamBeginIndex`. A positive `streamBeginIndex` allows you for example to create a substream of another `CharStream`, i.e. a `CharStream` instance
that only contains a sub‐segment of another char stream but is accessible through the same char indices.

`chars` must not be null. An `ArgumentOutOfRangeException` is thrown if the arguments do not satisfy the following conditions:

-
`index` ≥ 0, `length` ≥ 0, `index` + `length` ≤ `chars.Length` and

- 0 ≤ `streamBeginIndex` < 260.

Note

A `CharStream` constructed from a char array does not support .NET regex matching via
the `Match` method.

Important

The given char array is “pinned” until the `CharStream` is disposed. Pinning the char array prevents the GC from moving it around in
memory during garbage collection. On .NET (at least in versions up to and including 4.0) the pinning has no effect if the char array is
large enough to be allocated on the Large Object Heap, i.e. has a length of about 42500 chars or more. However, pinning smaller char
arrays does constrain the normal operations of the GC. Thus, **to minimize the negative impact on the GC, you should dispose `CharStream` instances constructed from small char arrays as soon as you’re done parsing
it**. If you keep a large number of `CharStream` instances constructed from
small char arrays around for an extended period of time, you risk fragmenting the heap.

```fsharp
new:    chars: NativePtr<char> * length: int
     -> CharStream
```

This constructor is not available in the Low‐Trust version
of FParsec.

Is equivalent to `new CharStream(chars, length, 0L)`.

```fsharp
new:    chars: NativePtr<char> * length: int * streamBeginIndex: int64
     -> CharStream
```

This constructor is not available in the Low‐Trust version
of FParsec.

Constructs a `CharStream` from the `length` chars at the pointer address. By directly referencing the chars at the pointer address this constructor
avoids any copy of the char buffer.

The first char in the stream is assigned the index `streamBeginIndex`. A positive `streamBeginIndex` allows you for example to create a substream of another `CharStream`, i.e. a `CharStream` instance
that only contains a sub‐segment of another char stream but is accessible through the same char indices.

`chars` must not be null. An `ArgumentOutOfRangeException` is thrown if the arguments do not satisfy the following conditions:

-
`length` ≥ 0, `chars + length` must not overflow and

- 0 ≤ `streamBeginIndex` < 260.

Note

A `CharStream` constructed from a pointer does not support .NET regex matching via the
`Match` method.

```fsharp
new:    path: string * encoding: System.Text.Encoding
     -> CharStream
```

Is equivalent to `new CharStream(path, encoding, true)`.

```fsharp
new:    path: string
      * encoding: System.Text.Encoding * detectEncodingFromByteOrderMarks: bool
     -> CharStream
```

Is equivalent to

```fsharp
new CharStream(
    path, encoding, detectEncodingFromByteOrderMarks,
    blockSize = DefaultBlockSize (* = 3*2^16 ≈ 200k *),
    blockOverlap = DefaultBlockSize/3,
    minRegexSpace = ((DefaultBlockSize/3)*2)/3,
    byteBufferLength = DefaultByteBufferLength
)
```

```fsharp
new:    path: string
      * encoding: System.Text.Encoding * detectEncodingFromByteOrderMarks: bool
      * blockSize: int * blockOverlap: int * minRegexSpace: int
      * byteBufferLength: int
     -> CharStream
```

Constructs a `CharStream` from a `FileStream` as if by calling

```fsharp
new CharStream(
    new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read, 4096,
                   FileOptions.SequentialScan),
    leaveOpen = false,
    encoding = encoding,
    detectEncoding = true,
    blockSize = DefaultBlockSize (* = 3*2^16 ≈ 200k *),
    blockOverlap = DefaultBlockSize/3,
    minRegexSpace = ((DefaultBlockSize/3)*2)/3,
    byteBufferLength = DefaultByteBufferLength
)
```

If an exception occurs after the `FileStream` is constructed but before the `CharStream`
constructor is finished, the `FileStream` is disposed.

Note

The `FileStream` constructor might throw an exception, too.

```fsharp
new:    stream: System.IO.Stream * encoding: System.Text.Encoding
     -> CharStream
```

Is equivalent to `new CharStream(stream, false, encoding, true)`.

```fsharp
new:    stream: System.IO.Stream * leaveOpen: bool
      * encoding: System.Text.Encoding
     -> CharStream
```

Is equivalent to `new CharStream(stream, leaveOpen, encoding, true)`.

```fsharp
new:    stream: System.IO.Stream * leaveOpen: bool
      * encoding: System.Text.Encoding * detectEncodingFromByteOrderMarks: bool
     -> CharStream
```

Is equivalent to

```fsharp
new CharStream(
    stream, leaveOpen, encoding, detectEncodingFromByteOrderMarks,
    blockSize = DefaultBlockSize (* = 3*2^16 ≈ 200k *),
    blockOverlap = DefaultBlockSize/3,
    minRegexSpace = ((DefaultBlockSize/3)*2)/3,
    byteBufferLength = DefaultByteBufferLength
)
```

```fsharp
new:    stream: System.IO.Stream * leaveOpen: bool
      * encoding: System.Text.Encoding * detectEncodingFromByteOrderMarks: bool
      * blockSize: int * blockOverlap: int * minRegexSpace: int
      * byteBufferLength: int
     -> CharStream
```

Constructs a `CharStream` from a `System.IO.Stream`.

The normal version of the `CharStream` class supports stream sizes up to approximately
(231/p)×(`blockSize` ‐ `blockOverlap`) chars, where p is 4 on a 32‐bit CLR and 8 on a 64‐bit CLR.
The Low‐Trust version only supports streams small enough that the complete content can be read into a
single string.

Note

This constructor reads the first block of chars from the input stream and hence can throw any of the I/O related exceptions detailed in
the exceptions section above.

Arguments:

`stream`

The byte stream providing the input. If `stream.CanRead` returns `false`, an `ArgumentException` is
thrown.

`leaveOpen`

Indicates whether the `stream` should be left open when the `CharStream` has finished reading it.

`encoding`

The default `Encoding` used for decoding the byte stream into chars.

If the preamble returned by `encoding.GetPreamble()` is present at the beginning of the stream, the `CharStream` will skip over it.

`detectEncodingFromByteOrderMarks`

Indicates whether the constructor should detect the encoding from a unicode byte‐order mark at the beginning of the stream. An encoding detected from a
byte‐order mark overrides the default `encoding`. The standard byte‐order marks for
the following encodings are supported: UTF‐8, UTF‐16 LE/BE and UTF‐32 LE/BE.

`blockSize`

The number of chars per block. The value is rounded up to the first positive multiple of 1536. The default is 3×216 ≈ 200k.

`blockOverlap`

The number of chars at the end of a block that are preserved when reading the next block into into its internal char buffer. If this
value is less than `encoding.GetMaxCharCount(1)` or not less than
`blockSize/2`, the default value is
used instead. The default is `blockSize/3`.

byteBufferLength

The size of the byte buffer used for decoding purposes. The default is 212 = 4KB.

```fsharp
member Dispose: unit -> unit
```

Releases all resources used by the `CharStream`. If the `CharStream` was constructed from a `System.IO.Stream` or a file path and the constructor was not called
with `leaveOpen = true`, the byte stream
is closed.

```fsharp
member BlockOverlap: int
```

The number of chars at the end of a block that are preserved when the `CharStream` reads
the next block into its internal char buffer.

This value is only relevant for optimization purposes and as the maximum value for `MinRegexSpace`.

This value can only be set at construction time with the respective constructor
parameter.

If the `CharStream` is constructed from a string, char array or char pointer or only
contains 1 block, then this value is 0. In the Low‐Trust version this value is always 0.

```fsharp
member IndexOfFirstChar: int64
```

The index of the first char in the stream. This value is determined by the `streamIndexOffset` argument of some of the `CharStream`
constructors. By default this value is 0.

```fsharp
member IndexOfLastCharPlus1: int64
```

The index of the last char of the stream plus 1, or `Int64.MaxValue` if the end of the stream has not yet been detected.

```fsharp
member IsBeginOfStream: bool
```

Indicates whether the next char in the stream is the first char, i.e. whether `Index` equals `IndexOfFirstChar`.

If the stream is empty, this value is always `true`.

```fsharp
member IsEndOfStream: bool
```

Indicates whether there is no char remaining in the stream, i.e. whether `Index` equals `IndexOfLastCharPlus1`.

If the stream is empty, this value is always `true`.

```fsharp
member Index: int64
```

The stream index of the next char.

```fsharp
member IndexToken: CharStreamIndexToken
```

A `CharStreamIndexToken` value representing the
current `Index` value.

```fsharp
member Line: int64
```

The line number for the next char. (The line count starts with 1.)

```fsharp
member LineBegin: int64
```

The stream index of the first char of the line that also contains the next char.

```fsharp
member Column: int64
```

The UTF‐16 column number of the next char, i.e. `Index` ‐ `LineBegin` + 1.

```fsharp
member Name: string with get, set
```

This string is used in error messages to describe the input stream.

If the `CharStream` is constructed from a file path, the constructor initializes the
`Name` value with the file path value. Otherwise, `Name` is initialized to `null`.

If the stream content is the concatenated content of multiple input files, you can improve error messages and help debugging by setting the
name and resetting the line and column count at the transitions between the different content pieces.

Setting the `Name` value increments the `StateTag` by 1, independent of whether the new value is different
from the previous one.

```fsharp
member Position: Position
```

Returns `new Position(Name, Index, Line, Column)`.

```fsharp
val mutable StateTag: uint64
```

The `StateTag`’s purpose is to provide an efficient way to determine whether the
publically visible state of the `CharStream` has changed after a series of method calls.
For the purpose of this property, the state is defined as the aggregate of the `Index`, `Line`, `LineBegin` and `Name`
values. The `UserState` value of `CharStream<'UserState>` instances is also part of the `CharStream` state. If a
method or property setter changes one or more of these state values it increments the `StateTag`’s by 1. Thus, to determine whether a series of method calls has changed the `CharStream`, it is often enough to compare the `StateTag` values
from before and after the method calls.

The `StateTag` property is primarily meant for use in the implementation of parser
combinators. If you directly call `CharStream` methods, you normally don’t need the `StateTag` to determine whether the state has changed, because that is usually obvious from
either the method’s return value or the context in which it was called. Please see section 5.4.3 for more details on the design rationale behind the
`StateTag`.

```fsharp
member Seek: index: int64 -> unit
```

Seeks the `CharStream` to the char with the specified index in the stream.

If you pass an index larger than the index of the last char in the stream, this method seeks the stream to the end of the stream, i.e. to
one char past the last char in the stream.

The index is zero‐based, except if the `CharStream` was constructed with a positive `streamIndexOffset` argument, in which case the index of the first char equals the value of the
`streamIndexOffset` argument (and the `IndexOfFirstChar` value).

When this method changes the stream position, it increments the `StateTag` by 1. When it does not change the position, it may or may not increment the `StateTag` by 1.

An `ArgumentOutOfRangeException` is thrown if the index is less than the `IndexOfFirstChar`. This method may also throw any of the I/O related exceptions detailed above.

```fsharp
member Seek: indexToken: CharStreamIndexToken -> unit
```

This method is an optimized implementation of `Seek(GetIndex(indexToken))`.

```fsharp
static val EndOfStreamChar: char
```

The char returned by `Peek` and `Read` at the end of the stream.

The value is `'\uFFFF'`.

```fsharp
member Peek: unit -> char
```

Returns the next char without changing the state of the `CharStream`.

At the end of the `CharStream` the `EndOfStreamChar` (`'\uFFFF'`) is returned.

```fsharp
member Peek2: unit -> TwoChars
```

`Peek2()` is an optimized implementation of `new TwoChars(Peek(), Peek(1))`.

```fsharp
member Peek: utf16Offset: int -> char
```

Returns the char at the stream index `Index + utf16Offset`, without changing the state of the `CharStream`.

If `Index + utf16Offset` is smaller than the index of the first char in the stream or larger than the index of the last char in
the stream, the `EndOfStreamChar`
(`'\uFFFF'`) is
returned.

This method may throw any of the I/O related exceptions detailed above.

```fsharp
member Peek: utf16Offset: uint32 -> char
```

This method is an optimized implementation of `Peek(int)` for `uint32` arguments.

```fsharp
member PeekString: length: int -> string
```

Returns a string with the next `length` stream chars, without changing the state of the
`CharStream`.

If less than `length` chars are remaining in the stream, only the remaining chars are
returned.

Note

This note does not apply to the Low‐Trust version of
FParsec.
If `length` is greater than the number of remaining chars
in the stream, a temporary string with `length` chars may be allocated. For very large
`length` values this might lead to an `OutOfMemoryException` even though a string with only the remaining chars in the stream would comfortably fit
into memory.

Please also note that the maximum length of a string on .NET is less than 230. Allocating a string larger than the maximum
length will always yield an `OutOfMemoryException`, even on 64‐bit systems with enough
physical memory.

If `length` is negative, an `ArgumentOutOfRangeException` is thrown. This method may also throw any of the I/O related exceptions detailed above.

```fsharp
member PeekString: buffer: char[] * bufferIndex: int * length: int -> int
```

Copies the next `length` stream chars into `buffer`, without changing the state of the `CharStream`. Returns
the number of chars copied.

The chars are written into `buffer` beginning at the index `bufferIndex`. If less than `length` chars are remaining in the
stream, only the remaining chars are copied.

An `ArgumentOutOfRangeException` is thrown if the arguments do not satisfy the following conditions: `bufferIndex` ≥ 0, `length` ≥ 0 and `bufferIndex` + `length` ≤ `buffer.Length`. This method may also throw any
of the I/O related exceptions detailed above.

```fsharp
member PeekString: buffer: NativePtr<char> * length: int -> int
```

This method is not available in the Low‐Trust version of
FParsec.

Copies the next `length` stream chars into the buffer at the specified pointer address,
without changing the state of the `CharStream`. Returns the number of chars copied.

If less than `length` chars are remaining in the stream, only the remaining chars are
copied.

If `length` is negative, an `ArgumentOutOfRangeException` is thrown. This method may also throw any of the I/O related exceptions detailed above.

```fsharp
member Match: char -> bool
```

Returns `true` if the next char in the stream matches the specified char. At the end of
the stream `Match` always returns `false`.

This method does not change the state of the `CharStream`.

This method may throw any of the I/O related exceptions detailed above.

```fsharp
member Match: chars: string -> bool
```

Returns `true` if the passed string `chars` matches the next `chars.Length` stream chars.

If not all the chars match or if there are not enough chars remaining in the stream, `false` is returned. If `chars` is empty, `true` is returned. `chars` must not be `null`.

This method does not change the state of the `CharStream`.

This method may throw any of the I/O related exceptions detailed above.

```fsharp
member Match: chars: char[] * charsIndex: int * length: int -> bool
```

Returns `true` if the next `length`
stream chars match the chars in the array `chars` at the indices `charIndex` to `charsIndex + length - 1`.

If not all the chars match or if there are not enough chars remaining in the stream, `false` is returned. If `length` is 0, `true` is returned. `chars` must not be `null`.

This method does not change the state of the `CharStream`.

An `ArgumentOutOfRangeException` is thrown if the arguments do not satisfy the following conditions: `charsIndex` ≥ 0, `length` ≥ 0 and `charsIndex` + `length` ≤ `chars.Length`. This method may also throw any
of the I/O related exceptions detailed above.

```fsharp
member Match: chars: NativePtr<char> * length: int -> bool
```

This method is not available in the Low‐Trust version of
FParsec.

Returns `true` if the next `length`
stream chars match the chars at the specified pointer address.

If not all the chars match or if there are not enough chars remaining in the stream, `false` is returned. If `length` is 0, `true` is returned.

This method does not change the state of the `CharStream`.

If `length` is negative, an `ArgumentOutOfRangeException` is thrown. This method may also throw any of the I/O related exceptions detailed above.

```fsharp
member MatchCaseFolded: caseFoldedChar: char -> bool
```

Behaves like `Match(caseFoldedChar)`, except that the next char in the stream is case‐folded before it is
compared with `caseFoldedChar`.

Note

While the char in the stream is case‐folded before it is matched, the char `caseFoldedChar` is assumed to already be case‐folded (e.g. with the help of `FParsec.Text.FoldCase`). Please also see the above remarks on case‐insensitive matching.

```fsharp
member MatchCaseFolded: caseFoldedChars: string -> bool
```

Behaves like `Match(caseFoldedChars)`, except that the chars in the stream are
case‐folded before they are compared with `caseFoldedChars`.

Note

While the chars in the `CharStream` are case‐folded before they are matched, the chars
in the string argument `caseFoldedChars` are assumed to already be case‐folded (e.g.
with the help of `FParsec.Text.FoldCase`). Please also see the above remarks on case‐insensitive matching.

```fsharp
member MatchCaseFolded: caseFoldedChars: NativePtr<char> * length:int -> bool
```

This method is not available in the Low‐Trust version of
FParsec.

Behaves like `Match(caseFoldedChars, length)`, except that the chars in the stream are case‐folded before they are compared with the chars at the pointer
address `caseFoldedChars`.

Note

While the chars in the `CharStream` are case‐folded before they are matched, the chars
at the pointer address `caseFoldedChars` are assumed to already be case‐folded (e.g.
with the help of `FParsec.Text.FoldCase`). Please also see the above remarks on case‐insensitive matching.

```fsharp
member Match: System.Text.RegularExpressions.Regex
              -> System.Text.RegularExpressions.Match
```

Applies the given regular expression to the stream chars beginning with the next char. Returns the resulting `Match` object.

For performance reasons you should specify the regular expression such that it can only match at the beginning of a string, for example by
prepending `"\\A"`.

For `CharStream` instances constructed from strings the regular expression is applied to
a string containing *all* the remaining chars in the stream.

For `CharStream` instances constructed from large binary streams (with more than 1 block)
the regular expression is not applied to a string containing all the remaining chars in the stream. Here the `MinRegexSpace` value determines the *minimum* number of
chars that are guaranteed to be visible to the regular expression (assuming there are still enough chars remaining in the stream). The
exact number of chars visible to the regular expression may be affected even by calls to `CharStream` methods like `Peek` or `Match` that otherwise guarantee to not change the (outwardly visible) state of the `CharStream`.

This method may throw any of the I/O related exceptions detailed above.

Important

This note does not apply to the Low‐Trust version of
FParsec.
This method is not supported by `CharStream` instances
constructed directly from char arrays or pointers. A `NotSupportedException` is thrown if this method is called on such a `CharStream` instance.

Important

This note does not apply to the Low‐Trust version of
FParsec.
If the `CharStream` was constructed from a `System.IO.Stream` or a file path, the
regular expression is applied to an internal *mutable* buffer. Since the `Match` object may work lazily, i.e. compute return values not before they are needed, you need to *retrieve
all the required information from the `Match` object before you continue to access the
`CharStream`*, otherwise you might get back invalid match results. Note that all
strings returned by the `Match` object are, of course, immutable.

```fsharp
member MinRegexSpace: int with get, set
```

The number of chars that are guaranteed to be visible to a regular expression when it is matched by `Match` (assuming there are enough chars remaining in the stream).

The value must be non‐negative and not greater than `BlockOverlap`. The default value is 2/3 of `BlockOverlap`.

If the `CharStream` is constructed from a string, char array or char pointer or has only
1 block, then this value has no relevance and calling the property setter has no effect. (No Low‐Trust version `CharStream` instance has more
than 1 block.)

The `MinRegexSpace` value is not recorded in `CharStreamState` instances and setting its value does not affect the `StateTag`.

An `ArgumentOutOfRangeException` is thrown if you try to set the property on a multi‐block `CharStream` instance to a negative value or a value larger than the `BlockOverlap`.

```fsharp
member RegisterNewline: unit -> bool
```

Registers a newline (an end‐of‐line character) at the previous stream char, i.e. increments the `Line` value by 1 and sets the `LineBegin` to `Index`.

The previous `LineBegin` value must not equal
`Index`. (For performance reasons this condition
is only checked by an assert check in the debug build).

This method also increments the `StateTag` by
1.

```fsharp
member RegisterNewlines: lineOffset: int -> newColumnMinus1: int -> bool
```

Increments the `Line` value by `lineOffset` and sets the `LineBegin` value to `Index - newColumnMinus1` (so that the `Column` value becomes `newColumnMinus1` + 1).

The `lineOffset` must not be 0, the new `Line` value must be greater than 0 and and the new `LineBegin` value must be different from the
previous one. (For performance reasons these conditions are only checked by assert checks in the debug build).

This method also increments the `StateTag` by
1.

```fsharp
member RegisterNewlines: lineOffset: int64 -> newColumnMinus1: int64 -> bool
```

This method is a variant of `RegisterNewlines` for `int64` arguments.

```fsharp
member Skip: unit -> unit
```

Advances the position within the stream by 1 char, except at the end of the stream, where it does nothing.

When this method changes the stream position, it increments the `StateTag` by 1; otherwise, it does not change the `StateTag`.

This method may throw any of the I/O related exceptions detailed above.

```fsharp
member Skip: utf16Offset: int -> unit
```

Advances the position within the stream by `utf16Offset` chars.

The new position within the stream will be `max(Index + utf16Offset, IndexOfLastCharPlus1)`. This means you can’t move past the end of the stream, because any position beyond the last char in the stream
is interpreted as precisely one char beyond the last char.

An `ArgumentOutOfRangeException` is thrown if the new position would lie before the beginning of the `CharStream`, i.e. if the new index would be less than `IndexOfFirstChar`. This method may also throw any of the I/O related exceptions detailed above.

When this method changes the stream position, it increments the `StateTag` by 1. When it does not change the position (because the given offset is 0 or because the stream has
already reached the end and the offset is positive), it may or may not increment the `StateTag` by 1.

```fsharp
member Skip: utf16Offset: uint32 -> unit
```

This method is an optimized implementation of `Skip` for `uint32` offsets.

```fsharp
member Skip: utf16Offset: int64 -> unit
```

This method is a variant of `Skip` for `int64` offsets.

```fsharp
member SkipAndPeek: unit -> char
```

`c <- SkipAndPeek()` is an optimized implementation of `Skip(); c <- Peek()`.

```fsharp
member SkipAndPeek: utf16Offset: int -> char
```

`c <- SkipAndPeek(utf16Offset)` is an optimized implementation of `Skip(utf16Offset); c <- Peek()`, with the following *exception for
negative offsets* `n`:
If the new position would lie before the beginning of
the `CharStream`, i.e. if the new index would be less than `IndexOfFirstChar`, then `SkipAndPeek(n)` does not throw an exception
like `stream.Skip(n)` would do. Instead it sets the
position of the stream to `IndexOfFirstChar` and returns the `EndOfStreamChar` (`'\uFFFF'`).

```fsharp
member SkipAndPeek: utf16Offset: uint32 -> char
```

`c <- SkipAndPeek(utf16Offset)` is an optimized implementation of `Skip(utf16Offset); c <- Peek()`.

```fsharp
member Skip: char -> bool
```

Skips over the next char in the stream if this char matches the passed argument char. Returns `true` if the chars match; otherwise, `false`. At the end of the
stream this method always returns `false`.

When this method changes the stream position, it increments the `StateTag` by 1; otherwise, it does not change the `StateTag`.

This method may throw any of the I/O related exceptions detailed above.

```fsharp
member Skip: TwoChars -> bool
```

Skips over the next two chars in the stream if these chars match the two chars in the passed `TwoChars` value. Returns `true` if the chars match.

If not both chars match or if there are less than 2 chars remaining in the stream, no char is skipped and `false` is returned.

When this method changes the stream position, it increments the `StateTag` by 1; otherwise, it does not change the `StateTag`.

This method may throw any of the I/O related exceptions detailed above.

```fsharp
member Skip: chars: string -> bool
```

Skips over the next `chars.Length` chars
in the stream if these chars match the passed string `chars`. Returns `true` if the chars match.

If not all the chars match or if there are not enough chars remaining in the stream, no char is skipped and `false` is returned. If `chars` is empty, `true` is returned. `chars` must not be `null`.

When this method changes the stream position, it increments the `StateTag` by 1; otherwise, it does not change the `StateTag`, except if `chars` is empty, in which case it may or may not increment the `StateTag` by 1.

This method may throw any of the I/O related exceptions detailed above.

```fsharp
member Skip: chars: char[] * charsIndex: int * length: int -> bool
```

Skips over the next `length` chars in the stream if these chars match the chars in the
passed array `chars` at the indices `charIndex` to `charsIndex + length - 1`. Returns `true` if the chars match.

If not all the chars match or if there are not enough chars remaining in the stream, `false` is returned and the position within the `CharStream` is
not changed. If `length` is 0, `true`
is returned. `chars` must not be `null`.

When this method changes the stream position, it increments the `StateTag` by 1; otherwise, it does not change the `StateTag`, except if `length` is 0, in which case it may or may not increment the `StateTag` by 1.

An `ArgumentOutOfRangeException` is thrown if the arguments do not satisfy the following conditions: `charsIndex` ≥ 0, `length` ≥ 0 and `charsIndex` + `length` ≤ `chars.Length`. This method may also throw any
of the I/O related exceptions detailed above.

```fsharp
member Skip: chars: NativePtr<char> * length: int -> bool
```

This method is not available in the Low‐Trust version of
FParsec.

Skips over the next `length` chars in the stream if these chars match the chars at the
pointer address `chars`. Returns `true`
if the chars match.

If not all the chars match or if there are not enough chars remaining in the stream, `false` is returned and the position within the `CharStream` is
not changed. If `length` is 0, `true`
is returned.

When this method changes the stream position, it increments the `StateTag` by 1; otherwise, it does not change the `StateTag`, except if `length` is 0, in which case it may or may not increment the `StateTag` by 1.

If `length` is negative, an `ArgumentOutOfRangeException` is thrown. This method may also throw any of the I/O related exceptions detailed above.

```fsharp
member SkipCaseFolded: caseFoldedChar: char -> bool
```

Behaves like `Skip(caseFoldedChar)`, except that the next char in the stream is case‐folded before it is
compared with `caseFoldedChar`.

Note

While the char in the stream is case‐folded before it is matched, the char `caseFoldedChar` is assumed to already be case‐folded (e.g. with the help of `FParsec.Text.FoldCase`). Please also see the above remarks on case‐insensitive matching.

```fsharp
member SkipCaseFolded: caseFoldedChars: string -> bool
```

Behaves like `Skip(caseFoldedChars)`, except that the chars in the stream are case‐folded before they are
compared with `caseFoldedChars`.

Note

While the chars in the `CharStream` are case‐folded before they are matched, the chars
in the string argument `caseFoldedChars` are assumed to already be case‐folded (e.g.
with the help of `FParsec.Text.FoldCase`). Please also see the above remarks on case‐insensitive matching.

```fsharp
member SkipCaseFolded: caseFoldedChars: NativePtr<char> * length:int -> bool
```

This method is not available in the Low‐Trust version of
FParsec.

Behaves like `Skip(caseFoldedChars)`, except that the chars in the stream are
case‐folded before they are compared with the chars at the pointer address `caseFoldedChars`.

Note

While the chars in the `CharStream` are case‐folded before they are matched, the chars
at the pointer address `caseFoldedChars` are assumed to already be case‐folded (e.g.
with the help of `FParsec.Text.FoldCase`). Please also see the above remarks on case‐insensitive matching.

```fsharp
member Read: unit -> char
```

Skips over the next char in the stream. Returns the skipped char.

At the end of the stream `Read()` does not change the stream
position and returns the `EndOfStreamChar` (`'\uFFFF'`).

When this method changes the stream position, it increments the `StateTag` by 1; otherwise, it does not change the `StateTag`.

This method may throw any of the I/O related exceptions detailed above.

```fsharp
member Read: length: int -> string
```

Skips over the next `length` chars in the stream. Returns the skipped chars as a string.

If less than `length` chars are remaining in the stream, only the remaining chars are
skipped and returned.

When this method changes the stream position, it increments the `StateTag` by 1; otherwise, it does not change the `StateTag`, except if `length` is 0, in which case it may or may not increment the `StateTag` by 1.

If `length` is negative, an `ArgumentOutOfRangeException` is thrown. This method may also throw any of the I/O related exceptions detailed above.

```fsharp
member Read: buffer: char[] * bufferIndex: int * length: int -> int
```

Skips over the next `length` stream chars and copies the skipped chars into `buffer`. Returns the number of copied and skipped chars.

The chars are written into `buffer` beginning at the index `bufferIndex`. If less than `length` chars are remaining in the
stream, only the remaining chars are copied and skipped.

When this method changes the stream position, it increments the `StateTag` by 1; otherwise, it does not change the `StateTag`, except if `length` is 0, in which case it may or may not increment the `StateTag` by 1.

An `ArgumentOutOfRangeException` is thrown if the arguments do not satisfy the following conditions: `bufferIndex` ≥ 0, `length` ≥ 0 and `bufferIndex` + `length` ≤ `buffer.Length`. This method may also throw any
of the I/O related exceptions detailed above.

```fsharp
member Read: buffer: NativePtr<char> * length: int -> int
```

This method is not available in the Low‐Trust version of
FParsec.

Skips over the next `length` stream chars and copies the skipped chars into the buffer at
the given pointer address. Returns the number of copied and skipped chars.

If less than `length` chars are remaining in the stream, only the remaining chars are
copied and skipped.

When this method changes the stream position, it increments the `StateTag` by 1; otherwise, it does not change the `StateTag`, except if `length` is 0, in which case it may or may not increment the `StateTag` by 1.

If `length` is negative, an `ArgumentOutOfRangeException` is thrown. This method may also throw any of the I/O related exceptions detailed above.

```fsharp
member ReadFrom: indexOfFirstChar: CharStreamIndexToken -> string
```

Returns a string with the chars between the stream index `indexOfFirstChar` (inclusive)
and the current `Index` of the stream
(exclusive).

This method trows

-
an `ArgumentOutOfRangeException`, if `Index < indexOfFirstChar`, and

-
an `ArgumentException`, if the `CharStreamIndexToken` is a zero‐initialized instance (i.e. constructed with the default value type
constructor).

It may also throw any of the I/O related exceptions detailed above.

Note

You may only pass `CharStreamToken` values that were retrieved from the `CharStream` instance on which you’re calling `ReadFrom`. Passing a `CharStreamToken` value that was created
for another `CharStream` instance triggers an assert exception in debug builds and
will otherwise lead to undefined behaviour.

```fsharp
member SkipWhitespace: unit -> bool
```

Skips over any sequence of space (`' '`), tab (`'\t'`) or newline (`'\r'`, `'\n'`) chars. Returns `true` if it
skips at least one char, otherwise `false`.

This method registers any skipped standard newline (`"\n"`, `"\r\n"` or `"\r"`).

When this method skips at least one char, it increments the `StateTag` by 1; otherwise, it does not change the `StateTag`.

This method may throw any of the I/O related exceptions detailed above.

```fsharp
member SkipUnicodeWhitespace: unit -> bool
```

Skips over any sequence of unicode whitespace chars (as identified by `System.Char.IsWhiteSpace`). Returns `true` if it skips at least one char, otherwise `false`.

This method registers any skipped unicode newline (`"\n"`, `"\r\n"`, `"\r"`, `"\u0085"`, `"\u000C"`, `"\u2028"` or `"\u2029"`).

Note

This method recognizes the form feed char `'\f'` (`'\u000C'`) as a Unicode whitespace character, but not as a newline character.

When this method skips at least one char, it increments the `StateTag` by 1; otherwise, it does not change the `StateTag`.

This method may throw any of the I/O related exceptions detailed above.

```fsharp
member SkipNewline: unit -> bool
```

Skips over a standard newline (`"\n"`, `"\r\n"` or `"\r"`). Returns `true` if a
newline is skipped, otherwise `false`.

When this method skips a newline, it also registers it.

When this method skips a newline, it increments the `StateTag` by 1, otherwise it does not change the `StateTag`.

This method may throw any of the I/O related exceptions detailed above.

```fsharp
member SkipUnicodeNewline: unit -> bool
```

Skips over a unicode newline (`"\n"`, `"\r\n"`, `"\r"`, `"\u0085"`, `"\u2028"`, or `"\u2029"`). Returns `true` if a
newline is skipped, otherwise `false`.

Note

This method does not recognize the form feed char `'\f'` (`'\u000C'`) as a newline character.

When this method skips a newline, it also registers it.

When this method skips a newline, it increments the `StateTag` by 1, otherwise it does not change the `StateTag`.

This method may throw any of the I/O related exceptions detailed above.

```fsharp
member SkipNewlineThenWhitespace:
    powerOf2TabStopDistance: int * allowFormFeed: bool -> int
```

Skips over a newline (`"\n"`, `"\r\n"` or `"\r"`) followed by any (possibly empty) sequence of whitespace chars (`' '`, `'\t'`, `'\r'`, `'\n'` and optionally `'\f'`).

If this method skips no chars because the next stream char is no newline char, it returns ‒1. Otherwise it returns the indentation of the
first line with non‐whitespace characters.

The *indentation* is calculated as follows:

-
Any newline char (`'\r'` or `'\n'`) or form feed char (`'\f'`) resets the *indentation* to 0.

-
Any space char (`' '`) increments the
*indentation* by 1.

-
Any tab char (`'\t'`) increments the *indentation* by
`powerOf2TabStopDistance` ‐ (*indentation* modulo `powerOf2TabStopDistance`).

The maximum indentation is 231 ‐ 1. If skipping a whitespace char would cause the indentation to overflow, the char is not
skipped and the method returns the indentation up to that char.

An `ArgumentOutOfRangeException` is thrown if `powerOf2TabStopDistance` is not a positive power of 2.

The value of the `allowFormFeed` argument determines whether this method accepts the form
feed char `'\f'` as a whitespace char.

This method registers all skipped standard newlines (`"\n"`, `"\r\n"` or `"\r"`).

When this method changes the stream position, it increments the `StateTag` by 1; otherwise, it does not change the `StateTag`.

This method may throw any of the I/O related exceptions detailed above.

```fsharp
member SkipRestOfLine: skipNewline: bool -> unit
```

Skips over any chars before the next newline (`"\n"`, `"\r\n"` or `"\r"`) or the end of the stream. If `skipNewline` is `true` and a newline is
present, the newline is also skipped.

When this method changes the stream position, it increments the `StateTag` by 1; otherwise, it does not change the `StateTag`.

This method may throw any of the I/O related exceptions detailed above.

```fsharp
member ReadRestOfLine: skipNewline: bool -> string
```

`ReadRestOfLine(skipNewline)` behaves like `SkipRestOfLine(skipNewline)`, except
that it returns a string with the skipped chars (without a newline).

```fsharp
member ReadCharOrNewline: unit -> char
```

Skips over any single char or standard newline (`"\n"`, `"\r\n"` or `"\r"`).

This method returns `'\n'` when it skips a newline. Otherwise, it returns the skipped char, except at the end of the stream, where
it returns the `EndOfStreamChar` (`'\uffff'`).

When this method skips a newline, it also registers it.

When this method skips a char or newline, it increments the `StateTag` by 1; otherwise, it does not change the `StateTag`.

This method may throw any of the I/O related exceptions detailed above.

```fsharp
member SkipCharsOrNewlines: maxCount: int -> int
```

Skips over up to `maxCount` chars. Returns the number of skipped chars.

The number of actually skipped chars is less than `maxCount` if the end of the stream is
reached after less than `maxCount` chars.

This method counts standard newlines (`"\n"`, `"\r\n"` or `"\r"`) as single chars. When this method skips a newline, it also registers it.

When this method changes the stream position, it increments the `StateTag` by 1; otherwise, it does not change the `StateTag`.

An `ArgumentOutOfRangeException` is thrown if `maxCount` is
negative. This method may also throw any of the I/O related exceptions detailed above.

```fsharp
member ReadCharsOrNewlines: maxCount: int * normalizeNewlines: bool -> string
```

Behaves like `SkipCharsOrNewlines(maxCount)`, except that it returns a string with the skipped
chars.

The `normalizeNewlines` parameter determines whether all newlines (`"\n"`, `"\r\n"` or `"\r"`) in the returned string are normalized to `'\n'` or whether they are preserved in the original form
they are encountered in the input.

```fsharp
member SkipCharsOrNewlinesWhile:
    predicate: (char -> bool) -> int
```

Skips over a sequence of chars that satisfy the `predicate` function. Stops at the first
char for which `predicate` returns `false`. Returns the number of skipped chars.

This method counts standard newlines (`"\n"`, `"\r\n"` or `"\r"`) as single chars and passes them to the predicate function as single `'\n'` chars. When
this method skips a newline, it also registers it.

When this method changes the stream position, it increments the `StateTag` by 1; otherwise, it does not change the `StateTag`.

Caution

The `predicate` function must not access the `CharStream` instance itself, because `SkipCharsOrNewlinesWhile` relies on `predicate` not having any
side‐effect on the internal state of the stream.

This method may throw any of the I/O related exceptions detailed above.

```fsharp
member SkipCharsOrNewlinesWhile:
    predicateForFirstChar: (char -> bool) * predicate: (char -> bool) -> int
```

Behaves like `SkipCharsOrNewlinesWhile(predicate)`,
except that the first char to be skipped must satisfy `predicateForFirstChar` instead of
`predicate`.

```fsharp
member SkipCharsOrNewlinesWhile:
    predicate: (char -> bool) * minCount: int * maxCount: int -> int
```

Skips over a sequence of up to `maxCount` chars that satisfy the `predicate` function, but backtracks to the start if it can only skip less than `minCount` chars. Returns the number of skipped chars.

This method counts standard newlines (`"\n"`, `"\r\n"` or `"\r"`) as single chars and passes them to the predicate function as single `'\n'` chars. When
this method skips a newline, it also registers it.

An `ArgumentOutOfRangeException` is thrown if `maxCount` is
negative. This method may also throw any of the I/O related exceptions detailed above.

Caution

The `predicate` function must not access the `CharStream` instance itself, because `SkipCharsOrNewlinesWhile` relies on `predicate` not having any
side‐effect on the internal state of the stream.

```fsharp
member SkipCharsOrNewlinesWhile:
    predicateForFirstChar: (char -> bool) * predicate: (char -> bool)
  * minCount: int * maxCount: int -> int
```

Behaves like `SkipCharsOrNewlinesWhile(predicate, nMin, nMax)`, except that the first char to
be skipped must satisfy `predicateForFirstChar` instead of `predicate`.

```fsharp
member ReadCharsOrNewlinesWhile:
    predicate: (char -> bool)
  * normalizeNewlines: bool -> string
```

Behaves like `SkipCharsOrNewlinesWhile(predicate)`,
except that it returns a string with the skipped chars.

The `normalizeNewlines` parameter determines whether all newlines (`"\n"`, `"\r\n"` or `"\r"`) in the returned string are normalized to `'\n'` or whether they are preserved in the original form
they are encountered in the input.

```fsharp
member ReadCharsOrNewlinesWhile:
    predicateForFirstChar: (char -> bool) * predicate: (char -> bool)
  * normalizeNewlines: bool -> string
```

Behaves like `ReadCharsOrNewlinesWhile(predicate, normalizeNewlines)`, except that the first char to be skipped must satisfy `predicateForFirstChar` instead of `predicate`.

```fsharp
member ReadCharsOrNewlinesWhile:
    predicate: (char -> bool)
  * minCount: int * maxCount: int * normalizeNewlines: bool -> string
```

Behaves like `SkipCharsOrNewlinesWhile(predicate, minCount, maxCount)`, except that it
returns a string with the skipped chars.

The `normalizeNewlines` parameter determines whether all newlines (`"\n"`, `"\r\n"` or `"\r"`) in the returned string are normalized to `'\n'` or whether they are preserved in the original form
they are encountered in the input.

```fsharp
member ReadCharsOrNewlinesWhile:
    predicateForFirstChar: (char -> bool) * predicate: (char -> bool)
  * minCount: int * maxCount: int * normalizeNewlines: bool -> string
```

Behaves like `ReadCharsOrNewlinesWhile(predicate, minCount, maxCount, normalizeNewlines)`, except that the first char to be skipped must satisfy `predicateForFirstChar` instead of `predicate`.

```fsharp
member SkipCharsOrNewlinesUntilString:
    str: string * maxCount: int
  * foundString: out<bool> -> int
```

Skips over all stream chars before the first occurrence of the specified string or the end of the stream, but not over more than `maxCount` chars. Assigns `true` to the
output parameter if the string is found, otherwise `false`.

This method registers skipped newlines (`"\n"`, `"\r\n"` or `"\r"`) and counts them as single chars. However, no newline normalization takes
place when the argument string `str` is matched with the stream chars. Hence, `str` should either contain no newlines or only in the form they occur in the stream. If `str` starts with `'\n'`, then `SkipCharsOrNewlinesUntilString` will not find occurences of `str`
in the stream that start in the middle of an `"\r\n"` newline.

When this method changes the stream position, it increments the `StateTag` by 1; otherwise, it does not change the `StateTag`.

This method throws

-
an `ArgumentException`, if the string argument is empty, and

-
an `ArgumentOutRangeException`, if `nMax` is negative.

It may also throw any of the I/O related exceptions detailed above.

```fsharp
member SkipCharsOrNewlinesUntilString:
    str: string * maxCount: int * normalizeNewlines: bool
  * skippedCharsIfStringFoundOtherwiseNull: out<string> -> int
```

Behaves like `SkipCharsOrNewlinesUntilString(str, maxCount, outBool)`, except that its output
parameter is a string instead of a boolean. If `str` is found, a string with the skipped
chars is assigned to this output parameter; otherwise, `null` is assigned to the output
parameter.

The `normalizeNewlines` parameter determines whether all newlines (`"\n"`, `"\r\n"` or `"\r"`) in the output string are normalized to `'\n'` or are preserved in the original form they are
encountered in the input.

```fsharp
member SkipCharsOrNewlinesUntilCaseFoldedString:
    caseFoldedString: string * maxCount: int
  * foundString: out<bool> -> int
```

Behaves like `SkipCharsOrNewlinesUntilString(caseFoldedString, maxCount, foundString)`, except that the chars in the stream are case‐folded before they are compared with `caseFoldedChars`.

Note

While the chars in the `CharStream` are case‐folded before they are matched, the chars
in the string argument `caseFoldedString` are assumed to already be case‐folded (e.g.
with the help of `FParsec.Text.FoldCase`). Please also see the above remarks on case‐insensitive matching.

```fsharp
member SkipCharsOrNewlinesUntilCaseFoldedString:
    caseFoldedString: string * maxCount: int * normalizeNewlines: bool
  * skippedCharsIfStringFoundOtherwiseNull: out<string> -> int
```

Behaves like `SkipCharsOrNewlinesUntilString(caseFoldedString, maxCount,` `normalizeNewlines, skippedCharsIfStringFoundOtherwiseNull)`, except that the chars in the stream are case‐folded before they are compared with `caseFoldedChars`.

Note

While the chars in the stream are case‐folded before they are matched, the chars in the string argument `caseFoldedString` are assumed to already be case‐folded (e.g. with the help of `FParsec.Text.FoldCase`). Please also see the above remarks on case‐insensitive matching.

## 6.11.2 CharStream

Provides read‐access to a sequence of UTF‐16 chars.

### 6.11.2.1 Interface

```fsharp
[<Sealed>]
type CharStream<'TUserState> =
  inherit CharStream

  // has the same constructors as CharStream

  member UserState: 'TUserState with get, set

  member State: CharStreamState<'TUserState>

  member BacktrackTo: CharStreamState<'TUserState> -> unit

  member ReadFrom:
      stateWhereStringBegins: CharStreamState<'TUserState>
    * normalizeNewlines: bool
   -> string

  member CreateSubstream<'TSubStreamUserState>:
      stateWhereSubstreamBegins: CharStreamState<'TUserState>
   -> CharStream<'TSubStreamUserState>
```

### 6.11.2.2 Remarks

The `CharStream<'TUserState>` class adds a user definable state component to its base class `CharStream`.

The user state is accessible through the property `UserState`. It has the type `'TUserState`.

You can retrieve a snapshot of the complete stream state, including the user state, from the `State` property. The value returned from the `State` property has the type `CharStreamState<'TUserState>`. You can pass a `CharStreamState` value to the `BacktrackTo` method in order to restore a previous state of the `CharStream`.

Important

`'TUserState` must be an immutable type or at least be treated as an immutable type if
you want `BacktrackTo` to completely
restore old values of the user state. Hence, when you need to change the user state, you should set a new `'TUserState` value to the `UserState` property of the `CharStream` instance, *not* mutate the existing `'TUserState` value.

### 6.11.2.3 Members

```fsharp
member UserState: 'TUserState with get, set
```

The current user state value.

Setting the `UserState` value increments the `StateTag` by 1, independent of whether the new value is different
from the previous one.

```fsharp
member State: CharStreamState<'TUserState>
```

Returns a snapshot of the current `StateTag`,
`Index`, `Line`, `LineBegin`, `Name`,
and `UserState` values in the form of an
immutable `CharStreamState` value.

```fsharp
member BacktrackTo: CharStreamState<'TUserState> -> unit
```

Restores the stream to the state represented by the given `CharStreamState` value.

For example:

```fsharp
fun (stream: CharStream<'u>) ->
    let state = stream.State
    // ... (do something with stream that might change the state)
    stream.BacktrackTo(state) // restores stream to previous state
    // ...
```

This method throws an `ArgumentException` if the `CharStreamState` instance is zero‐initialized (i.e. constructed with the default value type constructor). It
may also throw any of the I/O related exceptions detailed above.

Note

You may only pass `CharStreamState` values that were
retrieved from the `CharStream` instance on which you’re
calling `BacktrackTo`. Passing a `CharStreamState` value that was created for another `CharStream` instance triggers an assert exception in debug builds and will otherwise lead to undefined
behaviour.

```fsharp
member ReadFrom:
    stateWhereStringBegins: CharStreamState<'TUserState>
  * normalizeNewlines: bool
 -> string
```

Returns a string with the chars between the index of the `stateWhereStringBegins`
(inclusive) and the current `Index` of the stream
(exclusive).

The `normalizeNewlines` parameter determines whether all newlines (`"\n"`, `"\r\n"` or `"\r"`) in the returned string are normalized to `'\n'` or whether they are preserved in the original form
they are encountered in the input. (If `stateWhereStringBegins.Line` equals the current `Line`, this method will never normalize any newlines in the returned
string.)

This method trows

-
an `ArgumentOutOfRangeException`, if `Index < GetIndex(stateWhereStringBegins)`, and

-
an `ArgumentException`, if the `CharStreamState` instance is zero‐initialized (i.e. constructed with the default value type constructor).

It may also throw any of the I/O related exceptions detailed above.

Note

You may only pass `CharStreamState` values that were
retrieved from the `CharStream` instance on which you’re
calling `ReadFrom`. Passing a `CharStreamState` value that was created for another `CharStream` instance triggers an assert exception in debug builds and will otherwise lead to undefined
behaviour.

```fsharp
member CreateSubstream<'TSubStreamUserState>:
    stateWhereSubstreamBegins: CharStreamState<'TUserState>
 -> CharStream<'TSubStreamUserState>
```

Creates a new `CharStream<'TUserState>` instance with the stream chars between the index of the `stateWhereSubstreamBegins` (inclusive) and the current `Index` of the stream (exclusive).

The state of the substream is initialized to `stateWhereSubstreamBegin`, so that the
stream and the substream will report the same position (`Index`, `Line`, `LineBegin` and `Name`) for corresponding chars. However, the beginning and end will
normally differ between stream and substream, in particular the `IndexOfFirstChar` and `IndexOfLastCharPlus1` values will normally differ between stream and substream.

An example:

```fsharp
open FParsec
open FParsec.Primitives
open FParsec.CharParsers
open FParsec.Error

let embeddedBlock (beginDelim: string) (endDelim: string) : Parser<_,_> =
  let expectedEmbeddedBlock = expected "embedded block"
  fun stream ->
    if stream.Skip(beginDelim) then
      let stateAtBegin = stream.State
      let mutable foundString = false
      let maxChars = System.Int32.MaxValue
      stream.SkipCharsOrNewlinesUntilString(endDelim, maxChars, &foundString)
      |> ignore
      if foundString then
        // create substream with content between beginDelim and endDelim
        use substream = stream.CreateSubstream<unit>(stateAtBegin)
        // here we would normally work with the substream,
        // in this example we will just extract the string content
        let str = substream.ReadCharsOrNewlines(System.Int32.MaxValue, true)
        Reply(str)
      else
        Reply(Error, expectedString endDelim)
    else
      Reply(Error, expectedEmbeddedBlock)
```

```fsharp
> run (embeddedBlock "/*" "*/") "/*substream content*/";;
val it : ParserResult<string,unit> = Success: "substream content"
```

Note

This note does not apply to the Low‐Trust version of FParsec.

If you create a substream for a `CharStream` instance with
more than one block, the content of the substream needs to be copied. Thus, you can minimize the overhead associated with creating a
substream by ensuring that the `CharStream` has only one
block, either by choosing a sufficiently large `blockSize`, or by creating the `CharStream` from a string or char buffer.

You may use a stream and its substreams concurrently. However, notice the following warning:

Caution

This note does not apply to the Low‐Trust version of FParsec.

You may not dispose a stream before all of its substreams are disposed. Disposing a stream before all its substreams are disposed
triggers an assert exception in debug builds and otherwise lead to undefined behaviour.

This method trows

-
an `ArgumentOutOfRangeException`, if `Index < GetIndex(stateWhereSubstreamBegins)`,
and

-
an `ArgumentException`, if the `CharStreamState` instance is zero‐initialized (i.e. constructed with the default value type constructor).

It may also throw any of the I/O related exceptions detailed above.

Note

You may only pass `CharStreamState` values that were
retrieved from the `CharStream` instance on which you’re
calling `CreateSubstream`. Passing a `CharStreamState` value that was created for another `CharStream` instance triggers an assert exception in debug builds and will
otherwise lead to undefined behaviour.

## 6.11.3 CharStreamIndexToken

An opaque representation of a `CharStream` char index.

```fsharp
type CharStreamIndexToken = struct
    member GetIndex: CharStream -> int64
end
```

`CharStream` methods can handle `CharStreamIndexToken` values more efficiently than integer char indices.

You can retrieve `CharStreamIndexToken` values from the `CharStream.IndexToken` and `CharStreamState<_>.IndexToken` properties.

You can get the char index corresponding to a given `CharStreamIndexToken` value by calling
its `GetIndex` method with the `CharStream` instance from which the token was retrieved.

Zero‐initialized `CharStreamIndexToken` values constructed with the default value type
constructor are *not* valid and trying to call a `CharStream`
method with such an instance will trigger an exception.

Note

A `CharStreamIndexToken` instance *may only be used together with the `CharSteam` instance it was created for*.

```fsharp
member GetIndex: CharStream -> int64
```

Returns the stream index represented by the `CharStreamIndexToken` instance.

The `CharStream` instance passed as the argument must be the
`CharStream` instance from which the `CharStreamIndexToken` was retrieved. Passing a different `CharStream` instance triggers an assert exception in debug builds and will otherwise lead to undefined
behaviour.

An `InvalidOperationException` is thrown if the `CharStreamIndexToken` value is zero‐initialized (i.e. constructed with the default value type constructor).

## 6.11.4 CharStreamState

An immutable value type representation of the state of a `CharStream`.

```fsharp
type CharStreamState<'TUserState> = struct
    member Tag: int64
    member IndexToken: CharStreamIndexToken
    member Line: int64
    member LineBegin: int64
    member Name: string
    member UserState: 'TUserState

    member GetIndex:    CharStream<'TUserState> -> int64
    member GetPosition: CharStream<'TUserState> -> Position
end
```

You can retrieve `CharStreamState` values from the `CharStream<_>.State` property. By passing a `CharStreamState` value to the `BacktrackTo` method of a `CharStream<_>` instance, you can restore the stream to the state
represented by the `CharStreamState` value.

Zero‐initialized `CharStreamState` values constructed with the default value type constructor
are *not* valid and trying to call a `CharStream` method with
such an instance will trigger an exception.

Note

A `CharStreamState` instance *may only be used together with the `CharSteam` instance it was created for*.

```fsharp
member GetIndex: CharStream<'TUserState> -> int64
```

`state.GetIndex(stream)` is an optimized implementation of `state.IndexToken.GetIndex(stream)`.

The `CharStream<'TUserState>` instance passed as the argument must be the `CharStream` instance from which the `CharStreamState` was retrieved. Passing a different `CharStream` instance triggers an assert exception in debug builds and will otherwise lead to undefined
behaviour.

An `InvalidOperationException` is thrown if the `CharStreamState` instance is zero‐initialized (i.e. constructed with the default value type constructor).

```fsharp
member GetPosition: CharStream<'TUserState> -> Position
```

`state.GetPosition(stream)` is an optimized implementation of `new Position(state.Name, state.GetIndex(stream), state.Line, state.Column)`.

The `CharStream<'TUserState>` instance passed as the argument must be the `CharStream` instance from which the `CharStreamState` was retrieved. Passing a different `CharStream` instance triggers an assert exception in debug builds and will otherwise lead to undefined
behaviour.

An `InvalidOperationException` is thrown if the `CharStreamState` instance is zero‐initialized (i.e. constructed with the default value type constructor).

## 6.11.5 TwoChars

An immutable value type representation of two chars:

```fsharp
type TwoChars = struct
    new: char0: char * char1: char -> TwoChars
    val Char0: char
    val Char1: char
end
```

Footnotes:

| [1] | The detection of invalid byte sequences by the .NET decoders is not entirely reliable. For example, `System.Text.UnicodeEncoding` (UTF‐16) has an alignment related bug in .NET versions prior to 4.0 that sometimes leads to invalid surrogate pairs not being detected. The implementations of more complicated encodings, like GB18030, ISO‐2022 and ISCII, also have several issues with regard to the detection of invalid input data. |
| --- | --- |

# 6.5 FParsec.StaticMapping

This module defines functions for creating optimized mapping functions between keys and values.

This module is not available in the Low‐Trust version of FParsec.

## 6.5.1 Interface

```fsharp
// FParsec.dll

namespace FParsec

type Range = struct
  new: min: int * max: int -> Range

  val Min: int
  val Max: int
end

module StaticMapping =

  val createStaticCharIndicatorFunction:
          invert: bool -> charsInSet: seq<char>   -> (char -> bool)

  val createStaticCharRangeIndicatorFunction:
          invert: bool -> rangesInSet: seq<Range> -> (char -> bool)

  val createStaticIntIndicatorFunction:
          invert: bool -> valuesInSet: seq<int>   -> (int -> bool)

  val createStaticIntRangeIndicatorFunction:
          invert: bool -> rangesInSet: seq<Range> -> (int -> bool)


  val createStaticIntMapping:
          defaultValue: 'T -> keyValues: seq<int*'T>   -> (int -> 'T)

  val createStaticIntRangeMapping:
          defaultValue: 'T -> keyValues: seq<Range*'T> -> (int -> 'T)


  val createStaticStringMapping:
          defaultValue: 'T -> keyValues: seq<string*'T> -> (string -> 'T)
```

## 6.5.2 Remarks

The functions in the `StaticMapping` module use runtime code generation via `System.Reflection.Emit` to create optimized mapping functions between keys and values.

Note

Runtime code generation is relatively expensive, so the functions in this module should only be used for optimizing static mappings that are
potentially called a (very) large number of times.

Note

The code generated for the optimized mapping functions will occupy memory until the associated AppDomain is unloaded.

The performance of the generated functions depends a lot on the individual key‐value mapping and the application‐specific call pattern. Ignoring
the overhead of the function call, the generated mapping functions should generally be as fast as an equivalent statically compiled
switch‐statement in C# or F#. In certain cases they will even be faster.

The code size of the generated functions increases about linearly with the number of key ranges (i.e. continuous sequences of keys with the same
value). Hence, you should only use the `StaticMapping` module for small mappings. If you try
to turn arbitrarily large key‐value mappings into static mapping functions, you’ll likely hit upon certain implementation limitations (of this
module’s code, of `Reflection.Emit` or of the
CLR’s JIT).

If the conditional compilation symbol `DEBUG_STATIC_MAPPING` is defined when compiling FParsec, the generated
mapping functions will compute each result with two different methods and check the results against each other. Of course, this means that they
will take more than twice the time than without the `DEBUG_STATIC_MAPPING` symbol and will also consume more memory. In Debug builds of FParsec `DEBUG_STATIC_MAPPING` is switched on by default, since the `StaticMapping` module is still relatively new.

Note

Measuring and comparing the performance of the generated mapping functions only makes sense in Release builds.

## 6.5.3 Members

```fsharp
type Range
```

Represents an immutable range between the integer values `Min` and `Max` (inclusive).

```fsharp
type Range = struct
  new: min: int * max: int -> Range

  val Min: int
  val Max: int
end
```

The `Min` value must not be larger than the `Max` value. In a Debug build this condition is checked by an assert‐check in the `Range` constructor.

```fsharp
val createStaticCharIndicatorFunction:
        invert: bool -> charsInSet: seq<char> -> (char -> bool)
```

Creates an optimized indicator function for the chars specified by the `charsInSet`
sequence.

If `invert` is `false` (`true`), the returned indicator function will return `true` (`false`) if and only if it is called with a char contained
in `charsInSet`.

`charsInSet` may contain duplicate char values.

Internally, this function collects continuous ranges of chars into `Range` values and then uses the same compilation strategy as `createStaticCharRangeIndicatorFunction`.

Please also see the remarks at the beginning of this section.

```fsharp
val createStaticCharRangeIndicatorFunction:
        invert: bool -> rangesInSet: seq<Range> -> (char -> bool)
```

Creates an optimized indicator function for the chars in the ranges specified by the `rangesInSet` sequence.

If `invert` is `false` (`true`), the returned indicator function will return `true` (`false`) if and only if it is called with a char contained
in at least one of the ranges of `rangesInSet`.

`rangesInSet` may contain overlapping or duplicate ranges. However, the ranges must not
contain values less than `0` or greater than `0xffff` (the minimum and maximum UTF‐16 char values), otherwise an `ArgumentException` is
thrown.

Please also see the remarks at the beginning of this section.

```fsharp
val createStaticIntIndicatorFunction:
        invert: bool -> valuesInSet: seq<int> -> (int -> bool)
```

Creates an optimized indicator function for the integers specified by the `valuesInSet`
sequence.

If `invert` is `false` (`true`), the returned indicator function will return `true` (`false`) if and only if it is called with an integer
contained in `valuesInSet`.

`valuesInSet` may contain duplicate integer values.

Internally, this function collects continues ranges of integer into `Range` values and then uses the same compilation strategy as `createStaticIntRangeIndicatorFunction`.

Please also see the remarks at the beginning of this section.

```fsharp
val createStaticIntRangeIndicatorFunction:
        invert: bool -> rangesInSet: seq<Range> -> (int -> bool)
```

Creates an optimized indicator function for the integers in the ranges specified by the `rangesInSet` sequence.

If `invert` is `false` (`true`), the returned indicator function will return `true` (`false`) if and only if it is called with an `int` contained in at least one of the ranges of `rangesInSet`.

`rangesInSet` may contain overlapping or duplicate ranges.

Please also see the remarks at the beginning of this section.

```fsharp
val createStaticIntMapping:
        defaultValue: 'T -> keyValues: seq<int*'T> -> (int -> 'T)
```

Creates an optimized mapping function that maps integer keys to values.

The `keyValues` sequence specifies the key‐value pairs for the mapping. All keys not
specified in `keyValues` are mapped to `defaultValue`.

This function throws an `ArgumentException` if `keyValues` contains a duplicate key.

Internally, this function collects continues ranges of integer keys with equal values[1] into `Range` values and
then uses the same compilation strategy as `createStaticIntRangeMapping`.

Please also see the remarks at the beginning of this section.

```fsharp
val createStaticIntRangeMapping:
        defaultValue: 'T -> keyValues: seq<Range*'T> -> (int -> 'T)
```

Creates an optimized mapping function that maps integer key ranges to values.

The `keyValues` sequence specifies the range‐value pairs for the mapping. All keys not
contained in one of the ranges in `keyValues` are mapped to `defaultValue`.

This function throws an `ArgumentException` if `keyValues` contains an overlapping or
duplicate key range.

Please also see the remarks at the beginning of this section.

```fsharp
val createStaticStringMapping:
        defaultValue: 'T -> keyValues: seq<string*'T> -> (string -> 'T)
```

Creates an optimized mapping function that maps string keys to values.

The `keyValues` sequence specifies the key‐value pairs for the mapping. All keys not
specified in `keyValues` are mapped to `defaultValue`. A `null` key is not supported.

`createStaticStringMapping` throws an `ArgumentException` if `keyValues` contains a duplicate key or a `null` key. If the generated mapping function is called with a `null` string, it throws a `NullReferenceException`.

Note

The compilation strategy employed by `createStaticStringMapping` does not handle all
mappings equally well. It is optimized for mapping a relatively small set of string symbols to constants. If you want to use `createStaticStringMapping` to optimize a frequently used mapping in your program, you should
test how well `createStaticStringMapping` handles your situation (in a Release build!)
and see whether the performance is worth the compilation costs and the additional code dependency.

Please also see the remarks at the beginning of this section.

Footnotes:

| [1] | In the case of a reference type the values are only compared for reference‐equality. In the case of a value type the values are only compared if the type implements `System.IEquality<_>` or is an `int` enum type. |
| --- | --- |

# 6.12 FParsec.Text

## 6.12.1 Interface

```fsharp
// FParsecCS.dll

namespace FParsec

type Text =
    static member CountTextElements: string -> int
    static member FoldCase: char -> char
    static member FoldCase: string -> string
    static member IsWhitespace: char -> bool
    static member NormalizeNewlines: string -> string
```

## 6.12.2 Members

```fsharp
static member CountTextElements: string -> int
```

`FParsec.Text.CountTextElements(str)` is a faster
implementation of `System.Globalization.StringInfo(str).LengthInTextElements`.

```fsharp
static member FoldCase: char -> char
```

`FParsec.Text.FoldCase(chr)`
is an optimized implementation of `FParsec.Text.FoldCase(string chr)`.

```fsharp
static member FoldCase: string -> string
```

Returns a case‐folded copy of the string argument. All chars are mapped using the (non‐Turkic) 1‐to‐1 case folding mappings (v. 8.0.0) for Unicode code points in the Basic
Multilingual Plane, i.e. code points below 0x10000. If the case‐folded string equals the argument string, the original argument is returned
(to preserve its reference identity). If the argument is `null`, `null` is returned.

```fsharp
static member IsWhitespace: char -> bool
```

`FParsec.Text.IsWhitespace(chr)` is a faster
implementation of `System.Char.IsWhiteSpace(chr)`.

In the `LOW_TRUST`‐version of FParsec this method simply forwards all calls to `System.Char.IsWhiteSpace(chr)`.

```fsharp
static member NormalizeNewlines: string -> string
```

Returns the passed string with all occurrences of `"\r\n"` and `"\r"` replaced by `"\n"`. If the normalized string equals the
argument string, the original argument is returned (to preserve its reference identity). If the argument is `null`, `null` is returned.
