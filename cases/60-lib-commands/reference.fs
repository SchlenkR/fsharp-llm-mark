module Solution

open Argu
open Given

type ResizeArgs =
    | [<Mandatory>] Width of pixels: int
    | [<MainCommand; Mandatory>] Files of file: string list
    interface IArgParserTemplate with
        member this.Usage =
            match this with
            | Width _ -> "target width in pixels"
            | Files _ -> "images to resize"

type CleanArgs =
    | Dry_Run
    interface IArgParserTemplate with
        member this.Usage =
            match this with
            | Dry_Run -> "only list what would be deleted"

type ImageArgs =
    | [<CliPrefix(CliPrefix.None)>] Resize of ParseResults<ResizeArgs>
    | [<CliPrefix(CliPrefix.None)>] Clean of ParseResults<CleanArgs>
    interface IArgParserTemplate with
        member this.Usage =
            match this with
            | Resize _ -> "resize images"
            | Clean _ -> "delete old images"

let private toCommand arguments =
    match arguments with
    | Resize it -> ResizeImages (it.GetResult Width, it.GetResults Files |> List.concat)
    | Clean it -> CleanUp (if it.Contains Dry_Run then Simulate else Delete)

let parse arguments =
    let parser = ArgumentParser.Create<ImageArgs>(programName = "images")

    try
        parser.ParseCommandLine(arguments).GetSubCommand() |> toCommand |> Ok
    with :? ArguException as error -> Error error.Message
