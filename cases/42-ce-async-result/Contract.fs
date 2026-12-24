module Contract

open System
open Solution

type CopyError =
    | CannotOpen of name: string
    | Empty
    | TooLong of length: int

let copy
    (openFile: string -> Async<Result<'file, CopyError>>)
    (read: 'file -> Async<string>)
    (check: string -> Result<unit, CopyError>)
    (name: string)
    : Async<Result<int, CopyError>> when 'file :> IDisposable =
    asyncResult {
        use! file = openFile name
        let! text = read file
        do! check text

        if text = "" then
            return! Error Empty

        return text.Length
    }
