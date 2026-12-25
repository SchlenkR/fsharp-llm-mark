module Solution

open Given

let parse (arguments: string array) : Result<Command, string> =
    match List.ofArray arguments with
    | "resize" :: "--width" :: width :: (_ :: _ as files) -> Ok (ResizeImages (int width, files))
    | ["clean"] -> Ok (CleanUp Delete)
    | ["clean"; "--dry-run"] -> Ok (CleanUp Simulate)
    | _ -> Error "Invalid arguments"
