module Solution

open Argu
open Given

type ResizeArgs =
    | [<ExactlyOnce>] Width of width: int
    | [<MainCommand; Mandatory>] Files of file: string list

    interface IArgParserTemplate with
        member this.Usage =
            match this with
            | Width _ -> "specify the width for the resized images."
            | Files _ -> "files to resize."

type CleanArgs =
    | Dry_Run

    interface IArgParserTemplate with
        member this.Usage =
            match this with
            | Dry_Run -> "simulate the clean-up without deleting anything."

[<RequireSubcommand>]
type Args =
    | [<CliPrefix(CliPrefix.None)>] Resize of ParseResults<ResizeArgs>
    | [<CliPrefix(CliPrefix.None)>] Clean of ParseResults<CleanArgs>

    interface IArgParserTemplate with
        member this.Usage =
            match this with
            | Resize _ -> "resize images."
            | Clean _ -> "clean up."

let private parser =
    ArgumentParser.Create<Args>(programName = "image-tool", errorHandler = ExceptionExiter())

let parse (args: string array) : Result<Command, string> =
    try
        let results = parser.ParseCommandLine(inputs = args, raiseOnUsage = true)

        match results.GetSubCommand() with
        | Resize sub ->
            let width = sub.GetResult(Width, defaultValue = 0)
            let files = sub.GetResults(Files) |> List.concat
            Ok(ResizeImages(width, files))
        | Clean sub ->
            if sub.Contains Dry_Run then
                Ok(CleanUp Simulate)
            else
                Ok(CleanUp Delete)
    with
    | :? ArguParseException as e -> Error e.Message
    | :? ArguException as e -> Error e.Message
    | ex -> Error ex.Message
