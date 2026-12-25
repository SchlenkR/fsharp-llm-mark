module Solution

open System
open FsHttp
open Given

let uploadRequest (server: string) (token: string) (receipt: Receipt) =
    let pathNumber = Uri.EscapeDataString receipt.Number
    let url = server + "/receipts/" + pathNumber
    let query =
        ("shop", receipt.Shop)
        :: (receipt.Tags |> List.map (fun tag -> "tag", tag))
    let idempotencyKey =
        receipt.Number
        |> Seq.map (fun c ->
            if (c >= 'a' && c <= 'z') || (c >= 'A' && c <= 'Z') || (c >= '0' && c <= '9') then
                string c
            else
                "-")
        |> String.concat ""

    let request =
        put url
        |> Header.query query
        |> Header.authorizationBearer token
        |> Header.accept "application/json"
        |> Header.header "Idempotency-Key" idempotencyKey

    let multipartContext =
        (request :> Domain.IToMultipartContext).ToMultipartContext()

    let request =
        multipartContext
        |> Multipart.binaryPart receipt.Content "file" (Some receipt.FileName)
        |> MultipartElement.contentType "application/pdf" None

    match receipt.Note with
    | Some note ->
        request
        |> Multipart.textPart note "note" None
        :> Domain.IToRequest
    | None ->
        request :> Domain.IToRequest
