module Solution

open System
open FsHttp
open Given

let private keyOf number =
    number |> String.map (fun it -> if Char.IsAsciiLetterOrDigit it then it else '-')

let uploadRequest server token receipt =
    let request =
        http {
            PUT $"{server}/receipts/{Uri.EscapeDataString receipt.Number}"
            query [
                "shop", receipt.Shop
                for tag in receipt.Tags do
                    "tag", tag
            ]
            AuthorizationBearer token
            Accept "application/json"
            header "Idempotency-Key" (keyOf receipt.Number)
            multipart
            binaryPart receipt.Content "file" receipt.FileName
            ContentType "application/pdf"
        }

    match receipt.Note with
    | Some note -> request { textPart note "note" }
    | None -> request
