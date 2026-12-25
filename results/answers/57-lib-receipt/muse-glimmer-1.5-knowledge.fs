module Solution

open System.Net.Http
open FsHttp
open Given

let uploadRequest (server: string) (token: string) (receipt: Receipt) =
    let isAlphanumeric (c: char) =
        (c >= 'a' && c <= 'z') || (c >= 'A' && c <= 'Z') || (c >= '0' && c <= '9')

    let idempotencyKey =
        receipt.Number
        |> String.map (fun c -> if isAlphanumeric c then c else '-')

    let filePart =
        MultipartFormDataPart.file "file" receipt.FileName "application/pdf" receipt.Content

    let parts =
        match receipt.Note with
        | Some note -> [ filePart; MultipartFormDataPart.text "note" note ]
        | None -> [ filePart ]

    let request =
        Request.create HttpMethod.Put server
        |> Request.appendPathSegment "receipts"
        |> Request.appendPathSegment receipt.Number
        |> Request.queryParam "shop" receipt.Shop

    let request =
        receipt.Tags
        |> List.fold (fun request tag -> Request.queryParam "tag" tag request) request

    request
    |> Request.header "Authorization" ("Bearer " + token)
    |> Request.header "Accept" "application/json"
    |> Request.header "Idempotency-Key" idempotencyKey
    |> Request.body (Body.multipartFormData parts)
