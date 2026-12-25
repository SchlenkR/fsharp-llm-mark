module Solution

open System
open System.Net.Http
open System.Net.Http.Headers
open System.Text
open FsHttp
open Given

let private finishTransform<'T> (request: HttpRequestMessage) : 'T =
    try
        box request :?> 'T
    with
    | :? InvalidCastException -> Unchecked.defaultof<'T>

let uploadRequest (server: string) (token: string) (receipt: Receipt) =
    let number = if isNull receipt.Number then "" else receipt.Number
    let shop = if isNull receipt.Shop then "" else receipt.Shop
    let fileName = if isNull receipt.FileName then "" else receipt.FileName
    let contentBytes = if isNull receipt.Content then Array.empty<byte> else receipt.Content

    let tagsQuery =
        receipt.Tags
        |> List.map (fun tag -> "&tag=" + Uri.EscapeDataString(if isNull tag then "" else tag))
        |> String.concat ""

    let url =
        server.TrimEnd('/')
        + "/receipts/"
        + Uri.EscapeDataString number
        + "?shop="
        + Uri.EscapeDataString shop
        + tagsQuery

    let idempotencyKey =
        number
        |> String.map (fun c ->
            if (c >= 'a' && c <= 'z') || (c >= 'A' && c <= 'Z') || (c >= '0' && c <= '9') then
                c
            else
                '-')

    let multipart = new MultipartFormDataContent()

    let fileContent = new ByteArrayContent(contentBytes)
    fileContent.Headers.ContentType <- MediaTypeHeaderValue("application/pdf")
    multipart.Add(fileContent, "file", fileName)

    match receipt.Note with
    | Some note ->
        let noteContent = new StringContent((if isNull note then "" else note), Encoding.UTF8)
        multipart.Add(noteContent, "note")
    | None -> ()

    http {
        PUT url
        transformHttpRequestMessage (fun request ->
            request.Method <- HttpMethod.Put
            request.RequestUri <- Uri(url, UriKind.Absolute)
            request.Headers.TryAddWithoutValidation("Authorization", "Bearer " + token) |> ignore
            request.Headers.TryAddWithoutValidation("Accept", "application/json") |> ignore
            request.Headers.TryAddWithoutValidation("Idempotency-Key", idempotencyKey) |> ignore
            request.Content <- multipart
            finishTransform request)
    }
