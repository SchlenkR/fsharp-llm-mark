module Solution

open System.Net.Http
open System.Net.Http.Headers
open FsHttp
open Given

let private escapeData (value: string) : string =
    System.Uri.EscapeDataString value

let private toIdempotencyKey (value: string) : string =
    let chars =
        value.ToCharArray()
        |> Array.map (fun c ->
            if (c >= 'a' && c <= 'z') || (c >= 'A' && c <= 'Z') || (c >= '0' && c <= '9') then
                c
            else
                '-')
    new System.String(chars)

let private buildUrl (server: string) (receipt: Receipt) : string =
    let pairs =
        [ "shop", receipt.Shop ] @ (receipt.Tags |> List.map (fun tag -> "tag", tag))

    let queryString =
        (pairs, "")
        ||> List.fold (fun acc (key, value) ->
            let part = escapeData key + "=" + escapeData value
            if acc.Length = 0 then part else acc + "&" + part)

    let url = server + "/receipts/" + escapeData receipt.Number
    if queryString.Length = 0 then url else url + "?" + queryString

let private buildContent (receipt: Receipt) : MultipartFormDataContent =
    let content = new MultipartFormDataContent()

    let filePart = new ByteArrayContent(receipt.Content)
    filePart.Headers.ContentType <- new MediaTypeHeaderValue("application/pdf")
    ignore (content.Add(filePart, "file", receipt.FileName))

    match receipt.Note with
    | Some note -> ignore (content.Add(new StringContent(note), "note"))
    | None -> ()

    content

let uploadRequest (server: string) (token: string) (receipt: Receipt) =
    Http.Request {
        PUT (buildUrl server receipt)
        header "Authorization" ("Bearer " + token)
        header "Accept" "application/json"
        header "Idempotency-Key" (toIdempotencyKey receipt.Number)
        body (buildContent receipt)
    }
