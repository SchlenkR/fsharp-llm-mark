module Solution

open Argu
open Given

type ResizeArgs =
    | [<ExactlyOnce>] Width of int
    | [<MainCommand; ExactlyOnce>] Files of string list

    interface IArgParserTemplate with
        member this.Usage =
            match this with
            | Width _ -> "target width in pixels"
            | Files _ -> "one or more image files"

type CleanArgs =
    | [<Unique; CustomCommandLine("--dry-run")>] DryRun

    interface IArgParserTemplate with
        member this.Usage =
            match this with
            | DryRun -> "show what would be deleted without deleting anything"

type ImageCommands =
    | [<CliPrefix(CliPrefix.None)>] Resize of ResizeArgs
    | [<CliPrefix(CliPrefix.None)>] Clean of CleanArgs

    interface IArgParserTemplate with
        member this.Usage =
            match this with
            | Resize _ -> "resize one or more images"
            | Clean _ -> "clean up files"

let parse (args: string array) : Result<Command, string> =
    try
        let parser = ArgumentParser.Create<ImageCommands>(programName = "image-tool")
        let results = parser.Parse(args)

        if results.IsUsageRequested then
            Error(parser.PrintUsage())
        else
            match results.GetSubCommand() with
            | Some (name, subResults) ->
                match (string name).ToLowerInvariant() with
                | "resize" ->
                    let width = subResults.GetResult(Width)
                    let files = subResults.GetResult(Files)
                    Ok(ResizeImages(width, files))
                | "clean" ->
                    let mode =
                        if subResults.Contains(DryRun) then
                            Simulate
                        else
                            Delete
                    Ok(CleanUp mode)
                | _ ->
                    Error(parser.PrintUsage())
            | None ->
                Error(parser.PrintUsage())
    with ex ->
        Error ex.Message
