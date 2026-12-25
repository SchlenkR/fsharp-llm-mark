open Given

let orFail result =
    match result with
    | Ok sheet -> sheet
    | Error problem -> failwithf "Expected a sheet, got %A" problem

let problemOf (result: Result<Sheet, Problem>) =
    match result with
    | Ok _ -> None
    | Error problem -> Some problem

let edit name text = Sheet.edit (Contract.cell name) text
let filled entries sheet = List.fold (fun state (name, text) -> state |> edit name text |> orFail) sheet entries
let shown names sheet = names |> List.map (fun name -> Sheet.value (Contract.cell name) sheet)

// Values follow later changes, the old sheet stays as it was
let budget = orFail Contract.budget
let changed = budget |> filled ["A1", "7"]
equal (Ok 11) Contract.total
equal [5; 11; 0] (shown ["A1"; "B1"; "Z9"] budget)
equal None (Cell.tryParse "A0")
equal ([15], [11]) (shown ["B1"] changed, shown ["B1"] budget)
equal [-12; 3] (Sheet.empty |> filled ["A1", "-12"; "A2", "=3"] |> shown ["A1"; "A2"])
// Formulas may refer to cells that are filled later
let later = Sheet.empty |> filled ["D1", "=B1+C1"; "B1", "=A1+1"; "C1", "=A1+1"; "A1", "3"]
equal [8] (shown ["D1"] later)
equal (Some Cycle) (later |> edit "A1" "=D1" |> problemOf)
equal (Some Unreadable) (later |> edit "A1" "=D1-1" |> problemOf)

// The LLM does not see the checks from here on.

equal [Int32.MinValue; Int32.MaxValue] (Sheet.empty |> filled ["A1", "-2147483648"; "A2", "=2147483647"] |> shown ["A1"; "A2"])
equal (Some Cycle) (Sheet.empty |> edit "A1" "=A1" |> problemOf)
equal (Some Cycle) (later |> edit "A1" "=2+B1" |> problemOf)
equal [4; 9; 9] (Sheet.empty |> filled ["A1", "=B1"; "B1", "=C1+1"; "C1", "3"] |> fun it -> shown ["A1"] it @ (it |> filled ["B1", "9"; "C1", "=A1"] |> shown ["B1"; "C1"]))

for text in [""; " "; "x"; "1 2"; "="; "=B1+"; "=+B1"; "=B1++B2"; "=B1-1"; "=-1"; "= B1"; "=B1 "; "-"; "--1"; "+1"; "=b1"; "=B0"; "=B10"; "B1"; "=A1x"; "1.5"; "2147483648"; "=2147483648"] do
    equal (text, Some Unreadable) (text, budget |> edit "C3" text |> problemOf)

for text in [""; "A"; "1"; "a1"; "A0"; "A10"; "A1 "; " A1"; "AA"; "11"; "1A"; "Ä1"; "A²"] do
    equal (text, None) (text, Cell.tryParse text)

type Part =
    | Fixed of int
    | Other of int

let name number = $"{char (int 'A' + number)}{number + 1}"
let written parts = "=" + String.Join("+", parts |> List.map (function Fixed number -> string number | Other cell -> name cell))

let rec valueIn (model: Map<int, Part list>) cell =
    Map.tryFind cell model |> Option.defaultValue [] |> List.sumBy (function Fixed number -> number | Other cell -> valueIn model cell)

let rec reaches (model: Map<int, Part list>) target cell =
    cell = target || (Map.tryFind cell model |> Option.defaultValue [] |> List.exists (function Fixed _ -> false | Other next -> reaches model target next))

let anyEdit (random: Random) =
    let part _ = if random.Next 3 = 0 then Fixed (random.Next 20) else Other (random.Next 6)
    random.Next 6, List.init (random.Next(1, 4)) part

samples 300 (fun random -> List.init 25 (fun _ -> anyEdit random)) (fun edits ->
    let step (sheet, model) (cell, parts) =
        let cyclic = parts |> List.exists (function Fixed _ -> false | Other next -> reaches model cell next)

        match edit (name cell) (written parts) sheet with
        | Error Cycle when cyclic -> sheet, model
        | Ok next when not cyclic ->
            let known = Map.add cell parts model
            equal [for cell in 0..5 -> valueIn known cell] (shown (List.map name [0..5]) next)
            next, known
        | found -> failwithf "%s %s: cycle %b, got %A" (name cell) (written parts) cyclic (problemOf found)

    List.fold step (Sheet.empty, Map.empty) edits |> ignore)

equal ([], []) (openings typeof<Cell>, leaks typeof<Cell>)
equal ([], []) (openings typeof<Sheet>, leaks typeof<Sheet>)
