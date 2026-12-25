module Contract

open Given
open Solution

let filter: Result<Filter, string> = parse "price < 20 and not (color = 'red' or sold = 1)"

let select (text: string) (rows: Map<string, Literal> list) : Result<Result<bool, FilterError> list, string> =
    parse text |> Result.map (fun filter -> List.map (matches filter) rows)
