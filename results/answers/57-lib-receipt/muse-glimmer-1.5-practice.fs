module Solution

open FsHttp
open Given
open System

let uploadRequest (server: string) (token: string) (receipt: Receipt) =
    let idempotencyKey =
        receipt.Number
        |> String.map (fun c ->
            if (c >= 'a' && c <= 'z') || (c >= 'A' && c <= 'Z') || (c >= '0' && c <= '9') then c else '-')
    let url = server + "/receipts/" + Uri.EscapeDataString receipt.Number
    let queryParams =
        ("shop", receipt.Shop) :: List.map (fun tag -> ("tag", tag)) receipt.Tags
    let baseRequest =
        http {
            PUT url
            query queryParams
            AuthorizationBearer token
            Accept "application/json"
            header "Idempotency-Key" idempotencyKey
            multipart
        }
    let fileRequest =
        FsHttp.Dsl.Multipart.binaryPart receipt.Content "file" (Some receipt.FileName) baseRequest
    let typedFileRequest =
        FsHttp.Dsl.MultipartElement.contentType "application/pdf" None fileRequest
    match receipt.Note with
    | Some note -> FsHttp.Dsl.Multipart.textPart note "note" None typedFileRequest
    | None -> typedFileRequest
