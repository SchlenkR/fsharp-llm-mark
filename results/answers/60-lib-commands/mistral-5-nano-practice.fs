module Solution

open Argu
open Given

type ResizeArgs =
    | [<Mandatory>] Width of width: int
    | [<MainCommand; Mandatory>] Files of files: string list
    interface IArgParserTemplate with
        member this.Usage =
            match this with
            | Width _ -> "Set the output width."
            | Files _ -> "Input image files."

and CleanArgs =
    | Dry_Run
    interface IArgParserTemplate with
        member this.Usage =
            match this with
            | Dry_Run -> "Simulate the cleanup."

[<RequireSubcommand>]
type ImageArgs =
    | [<CliPrefix(CliPrefix.None)>] Resize of ParseResults<ResizeArgs>
    | [<CliPrefix(CliPrefix.None)>] Clean of ParseResults<CleanArgs>
    interface IArgParserTemplate with
        member this.Usage =
            match this with
            | Resize _ -> "Resize images."
            | Clean _ -> "Clean up images."

let private parser = ArgumentParser.Create<ImageArgs>(programName = "image")

let parse (args: string array) : Result<Command, string> =
    try
        let results = parser.ParseCommandLine(inputs = args, raiseOnUsage = true)
        match results.GetSubCommand() with
        | Resize resize ->
            let width = resize.GetResult Width
            let files = resize.GetResults Files |> List.concat
            Ok (ResizeImages(width, files))
        | Clean clean ->
            let mode = if clean.Contains Dry_Run then Simulate else Delete
            Ok (CleanUp mode)
    with ex ->
        Error ex.Message
