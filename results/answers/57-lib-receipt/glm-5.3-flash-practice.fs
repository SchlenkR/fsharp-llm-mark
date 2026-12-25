module Solution

open System
open FsHttp
open FsHttp.Dsl
open Given

let private isKeyCharacter (c: char) =
    (c >= 'a' && c <= 'z') || (c >= 'A' && c <= 'Z') || (c >= '0' && c <= '9')

let private idempotencyKeyOf (number: string) =
    number |> String.map (fun c -> if isKeyCharacter c then c else '-')

let private queryOf (receipt: Receipt) =
    ([ "shop", receipt.Shop ] @ List.map (fun tag -> "tag", tag) receipt.Tags)
    |> List.map (fun (name, value) -> name + "=" + Uri.EscapeDataString value)
    |> String.concat "&"

let private addressOf (server: string) (receipt: Receipt) =
    server.TrimEnd '/' + "/receipts/" + Uri.EscapeDataString receipt.Number + "?" + queryOf receipt

let uploadRequest (server: string) (token: string) (receipt: Receipt) =
    let withFile =
        put (addressOf server receipt)
        |> Header.authorizationBearer token
        |> Header.accept "application/json"
        |> Header.header "Idempotency-Key" (idempotencyKeyOf receipt.Number)
        |> Multipart.binaryPart receipt.Content "file" (Some receipt.FileName)
        |> MultipartElement.contentType "application/pdf" None
    match receipt.Note with
    | Some note -> withFile |> Multipart.textPart note "note" None
    | None -> withFile
