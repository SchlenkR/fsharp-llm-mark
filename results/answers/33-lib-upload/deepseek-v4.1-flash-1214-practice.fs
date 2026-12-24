module Solution

open System
open FsHttp
open Given

let private sanitizeKey (value: string) =
    value
    |> String.map (fun c ->
        if (c >= 'a' && c <= 'z') || (c >= 'A' && c <= 'Z') || (c >= '0' && c <= '9') then
            c
        else
            '-')

let uploadRequest (server: string) (token: string) (receipt: Receipt) =
    let url = server + "/receipts/" + Uri.EscapeDataString receipt.Number
    let queryParams =
        ("shop", receipt.Shop)
        :: (receipt.Tags |> List.map (fun tag -> ("tag", tag)))

    let headerContext =
        put url
        |> FsHttp.Dsl.Header.authorizationBearer token
        |> FsHttp.Dsl.Header.accept "application/json"
        |> FsHttp.Dsl.Header.header "Idempotency-Key" (sanitizeKey receipt.Number)
        |> FsHttp.Dsl.Header.query queryParams

    let filePart =
        headerContext
        |> FsHttp.Dsl.Multipart.binaryPart receipt.Content "file" (Some receipt.FileName)
        |> FsHttp.Dsl.MultipartElement.contentType "application/pdf" None

    match receipt.Note with
    | Some note ->
        filePart
        |> FsHttp.Dsl.Multipart.textPart note "note" None
    | None ->
        filePart
