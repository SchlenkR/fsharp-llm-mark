module Solution

open System
open FsHttp
open Given

let private idempotencyKey (number: string) =
    number
    |> String.map (fun c ->
        if (c >= 'a' && c <= 'z') ||
           (c >= 'A' && c <= 'Z') ||
           (c >= '0' && c <= '9') then
            c
        else
            '-')

let uploadRequest (server: string) (token: string) (receipt: Receipt) =
    let address =
        server + "/receipts/" + Uri.EscapeDataString receipt.Number

    let queryParams =
        ("shop", receipt.Shop)
        :: (receipt.Tags |> List.map (fun tag -> "tag", tag))

    let context =
        http {
            PUT address
            query queryParams
            AuthorizationBearer token
            Accept "application/json"
            header "Idempotency-Key" (idempotencyKey receipt.Number)
            multipart
        }

    let file =
        context
        |> Multipart.binaryPart receipt.Content "file" (Some receipt.FileName)
        |> MultipartElement.contentType "application/pdf" None

    match receipt.Note with
    | Some note ->
        file
        |> Multipart.textPart note "note" None
    | None ->
        file
