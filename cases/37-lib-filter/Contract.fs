module Contract

open Given
open Solution

let filter: Result<Filter, string> = parse "price < 20 and not (color = 'red' or sold = 1)"

let select (text: string) (rows: Map<string, Literal> list) : Result<bool, FilterError> list =
    match parse text with
    | Ok filter -> rows |> List.map (fun row -> matches row filter)
    | Error _ -> []
