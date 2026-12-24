module Solution

open Argu
open Given

type ResizeArgs =
    | [<Mandatory>] Width of int
    | [<MainCommand; Mandatory>] Files of files: string list

    interface IArgParserTemplate with
        member this.Usage =
            match this with
            | Width _ -> "width of the resized images."
            | Files _ -> "images to resize."

and CleanArgs =
    | Dry_Run

    interface IArgParserTemplate with
        member this.Usage =
            match this with
            | Dry_Run -> "simulate cleaning without deleting anything."

and [<RequireSubcommand>] CliArgs =
    | [<CliPrefix(CliPrefix.None)>] Resize of ParseResults<ResizeArgs>
    | [<CliPrefix(CliPrefix.None)>] Clean of ParseResults<CleanArgs>

    interface IArgParserTemplate with
        member this.Usage =
            match this with
            | Resize _ -> "resize images."
            | Clean _ -> "clean up."

let private parser = ArgumentParser.Create<CliArgs>(programName = "image")

let parse (args: string array) : Result<Command, string> =
    try
        let results = parser.ParseCommandLine(inputs = args, raiseOnUsage = true)
        match results.GetAllResults() with
        | [ Resize r ] ->
            let width = r.GetResult(<@ Width @>)
            let files = r.GetResults(<@ Files @>) |> List.concat
            Ok(ResizeImages(width, files))
        | [ Clean c ] ->
            let mode = if c.Contains <@ Dry_Run @> then Simulate else Delete
            Ok(CleanUp mode)
        | _ -> Error(parser.PrintUsage())
    with e ->
        Error e.Message
