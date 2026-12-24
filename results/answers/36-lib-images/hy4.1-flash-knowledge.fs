module Solution

open Argu
open Given

[<CliPrefix(CliPrefix.DoubleDash)>]
type ResizeArguments =
    | [<ExactlyOnce>] Width of width: int
    | [<MainCommand; ExactlyOnce>] First_File of file: string
    | [<MainCommand; Extras>] Remaining_Files of files: string list

    interface IArgParserTemplate with
        member this.Usage =
            match this with
            | Width _ -> "the target width in pixels."
            | First_File _ -> "the first image file."
            | Remaining_Files _ -> "additional image files."

[<CliPrefix(CliPrefix.DoubleDash)>]
type CleanArguments =
    | Dry_Run

    interface IArgParserTemplate with
        member this.Usage =
            match this with
            | Dry_Run -> "simulate cleanup without deleting files."

[<CliPrefix(CliPrefix.DoubleDash)>]
type CommandLineArguments =
    | [<SubCommand; CliPrefix(CliPrefix.None)>] Resize of ParseResults<ResizeArguments>
    | [<SubCommand; CliPrefix(CliPrefix.None)>] Clean of ParseResults<CleanArguments>

    interface IArgParserTemplate with
        member this.Usage =
            match this with
            | Resize _ -> "resize one or more images."
            | Clean _ -> "clean up temporary files."

let private parser = ArgumentParser.Create<CommandLineArguments>(programName = "image-tool")

let parse (args: string array) : Result<Command, string> =
    try
        let results = parser.Parse args

        match results.TryGetResult <@ Resize @> with
        | Some resize ->
            let width = resize.GetResult <@ Width @>
            let first = resize.GetResult <@ First_File @>
            let rest = defaultArg (resize.TryGetResult <@ Remaining_Files @>) []
            Ok(ResizeImages(width, first :: rest))
        | None ->
            match results.TryGetResult <@ Clean @> with
            | Some clean ->
                let mode = if clean.Contains <@ Dry_Run @> then Simulate else Delete
                Ok(CleanUp mode)
            | None ->
                Error(parser.PrintUsage())
    with
    | :? ArguParseException as ex -> Error ex.Message
    | ex ->
        match ex.InnerException with
        | :? ArguParseException as inner -> Error inner.Message
        | _ -> Error ex.Message
