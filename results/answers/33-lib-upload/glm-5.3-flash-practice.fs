module Solution

open System
open FsHttp
open FsHttp.Dsl
open Given

let sanitize (s: string) =
    String(
        s.ToCharArray()
        |> Array.map (fun c ->
            if (c >= 'a' && c <= 'z') || (c >= 'A' && c <= 'Z') || (c >= '0' && c <= '9') then c
            else '-')
    )

let uploadRequest (server: string) (token: string) (receipt: Receipt) =
    let url = server + "/receipts/" + Uri.EscapeDataString receipt.Number

    let queryParams =
        [ "shop", receipt.Shop
          for tag in receipt.Tags do
              "tag", tag ]

    let headerContext =
        put url
        |> Header.query queryParams
        |> Header.authorizationBearer token
        |> Header.accept "application/json"
        |> Header.header "Idempotency-Key" (sanitize receipt.Number)

    let multipartContext =
        headerContext
        |> Multipart.binaryPart receipt.Content "file" (Some receipt.FileName)
        |> MultipartElement.contentType "application/pdf" None

    match receipt.Note with
    | Some note -> multipartContext |> Multipart.textPart note "note" None
    | None -> multipartContext
