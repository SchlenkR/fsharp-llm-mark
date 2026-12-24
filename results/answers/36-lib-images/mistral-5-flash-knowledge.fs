module Solution

open Argu
open Given

type ResizeArguments =
    | [<Mandatory; Unique>] Width of int
    | [<MainCommand; Mandatory>] Files of string list
    with
        interface IArgParserTemplate with
            member this.Usage =
                match this with
                | Width _ -> "target width in pixels"
                | Files _ -> "image files to resize, kept in order"

type CleanArguments =
    | [<Unique>] Dry_Run
    with
        interface IArgParserTemplate with
            member this.Usage =
                match this with
                | Dry_Run -> "show what would be deleted without deleting it"

type CliArguments =
    | [<CliPrefix(CliPrefix.None)>] Resize of ParseResults<ResizeArguments>
    | [<CliPrefix(CliPrefix.None)>] Clean of ParseResults<CleanArguments>
    with
        interface IArgParserTemplate with
            member this.Usage =
                match this with
                | Resize _ -> "resize one or more images"
                | Clean _ -> "clean up images"

let private parser =
    ArgumentParser.Create<CliArguments>(
        programName = "image-tool",
        errorHandler = Reraise())

let parse (args: string array) : Result<Command, string> =
    try
        let results = parser.ParseCommandLine(args, raiseOnUsage = false)

        if results.IsUsageRequested then
            Error(parser.PrintUsage())
        else
            match results.TryGetSubCommand() with
            | Some (Resize resize) ->
                let width = resize.GetResult(<@ Width @>)
                let files = resize.GetResult(<@ Files @>)
                Ok(ResizeImages(width, files))
            | Some (Clean clean) ->
                let mode =
                    if clean.Contains(<@ Dry_Run @>) then Simulate
                    else Delete
                Ok(CleanUp mode)
            | None ->
                Error(parser.PrintUsage())
    with
    | ex -> Error ex.Message
