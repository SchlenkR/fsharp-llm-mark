module Solution

open System
open FsHttp
open Given

let private isAsciiAlphaNum (c: char) =
    (c >= 'a' && c <= 'z') || (c >= 'A' && c <= 'Z') || (c >= '0' && c <= '9')

let uploadRequest (server: string) (token: string) (receipt: Receipt) =
    let address = server + "/receipts/" + Uri.EscapeDataString receipt.Number
    let idempotencyKey =
        String.map (fun c -> if isAsciiAlphaNum c then c else '-') receipt.Number
    let queryParams =
        ("shop", receipt.Shop) :: (receipt.Tags |> List.map (fun tag -> "tag", tag))
    let request =
        Dsl.Http.put address
        |> Dsl.Header.query queryParams
        |> Dsl.Header.authorizationBearer token
        |> Dsl.Header.accept "application/json"
        |> Dsl.Header.header "Idempotency-Key" idempotencyKey
        |> Dsl.Multipart.binaryPart receipt.Content "file" (Some receipt.FileName)
        |> Dsl.MultipartElement.contentType "application/pdf" None
    match receipt.Note with
    | Some note -> request |> Dsl.Multipart.textPart note "note" None
    | None -> request
