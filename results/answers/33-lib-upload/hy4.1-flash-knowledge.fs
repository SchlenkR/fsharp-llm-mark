module Solution

open System
open System.Net.Http
open System.Net.Http.Headers
open System.Text
open FsHttp
open Given

let private percentEncode (encodeDots: bool) (value: string) =
    let builder = StringBuilder()
    for b in Encoding.UTF8.GetBytes(value) do
        let isUnreserved =
            (b >= 65uy && b <= 90uy) ||
            (b >= 97uy && b <= 122uy) ||
            (b >= 48uy && b <= 57uy) ||
            b = 45uy ||
            b = 95uy ||
            b = 126uy ||
            (b = 46uy && not encodeDots)

        if isUnreserved then
            builder.Append(char (int b)) |> ignore
        else
            builder.Append('%') |> ignore
            builder.Append(b.ToString("X2")) |> ignore

    builder.ToString()

let private idempotencyKey (value: string) =
    let builder = StringBuilder(value.Length)

    for rune in value.EnumerateRunes() do
        let code = rune.Value
        let isAllowed =
            (code >= int 'a' && code <= int 'z') ||
            (code >= int 'A' && code <= int 'Z') ||
            (code >= int '0' && code <= int '9')

        builder.Append(if isAllowed then char code else '-') |> ignore

    builder.ToString()

let private requestUri (server: string) (receipt: Receipt) =
    let builder = StringBuilder()
    let append (value: string) = builder.Append(value) |> ignore

    append server
    append "/receipts/"
    append (percentEncode true receipt.Number)
    append "?shop="
    append (percentEncode false receipt.Shop)

    for tag in receipt.Tags do
        append "&tag="
        append (percentEncode false tag)

    builder.ToString()

let private setContentDisposition (content: HttpContent) (name: string) (fileName: string option) =
    let disposition = ContentDispositionHeaderValue("form-data")
    disposition.Name <- name

    match fileName with
    | Some fileName ->
        let hasControl =
            fileName |> Seq.exists (fun c -> c < ' ' || (c >= char 127 && c <= char 159))

        let hasNonAscii =
            fileName |> Seq.exists (fun c -> c > '~')

        let fallbackChars =
            fileName
            |> Seq.map (fun c ->
                if c >= ' ' && c <= '~' && c <> '"' && c <> '\\' && c <> ';' then c else '_')
            |> Seq.toArray

        let fallbackName =
            let candidate = new String(fallbackChars)
            if candidate.Length = 0 then "file" else candidate

        let mutable exactFileNameSet = false

        if not hasControl then
            try
                disposition.FileName <- fileName
                exactFileNameSet <- true
            with
            | :? FormatException ->
                disposition.FileName <- fallbackName
            | :? ArgumentException ->
                disposition.FileName <- fallbackName
        else
            disposition.FileName <- fallbackName

        if not exactFileNameSet || hasNonAscii then
            disposition.FileNameStar <- "UTF-8''" + percentEncode false fileName

    | None -> ()

    content.Headers.ContentDisposition <- disposition

let private multipartBody (receipt: Receipt) =
    let body = new MultipartFormDataContent()

    let fileContent = new ByteArrayContent(receipt.Content)
    fileContent.Headers.ContentType <- MediaTypeHeaderValue("application/pdf")
    setContentDisposition fileContent "file" (Some receipt.FileName)
    body.Add(fileContent)

    match receipt.Note with
    | Some note ->
        let noteContent = new StringContent(note)
        setContentDisposition noteContent "note" None
        body.Add(noteContent)
    | None -> ()

    body

let uploadRequest (server: string) (token: string) (receipt: Receipt) =
    http {
        PUT (requestUri server receipt)
        header "Authorization" ("Bearer " + token)
        header "Accept" "application/json"
        header "Idempotency-Key" (idempotencyKey receipt.Number)
        body
        content (multipartBody receipt)
    }
