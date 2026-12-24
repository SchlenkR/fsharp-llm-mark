module Solution

open System
open System.Net.Http
open System.Net.Http.Headers
open System.Text
open FsHttp
open Given

let private idempotencyKey (value: string) =
    value
    |> Seq.map (fun c ->
        if (c >= 'a' && c <= 'z') ||
           (c >= 'A' && c <= 'Z') ||
           (c >= '0' && c <= '9') then
            c
        else
            '-')
    |> Seq.toArray
    |> String

let uploadRequest (server: string) (token: string) (receipt: Receipt) =
    let multipartContent = new MultipartFormDataContent()

    let fileContent = new ByteArrayContent(receipt.Content)
    fileContent.Headers.ContentType <- MediaTypeHeaderValue("application/pdf")
    multipartContent.Add(fileContent, "file", receipt.FileName)

    receipt.Note
    |> Option.iter (fun note ->
        multipartContent.Add(new StringContent(note, Encoding.UTF8), "note"))

    let queryParameters =
        ("shop", receipt.Shop)
        :: (receipt.Tags |> List.map (fun tag -> "tag", tag))

    let url =
        server + "/receipts/" + Uri.EscapeDataString(receipt.Number)

    http {
        PUT url
        query queryParameters
        header "Authorization" ("Bearer " + token)
        header "Accept" "application/json"
        header "Idempotency-Key" (idempotencyKey receipt.Number)
        body
        multipart multipartContent
    }
