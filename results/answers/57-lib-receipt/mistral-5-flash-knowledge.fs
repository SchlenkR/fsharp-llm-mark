module Solution

open System
open FsHttp
open Given

let private sanitizeIdempotencyKey (value: string) =
    let characters =
        value
        |> Seq.map (fun c ->
            if (c >= 'a' && c <= 'z')
               || (c >= 'A' && c <= 'Z')
               || (c >= '0' && c <= '9') then
                c
            else
                '-')
        |> Seq.toArray

    System.String(characters)

let uploadRequest (server: string) (token: string) (receipt: Receipt) =
    let address =
        server + "/receipts/" + Uri.EscapeDataString(receipt.Number)

    let queryParameters =
        ("shop", receipt.Shop)
        :: (receipt.Tags |> List.map (fun tag -> "tag", tag))

    let parts =
        [ yield Multipart.file "file" receipt.FileName "application/pdf" receipt.Content
          match receipt.Note with
          | Some note -> yield Multipart.text "note" note
          | None -> () ]

    http {
        PUT address
        query queryParameters
        header "Authorization" ("Bearer " + token)
        header "Accept" "application/json"
        header "Idempotency-Key" (sanitizeIdempotencyKey receipt.Number)
        body
        multipart parts
    }
