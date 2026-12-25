module Solution

open Argu
open Given

type ResizeArgs =
    | [<Mandatory>] Width of int
    | [<MainCommand; Mandatory>] Files of string list
    interface IArgParserTemplate with
        member this.Usage =
            match this with
            | Width _ -> "width of the resized image"
            | Files _ -> "files to resize"

type CleanArgs =
    | Dry_Run
    interface IArgParserTemplate with
        member this.Usage =
            match this with
            | Dry_Run -> "simulate the cleanup"

[<RequireSubcommand>]
type CliArgs =
    | [<CliPrefix(CliPrefix.None)>] Resize of ParseResults<ResizeArgs>
    | [<CliPrefix(CliPrefix.None)>] Clean of ParseResults<CleanArgs>
    interface IArgParserTemplate with
        member this.Usage =
            match this with
            | Resize _ -> "resize images"
            | Clean _ -> "clean up"

let private parser =
    ArgumentParser.Create<CliArgs>(programName = "image", errorHandler = ExceptionExiter())

let parse (args: string array) : Result<Command, string> =
    try
        let results = parser.ParseCommandLine(inputs = args, raiseOnUsage = true)
        match results.GetSubCommand() with
        | Resize sub ->
            let width = sub.GetResult(ResizeArgs.Width)
            let files = sub.GetResults(ResizeArgs.Files) |> List.concat
            Ok (ResizeImages (width, files))
        | Clean sub ->
            let mode = if sub.Contains(CleanArgs.Dry_Run) then Simulate else Delete
            Ok (CleanUp mode)
    with
    | :? ArguParseException as e -> Error e.Message
    | ex -> Error ex.Message
