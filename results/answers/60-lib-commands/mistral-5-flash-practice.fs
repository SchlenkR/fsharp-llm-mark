module Solution

open Argu
open Given

type ResizeArgs =
    | [<Mandatory; Unique>] Width of width: int
    | [<MainCommand; Mandatory>] Files of files: string list

    interface IArgParserTemplate with
        member this.Usage =
            match this with
            | Width _ -> "specify the width for the resized images."
            | Files _ -> "specify the image files to resize."

type CleanArgs =
    | Dry_Run

    interface IArgParserTemplate with
        member this.Usage =
            match this with
            | Dry_Run -> "simulate the clean-up without deleting files."

[<RequireSubcommand>]
type CliArgs =
    | [<CliPrefix(CliPrefix.None)>] Resize of ParseResults<ResizeArgs>
    | [<CliPrefix(CliPrefix.None)>] Clean of ParseResults<CleanArgs>

    interface IArgParserTemplate with
        member this.Usage =
            match this with
            | Resize _ -> "resize one or more images."
            | Clean _ -> "clean up image files."

let private parser = ArgumentParser.Create<CliArgs>(programName = "image-tool")

let parse (args: string array) : Result<Command, string> =
    try
        let results = parser.ParseCommandLine(inputs = args, raiseOnUsage = true)

        match results.GetSubCommand() with
        | Resize resizeResults ->
            let width = resizeResults.GetResult Width
            let files = resizeResults.GetResults Files |> List.concat
            Ok (ResizeImages (width, files))
        | Clean cleanResults ->
            let mode = if cleanResults.Contains Dry_Run then Simulate else Delete
            Ok (CleanUp mode)
    with
    | :? ArguParseException as ex -> Error ex.Message
    | ex -> Error ex.Message
