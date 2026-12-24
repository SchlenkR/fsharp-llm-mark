module Solution

open System
open FsHttp
open Given

let private sanitizeKey (value: string) =
    value
    |> String.map (fun c ->
        if (c >= 'a' && c <= 'z') || (c >= 'A' && c <= 'Z') || (c >= '0' && c <= '9') then c
        else '-')

let uploadRequest (server: string) (token: string) (receipt: Receipt) : Domain.IToRequest =
    let url = sprintf "%s/receipts/%s" server (Uri.EscapeDataString receipt.Number)
    let queryParams =
        ("shop", receipt.Shop) :: (receipt.Tags |> List.map (fun tag -> "tag", tag))

    let request =
        http {
            PUT url
            query queryParams
            AuthorizationBearer token
            Accept "application/json"
            header "Idempotency-Key" (sanitizeKey receipt.Number)
        }

    let withFile =
        request
        |> Multipart.binaryPart receipt.Content "file" (Some receipt.FileName)
        |> MultipartElement.contentType "application/pdf" None

    match receipt.Note with
    | Some note ->
        withFile
        |> Multipart.textPart note "note" None
        :> Domain.IToRequest
    | None -> withFile :> Domain.IToRequest
