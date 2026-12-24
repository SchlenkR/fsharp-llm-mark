module Solution

open FsHttp
open Given

/// Replaces every character that is not a letter a-z, A-Z or a digit with a hyphen.
let private sanitize (value: string) =
    value
    |> Seq.map (fun c -> if System.Char.IsAsciiLetterOrDigit c then c else '-')
    |> System.String.Concat

let uploadRequest (server: string) (token: string) (receipt: Receipt) =
    // The receipt number stays one path segment, even if it contains slashes, spaces or other special characters.
    let url = sprintf "%s/receipts/%s" server (System.Uri.EscapeDataString receipt.Number)

    let queryParams =
        [("shop", receipt.Shop)] @ (receipt.Tags |> List.map (fun tag -> "tag", tag))

    let idempotencyKey = sanitize receipt.Number

    match receipt.Note with
    | Some note ->
        http {
            PUT url
            query queryParams
            AuthorizationBearer token
            Accept "application/json"
            header "Idempotency-Key" idempotencyKey
            multipart
            binaryPart receipt.Content "file" receipt.FileName
            ContentType "application/pdf"
            textPart note "note"
        }
    | None ->
        http {
            PUT url
            query queryParams
            AuthorizationBearer token
            Accept "application/json"
            header "Idempotency-Key" idempotencyKey
            multipart
            binaryPart receipt.Content "file" receipt.FileName
            ContentType "application/pdf"
        }
