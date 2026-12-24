module Solution

open System
open FsHttp
open Given

let uploadRequest (server: string) (token: string) (receipt: Receipt) =
    let url = server + "/receipts/" + Uri.EscapeDataString receipt.Number
    let idempotency =
        receipt.Number
        |> Seq.map (fun c ->
            if (c >= 'a' && c <= 'z') || (c >= 'A' && c <= 'Z') || (c >= '0' && c <= '9') then string c
            else "-")
        |> String.concat ""
    let queryParams =
        [ ("shop", receipt.Shop) ]
        @ [ for tag in receipt.Tags -> ("tag", tag) ]
    let ctx =
        Http.put url
        |> Header.query queryParams
        |> Header.authorizationBearer token
        |> Header.accept "application/json"
        |> Header.header "Idempotency-Key" idempotency
    let fileCtx =
        Multipart.binaryPart receipt.Content "file" (Some receipt.FileName) ctx
        |> MultipartElement.contentType "application/pdf" None
    match receipt.Note with
    | None -> fileCtx
    | Some note -> Multipart.textPart note "note" None fileCtx
