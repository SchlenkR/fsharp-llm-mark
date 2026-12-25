module Solution

open Argu
open Given

type ResizeArgs =
    | [<Mandatory>] Width of int
    | [<Main; Mandatory>] Files of string list
    interface IArgParserArgumentUsage with
        member _.AlternateCommandLineValues = []
        member _.HelpText = "Resize images"
        member _.DefaultValue = None

type CleanArgs =
    | DryRun
    interface IArgParserArgumentUsage with
        member _.AlternateCommandLineValues = []
        member _.HelpText = "Clean up"
        member _.DefaultValue = None

type Args =
    | Resize of ResizeArgs
    | Clean of CleanArgs
    interface IArgParserArgumentUsage with
        member _.AlternateCommandLineValues = []
        member _.HelpText = "Image tool"
        member _.DefaultValue = None

let parse (args: string array) : Result<Command, string> =
    try
        let parser = ArgumentParser.Create<Args>("image-tool")
        let results = parser.Parse(args)
        match results.TryGetSubCommand<ResizeArgs>() with
        | Some (_, subResults) ->
            Ok (ResizeImages (subResults.GetArgument(Width), subResults.GetAllArguments(Files)))
        | None ->
            match results.TryGetSubCommand<CleanArgs>() with
            | Some (_, subResults) ->
                if subResults.Contains(DryRun) then
                    Ok (CleanUp Simulate)
                else
                    Ok (CleanUp Delete)
            | None ->
                Error (parser.GetHelpText())
    with
    | :? ArgumentParseException as ex -> Error ex.Message
    | :? HelpDisplayedException as ex -> Error ex.Message
    | ex -> Error ex.Message
