module Contract

open Given
open Solution

let read (args: string array) : Result<Command, string> = parse args

let sample: Result<Command, string> = read [| "resize"; "--width"; "800"; "cat.png"; "dog.png" |]
