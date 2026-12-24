module Solution

open System
open System.Net.Http
open System.Net.Http.Headers
open System.Text
open FsHttp
open Given

let uploadRequest (server: string) (token: string) (receipt: Receipt) =
    let escape value = Uri.EscapeDataString value
    let number = escape receipt.Number

    let queryParameters =
        seq {
            yield "shop=" + escape receipt.Shop
            for tag in receipt.Tags do
                yield "tag=" + escape tag
        }

    let url =
        server + "/receipts/" + number + "?" + String.concat "&" queryParameters

    let isAsciiLetterOrDigit c =
        (c >= 'a' && c <= 'z')
        || (c >= 'A' && c <= 'Z')
        || (c >= '0' && c <= '9')

    let idempotencyKey =
        receipt.Number
        |> String.map (fun c -> if isAsciiLetterOrDigit c then c else '-')

    let multipart = new MultipartFormDataContent()

    let file = new ByteArrayContent(receipt.Content)
    file.Headers.ContentType <- MediaTypeHeaderValue.Parse "application/pdf"
    multipart.Add(file, "file", receipt.FileName)

    match receipt.Note with
    | Some note ->
        multipart.Add(new StringContent(note, Encoding.UTF8), "note")
    | None ->
        ()

    Request.put url
    |> Request.addHeader "Authorization" ("Bearer " + token)
    |> Request.addHeader "Accept" "application/json"
    |> Request.addHeader "Idempotency-Key" idempotencyKey
    |> Request.setBody multipart
