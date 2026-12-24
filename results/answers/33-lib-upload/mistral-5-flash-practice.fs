module Solution

open System
open FsHttp
open Given

let uploadRequest (server: string) (token: string) (receipt: Receipt) =
    let address =
        sprintf "%s/receipts/%s" server (Uri.EscapeDataString receipt.Number)

    let queryParams =
        ("shop", receipt.Shop)
        :: (receipt.Tags |> List.map (fun tag -> "tag", tag))

    let idempotencyKey =
        receipt.Number
        |> Seq.map (fun c ->
            if (c >= 'a' && c <= 'z') ||
               (c >= 'A' && c <= 'Z') ||
               (c >= '0' && c <= '9') then string c
            else "-")
        |> String.concat ""

    let request =
        http {
            PUT address
            query queryParams
            AuthorizationBearer token
            Accept "application/json"
            header "Idempotency-Key" idempotencyKey
            multipart
            binaryPart receipt.Content "file" receipt.FileName
            ContentType "application/pdf"
        }

    match receipt.Note with
    | Some note -> Multipart.textPart note "note" None request
    | None -> request
