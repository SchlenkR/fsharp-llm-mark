module Solution

open Argu
open Given

type private ArguHandled(message: string) =
    inherit System.Exception(message)

type private NoExit() =
    interface IExiter with
        member _.Exit(msg, _) = raise (ArguHandled(msg))

type private ResizeArguments =
    | [<Mandatory; ExactlyOnce>] Width of int
    | [<MainCommand; Mandatory>] File of string
    with
        interface IArgParserTemplate with
            member this.Usage =
                match this with
                | Width _ -> "Width of the resized images."
                | File _ -> "Image file to resize."

type private CleanArguments =
    | Dry_Run
    with
        interface IArgParserTemplate with
            member this.Usage =
                match this with
                | Dry_Run -> "Show what would be cleaned without deleting anything."

type private Arguments =
    | [<CliPrefix(CliPrefix.None)>] Resize of ParseResult<ResizeArguments>
    | [<CliPrefix(CliPrefix.None)>] Clean of ParseResult<CleanArguments>
    with
        interface IArgParserTemplate with
            member this.Usage =
                match this with
                | Resize _ -> "Resize one or more images."
                | Clean _ -> "Clean up temporary files."

let private parser =
    ArgumentParser.Create<Arguments>(
        programName = "image-tool",
        errorHandler = NoExit())

let parse (args: string array) : Result<Given.Command, string> =
    try
        let parsed = parser.ParseCommandLine(inputs = args)

        if not (parsed.Contains <@ Resize @>) && not (parsed.Contains <@ Clean @>) then
            Error (parser.PrintUsage())
        elif parsed.Contains <@ Resize @> then
            let resize = parsed.GetResult <@ Resize @>
            let width = resize.GetResult <@ Width @>
            let files = resize.GetAllArgs <@ File @>
            Ok (ResizeImages (width, files))
        else
            let clean = parsed.GetResult <@ Clean @>
            if clean.Contains <@ Dry_Run @> then
                Ok (CleanUp Simulate)
            else
                Ok (CleanUp Delete)
    with
    | :? ArguHandled as ex -> Error ex.Message
    | ex -> Error ex.Message
