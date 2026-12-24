module Solution

open Argu
open Given

[<CliPrefix(CliPrefix.DoubleDash)>]
type ResizeArgs =
    | [<Mandatory; Unique>] Width of int
    | [<Mandatory; MainCommand>] Files of string list
    interface IArgParserTemplate with
        member this.Usage =
            match this with
            | Width _ -> "width in pixels"
            | Files _ -> "files to resize"

[<CliPrefix(CliPrefix.DoubleDash)>]
type CleanArgs =
    | Dry_Run
    interface IArgParserTemplate with
        member this.Usage =
            match this with
            | Dry_Run -> "simulate cleanup without deleting"

[<RequireSubcommand>]
type Args =
    | [<CliPrefix(CliPrefix.None)>] Resize of ParseResults<ResizeArgs>
    | [<CliPrefix(CliPrefix.None)>] Clean of ParseResults<CleanArgs>
    interface IArgParserTemplate with
        member this.Usage =
            match this with
            | Resize _ -> "resize images"
            | Clean _ -> "clean up"

let private parser =
    ArgumentParser.Create<Args>(programName = "image-tool", errorHandler = ExceptionExiter())

let parse (args: string array) : Result<Command, string> =
    try
        let results = parser.ParseCommandLine(inputs = args, raiseOnUsage = true)
        match results.TryGetSubCommand() with
        | Some (Resize sub) ->
            let width = sub.GetResult(Width)
            let files = sub.GetResult(Files)
            Ok (ResizeImages(width, files))
        | Some (Clean sub) ->
            if sub.Contains Dry_Run then Ok (CleanUp Simulate) else Ok (CleanUp Delete)
        | None ->
            Error (parser.PrintUsage())
    with
    | :? ArguParseException as e -> Error e.Message
    | :? ArguException as e -> Error e.Message
    | ex -> Error ex.Message
