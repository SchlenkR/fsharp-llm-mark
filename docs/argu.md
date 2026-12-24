# Argu 6.2.5

Source: https://github.com/fsprojects/Argu at 6.2.5. License: MIT License, Argu contributors.

## Guide

```fsharp
// This block of code is omitted in the generated HTML documentation. Use
// it to define helpers that you do not want to show in the documentation.
#r "Argu.dll"

open Argu

type Args =
    | Working_Directory of path: string
    | Listener of host: string * port: int
    | Log_Level of level: int
    | Detach
with
    interface IArgParserTemplate with
        member _.Usage =
            "(see the Tutorial for how this should be written)"
```

# Introduction

Argu (pronounced "Argue") is a declarative CLI argument parser for F# console applications.
It allows modelling the command-line syntax using discriminated unions,
which the library converts into a working parser using reflection.

Argu is a mature library that comes with many features

  * Declarative: easily model your syntax definitions using F# unions.
  * Convenient: automatic derivation of CLI syntax and documentation.
  * Customizable: control most aspects of your parser behaviour.
  * Subcommands: use contextual syntax with nested argument schemata.

It can be installed using <a href="https://nuget.org/packages/Argu">NuGet</a>.

## Basic Concepts

The library is based on the simple observation that
configuration parameters can be naturally described using discriminated unions.
For instance:

```fsharp
type Arguments =
    | Working_Directory of path: string
    | Listener of host: string * port: int
    | Log_Level of level: int
    | Detach
```

Argu takes such discriminated unions and generates
a corresponding argument parsing scheme.
For example, a parser generated from the above template would
take the following command line input

    [lang=bash]
    --working-directory /var/run --listener localhost 8080 --detach

and parse it into the list

```fsharp
[ Working_Directory "/var/run"; Listener("localhost", 8080); Detach ]
```

Argu is also capable of reading the `AppSettings` section
of an application's configuration file:

    [lang=xml]
    <appSettings>
        <add key="working directory" value="C:\temp" />
        <add key="listener" value="192.168.0.3, 2675" />
        <add key="log level" value="3" />
        <add key="detach" value="true" />
    </appSettings>

Furthermore, you can parse environment variables, by supplying the an `EnvironmentVariableReader` to the `Parse` call:

```fsharp
let argv = [| "--log-level"; "3" |]
let reader = EnvironmentVariableConfigurationReader() :> IConfigurationReader
let parser = ArgumentParser.Create<Args>(programName = "rutta")
// pass the reader to the Parse call
let results = parser.Parse(argv, configurationReader = reader)
```

## Who uses Argu?

  * [MBrace](http://m-brace.net/)

  * [FAKE](http://fsharp.github.io/FAKE/)

  * [Paket](http://fsprojects.github.io/Paket/)

  * [Logary](https://logary.tech)

  * [Equinox + Propulsion](https://github.com/jet/Equinox)

## Documentation

  * [Tutorial](tutorial.html) A short walkthrough of Argu features.

  * [API Reference](reference/index.html) contains automatically generated documentation for all types,
    modules and functions in the library.

## Contributing and copyright

The project is hosted on [GitHub][gh] where you can [report issues][issues], fork
the project and submit pull requests.

The library is available under the MIT License.
For more information see the [License file][license] in the GitHub repository.

  [gh]: https://github.com/fsprojects/Argu
  [issues]: https://github.com/fsprojects/Argu/issues
  [license]: https://github.com/fsprojects/Argu/blob/master/LICENSE.md

```fsharp
// This block of code is omitted in the generated HTML documentation. Use
// it to define helpers that you do not want to show in the documentation.
#r "Argu.dll"

open System
```

# Tutorial

## Introduction

The library is based on the simple observation that
configuration parameters can be naturally described using discriminated unions.
For instance:

```fsharp
type Arguments =
    | Working_Directory of path: string
    | Listener of host: string * port: int
    | Log_Level of level: int
    | Detach
```

Argu takes such discriminated unions and generates
a corresponding argument parsing scheme.
For example, a parser generated from the above template would
take the following command line input

    [lang=bash]
    --working-directory /var/run --listener localhost 8080 --detach

and parse it into the list

```fsharp
[ Working_Directory "/var/run" ; Listener("localhost", 8080) ; Detach ]
```

Argu is also capable of reading the `AppSettings` section
of an application's configuration file:

    [lang=xml]
    <appSettings>
        <add key="working directory" value="C:\temp" />
        <add key="listener" value="192.168.0.3, 2675" />
        <add key="log level" value="3" />
        <add key="detach" value="true" />
    </appSettings>

Both XML configuration and command line arguments can be parsed
at the same time. By default, command line parameters override
their corresponding XML configuration.

## Basic Usage

A minimal parser based on the above example can be created as follows:

```fsharp
open Argu

type CliArguments =
    | Working_Directory of path: string
    | Listener of host: string * port: int
    | Data of base64: byte[]
    | Port of tcp_port: int
    | Log_Level of level: int
    | Detach

    interface IArgParserTemplate with
        member s.Usage =
            match s with
            | Working_Directory _ -> "specify a working directory."
            | Listener _ -> "specify a listener (hostname : port)."
            | Data _ -> "binary data in base64 encoding."
            | Port _ -> "specify a primary port."
            | Log_Level _ -> "set the log level."
            | Detach -> "detach daemon from console."
```

We extract the argument parser from the template using the following command:

```fsharp
let parser = ArgumentParser.Create<CliArguments>(programName = "gadget.exe")
```

We can get the automatically generated usage string by typing

```fsharp
let usage = parser.PrintUsage()
```

giving

    [lang=bash]
    USAGE: gadget.exe [--help] [--working-directory <path>] [--listener <host> <port>] [--data <base64>]
                      [--port <tcp port>] [--log-level <level>] [--detach]

    OPTIONS:

        --working-directory <path>
                              specify a working directory.
        --listener <host> <port>
                              specify a listener (hostname : port).
        --data <base64>       binary data in base64 encoding.
        --port <tcp port>     specify a primary port.
        --log-level <level>   set the log level.
        --detach              detach daemon from console.
        --help                display this list of options.

To parse a command line input:

```fsharp
let results = parser.Parse [| "--detach"; "--listener"; "localhost" ; "8080" |]
```

which gives

```fsharp
let all = results.GetAllResults() // [ Detach; Listener ("localhost", 8080) ]
```

## Querying Parameters

While getting a single list of all parsed results might be useful for some cases,
it is more likely that you need to query the results for specific parameters:

```fsharp
let detach = results.Contains Detach
let listener = results.GetResults Listener
```

The following methods return the last observed result for given argument case

```fsharp
let dataOpt = results.TryGetResult Data
let logLevel = results.GetResult(Log_Level, defaultValue = 0)
```

Querying using quotations enables a simple and type safe way
to deconstruct parse results into their constituent values.

## Customization

The parsing behaviour of the configuration parameters
can be customized by fixing attributes to the union cases:

```fsharp
type Argument =
    | [<Mandatory>] Cache_Path of path: string
    | [<NoCommandLine>] Connection_String of conn: string
    | [<Unique>] Listener of host: string * port: int
    | [<EqualsAssignment>] Assignment of value: string
    | [<EqualsAssignmentOrSpaced>] AssignmentOrSpace of value: string
    | [<AltCommandLine("-p")>] Primary_Port of tcp_port: int
```

In this case,

  * [`Mandatory`](reference/argu-arguattributes-mandatoryattribute.html): parser will fail if no configuration for this parameter is given.

  * [`NoCommandLine`](reference/argu-arguattributes-nocommandlineattribute.html): restricts this parameter to the AppSettings section.

  * [`AltCommandLine`](reference/argu-arguattributes-altcommandlineattribute.html): specifies an alternative command line switch.

  * [`EqualsAssignment`](reference/argu-arguattributes-equalsassignmentattribute.html) : enforces `--assignment=value` and `--assignment key=value` CLI syntax.

  * [`EqualsAssignmentOrSpaced`](reference/argu-arguattributes-equalsassignmentorspacedattribute.html) : enforces `--assignment=value` and `--assignment value` CLI syntax.

  * [`Unique`](reference/argu-arguattributes-uniqueattribute.html) : parser will fail if CLI provides this argument more than once.

Many more attributes are also available, such as

  * [`First`](reference/argu-arguattributes-firstattribute.html): Argument can only be placed at the beginning of the command line.

  * [`Hidden`](reference/argu-arguattributes-hiddenattribute.html): do not display in the help usage string.

  * [`CustomAppSettings`](reference/argu-arguattributes-customappsettingsattribute.html): sets a custom key name for AppSettings.

  * [`CustomAssignment`](reference/argu-arguattributes-customassignmentattribute.html): works like EqualsAssignment but with a custom separator string.

Please see the [API Reference](http://fsprojects.github.io/Argu/reference/argu-arguattributes.html)
for a complete list of all attributes provided by Argu.

## Supported Primitives

Arguments can specify the following primitives as parameters:

  * `bool`, `byte` and `sbyte`.
  * `int`, `int16` and `int64`.
  * `uint`, `uint16` and `uint64`.
  * `char`, `string` and `guid`.
  * `float`, `double` and `decimal`.
  * `System.Numerics.BigInt`.
  * `byte[]`, which accepts base64 representations.

## Optional and List parameters

Additionally, it is possible to specify argument parameters that are either optional or lists:

```fsharp
type VariadicParameters =
    | [<EqualsAssignment>] Enable_Logging of path: string option
    | Tcp_Ports of port: int list
```

which results in the following syntax:

    [lang=console]
    USAGE: gadget.exe [--help] [--enable-logging[=<path>]] [--tcp-ports [<port>...]]

    OPTIONS:

        --enable-logging[=<path>]  enable logging for the process; optionally path to the logfile can be specified.
        --tcp-ports [<port>...]    specify a list of TCP ports for the process.
        --help                     display this list of options.

Note that arguments that use optional or list must have precisely one parameter.

## Enumeration parameters

Argu can also accept enumerations as parameters:

```fsharp
type MyEnum =
    | First  = 1
    | Second = 2
    | Third  = 3

type EnumArguments =
    | Get_Enum of MyEnum
```

which results in the syntax

    [lang=console]
    USAGE: gadget.exe [--help] [--get-enum <first|second|third>]

    OPTIONS:

        --get-enum <first|second|third>
                              specify either of 'first', 'second' or 'third'.
        --help                display this list of options.

Note that it is possible to specify F# unions instead of enumerations in this context,
provided that these do not specify any parameters in any of their cases.

## Main commands

Arguments carrying the [MainCommand](reference/argu-arguattributes-maincommandattribute.html)
attribute can be used to specify the main set of arguments for the CLI.
These arguments can be passed without the need to specify a switch identifier.

```fsharp
type WGetArguments =
    | Quiet
    | No_Check_Certificate
    | [<MainCommand; ExactlyOnce; Last>] Urls of url: string list
```

which generates the syntax

    [lang=console]
    USAGE: wget [--help] [--quiet] [--no-check-certificate] <url>...

    URLS:

        <url>...              List of urls to download from.

    OPTIONS:

        --quiet               Turn off Wget's output.
        --no-check-certificate
                              Don't check the server certificate.
        --help                display this list of options.

## SubCommands

As of Argu 3.0, it is possible to provide nested, contextual parsing.
For example, consider this mock git CLI syntax:

```fsharp
[<CliPrefix(CliPrefix.Dash)>]
type CleanArgs =
    | D
    | F
    | X

    interface IArgParserTemplate with
        member this.Usage =
            match this with
            | D -> "Remove untracked directories in addition to untracked files"
            | F -> "Git clean will refuse to delete files or directories unless given -f."
            | X -> "Remove only files ignored by Git."
```

```fsharp
and CommitArgs =
    | Amend
    | [<AltCommandLine("-p")>] Patch
    | [<AltCommandLine("-m")>] Message of msg: string

    interface IArgParserTemplate with
        member this.Usage =
            match this with
            | Amend -> "Replace the tip of the current branch by creating a new commit."
            | Patch -> "Use the interactive patch selection interface to chose which changes to commit."
            | Message _ -> "Use the given <msg> as the commit message. "
```

```fsharp
and GitArgs =
    | Version
    | [<AltCommandLine("-v")>] Verbose
    | [<CliPrefix(CliPrefix.None)>] Clean of ParseResults<CleanArgs>
    | [<CliPrefix(CliPrefix.None)>] Commit of ParseResults<CommitArgs>

    interface IArgParserTemplate with
        member this.Usage =
            match this with
            | Version -> "Prints the Git suite version that the git program came from."
            | Verbose -> "Print a lot of output to stdout."
            | Clean _ -> "Remove untracked files from the working tree."
            | Commit _ -> "Record changes to the repository."
```

and the following console app entrypoint

```fsharp
//[<EntryPoint>]
let main argv =
    try
        parser.ParseCommandLine(inputs = argv, raiseOnUsage = true) |> ignore
        0
    with :? ArguParseException as e -> eprintfn "%s" e.Message; 1
```

which generates the following syntax on corresponding command and subcommand help requests:

    [lang=console]
    USAGE: git [--help] [--version] [--verbose] [<subcommand> [<options>]]

    SUBCOMMANDS:

        clean <options>       Remove untracked files from the working tree.
        commit <options>      Record changes to the repository.

	    Use 'git <subcommand> --help' for additional information.

    OPTIONS:

        --version             Prints the Git suite version that the git program came from.
        --verbose, -v         Print a lot of output to stdout.
        --help                display this list of options.

and for the subcommand:

    [lang=console]
    USAGE: git commit [--help] [--amend] [--patch] [--message <msg>]

    OPTIONS:

        --amend               Replace the tip of the current branch by creating a new commit.
        --patch, -p           Use the interactive patch selection interface to chose which changes to commit.
        --message, -m <msg>   Use the given <msg> as the commit message.
        --help                display this list of options.

This allows specifying parameters that are particular to a subcommand context.
For instance, `git clean -fdx` parses correctly to `[Clean [F; D; X]]`, however
`git -f` or `git commit -f` will both result in a parse error:

    [lang=console]
    ERROR: unrecognized argument: '-f'.

### Inheriting parent arguments

Switches specified in the parent argument union do not automatically
make it to the syntax of the child subcommand. For example the command

    [lang=console]
    git clean --version

will result in parse error since `Version` is not a part of the subcommand syntax,
but one of its parent syntax. It is possible to parent options visible inside subcommands
by attaching the [`InheritAttribute`](http://fsprojects.github.io/Argu/reference/argu-arguattributes-inheritattribute.html)
to switches.

    [lang=fsharp]
    type GitArgs =
        | [<Inherit>] Version

which would make the aforementioned syntax valid.

## Post Processing

It should be noted here that arbitrary unions are not supported by the parser.
Union cases can only contain fields of primitive types. This means that user-defined
parsers are not supported. For configuration inputs that are non-trivial,
a post-process facility is provided

NOTE prior to version 6.2.0, these methods were called PostProcessResult, PostProcessResults, TryPostProcessResult

```fsharp
let parsePort p =
    if p < 0 || p > int UInt16.MaxValue then
        failwith "invalid port number."
    else p

let ports = results.GetResults(Port, parsePort)
```

This construct is useful since error handling is delegated to the mechanisms of Argu.

## Unparsing Support

Argu is convenient when it comes to automated process spawning:

```fsharp
open System.Diagnostics

let arguments = parser.PrintCommandLineArgumentsFlat [ Port 42; Working_Directory "temp" ]

Process.Start("foo.exe", arguments)
```

It can also be used to auto-generate a suitable `AppSettings` configuration file:

```fsharp
let xml = parser.PrintAppSettingsArguments [ Port 42; Working_Directory "/tmp" ]
```

which would yield the following:

    [lang=xml]
    <?xml version="1.0" encoding="utf-16"?>
    <configuration>
      <appSettings>
        <!-- sets the port number. : port -->
        <add key="port" value="42" />
        <!-- sets the working directory. : path -->
        <add key="working directory" value="/tmp" />
      </appSettings>
    </configuration>

## More Examples

Check out the [samples](https://github.com/fsprojects/Argu/tree/master/samples)
folder for CLI implementations that use Argu.

```fsharp
// This block of code is omitted in the generated HTML documentation. Use
// it to define helpers that you do not want to show in the documentation.
#r "Argu.dll"

open Argu

type Arguments =
    | Argument
with
    interface IArgParserTemplate with
        member _.Usage =
            "Usage"

type FactAttribute () = inherit System.Attribute()
```

# Performance Tips

## Introduction

Argu simplicity is achieved via Reflection and as such it's performance heavily depend on the size and depth of the
discriminated union used.

For applications that wants to get a little more performance out of Argu it's also possible to get a little more
performance.

## Bypassing structure checks

By default Argu checks that the discriminated union is well formed and only contains entries that are valid.
This incur both the cost of the checks themselves but also the cost of materializing the whole argument graph that could
be loaded only if the corresponding arguments are used.

This check can easily be bypassed either only in release builds :

```fsharp
let checkStructure =
#if DEBUG
    true
#else
    false
#endif

let parser = ArgumentParser.Create<Arguments>(checkStructure = checkStructure)
```

Or always, forcing the check to happen during unit tests:

```fsharp
// In the application
module AppArgs =
    let parser = ArgumentParser.Create<Arguments>(checkStructure = false)

// In tests
[<Fact>]
let ``Argument structure is correct`` () =
    ArgumentParser<Arguments>.CheckStructure()
```

## API reference

All public types, functions and members, read from the published package.

### Argu.ArgumentParser

```fsharp
namespace Argu
/// The Argu type generates an argument parser given a type argument
/// that is an F# discriminated union. It can then be used to parse command line arguments
/// or XML configuration.
[<AbstractClass; NoEquality; NoComparison>]
type ArgumentParser =
  /// Create a new argument parsing scheme using given 'Template type
  /// which must be an F# Discriminated Union.
  /// programName: Program identifier, e.g. 'cat'. Defaults to the current executable name.
  /// helpTextMessage: Message that will be displayed at the top of the help text.
  /// usageStringCharacterWidth: Text width used when formatting the usage string. Defaults to 80 chars.
  /// errorHandler: The implementation of IExiter used for error handling. Exception is default.
  /// checkStructure: Indicate if the structure of the arguments discriminated union should be checked for errors.
  static member Create: ?programName: string * ?helpTextMessage: string * ?usageStringCharacterWidth: int * ?errorHandler: IExiter * ?checkStructure: bool -> ArgumentParser<#IArgParserTemplate>
  /// Enables access to the typed API of an ArgumentParser
  /// when template type is unknown.
  /// visitor: Visitor used to access the parser.
  abstract Accept: visitor: IArgumentParserVisitor<'R> -> 'R
  /// Gets metadata for all union cases used by parser
  member GetArgumentCases: unit -> ArgumentCaseInfo list
  /// Gets all subcommand parsers for given parser
  member GetSubCommandParsers: unit -> ArgumentParser list
  /// Prints command line syntax. Useful for generating documentation.
  /// programName: Program name identifier placed at start of syntax string
  /// usageStringCharacterWidth: Text width used when formatting the usage string.
  member PrintCommandLineSyntax: ?programName: string * ?usageStringCharacterWidth: int -> string
  /// Formats a usage string for the argument parser.
  /// message: The message to be displayed on top of the usage string.
  /// programName: Override the default program name settings.
  /// hideSyntax: Do not display 'USAGE: [syntax]' at top of usage string. Defaults to false.
  /// usageStringCharacterWidth: Text width used when formatting the usage string.
  member PrintUsage: ?message: string * ?programName: string * ?hideSyntax: bool * ?usageStringCharacterWidth: int -> string
  /// Gets the default error handler used by the instance
  member ErrorHandler: IExiter
  /// Gets the help description specified for the CLI parser
  member HelpDescription: string
  /// Gets the help flags specified for the CLI parser
  member HelpFlags: string list
  /// Gets the message that will be displayed at the top of the help text
  member HelpTextMessage: string option
  /// Returns true if parser corresponds to a subcommand
  member IsSubCommandParser: bool
  /// If subcommand parser, gets parent argument metadata
  member ParentInfo: ArgumentCaseInfo option

```

### Argu.ArgumentParser

```fsharp
namespace Argu
/// The Argu type generates an argument parser given a type argument
/// that is an F# discriminated union. It can then be used to parse command line arguments
/// or XML configuration.
[<Sealed; NoEquality; NoComparison>]
type ArgumentParser<'Template when 'Template :> IArgParserTemplate> =
  inherit ArgumentParser
  /// Creates a new parser instance based on supplied F# union template.
  /// programName: Program identifier, e.g. 'cat'. Defaults to the current running executable per `Assembly.GetEntryAssembly()`.
  /// helpTextMessage: Message that will be displayed at the top of the help text.
  /// usageStringCharacterWidth: Text width used when formatting the usage string. Defaults to 80 chars.
  /// errorHandler: The implementation of IExiter used for error handling. Exception is default.
  /// checkStructure: Indicate if the structure of the arguments discriminated union should be checked for errors.
  new: ?programName: string * ?helpTextMessage: string * ?usageStringCharacterWidth: int * ?errorHandler: IExiter * ?checkStructure: bool -> ArgumentParser<'Template>
  /// Force a check of the discriminated union structure.
  static member CheckStructure: unit -> unit
  override Accept: visitor: IArgumentParserVisitor<'a1> -> 'a1
  /// Gets argument metadata for given argument instance.
  /// value: Argument instance.
  member GetArgumentCaseInfo: value: 'Template -> ArgumentCaseInfo
  /// Gets argument metadata for given union case constructor
  /// ctorExpr: Quoted union case constructor.
  member GetArgumentCaseInfo: [<ReflectedDefinition>] ctorExpr: Quotations.Expr<('Fields -> 'Template)> -> ArgumentCaseInfo
  /// Gets a subparser associated with specific subcommand instance
  /// expr: Expression providing the subcommand union constructor.
  member GetSubCommandParser: [<ReflectedDefinition>] expr: Quotations.Expr<(ParseResults<'SubTemplate> -> 'Template)> -> ArgumentParser<'SubTemplate> when 'SubTemplate :> IArgParserTemplate
  /// Gets the F# union tag representation for given argument
  /// value: Argument instance.
  member GetTag: value: 'Template -> int
  /// Parse both command line args and supplied configuration reader.
  /// Results are merged with command line args overriding configuration parameters.
  /// inputs: The command line input. Taken from System.Environment if not specified.
  /// configurationReader: Configuration reader used to source the arguments. Defaults to the AppSettings configuration of the current process.
  /// ignoreMissing: Ignore errors caused by the Mandatory attribute. Defaults to false.
  /// ignoreUnrecognized: Ignore CLI arguments that do not match the schema. Defaults to false.
  /// raiseOnUsage: Treat '--help' parameters as parse errors. Defaults to true.
  member Parse: ?inputs: string array * ?configurationReader: IConfigurationReader * ?ignoreMissing: bool * ?ignoreUnrecognized: bool * ?raiseOnUsage: bool -> ParseResults<'Template>
  /// Parse command line arguments only.
  /// inputs: The command line input. Taken from System.Environment if not specified.
  /// ignoreMissing: Ignore errors caused by the Mandatory attribute. Defaults to false.
  /// ignoreUnrecognized: Ignore CLI arguments that do not match the schema. Defaults to false.
  /// raiseOnUsage: Treat '--help' parameters as parse errors. Defaults to true.
  member ParseCommandLine: ?inputs: string array * ?ignoreMissing: bool * ?ignoreUnrecognized: bool * ?raiseOnUsage: bool -> ParseResults<'Template>
  /// Parse arguments using specified configuration reader only. This defaults to the AppSettings configuration of the current process.
  /// configurationReader: Configuration reader used to source the arguments. Defaults to the AppSettings configuration of the current process.
  /// ignoreMissing: Ignore errors caused by the Mandatory attribute. Defaults to false.
  member ParseConfiguration: configurationReader: IConfigurationReader * ?ignoreMissing: bool -> ParseResults<'Template>
  /// Prints parameters in App.Config format.
  /// args: The parameters that fill out the XML document.
  /// printComments: Print XML comments over every configuration entry.
  member PrintAppSettingsArguments: args: 'Template list * ?printComments: bool -> string
  /// Prints parameters in command line format. Useful for argument string generation.
  member PrintCommandLineArguments: args: 'Template list -> string array
  /// Prints parameters in command line format. Useful for argument string generation.
  member PrintCommandLineArgumentsFlat: args: 'Template list -> string
  /// Converts a sequence of template argument inputs into a ParseResults instance
  /// inputs: Argument input sequence.
  member ToParseResults: inputs: 'Template seq -> ParseResults<'Template>
  /// The Program Name, as used when rendering help messages. Can be overridden via the `programName` constructor argument.
  member ProgramName: string

```

### Argu.IArgumentParserVisitor

```fsharp
namespace Argu
/// Rank-2 function used for accessing typed APIs of untyped parsers
type IArgumentParserVisitor<'R> =
  /// Visit argument parser of generic type.
  /// parser: Supplied argument parser.
  abstract Visit: parser: ArgumentParser<#IArgParserTemplate> -> 'R

```

### Argu.ArgumentParserUtils

```fsharp
namespace Argu
[<AutoOpen>]
module ArgumentParserUtils =
  /// Gets the parser instance corresponding to the parse result
  member Parser: ArgumentParser<#IArgParserTemplate>
  /// gets the F# union tag representation of given argument instance
  val tagOf: input: #IArgParserTemplate -> int
  /// converts a sequence of inputs to a ParseResults instance
  val toParseResults: inputs: 'Template seq -> ParseResults<'Template> when 'Template :> IArgParserTemplate

```

### Argu.ParseResults

```fsharp
namespace Argu
/// Argument parsing result holder.
[<Sealed; StructuredFormatDisplay ("{StructuredFormatDisplay}")>]
type ParseResults<[<EqualityConditionalOn; ComparisonConditionalOn>] 'Template when [<EqualityConditionalOn; ComparisonConditionalOn>] 'Template :> IArgParserTemplate> =
  interface System.IComparable
  interface UnionArgInfo.IParseResult
  /// Handles any raised exception through the argument parser's exiter mechanism.
  /// f: The operation to be executed.
  /// errorCode: The error code to be returned.
  /// showUsage: Print usage together with error message. Defaults to `true`
  member Catch: f: (unit -> 'T) * ?errorCode: ErrorCode * ?showUsage: bool -> 'T
  /// Checks if parameter of specific kind has been specified.
  /// expr: The name of the parameter, expressed as quotation of DU constructor.
  /// source: Optional source restriction: AppSettings or CommandLine.
  member Contains: [<ReflectedDefinition>] expr: Quotations.Expr<'Template> * ?source: ParseSource -> bool
  /// Checks if parameter of specific kind has been specified.
  /// expr: The name of the parameter, expressed as quotation of DU constructor.
  /// source: Optional source restriction: AppSettings or CommandLine.
  member Contains: [<ReflectedDefinition>] expr: Quotations.Expr<('Field -> 'Template)> * ?source: ParseSource -> bool
  /// Gets all parse results.
  /// source: Optional source restriction: AppSettings or CommandLine.
  member GetAllResults: ?source: ParseSource -> 'Template list
  /// Returns the *last* specified parameter of given type.
  /// Command line parameters have precedence over AppSettings parameters.
  /// expr: The name of the parameter, expressed as quotation of DU constructor.
  /// defaultValue: Return this if no parameter of specific kind has been specified.
  /// source: Optional source restriction: AppSettings or CommandLine.
  member GetResult: [<ReflectedDefinition>] expr: Quotations.Expr<'Template> * ?defaultValue: 'Template * ?source: ParseSource -> 'Template
  /// Returns the *last* specified parameter of given type.
  /// Command line parameters have precedence over AppSettings parameters.
  /// expr: The name of the parameter, expressed as quotation of DU constructor.
  /// defaultValue: Return this if no parameter of specific kind has been specified.
  /// source: Optional source restriction: AppSettings or CommandLine.
  member GetResult: [<ReflectedDefinition>] expr: Quotations.Expr<('Field -> 'Template)> * ?defaultValue: 'Field * ?source: ParseSource -> 'Field
  /// Returns the *last* specified parameter of given type.
  /// Command line parameters have precedence over AppSettings parameters.
  /// Results are passed to a post-processing function that is error handled by the parser.
  /// expr: The name of the parameter, expressed as quotation of DU constructor.
  /// parser: The post-processing parser.
  /// source: Optional source restriction: AppSettings or CommandLine.
  member GetResult: [<ReflectedDefinition>] expr: Quotations.Expr<('Field -> 'Template)> * parser: ('Field -> 'R) * ?source: ParseSource -> 'R
  /// Returns the *last* specified parameter of given type,
  /// trapping exceptions from the `defThunk` used if no argument has been supplied.
  /// Command line parameters have precedence over AppSettings parameters.
  /// expr: The name of the parameter, expressed as quotation of DU constructor.
  /// defThunk: Function used to default if no parameter has been specified.
  /// Any resulting Exception will be trapped, and the Exception's `.Message` will be used as the Failure Message as per `Raise` and `Catch`.
  /// source: Optional source restriction: AppSettings or CommandLine.
  /// errorCode: The error code to be returned.
  /// showUsage: Print usage together with error message.
  member GetResult: [<ReflectedDefinition>] expr: Quotations.Expr<('Field -> 'Template)> * defThunk: (unit -> 'Field) * ?source: ParseSource * ?errorCode: ErrorCode * ?showUsage: bool -> 'Field
  /// Returns the *last* specified parameter of given type,
  /// trapping exceptions from the `defThunk` used if no argument has been supplied.
  /// Results are passed to a post-processing function `parse` that is error handled by the parser.
  /// Command line parameters have precedence over AppSettings parameters.
  /// expr: The name of the parameter, expressed as quotation of DU constructor.
  /// defThunk: Function used to default if no parameter has been specified.
  /// Any resulting Exception will be trapped, and the Exception's `.Message` will be used as the Failure Message as per `Raise` and `Catch`.
  /// parser: The post-processing parser.
  /// source: Optional source restriction: AppSettings or CommandLine.
  /// errorCode: The error code to be returned.
  /// showUsage: Print usage together with error message. Defaults to `true`
  member GetResult: [<ReflectedDefinition>] expr: Quotations.Expr<('Field -> 'Template)> * defThunk: (unit -> 'Field) * parser: ('Field -> 'R) * ?source: ParseSource * ?errorCode: ErrorCode * ?showUsage: bool -> 'R
  /// Returns the *last* specified parameter of given type.
  /// Results are passed to a post-processing function `parse` that is error handled by the parser.
  /// Command line parameters have precedence over AppSettings parameters.
  /// expr: The name of the parameter, expressed as quotation of DU constructor.
  /// defaultValue: Use this if no parameter of specific kind has been specified.
  /// parser: The post-processing parser.
  /// source: Optional source restriction: AppSettings or CommandLine.
  /// errorCode: The error code to be returned.
  /// showUsage: Print usage together with error message.
  member GetResult: [<ReflectedDefinition>] expr: Quotations.Expr<('Field -> 'Template)> * defaultValue: 'Field * parser: ('Field -> 'R) * ?source: ParseSource * ?errorCode: ErrorCode * ?showUsage: bool -> 'R
  /// Query parse results for parameterless argument.
  /// expr: The name of the parameter, expressed as quotation of DU constructor.
  /// source: Optional source restriction: AppSettings or CommandLine.
  member GetResults: [<ReflectedDefinition>] expr: Quotations.Expr<'Template> * ?source: ParseSource -> 'Template list
  /// Query parse results for argument with parameters.
  /// expr: The name of the parameter, expressed as quotation of DU constructor.
  /// source: Optional source restriction: AppSettings or CommandLine.
  member GetResults: [<ReflectedDefinition>] expr: Quotations.Expr<('Field -> 'Template)> * ?source: ParseSource -> 'Field list
  /// Query parse results for given argument kind.
  /// Command line parameters have precedence over AppSettings parameters.
  /// Results are passed to a post-processing function that is error handled by the parser.
  /// expr: The name of the parameter, expressed as quotation of DU constructor.
  /// parser: The post-processing parser.
  /// source: Optional source restriction: AppSettings or CommandLine.
  member GetResults: [<ReflectedDefinition>] expr: Quotations.Expr<('Field -> 'Template)> * parser: ('Field -> 'R) * ?source: ParseSource -> 'R list
  /// Attempts to recover the subcommand parameter from the results,
  /// if one has been specified.
  member GetSubCommand: unit -> 'Template
  /// Iterates through the *last* parse result for a given argument kind.
  /// Command line parameters have precedence over AppSettings parameters.
  /// Results are passed to an iterator function that is error handled by the parser.
  /// expr: The name of the parameter, expressed as quotation of DU constructor.
  /// iterator: The iterator body.
  /// source: Option source restriction: AppSettings or CommandLine.
  member IterResult: [<ReflectedDefinition>] expr: Quotations.Expr<('Field -> 'Template)> * iterator: ('Field -> unit) * ?source: ParseSource -> unit
  /// Iterates through *all* parse results for a given argument kind.
  /// Command line parameters have precedence over AppSettings parameters.
  /// Results are passed to an iterator function that is error handled by the parser.
  /// expr: The name of the parameter, expressed as quotation of DU constructor.
  /// iterator: The iterator body.
  /// source: Option source restriction: AppSettings or CommandLine.
  member IterResults: [<ReflectedDefinition>] expr: Quotations.Expr<('Field -> 'Template)> * iterator: ('Field -> unit) * ?source: ParseSource -> unit
  /// Returns the *last* specified parameter of given type.
  /// Command line parameters have precedence over AppSettings parameters.
  /// Results are passed to a post-processing function that is error handled by the parser.
  /// expr: The name of the parameter, expressed as quotation of DU constructor.
  /// parser: The post-processing parser.
  /// source: Optional source restriction: AppSettings or CommandLine.
  member PostProcessResult: [<ReflectedDefinition>] expr: Quotations.Expr<('Field -> 'Template)> * parser: ('Field -> 'R) * ?source: ParseSource -> 'R
  /// Query parse results for given argument kind.
  /// Command line parameters have precedence over AppSettings parameters.
  /// Results are passed to a post-processing function that is error handled by the parser.
  /// expr: The name of the parameter, expressed as quotation of DU constructor.
  /// parser: The post-processing parser.
  /// source: Optional source restriction: AppSettings or CommandLine.
  member PostProcessResults: [<ReflectedDefinition>] expr: Quotations.Expr<('Field -> 'Template)> * parser: ('Field -> 'R) * ?source: ParseSource -> 'R list
  /// Raise an error through the argument parser's exiter mechanism. Display usage optionally.
  /// msg: The error message to be displayed.
  /// errorCode: The error code to be returned.
  /// showUsage: Print usage together with error message.
  member Raise: msg: string * ?errorCode: ErrorCode * ?showUsage: bool -> 'T
  /// Raise an error through the argument parser's exiter mechanism. Display usage optionally.
  /// error: The error to be displayed.
  /// errorCode: The error code to be returned.
  /// showUsage: Print usage together with error message.
  member Raise: error: exn * ?errorCode: ErrorCode * ?showUsage: bool -> 'T
  override ToString: unit -> string
  /// Returns the *last* specified parameter of given type, if it exists.
  /// Command line parameters have precedence over AppSettings parameters.
  /// expr: The name of the parameter, expressed as quotation of DU constructor.
  /// source: Optional source restriction: AppSettings or CommandLine.
  member TryGetResult: [<ReflectedDefinition>] expr: Quotations.Expr<'Template> * ?source: ParseSource -> 'Template option
  /// Returns the *last* specified parameter of given type, if it exists.
  /// Command line parameters have precedence over AppSettings parameters.
  /// expr: The name of the parameter, expressed as quotation of DU constructor.
  /// source: Optional source restriction: AppSettings or CommandLine.
  member TryGetResult: [<ReflectedDefinition>] expr: Quotations.Expr<('Field -> 'Template)> * ?source: ParseSource -> 'Field option
  /// Returns the *last* specified parameter of given type.
  /// Command line parameters have precedence over AppSettings parameters.
  /// Results are passed to a post-processing function that is error handled by the parser.
  /// expr: The name of the parameter, expressed as quotation of DU constructor.
  /// parser: The post-processing parser.
  /// source: Optional source restriction: AppSettings or CommandLine.
  member TryGetResult: [<ReflectedDefinition>] expr: Quotations.Expr<('Field -> 'Template)> * parser: ('Field -> 'R) * ?source: ParseSource -> 'R option
  /// Attempts to recover the subcommand parameter from the results,
  /// if one has been specified.
  member TryGetSubCommand: unit -> 'Template option
  /// Returns the *last* specified parameter of given type.
  /// Command line parameters have precedence over AppSettings parameters.
  /// Results are passed to a post-processing function that is error handled by the parser.
  /// expr: The name of the parameter, expressed as quotation of DU constructor.
  /// parser: The post-processing parser.
  /// source: Optional source restriction: AppSettings or CommandLine.
  member TryPostProcessResult: [<ReflectedDefinition>] expr: Quotations.Expr<('Field -> 'Template)> * parser: ('Field -> 'R) * ?source: ParseSource -> 'R option
  member ErrorHandler: IExiter
  /// Returns true if '--help' parameter has been specified in the command line.
  member IsUsageRequested: bool
  member ProgramName: string
  /// Gets all unrecognized CLI parameters which
  /// accumulates if parsed with 'ignoreUnrecognized = true'
  member UnrecognizedCliParams: string list
  /// Gets all parse results that are not part of the current parsing context
  /// This is only applicable to subcommand parsing operations
  member UnrecognizedCliParseResults: obj list

```

### Argu.IConfigurationReader

```fsharp
namespace Argu
/// Abstract key/value configuration reader
type IConfigurationReader =
  /// Gets value corresponding to supplied key
  abstract GetValue: key: string -> string
  /// Configuration reader identifier
  abstract Name: string

```

### Argu.NullConfigurationReader

```fsharp
namespace Argu
/// Configuration reader that never returns a value
type NullConfigurationReader =
  interface IConfigurationReader
  new: unit -> NullConfigurationReader

```

### Argu.EnvironmentVariableConfigurationReader

```fsharp
namespace Argu
/// Environment variable-based configuration reader
type EnvironmentVariableConfigurationReader =
  interface IConfigurationReader
  new: unit -> EnvironmentVariableConfigurationReader

```

### Argu.DictionaryConfigurationReader

```fsharp
namespace Argu
/// Configuration reader dictionary proxy
type DictionaryConfigurationReader =
  interface IConfigurationReader
  new: keyValueDictionary: System.Collections.Generic.IDictionary<string,string> * ?name: string -> DictionaryConfigurationReader

```

### Argu.FunctionConfigurationReader

```fsharp
namespace Argu
/// Function configuration reader proxy
type FunctionConfigurationReader =
  interface IConfigurationReader
  new: configFunc: (string -> string option) * ?name: string -> FunctionConfigurationReader

```

### Argu.AppSettingsConfigurationReader

```fsharp
namespace Argu
/// AppSettings XML configuration reader
type AppSettingsConfigurationReader =
  interface IConfigurationReader
  new: unit -> AppSettingsConfigurationReader

```

### Argu.AppSettingsConfigurationFileReader

```fsharp
namespace Argu
/// AppSettings XML configuration reader
type AppSettingsConfigurationFileReader =
  interface IConfigurationReader
  /// Create used supplied XML file path
  static member Create: path: string -> AppSettingsConfigurationFileReader
  member Path: string

```

### Argu.ConfigurationReader

```fsharp
namespace Argu
/// Configuration reader implementations
type ConfigurationReader =
  /// Create a configuration reader instance using the application's resident AppSettings configuration
  static member FromAppSettings: unit -> IConfigurationReader
  /// Create a configuration reader instance using the location of an assembly file
  static member FromAppSettings: assembly: System.Reflection.Assembly -> IConfigurationReader
  /// Create a configuration reader instance using a local xml App.Config file
  static member FromAppSettingsFile: path: string -> IConfigurationReader
  /// Create a configuration reader instance using an IDictionary instance
  static member FromDictionary: keyValueDictionary: System.Collections.Generic.IDictionary<string,string> * ?name: string -> IConfigurationReader
  /// Create a configuration reader instance using environment variables
  static member FromEnvironmentVariables: unit -> IConfigurationReader
  /// Create a configuration reader instance using an F# function
  static member FromFunction: reader: (string -> string option) * ?name: string -> IConfigurationReader
  /// Create a configuration reader that always returns null
  static member NullReader: IConfigurationReader

```

### Argu.ArguAttributes

```fsharp
namespace Argu
/// Argu Attribute declaration module
[<AutoOpen>]
module ArguAttributes =
  [<System.Obsolete ("Please use list parameters instead."); System.AttributeUsage (enum<System.AttributeTargets> (64) ||| enum<System.AttributeTargets> (128), AllowMultiple = false)>]
  type ParseCSVAttribute =
    inherit System.Attribute
    new: unit -> ParseCSVAttribute
  [<System.Obsolete ("Please use list parameters instead."); System.AttributeUsage (enum<System.AttributeTargets> (64) ||| enum<System.AttributeTargets> (128), AllowMultiple = false)>]
  type RestAttribute =
    inherit System.Attribute
    new: unit -> RestAttribute
  [<System.AttributeUsage (enum<System.AttributeTargets> (64) ||| enum<System.AttributeTargets> (128), AllowMultiple = false)>]
  type HiddenAttribute =
    inherit System.Attribute
    new: unit -> HiddenAttribute
  [<System.AttributeUsage (enum<System.AttributeTargets> (4) ||| enum<System.AttributeTargets> (64) ||| enum<System.AttributeTargets> (128), AllowMultiple = false)>]
  type MandatoryAttribute =
    inherit System.Attribute
    new: unit -> MandatoryAttribute
  [<System.AttributeUsage (enum<System.AttributeTargets> (4) ||| enum<System.AttributeTargets> (64) ||| enum<System.AttributeTargets> (128), AllowMultiple = false)>]
  type UniqueAttribute =
    inherit System.Attribute
    new: unit -> UniqueAttribute
  [<System.AttributeUsage (enum<System.AttributeTargets> (4) ||| enum<System.AttributeTargets> (64) ||| enum<System.AttributeTargets> (128), AllowMultiple = false)>]
  type ExactlyOnceAttribute =
    inherit System.Attribute
    new: unit -> ExactlyOnceAttribute
  [<System.AttributeUsage (enum<System.AttributeTargets> (64) ||| enum<System.AttributeTargets> (128), AllowMultiple = false)>]
  type InheritAttribute =
    inherit System.Attribute
    new: unit -> InheritAttribute
  [<System.AttributeUsage (enum<System.AttributeTargets> (64) ||| enum<System.AttributeTargets> (128), AllowMultiple = false)>]
  type GatherUnrecognizedAttribute =
    inherit System.Attribute
    new: unit -> GatherUnrecognizedAttribute
  [<System.AttributeUsage (enum<System.AttributeTargets> (4), AllowMultiple = false)>]
  type RequireSubcommandAttribute =
    inherit System.Attribute
    new: unit -> RequireSubcommandAttribute
  [<System.AttributeUsage (enum<System.AttributeTargets> (4) ||| enum<System.AttributeTargets> (64) ||| enum<System.AttributeTargets> (128), AllowMultiple = false)>]
  type GatherAllSourcesAttribute =
    inherit System.Attribute
    new: unit -> GatherAllSourcesAttribute
  [<System.AttributeUsage (enum<System.AttributeTargets> (4) ||| enum<System.AttributeTargets> (64) ||| enum<System.AttributeTargets> (128), AllowMultiple = false)>]
  type NoCommandLineAttribute =
    inherit System.Attribute
    new: unit -> NoCommandLineAttribute
  [<System.AttributeUsage (enum<System.AttributeTargets> (4) ||| enum<System.AttributeTargets> (64) ||| enum<System.AttributeTargets> (128), AllowMultiple = false)>]
  type NoAppSettingsAttribute =
    inherit System.Attribute
    new: unit -> NoAppSettingsAttribute
  [<System.AttributeUsage (enum<System.AttributeTargets> (4), AllowMultiple = false)>]
  type HelpFlagsAttribute =
    inherit System.Attribute
    new: [<System.ParamArray>] names: string array -> HelpFlagsAttribute
    member Names: string array
  [<System.AttributeUsage (enum<System.AttributeTargets> (4), AllowMultiple = false)>]
  type DisableHelpFlagsAttribute =
    inherit HelpFlagsAttribute
    new: unit -> DisableHelpFlagsAttribute
  [<System.AttributeUsage (enum<System.AttributeTargets> (4), AllowMultiple = false)>]
  type HelpDescriptionAttribute =
    inherit System.Attribute
    new: description: string -> HelpDescriptionAttribute
    member Description: string
  [<System.AttributeUsage (enum<System.AttributeTargets> (64) ||| enum<System.AttributeTargets> (128), AllowMultiple = false)>]
  type CliPositionAttribute =
    inherit System.Attribute
    new: position: CliPosition -> CliPositionAttribute
    member Position: CliPosition
  [<System.AttributeUsage (enum<System.AttributeTargets> (64) ||| enum<System.AttributeTargets> (128), AllowMultiple = false)>]
  type FirstAttribute =
    inherit CliPositionAttribute
    new: unit -> FirstAttribute
  [<System.AttributeUsage (enum<System.AttributeTargets> (64) ||| enum<System.AttributeTargets> (128), AllowMultiple = false)>]
  type LastAttribute =
    inherit CliPositionAttribute
    new: unit -> LastAttribute
  [<System.AttributeUsage (enum<System.AttributeTargets> (64) ||| enum<System.AttributeTargets> (128), AllowMultiple = false)>]
  type SubCommandAttribute =
    inherit System.Attribute
    new: unit -> SubCommandAttribute
  [<System.AttributeUsage (enum<System.AttributeTargets> (64) ||| enum<System.AttributeTargets> (128), AllowMultiple = false)>]
  type MainCommandAttribute =
    inherit System.Attribute
    new: argumentName: string -> MainCommandAttribute
    new: unit -> MainCommandAttribute
    member ArgumentName: string
  [<System.AttributeUsage (enum<System.AttributeTargets> (4) ||| enum<System.AttributeTargets> (64) ||| enum<System.AttributeTargets> (128), AllowMultiple = false); System.Obsolete ("Argu 3.0 prints union labels by default. Please remove this attribute.")>]
  type PrintLabelsAttribute =
    inherit System.Attribute
    new: unit -> PrintLabelsAttribute
  [<System.AttributeUsage (enum<System.AttributeTargets> (64) ||| enum<System.AttributeTargets> (128), AllowMultiple = false)>]
  type CustomAssignmentAttribute =
    inherit System.Attribute
    new: separator: string -> CustomAssignmentAttribute
    member Separator: string
  [<System.AttributeUsage (enum<System.AttributeTargets> (64) ||| enum<System.AttributeTargets> (128), AllowMultiple = false)>]
  type EqualsAssignmentAttribute =
    inherit CustomAssignmentAttribute
    new: unit -> EqualsAssignmentAttribute
  [<System.AttributeUsage (enum<System.AttributeTargets> (64) ||| enum<System.AttributeTargets> (128), AllowMultiple = false)>]
  type ColonAssignmentAttribute =
    inherit CustomAssignmentAttribute
    new: unit -> ColonAssignmentAttribute
  [<System.AttributeUsage (enum<System.AttributeTargets> (64) ||| enum<System.AttributeTargets> (128), AllowMultiple = false)>]
  type CustomAssignmentOrSpacedAttribute =
    inherit System.Attribute
    new: separator: string -> CustomAssignmentOrSpacedAttribute
    member Separator: string
  [<System.AttributeUsage (enum<System.AttributeTargets> (64) ||| enum<System.AttributeTargets> (128), AllowMultiple = false)>]
  type EqualsAssignmentOrSpacedAttribute =
    inherit CustomAssignmentOrSpacedAttribute
    new: unit -> EqualsAssignmentOrSpacedAttribute
  [<System.AttributeUsage (enum<System.AttributeTargets> (64) ||| enum<System.AttributeTargets> (128), AllowMultiple = false)>]
  type ColonAssignmentOrSpacedAttribute =
    inherit CustomAssignmentOrSpacedAttribute
    new: unit -> ColonAssignmentOrSpacedAttribute
  [<System.AttributeUsage (enum<System.AttributeTargets> (64) ||| enum<System.AttributeTargets> (128), AllowMultiple = false)>]
  type CustomCommandLineAttribute =
    inherit System.Attribute
    new: name: string * [<System.ParamArray>] altNames: string array -> CustomCommandLineAttribute
    member AltNames: string array
    member Name: string
  [<System.AttributeUsage (enum<System.AttributeTargets> (64) ||| enum<System.AttributeTargets> (128), AllowMultiple = true)>]
  type AltCommandLineAttribute =
    inherit System.Attribute
    new: [<System.ParamArray>] names: string array -> AltCommandLineAttribute
    member Names: string array
  [<System.AttributeUsage (enum<System.AttributeTargets> (64) ||| enum<System.AttributeTargets> (128), AllowMultiple = false)>]
  type CustomAppSettingsAttribute =
    inherit System.Attribute
    new: name: string -> CustomAppSettingsAttribute
    member Name: string
  [<System.AttributeUsage (enum<System.AttributeTargets> (4) ||| enum<System.AttributeTargets> (64) ||| enum<System.AttributeTargets> (128), AllowMultiple = false)>]
  type AppSettingsSeparatorAttribute =
    inherit System.Attribute
    new: [<System.ParamArray>] separators: string array * splitOptions: System.StringSplitOptions -> AppSettingsSeparatorAttribute
    new: separator: char -> AppSettingsSeparatorAttribute
    member Separators: string array
    member SplitOptions: System.StringSplitOptions
  [<System.AttributeUsage (enum<System.AttributeTargets> (64) ||| enum<System.AttributeTargets> (128) ||| enum<System.AttributeTargets> (4), AllowMultiple = false)>]
  type CliPrefixAttribute =
    inherit System.Attribute
    new: prefix: string -> CliPrefixAttribute
    member Prefix: string
  new: unit -> ParseCSVAttribute
  new: unit -> RestAttribute
  new: unit -> HiddenAttribute
  new: unit -> MandatoryAttribute
  new: unit -> UniqueAttribute
  new: unit -> ExactlyOnceAttribute
  new: unit -> InheritAttribute
  new: unit -> GatherUnrecognizedAttribute
  new: unit -> RequireSubcommandAttribute
  new: unit -> GatherAllSourcesAttribute
  new: unit -> NoCommandLineAttribute
  new: unit -> NoAppSettingsAttribute
  new: [<System.ParamArray>] names: string array -> HelpFlagsAttribute
  new: unit -> DisableHelpFlagsAttribute
  new: description: string -> HelpDescriptionAttribute
  new: position: CliPosition -> CliPositionAttribute
  new: unit -> FirstAttribute
  new: unit -> LastAttribute
  new: unit -> SubCommandAttribute
  new: argumentName: string -> MainCommandAttribute
  new: unit -> MainCommandAttribute
  new: unit -> PrintLabelsAttribute
  new: separator: string -> CustomAssignmentAttribute
  new: unit -> EqualsAssignmentAttribute
  new: unit -> ColonAssignmentAttribute
  new: separator: string -> CustomAssignmentOrSpacedAttribute
  new: unit -> EqualsAssignmentOrSpacedAttribute
  new: unit -> ColonAssignmentOrSpacedAttribute
  new: name: string * [<System.ParamArray>] altNames: string array -> CustomCommandLineAttribute
  new: [<System.ParamArray>] names: string array -> AltCommandLineAttribute
  new: name: string -> CustomAppSettingsAttribute
  new: [<System.ParamArray>] separators: string array * splitOptions: System.StringSplitOptions -> AppSettingsSeparatorAttribute
  new: separator: char -> AppSettingsSeparatorAttribute
  new: prefix: string -> CliPrefixAttribute
  member AltNames: string array
  member ArgumentName: string
  member Description: string
  member Name: string
  member Name: string
  member Names: string array
  member Names: string array
  member Position: CliPosition
  member Prefix: string
  member Separator: string
  member Separator: string
  member Separators: string array
  member SplitOptions: System.StringSplitOptions

```

### Argu.IArgParserTemplate

```fsharp
namespace Argu
/// Interface that must be implemented by all Argu template types
type IArgParserTemplate =
  /// returns a usage string for every union case
  abstract Usage: string

```

### Argu.CliPrefix

```fsharp
namespace Argu
/// Predefined CLI prefixes to be added
[<RequireQualifiedAccess>]
module CliPrefix =
  /// Single Dash prefix '-'
  [<Literal>]
  val Dash: string = "-"
  /// Double Dash prefix '--'
  [<Literal>]
  val DoubleDash: string = "--"
  /// No Cli Prefix
  [<Literal>]
  val None: string = ""

```

### Argu.ParseSource

```fsharp
namespace Argu
/// Source from which to parse arguments
[<System.Flags; Struct>]
type ParseSource =
  | None = 0
  | AppSettings = 1
  | CommandLine = 2
  | All = 3

```

### Argu.ErrorCode

```fsharp
namespace Argu
/// Error codes reported by Argu
[<Struct>]
type ErrorCode =
  | HelpText = 0
  | AppSettings = 1
  | CommandLine = 2
  | PostProcess = 3

```

### Argu.CliPosition

```fsharp
namespace Argu
/// Cli Position required to place argument
[<Struct>]
type CliPosition =
  | First = 1
  | Unspecified = 2
  | Last = 3

```

### Argu.ArguException

```fsharp
namespace Argu
/// Exception raised by Argu
type ArguException =
  inherit System.Exception
```

### Argu.ArguParseException

```fsharp
namespace Argu
/// Parse exception raised by Argu
type ArguParseException =
  inherit ArguException
  member ErrorCode: ErrorCode

```

### Argu.IExiter

```fsharp
namespace Argu
/// An interface for error handling in the argument parser
type IExiter =
  /// handle error of given message and error code
  abstract Exit: msg: string * errorCode: ErrorCode -> 'T
  /// IExiter identifier
  abstract Name: string

```

### Argu.ExceptionExiter

```fsharp
namespace Argu
/// Handles argument parser errors by raising an exception
type ExceptionExiter =
  interface IExiter
  new: unit -> ExceptionExiter

```

### Argu.ProcessExiter

```fsharp
namespace Argu
/// Handles argument parser errors by exiting the process
/// after printing a parse error.
type ProcessExiter =
  interface IExiter
  new: colorizerOption: (ErrorCode -> System.ConsoleColor option) option -> ProcessExiter
  new: unit -> ProcessExiter
  new: colorizer: (ErrorCode -> System.ConsoleColor option) -> ProcessExiter

```

### Argu.ArgumentType

```fsharp
namespace Argu
/// Argument parameter type identifier
[<Struct>]
type ArgumentType =
  | Primitive = 1
  | Optional = 2
  | List = 3
  | SubCommand = 4

```

### Argu.CustomAssignmentSeparator

```fsharp
namespace Argu
/// Describes the permitted separators between arguments and their values
type CustomAssignmentSeparator =
  {
    Separator: string
    TolerateSpacedArguments: bool
  }

```

### Argu.ArgumentCaseInfo

```fsharp
namespace Argu
/// Union argument metadata
[<NoEquality; NoComparison>]
type ArgumentCaseInfo =
  {
    /// Human readable name identifier
    Name: System.Lazy<string>
    /// Union case reflection identifier
    UnionCaseInfo: Reflection.UnionCaseInfo
    /// Type of argument parser
    ArgumentType: ArgumentType
    /// head element denotes primary command line arg
    CommandLineNames: System.Lazy<string list>
    /// name used in AppSettings
    AppSettingsName: System.Lazy<string option>
    /// Description of the parameter
    Description: System.Lazy<string>
    /// AppSettings parameter separator
    AppSettingsSeparators: string list
    /// AppSettings parameter split options
    AppSettingsSplitOptions: System.StringSplitOptions
    /// Mandated Cli position for the argument
    CliPosition: System.Lazy<CliPosition>
    /// Specifies that this argument is the main CLI command
    IsMainCommand: bool
    /// If specified, should consume remaining tokens from the CLI
    IsRest: System.Lazy<bool>
    /// Separator token used for EqualsAssignment syntax; e.g. '=' forces '--param=arg' syntax
    CustomAssignmentSeparator: System.Lazy<CustomAssignmentSeparator option>
    /// If specified, multiple parameters can be added in AppSettings in CSV form.
    AppSettingsCSV: System.Lazy<bool>
    /// Fails if no argument of this type is specified
    IsMandatory: System.Lazy<bool>
    /// Specifies that argument should be specified at most once in CLI
    IsUnique: System.Lazy<bool>
    /// Hide from Usage
    IsHidden: System.Lazy<bool>
    /// Declares that the parameter should gather any unrecognized CLI params
    IsGatherUnrecognized: System.Lazy<bool>
    /// Combine AppSettings with CLI inputs
    GatherAllSources: System.Lazy<bool>
  }

```
