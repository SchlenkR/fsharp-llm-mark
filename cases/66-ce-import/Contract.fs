module Contract

open System
open System.Globalization
open System.IO
open Solution

type Price = { Article: string; Amount: decimal }

type ImportError =
    | FileNotFound of path: string
    | InvalidLine of line: string
    | NoPrices
    | StorageFull
    | UnknownArticle of article: string

type Shop = {
    Open: string -> Async<Result<TextReader, ImportError>>
    Backup: unit -> Async<Result<string, ImportError>>
    Save: Price list -> Async<Result<unit, ImportError>>
    Notify: string -> Async<unit>
}

let readText (reader: TextReader) : Async<string> =
    reader.ReadToEndAsync() |> Async.AwaitTask

let parseLine (line: string) : Price option =
    match line.Split ';' with
    | [| article; amount |] ->
        match Decimal.TryParse(amount, NumberStyles.Number, CultureInfo.InvariantCulture) with
        | true, amount -> Some { Article = article; Amount = amount }
        | _ -> None
    | _ -> None

let parsePrices (text: string) : Result<Price list, ImportError> =
    let addLine line prices =
        match parseLine line with
        | Some price -> prices |> Result.map (fun prices -> price :: prices)
        | None -> Error (InvalidLine line)

    Array.foldBack addLine (text.Split('\n', StringSplitOptions.RemoveEmptyEntries)) (Ok [])

let importPrices (shop: Shop) (path: string) : Async<Result<int, ImportError>> =
    asyncResult {
        use! reader = shop.Open path
        let! text = readText reader
        let! prices = parsePrices text

        if List.isEmpty prices then
            return! Error NoPrices

        let! _ = shop.Backup ()
        do! shop.Save prices
        do! shop.Notify $"{prices.Length} prices imported from {path}"
        return prices.Length
    }
