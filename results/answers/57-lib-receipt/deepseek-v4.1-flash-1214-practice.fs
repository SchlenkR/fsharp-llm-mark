module Solution

open System
open FsHttp
open Given

let uploadRequest (server: string) (token: string) (receipt: Receipt) =
    let encodedNumber = Uri.EscapeDataString receipt.Number
    let url = server.TrimEnd('/') + "/receipts/" + encodedNumber
    let queryParams =
        ("shop", receipt.Shop)
        :: (receipt.Tags |> List.map (fun tag -> ("tag", tag)))
    let idempotencyKey =
        receipt.Number
        |> String.map (fun c ->
            if (c >= 'a' && c <= 'z') || (c >= 'A' && c <= 'Z') || (c >= '0' && c <= '9') then c
            else '-')
    let baseContext =
        put url
        |> Header.authorizationBearer token
        |> Header.accept "application/json"
        |> Header.header "Idempotency-Key" idempotencyKey
        |> Header.query queryParams
    let filePart =
        baseContext
        |> Multipart.binaryPart receipt.Content "file" (Some receipt.FileName)
        |> MultipartElement.contentType "application/pdf" None
    match receipt.Note with
    | Some note ->
        filePart
        |> Multipart.textPart note "note" None
    | None ->
        filePart
