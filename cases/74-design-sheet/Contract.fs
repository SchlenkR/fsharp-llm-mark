module Contract

open Given
open Solution

let cell (text: string) : Cell =
    match Cell.tryParse text with
    | Some cell -> cell
    | None -> failwithf "Not a cell: %s" text

let budget: Result<Sheet, Problem> =
    Sheet.empty
    |> Sheet.edit (cell "A1") "5"
    |> Result.bind (Sheet.edit (cell "B1") "=A1+A1+1")

let total: Result<int, Problem> = budget |> Result.map (Sheet.value (cell "B1"))
