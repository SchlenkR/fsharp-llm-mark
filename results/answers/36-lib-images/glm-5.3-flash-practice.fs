module Solution

open Argu
open Given

[<CliPrefix(CliPrefix.DoubleDash)>]
type ResizeArgs =
    | [<Mandatory>] Width of width: int
    | [<MainCommand; ExactlyOnce>] Files of files: string list

    interface IArgParserTemplate with
        member s.Usage =
            match s with
            | Width _ -> "width of the resized images."
            | Files _ -> "image files to resize."

[<CliPrefix(CliPrefix.DoubleDash)>]
type CleanArgs =
    | Dry_Run

    interface IArgParserTemplate with
        member s.Usage =
            match s with
            | Dry_Run -> "only show what would be deleted."

[<CliPrefix(CliPrefix.None)>]
type Args =
    | Resize of ParseResults<ResizeArgs>
    | Clean of ParseResults<CleanArgs>

    interface IArgParserTemplate with
        member s.Usage =
            match s with
            | Resize _ -> "resize images."
            | Clean _ -> "clean up files."

let exiter = ExceptionExiter() :> IExiter
let parser =
    ArgumentParser.Create<Args>(programName = "imgtool", errorHandler = exiter)

let parse (args: string array) : Result<Command, string> =
    try
        let results = parser.ParseCommandLine(inputs = args, raiseOnUsage = true)
        match results.GetAllResults() with
        | [ Resize r ] ->
            let width = r.GetResult <@ Width @>
            let files = r.GetResult <@ Files @>
            Ok (ResizeImages (width, files))
        | [ Clean c ] ->
            if c.Contains Dry_Run then Ok (CleanUp Simulate) else Ok (CleanUp Delete)
        | _ -> Error (parser.PrintUsage())
    with
    | :? ArguParseException as e -> Error e.Message
    | e -> Error e.Message
