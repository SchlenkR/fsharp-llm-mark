module Solution

open Argu
open Given

type ResizeArguments =
    | [<Mandatory>] Width of int
    | [<MainCommand; Mandatory>] Files of files: string list

    interface IArgParserTemplate with
        member this.Usage =
            match this with
            | Width _ -> "the width to resize the images to."
            | Files _ -> "the images to resize."

and CleanArguments =
    | Dry_Run

    interface IArgParserTemplate with
        member this.Usage =
            match this with
            | Dry_Run -> "simulate the clean up without deleting anything."

and [<RequireSubcommand>] CommandLineArguments =
    | [<CliPrefix(CliPrefix.None)>] Resize of ParseResults<ResizeArguments>
    | [<CliPrefix(CliPrefix.None)>] Clean of ParseResults<CleanArguments>

    interface IArgParserTemplate with
        member this.Usage =
            match this with
            | Resize _ -> "resize images."
            | Clean _ -> "clean up unused files."

let private parser =
    ArgumentParser.Create<CommandLineArguments>(
        programName = "imgtool",
        errorHandler = ExceptionExiter())

let parse (args: string array) : Result<Command, string> =
    try
        let results = parser.ParseCommandLine(inputs = args, raiseOnUsage = true)
        match results.GetAllResults() with
        | [ Resize r ] ->
            let width = r.GetResult(Width)
            let files = r.GetResults(Files) |> List.concat
            Ok (ResizeImages(width, files))
        | [ Clean c ] ->
            Ok (CleanUp(if c.Contains Dry_Run then Simulate else Delete))
        | _ -> Error (parser.PrintUsage())
    with exn ->
        Error exn.Message
