module Solution

open System
open Argu
open Given

type private ResizeArguments =
    | [<Mandatory; Unique>] Width of int
    | [<MainCommand; Mandatory>] Files of string
with
    interface IArgParserTemplate with
        member this.Usage =
            match this with
            | Width _ -> "width in pixels"
            | Files _ -> "image files to resize"

type private CleanArguments =
    | [<CustomCommandLine("dry-run")>] DryRun
with
    interface IArgParserTemplate with
        member this.Usage =
            match this with
            | DryRun -> "simulate the clean-up without deleting files"

type private Arguments =
    | [<CliPrefix(CliPrefix.None)>] Resize of ParseResults<ResizeArguments>
    | [<CliPrefix(CliPrefix.None)>] Clean of ParseResults<CleanArguments>
with
    interface IArgParserTemplate with
        member this.Usage =
            match this with
            | Resize _ -> "resize one or more images"
            | Clean _ -> "clean up generated files"

type private ParseFailure(message: string) =
    inherit Exception(message)

type private CaptureExiter() =
    interface IExiter with
        member _.Name = "capture"
        member _.Exit(message, _code) =
            raise (ParseFailure message)

let parse (args: string array) : Result<Command, string> =
    try
        let parser =
            ArgumentParser.Create<Arguments>(
                programName = "image-tool",
                errorHandler = (CaptureExiter() :> IExiter))

        if Array.isEmpty args then
            Error (parser.PrintUsage())
        else
            let results = parser.ParseCommandLine(args)

            match results.GetSubCommand() with
            | Resize resizeResults ->
                let width = resizeResults.GetResult(<@ ResizeArguments.Width @>)
                let files = resizeResults.GetResults(<@ ResizeArguments.Files @>)
                Ok (ResizeImages(width, files))
            | Clean cleanResults ->
                if cleanResults.Contains(<@ CleanArguments.DryRun @>) then
                    Ok (CleanUp Simulate)
                else
                    Ok (CleanUp Delete)
    with ex ->
        Error (ex.Message)
