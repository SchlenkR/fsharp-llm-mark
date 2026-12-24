module Solution

open Argu
open Given

type ResizeArgs =
    | [<Mandatory>] Width of width: int
    | [<Mandatory; MainCommand>] Files of files: string list

    interface IArgParserTemplate with
        member this.Usage =
            match this with
            | Width _ -> "specify the width."
            | Files _ -> "specify the image files."

type CleanArgs =
    | Dry_Run

    interface IArgParserTemplate with
        member this.Usage =
            match this with
            | Dry_Run -> "simulate the cleanup without deleting files."

[<RequireSubcommand>]
type ImageArgs =
    | [<CliPrefix(CliPrefix.None)>] Resize of ParseResults<ResizeArgs>
    | [<CliPrefix(CliPrefix.None)>] Clean of ParseResults<CleanArgs>

    interface IArgParserTemplate with
        member this.Usage =
            match this with
            | Resize _ -> "resize images."
            | Clean _ -> "clean up files."

let private parser = ArgumentParser.Create<ImageArgs>(programName = "image")

let parse (args: string array) : Result<Command, string> =
    try
        let results = parser.ParseCommandLine(inputs = args, raiseOnUsage = true)
        match results.TryGetSubCommand() with
        | Some (Resize resizeArgs) ->
            let width = resizeArgs.GetResult Width
            let files = resizeArgs.GetResults Files |> List.concat
            Ok (ResizeImages (width, files))
        | Some (Clean cleanArgs) ->
            let mode =
                if cleanArgs.Contains Dry_Run then Simulate
                else Delete
            Ok (CleanUp mode)
        | None ->
            Error (parser.PrintUsage())
    with
    | :? ArguParseException as ex -> Error ex.Message
    | ex -> Error ex.Message
