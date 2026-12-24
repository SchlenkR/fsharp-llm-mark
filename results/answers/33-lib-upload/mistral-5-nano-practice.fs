module Solution

open System
open FsHttp
open Given

let uploadRequest (server: string) (token: string) (receipt: Receipt) =
    let idempotencyKey =
        receipt.Number.EnumerateRunes()
        |> Seq.map (fun rune ->
            let value = rune.Value
            if (value >= int 'a' && value <= int 'z')
               || (value >= int 'A' && value <= int 'Z')
               || (value >= int '0' && value <= int '9') then
                rune.ToString()
            else
                "-")
        |> String.concat ""

    let queryParams =
        ("shop", receipt.Shop)
        :: [ for tag in receipt.Tags -> "tag", tag ]

    let request =
        http {
            PUT (server + "/receipts/" + Uri.EscapeDataString receipt.Number)
            AuthorizationBearer token
            Accept "application/json"
            header "Idempotency-Key" idempotencyKey
            query queryParams
            multipart
            binaryPart receipt.Content "file"
            ContentType "application/pdf"
        }

    let request =
        { request with part = { request.part with fileName = Some receipt.FileName } }

    match receipt.Note with
    | Some note -> Multipart.textPart note "note" None request
    | None -> request
