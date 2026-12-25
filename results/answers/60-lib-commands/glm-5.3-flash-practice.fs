module Solution

open Argu
open Given

/// Arguments of the `resize` subcommand.
type ResizeArguments =
    | [<Mandatory>] Width of width: int
    | [<Mandatory; MainCommand>] Files of files: string list

    interface IArgParserTemplate with
        member this.Usage =
            match this with
            | Width _ -> "target width of the images in pixels."
            | Files _ -> "image files to resize."

/// Arguments of the `clean` subcommand.
type CleanArguments =
    | Dry_Run

    interface IArgParserTemplate with
        member this.Usage =
            match this with
            | Dry_Run -> "only report what would be removed."

/// The image tool's commands.
type ImageToolArguments =
    | [<CliPrefix(CliPrefix.None)>] Resize of ParseResults<ResizeArguments>
    | [<CliPrefix(CliPrefix.None)>] Clean of ParseResults<CleanArguments>

    interface IArgParserTemplate with
        member this.Usage =
            match this with
            | Resize _ -> "resize images to a common width."
            | Clean _ -> "remove files that are no longer needed."

let private parser = lazy (ArgumentParser.Create<ImageToolArguments>(programName = "imagetool"))

/// Reads the command line of the image tool.
let parse (args: string array) : Result<Command, string> =
    try
        let parser = parser.Force()
        let results = parser.ParseCommandLine(inputs = args, raiseOnUsage = true)
        match results.TryGetSubCommand() with
        | Some (Resize resize) ->
            let width = resize.GetResult <@ Width @>
            // Argu gathers each run of file names as one result; runs appear
            // in command line order, so concatenating keeps the file order.
            let files = resize.GetResults <@ Files @> |> List.concat
            Ok (ResizeImages (width, files))
        | Some (Clean clean) ->
            let mode = if clean.Contains <@ Dry_Run @> then Simulate else Delete
            Ok (CleanUp mode)
        | None ->
            // no command given: the usage text lists the available commands
            Error (parser.PrintUsage())
    with e ->
        // missing, unknown or malformed arguments and --help all surface
        // as Argu's own error/help text; nothing escapes, nothing exits
        Error e.Message
