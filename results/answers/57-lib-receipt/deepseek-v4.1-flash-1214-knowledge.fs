module Solution

open System
open FsHttp
open Given

let uploadRequest (server: string) (token: string) (receipt: Receipt) =
    let encodedNumber = Uri.EscapeDataString receipt.Number

    let query =
        let shop = "shop=" + Uri.EscapeDataString receipt.Shop
        let tags =
            receipt.Tags
            |> List.map (fun tag -> "tag=" + Uri.EscapeDataString tag)
        String.concat "&" (shop :: tags)

    let url = server + "/receipts/" + encodedNumber + "?" + query

    let idempotencyKey =
        receipt.Number
        |> String.map (fun c ->
            if (c >= 'a' && c <= 'z')
               || (c >= 'A' && c <= 'Z')
               || (c >= '0' && c <= '9') then
                c
            else
                '-')

    let multipartBody =
        match receipt.Note with
        | Some note ->
            multipart {
                file "file" receipt.FileName receipt.Content "application/pdf"
                text "note" note
            }
        | None ->
            multipart {
                file "file" receipt.FileName receipt.Content "application/pdf"
            }

    httpRequest {
        PUT url
        header "Authorization" ("Bearer " + token)
        header "Accept" "application/json"
        header "Idempotency-Key" idempotencyKey
        body multipartBody
    }
