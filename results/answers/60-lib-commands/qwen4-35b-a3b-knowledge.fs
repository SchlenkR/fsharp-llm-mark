module Solution

open Argu
open Given

type CliParser =
    | [<MainCommand; ExactlyOnce>] Resize of [<Mandatory>] width: int * [<Last>] files: string list
    | [<MainCommand; ExactlyOnce>] Clean of [<Flag("dry-run")>] dry_run: unit
with
    interface IArgParserTemplate with
        member x.Usage =
            match x with
            | Resize _ -> "Resize images to the given width."
            | Clean _ -> "Clean up image files."

let parse (args: string array) : Result<Command, string> =
    let parser = ArgumentParser.Create<CliParser>(programName = "imagetool")
    try
        let results = parser.Parse(args)
        match results.GetAllResults() with
        | [ Resize(width, files) ] -> Ok(ResizeImages(width, files))
        | [ Clean() ] ->
            if results.IsFlagPresent(CliParser.Clean()) then
                Ok(CleanUp Simulate)
            else
                Ok(CleanUp Delete)
        | _ -> Error "Unexpected parsing result."
    with
    | :? ArguParseException as ex -> Error ex.Message
