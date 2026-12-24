module Solution

open Argu
open Given

type ResizeArgs =
    | [<Mandatory>] Width of int
    | [<MainCommand>] Files of string list

    interface IArgParserTemplate with
        member this.Usage =
            match this with
            | Width _ -> "Set the output width in pixels."
            | Files _ -> "Input image files."

and CleanArgs =
    | Dry_Run

    interface IArgParserTemplate with
        member this.Usage =
            match this with
            | Dry_Run -> "Simulate the cleanup without deleting files."

[<RequireSubcommand>]
type ImageToolArgs =
    | [<CliPrefix(CliPrefix.None)>] Resize of ParseResults<ResizeArgs>
    | [<CliPrefix(CliPrefix.None)>] Clean of ParseResults<CleanArgs>

    interface IArgParserTemplate with
        member this.Usage =
            match this with
            | Resize _ -> "Resize images."
            | Clean _ -> "Clean up files."

let private parser = ArgumentParser.Create<ImageToolArgs>(programName = "image-tool")

let parse (args: string array) : Result<Command, string> =
    try
        let results = parser.ParseCommandLine(inputs = args)
        match results.GetSubCommand() with
        | Resize resize ->
            let width = resize.GetResult Width
            let files = resize.GetResult Files
            Ok(ResizeImages(width, files))
        | Clean clean ->
            let mode = if clean.Contains Dry_Run then Simulate else Delete
            Ok(CleanUp mode)
    with
    | :? ArguParseException as ex -> Error ex.Message
    | ex -> Error ex.Message
