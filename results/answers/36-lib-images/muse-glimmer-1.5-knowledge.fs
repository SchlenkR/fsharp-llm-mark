module Solution

open Argu
open Given

type ResizeArgs =
    | [<Mandatory>] [<Constant("resize")>] Resize
    | [<Mandatory>] [<Field>] Width of int
    | [<Mandatory>] [<Remaining>] Files of string list

type CleanArgs =
    | [<Constant("clean")>] Clean
    | [<Flag>] DryRun

type Args =
    | [<SubCommand>] Resize of ResizeArgs
    | [<SubCommand>] Clean of CleanArgs

let private parser = ArgumentParser.Create<Args>("image tool", ignore)

let parse (args: string array) : Result<Command, string> =
    try
        match parser.TryParseCommandLine(args) with
        | Error ex -> Error ex.Message
        | Ok results ->
            match results.GetSubCommand() with
            | Resize resizeArgs ->
                let width = resizeArgs.GetResult(Width)
                let files = resizeArgs.GetResult(Files)
                if List.isEmpty files then
                    Error "Missing required argument: Files"
                else
                    Ok (ResizeImages(width, files))
            | Clean cleanArgs ->
                if cleanArgs.Contains(DryRun) then
                    Ok (CleanUp Simulate)
                else
                    Ok (CleanUp Delete)
    with
    | :? CommandLineException as ex -> Error ex.Message
    | ex -> Error ex.Message
