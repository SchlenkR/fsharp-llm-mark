module Solution

open Given
open Argu

type ResizeArgs =
    | [<Mandatory>] Width of width: int
    | [<Mandatory; MainCommand>] Files of files: string list
with
    interface IArgParserTemplate with
        member s.Usage =
            match s with
            | Width _ -> "target width in pixels."
            | Files _ -> "the image files to resize."

and CleanArgs =
    | [<AltCommandLine("--dry-run")>] DryRun
with
    interface IArgParserTemplate with
        member s.Usage =
            match s with
            | DryRun -> "only simulate the cleanup, do not delete anything."

and TopArgs =
    | [<CliPrefix(CliPrefix.None)>] Resize of ParseResults<ResizeArgs>
    | [<CliPrefix(CliPrefix.None)>] Clean of ParseResults<CleanArgs>
with
    interface IArgParserTemplate with
        member s.Usage =
            match s with
            | Resize _ -> "resize the given images to a common width."
            | Clean _ -> "clean up the working directory."

let private parser = ArgumentParser.Create<TopArgs>(programName = "image")

let parse (args: string array) : Result<Command, string> =
    try
        let results = parser.ParseCommandLine(inputs = args, raiseOnUsage = true)
        match results.TryGetSubCommand() with
        | None -> Error (parser.PrintUsage())
        | Some cmd ->
            match cmd with
            | TopArgs.Resize r ->
                let width = r.GetResult(ResizeArgs.Width)
                let files = r.GetResults(ResizeArgs.Files) |> List.concat
                Ok (ResizeImages (width, files))
            | TopArgs.Clean r ->
                Ok (CleanUp (if r.Contains CleanArgs.DryRun then Simulate else Delete))
    with
    | :? ArguParseException as e -> Error e.Message
    | e -> Error e.Message
