module Solution

open System
open FsHttp
open Given

let uploadRequest (server: string) (token: string) (receipt: Receipt) : Request =
    let idempotencyKey =
        receipt.Number
        |> Seq.map (fun c ->
            if (c >= 'a' && c <= 'z') || (c >= 'A' && c <= 'Z') || (c >= '0' && c <= '9') then c else '-')
        |> Seq.toArray
        |> String

    let url = server + "/receipts/" + Uri.EscapeDataString receipt.Number

    let parts =
        let filePart = MultipartPart.file "file" receipt.FileName "application/pdf" receipt.Content
        match receipt.Note with
        | Some note -> [ filePart; MultipartPart.text "note" note ]
        | None -> [ filePart ]

    Request.put url
    |> Request.queryParam "shop" receipt.Shop
    |> List.fold (fun req tag -> Request.queryParam "tag" tag req) receipt.Tags
    |> Request.header "Authorization" ("Bearer " + token)
    |> Request.header "Accept" "application/json"
    |> Request.header "Idempotency-Key" idempotencyKey
    |> Request.multipart parts
