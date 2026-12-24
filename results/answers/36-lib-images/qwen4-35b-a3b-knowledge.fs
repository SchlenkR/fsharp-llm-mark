module Solution

open Given
open Argu

type ResizeArgs =
    | [<Mandatory>] Width of width: int
    | [<Rest>] Files of files: string list
with
    interface IArgParserTemplate with
        member s.Usage =
            match s with
            | Width _ -> "the target width in pixels"
            | Files _ -> "the image files to resize"

type CleanArgs =
    | [<AltCommandLine("--dry-run")>] DryRun
with
    interface IArgParserTemplate with
        member s.Usage =
            match s with
            | DryRun -> "only simulate the cleanup, do not delete anything"

type MainArgs =
    | [<SubCommand>] Resize of ParseResults<ResizeArgs>
    | [<SubCommand>] Clean of ParseResults<CleanArgs>
with
    interface IArgParserTemplate with
        member s.Usage =
            match s with
            | Resize _ -> "resize the given image files to a target width"
            | Clean _ -> "clean up temporary files"

let parse (args: string array) : Result<Command, string> =
    try
        let parser = ArgumentParser.Create<MainArgs>(programName = "imgtool")
        let results = parser.Parse(args)
        match results.GetAllResults() with
        | [ Resize sub ] ->
            let subResults = sub.GetAllResults()
            let width =
                subResults
                |> List.tryPick (fun r -> match r with Width w -> Some w | _ -> None)
            let files =
                subResults
                |> List.tryPick (fun r -> match r with Files f -> Some f | _ -> None)
            match width, files with
            | Some w, Some fs when not (List.isEmpty fs) -> Ok (ResizeImages (w, fs))
            | _ -> Error "The --width option and at least one file are required."
        | [ Clean sub ] ->
            let simulate =
                sub.GetAllResults()
                |> List.exists (fun r -> match r with DryRun -> true | _ -> false)
            Ok (CleanUp (if simulate then Simulate else Delete))
        | _ -> Error "A command is required. Available commands: resize, clean."
    with ex ->
        Error ex.Message
