module Solution

open Argu
open Given

type ImageToolArguments =
    | [<CliPrefix(CliPrefix.None)>] Resize of ParseResult<ResizeArguments>
    | [<CliPrefix(CliPrefix.None)>] Clean of ParseResult<CleanArguments>

and ResizeArguments =
    | [<Mandatory>] Width of int
    | [<MainCommand; Mandatory>] Files of string list

and CleanArguments =
    | DryRun

let private raiseArguError (message: string) : unit =
    raise (System.Exception(message))

let parse (args: string array) : Result<Command, string> =
    try
        let parser =
            ArgumentParser.Create<ImageToolArguments>(
                programName = "image-tool",
                helpHandler = raiseArguError,
                errorHandler = raiseArguError,
                regrade = true)

        let results = parser.Parse args

        match results.GetSubCommand() with
        | Some (Resize resizeResults) ->
            let width = resizeResults.GetResult Width
            let files = resizeResults.GetResult Files
            Ok (ResizeImages(width, files))
        | Some (Clean cleanResults) ->
            let mode =
                if cleanResults.Contains DryRun then Simulate
                else Delete
            Ok (CleanUp mode)
        | None ->
            Error (parser.Usage)
    with
    | :? ArguParseException as ex ->
        Error ex.Message
    | ex ->
        Error ex.Message
