module Solution

open System
open FsHttp
open Given

let sanitize (s: string) =
    s.ToCharArray()
    |> Array.map (fun c ->
        if (c >= 'a' && c <= 'z')
           || (c >= 'A' && c <= 'Z')
           || (c >= '0' && c <= '9') then c
        else '-')
    |> System.String

let uploadRequest (server: string) (token: string) (receipt: Receipt) =
    let pathSegment = Uri.EscapeDataString receipt.Number
    let queryParts =
        [ "shop", receipt.Shop
          yield! (receipt.Tags |> List.map (fun t -> "tag", t)) ]
        |> List.map (fun (k, v) -> k + "=" + Uri.EscapeDataString v)
        |> String.concat "&"
    let url =
        server + "/receipts/" + pathSegment
        + (if queryParts = "" then "" else "?" + queryParts)
    let notePart =
        match receipt.Note with
        | Some note -> [ partValue "note" note ]
        | None -> []
    http {
        PUT url
        header "Authorization" ("Bearer " + token)
        Accept "application/json"
        header "Idempotency-Key" (sanitize receipt.Number)
        multipart [
            filePart "file" (receipt.FileName, receipt.Content, "application/pdf")
            yield! notePart
        ]
    }
