module Solution

open Argu
open Given

type ResizeArguments =
    | [<Required; Unique>] Width of int
    | [<Required; MainCommand>] Files of string list

type CleanArguments =
    | DryRun

type ImageToolCommand =
    | [<AltCommandLine "resize">] Resize of ParseResults<ResizeArguments>
    | [<AltCommandLine "clean">] Clean of ParseResults<CleanArguments>

let private parser =
    ArgumentParser.Create<ImageToolCommand>(programName = "image-tool")

let parse (args: string array) : Result<Command, string> =
    try
        let results =
            parser.Parse(
                args,
                errorHandler = ErrorHandler.Throw,
                raiseOnUsage = true
            )

        match results.GetSubCommand() with
        | Some (Resize subResults) ->
            let width = subResults.GetResult Width
            let files = subResults.GetMainCommandResults()

            if List.isEmpty files then
                Error (subResults.Usage())
            else
                Ok (ResizeImages(width, files))
        | Some (Clean subResults) ->
            let mode =
                if subResults.Contains DryRun then Simulate
                else Delete

            Ok (CleanUp mode)
        | None ->
            Error (parser.Usage())
    with
    | ex -> Error ex.Message
