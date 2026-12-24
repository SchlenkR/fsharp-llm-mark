module Solution

open System
open System.Net.Http
open System.Net.Http.Headers
open FsHttp
open Given

let uploadRequest (server: string) (token: string) (receipt: Receipt) =
    let encode = Uri.EscapeDataString

    let query =
        [ "shop", receipt.Shop ]
        @ (receipt.Tags |> List.map (fun tag -> "tag", tag))
        |> List.map (fun (key, value) -> encode key + "=" + encode value)
        |> String.concat "&"

    let url =
        server + "/receipts/" + encode receipt.Number + "?" + query

    let idempotencyKey =
        receipt.Number
        |> String.map (fun c ->
            if (c >= 'a' && c <= 'z') || (c >= 'A' && c <= 'Z') || (c >= '0' && c <= '9') then
                c
            else
                '-')

    let multipartContent = new MultipartFormDataContent()

    let filePart = new ByteArrayContent(receipt.Content)
    filePart.Headers.ContentType <- MediaTypeHeaderValue("application/pdf")
    multipartContent.Add(filePart, "file", receipt.FileName)

    match receipt.Note with
    | Some note -> multipartContent.Add(new StringContent(note), "note")
    | None -> ()

    http {
        PUT url
        header (Custom ("Authorization", "Bearer " + token))
        header (Custom ("Accept", "application/json"))
        header (Custom ("Idempotency-Key", idempotencyKey))
        multipartContent
    }
