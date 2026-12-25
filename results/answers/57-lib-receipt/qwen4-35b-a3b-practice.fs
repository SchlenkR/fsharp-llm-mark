module Solution

open System
open FsHttp
open Given

let private escapeData (value: string) = Uri.EscapeDataString value

let private idempotencyKey (number: string) =
    System.String
        (Array.init
            number.Length
            (fun i ->
                let c = number.[i]

                if (c >= 'a' && c <= 'z') || (c >= 'A' && c <= 'Z') || (c >= '0' && c <= '9') then
                    c
                else
                    '-'))

let private buildUrl (server: string) (receipt: Receipt) =
    let parts =
        seq {
            yield "shop=" + escapeData receipt.Shop

            for tag in receipt.Tags do
                yield "tag=" + escapeData tag
        }
        |> Seq.toArray

    let query = System.String.Join("&", parts)
    sprintf "%s/receipts/%s?%s" (server.TrimEnd '/') (escapeData receipt.Number) query

let uploadRequest (server: string) (token: string) (receipt: Receipt) : Domain.IToRequest =
    let url = buildUrl server receipt
    let key = idempotencyKey receipt.Number

    match receipt.Note with
    | Some note ->
        http {
            PUT url
            AuthorizationBearer token
            Accept "application/json"
            header "Idempotency-Key" key
            multipart
            binaryPart receipt.Content "file" receipt.FileName
            ContentType "application/pdf"
            textPart note "note"
        }
    | None ->
        http {
            PUT url
            AuthorizationBearer token
            Accept "application/json"
            header "Idempotency-Key" key
            multipart
            binaryPart receipt.Content "file" receipt.FileName
            ContentType "application/pdf"
        }
