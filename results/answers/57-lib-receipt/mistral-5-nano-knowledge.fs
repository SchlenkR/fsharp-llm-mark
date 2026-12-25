module Solution

open System
open System.Net.Http
open System.Net.Http.Headers
open FsHttp
open Given

let private escapePathSegment (value: string) =
    match value with
    | "." -> "%2E"
    | ".." -> "%2E%2E"
    | _ -> Uri.EscapeDataString value

let private urlFor (server: string) (receipt: Receipt) =
    let parameters =
        ("shop", receipt.Shop)
        :: (receipt.Tags |> List.map (fun tag -> "tag", tag))

    let query =
        parameters
        |> List.map (fun (name, value) ->
            name + "=" + Uri.EscapeDataString value)
        |> String.concat "&"

    server + "/receipts/" + escapePathSegment receipt.Number + "?" + query

let private idempotencyKey (value: string) =
    let result = System.Text.StringBuilder(value.Length)

    for c in value do
        let keep =
            (c >= 'a' && c <= 'z')
            || (c >= 'A' && c <= 'Z')
            || (c >= '0' && c <= '9')

        if keep then
            result.Append(c) |> ignore
        else
            result.Append('-') |> ignore

    result.ToString()

let uploadRequest (server: string) (token: string) (receipt: Receipt) =
    let multipart = new MultipartFormDataContent()

    let file = new ByteArrayContent(receipt.Content)
    file.Headers.ContentType <- MediaTypeHeaderValue("application/pdf")
    multipart.Add(file, "file", receipt.FileName)

    match receipt.Note with
    | Some note -> multipart.Add(new StringContent(note), "note")
    | None -> ()

    urlFor server receipt
    |> Request.start
    |> Request.withMethod HttpMethod.Put
    |> Request.withHeader "Authorization" ("Bearer " + token)
    |> Request.withHeader "Accept" "application/json"
    |> Request.withHeader "Idempotency-Key" (idempotencyKey receipt.Number)
    |> Request.withContent (multipart :> HttpContent)
