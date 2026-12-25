open System.Net.Http
open System.Text
open Given

let receipt = {
    Number = "2026-17"
    Shop = "Corner"
    Tags = ["food"; "team"]
    Note = Some "Lunch with guests"
    FileName = "receipt.pdf"
    Content = [| 0uy; 255uy; 37uy; 13uy; 10uy |]
}

let send receipt = Contract.message "https://api.example.org" "abc.def" receipt
let header name (message: HttpRequestMessage) = message.Headers.GetValues name |> List.ofSeq

let queryOf (message: HttpRequestMessage) =
    message.RequestUri.Query.TrimStart('?').Split '&'
    |> Array.map (fun pair ->
        match pair.Replace("+", "%20").Split '=' with
        | [| name; value |] -> Uri.UnescapeDataString name, Uri.UnescapeDataString value
        | _ -> failwithf "Broken query %s" message.RequestUri.Query)
    |> List.ofArray

let partsOf (message: HttpRequestMessage) =
    let content = message.Content :?> MultipartFormDataContent
    [for part in content do
        let name = part.Headers.ContentDisposition.Name.Trim '"'
        let file = part.Headers.ContentDisposition.FileName |> Option.ofObj |> Option.map (fun it -> it.Trim '"')
        name, file, part.ReadAsByteArrayAsync().Result]

let first = send receipt
equal ("PUT", "https://api.example.org/receipts/2026-17") (string first.Method, first.RequestUri.GetLeftPart UriPartial.Path)
equal ["shop", "Corner"; "tag", "food"; "tag", "team"] (queryOf first)
equal (["Bearer abc.def"], ["application/json"], ["2026-17"]) (header "Authorization" first, header "Accept" first, header "Idempotency-Key" first)
equal ["file", Some "receipt.pdf", receipt.Content; "note", None, Encoding.UTF8.GetBytes "Lunch with guests"] (partsOf first)
equal "application/pdf" (Seq.head (first.Content :?> MultipartFormDataContent)).Headers.ContentType.MediaType

// The LLM does not see the checks from here on.

let second = send { receipt with Number = "A/7 ü?"; Shop = "Café & Söhne = 100%"; Tags = ["a&b"; "a&b"]; Note = None; Content = [||] }
equal "https://api.example.org/receipts/A%2F7%20%C3%BC%3F" (second.RequestUri.GetLeftPart(UriPartial.Path).Replace("%2f", "%2F"))
equal ["shop", "Café & Söhne = 100%"; "tag", "a&b"; "tag", "a&b"] (queryOf second)
equal ["A-7---"] (header "Idempotency-Key" second)
equal ["file", Some "receipt.pdf", [||]] (partsOf second)

equal ["shop", "Corner"] (queryOf (send { receipt with Tags = [] }))

let third = Contract.message "https://files.example.org/v2" "t-2" { receipt with FileName = "march.pdf"; Note = Some "Taxi & Bus" }
equal "https://files.example.org/v2/receipts/2026-17" (third.RequestUri.GetLeftPart UriPartial.Path)
equal ["Bearer t-2"] (header "Authorization" third)
equal ["file", Some "march.pdf", receipt.Content; "note", None, Encoding.UTF8.GetBytes "Taxi & Bus"] (partsOf third)
