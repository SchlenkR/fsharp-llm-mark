module Solution

open Argu
open Given

type ResizeArgs =
    | [<Mandatory>] Width of int
    | [<MainCommand; Mandatory>] Files of string list

type CleanArgs =
    | [<Unique>] DryRun

type Arguments =
    | [<CliPrefix(CliPrefix.None)>] Resize of ParseResults<ResizeArgs>
    | [<CliPrefix(CliPrefix.None)>] Clean of ParseResults<CleanArgs>

let parse (args: string array) : Result<Command, string> =
    try
        let parser = ArgumentParser.Create<Arguments>()
        let results = parser.Parse(args)
        if results.IsUsageRequested then
            Error (parser.PrintUsage())
        else
            match results.GetSubCommand() with
            | Resize r ->
                let width = r.GetResult <@ ResizeArgs.Width @>
                let files = r.GetResult <@ ResizeArgs.Files @>
                Ok (ResizeImages (width, files))
            | Clean c ->
                let mode =
                    if c.Contains <@ CleanArgs.DryRun @> then Simulate
                    else Delete
                Ok (CleanUp mode)
    with
    | :? ArguParseException as ex -> Error ex.Message
    | ex -> Error ex.Message
