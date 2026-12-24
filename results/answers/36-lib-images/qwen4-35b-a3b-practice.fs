module Solution

open Given
open Argu

type ResizeArgs =
    | [<Mandatory>] Width of width: int
    | [<MainCommand; Mandatory>] Files of files: string list
    interface IArgParserTemplate with
        member s.Usage =
            match s with
            | Width _ -> "target width in pixels."
            | Files _ -> "the image files to resize."

and CleanArgs =
    | Dry_Run
    interface IArgParserTemplate with
        member s.Usage =
            match s with
            | Dry_Run -> "only simulate the cleanup, do not delete anything."

and [<RequireSubcommand>] TopArgs =
    | [<CliPrefix(CliPrefix.None)>] Resize of ParseResults<ResizeArgs>
    | [<CliPrefix(CliPrefix.None)>] Clean of ParseResults<CleanArgs>
    interface IArgParserTemplate with
        member s.Usage =
            match s with
            | Resize _ -> "resize the given images to a common width."
            | Clean _ -> "clean up temporary files."

let private parser = ArgumentParser.Create<TopArgs>(programName = "imgtool")

let parse (args: string array) : Result<Command, string> =
    try
        let results = parser.ParseCommandLine(inputs = args)
        match results.TryGetSubCommand() with
        | None -> Error(parser.PrintUsage())
        | Some top ->
            match top with
            | Resize r ->
                let all = r.GetAllResults()
                let width =
                    all
                    |> List.tryPick (function Width w -> Some w | _ -> None)
                let files =
                    all
                    |> List.collect (function Files fs -> fs | _ -> [])
                match width with
                | Some w -> Ok (ResizeImages (w, files))
                | None -> Error(parser.PrintUsage())
            | Clean r ->
                let mode =
                    if r.GetAllResults() |> List.contains Dry_Run then Simulate else Delete
                Ok (CleanUp mode)
    with
    | :? ArguParseException as e -> Error(e.Message)
    | e -> Error(e.Message)
