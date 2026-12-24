module Solution

open System
open Argu
open Given

type ResizeArgs =
    | [<Mandatory>] Width of width: int
    | [<Mandatory; Gather>] Files of path: string

type CleanArgs =
    | [<AltCommandLine("--dry-run")>] Dry_Run

type Cli =
    | [<AltCommandLine("resize")>] Resize of ParseResults<ResizeArgs>
    | [<AltCommandLine("clean")>] Clean of ParseResults<CleanArgs>
    interface IArgParserTemplate with
        member s.Usage =
            match s with
            | Resize _ -> "resize images to a given width"
            | Clean _ -> "clean up temporary files"

type private ThrowingHandler() =
    interface IExceptionHandler with
        member _.Handle(exn: exn, _: ErrorCode) : unit = raise exn
        member _.HandleError(message: string, _: ErrorCode) : unit = raise (ArguException(message))

let private handler =
    ThrowingHandler() :> IExceptionHandler

let parse (args: string array) : Result<Command, string> =
    try
        let parser = ArgumentParser.Create<Cli>()
        let results = parser.Parse(args, ignoreMissing = false, errorHandler = handler)

        match results.GetAllResults() with
        | [ Resize r ] ->
            let width = r.GetResult Width
            let files = r.GetResults Files
            Ok (ResizeImages (width, files))
        | [ Clean c ] ->
            let mode = if c.Contains Dry_Run then Simulate else Delete
            Ok (CleanUp mode)
        | _ ->
            Error (parser.PrintUsage())
    with
    | e -> Error e.Message
