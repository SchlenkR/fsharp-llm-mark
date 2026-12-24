module Solution

open System
open System.Net.Http
open System.Net.Http.Headers
open FsHttp
open Given

/// Replaces every character that is neither a letter nor a digit with a hyphen.
let private sanitizeKey (value: string) =
    let buffer = Array.zeroCreate<char> value.Length

    for i in 0 .. value.Length - 1 do
        let c = value.[i]

        buffer.[i] <-
            if (c >= 'a' && c <= 'z') || (c >= 'A' && c <= 'Z') || (c >= '0' && c <= '9') then
                c
            else
                '-'

    new string(buffer)

/// Builds the multipart form data body: a "file" part with the receipt bytes and an optional "note" part.
let private buildBody (receipt: Receipt) : HttpContent =
    let form = new MultipartFormDataContent()

    let filePart = new ByteArrayContent(receipt.Content)
    filePart.Headers.ContentType <- MediaTypeHeaderValue("application/pdf")
    form.Add(filePart, "file", receipt.FileName)

    match receipt.Note with
    | Some note ->
        let notePart = new StringContent(note, System.Text.Encoding.UTF8, "text/plain")
        form.Add(notePart, "note")
    | None -> ()

    form :> HttpContent

/// Describes (but does not send) the PUT request that uploads a receipt.
let uploadRequest (server: string) (token: string) (receipt: Receipt) : Request =
    let url = sprintf "%s/receipts/%s" server (Uri.EscapeDataString receipt.Number)

    let queryParams =
        [ yield "shop", receipt.Shop

          for tag in receipt.Tags do
              yield "tag", tag ]

    Request.put url
    |> Request.query queryParams
    |> Request.header "Authorization" (sprintf "Bearer %s" token)
    |> Request.header "Accept" "application/json"
    |> Request.header "Idempotency-Key" (sanitizeKey receipt.Number)
    |> Request.body (buildBody receipt)
