module Solution

open Given

type Cell = private | Cell of int

module Cell =
    let tryParse (text: string) : Cell option =
        if isNull text || text.Length <> 2 then
            None
        else
            let letter = text.[0]
            let digit = text.[1]
            if letter >= 'A' && letter <= 'Z' && digit >= '1' && digit <= '9' then
                Some (Cell ((int letter - int 'A') * 9 + (int digit - int '1')))
            else
                None

type private Term =
    | Ref of int
    | Num of int

type private Content =
    | Number of int
    | Formula of Term list

type Sheet = private | Sheet of Map<int, Content>

module Sheet =
    let empty : Sheet = Sheet Map.empty

    let private parseNumber (text: string) : int option =
        if System.String.IsNullOrEmpty text then
            None
        else
            let digits =
                if text.[0] = '-' then
                    if text.Length = 1 then
                        None
                    else
                        Some (text.Substring 1)
                else
                    Some text

            match digits with
            | None -> None
            | Some d ->
                if d.Length = 0 || not (d |> Seq.forall (fun c -> c >= '0' && c <= '9')) then
                    None
                else
                    match System.Int32.TryParse(text) with
                    | true, value -> Some value
                    | false, _ -> None

    let private parseTerm (text: string) : Term option =
        if text.Length = 2 && text.[0] >= 'A' && text.[0] <= 'Z' && text.[1] >= '1' && text.[1] <= '9' then
            Some (Ref ((int text.[0] - int 'A') * 9 + (int text.[1] - int '1')))
        elif text.Length > 0 && text |> Seq.forall (fun c -> c >= '0' && c <= '9') then
            match System.Int32.TryParse(text) with
            | true, value -> Some (Num value)
            | false, _ -> None
        else
            None

    let private parseContent (text: string) : Content option =
        if isNull text then
            None
        elif text.Length > 0 && text.[0] = '=' then
            let rest = text.Substring 1
            if rest.Length = 0 then
                None
            else
                let parts = rest.Split [| '+' |]
                if parts |> Array.exists (fun p -> p.Length = 0) then
                    None
                else
                    let rec loop (parts: string list) (acc: Term list) : Term list option =
                        match parts with
                        | [] -> Some (List.rev acc)
                        | head :: tail ->
                            match parseTerm head with
                            | Some term -> loop tail (term :: acc)
                            | None -> None

                    loop (Array.toList parts) [] |> Option.map Formula
        else
            parseNumber text |> Option.map Number

    let private dependenciesOf (content: Content) : int list =
        match content with
        | Number _ -> []
        | Formula terms -> terms |> List.choose (function Ref c -> Some c | Num _ -> None)

    let private wouldCycle (edited: int) (newContent: Content) (contents: Map<int, Content>) : bool =
        let direct = dependenciesOf newContent
        if List.contains edited direct then
            true
        else
            let mutable visited = Set.empty<int>
            let mutable stack = direct
            let mutable found = false
            while not found && not (List.isEmpty stack) do
                let current = List.head stack
                stack <- List.tail stack
                if current = edited then
                    found <- true
                elif not (Set.contains current visited) then
                    visited <- Set.add current visited
                    match Map.tryFind current contents with
                    | Some content -> stack <- dependenciesOf content @ stack
                    | None -> ()
            found

    let edit (cell: Cell) (text: string) (sheet: Sheet) : Result<Sheet, Problem> =
        let (Cell code) = cell
        let (Sheet contents) = sheet
        match parseContent text with
        | None -> Error Unreadable
        | Some content ->
            if wouldCycle code content contents then
                Error Cycle
            else
                Ok (Sheet (Map.add code content contents))

    let value (cell: Cell) (sheet: Sheet) : int =
        let (Cell code) = cell
        let (Sheet contents) = sheet
        let cache = System.Collections.Generic.Dictionary<int, int>()

        let rec eval (c: int) : int =
            match cache.TryGetValue c with
            | true, cached -> cached
            | false, _ ->
                let result =
                    match Map.tryFind c contents with
                    | None -> 0
                    | Some (Number n) -> n
                    | Some (Formula terms) ->
                        terms
                        |> List.fold
                            (fun acc term ->
                                acc +
                                (match term with
                                 | Ref refCode -> int64 (eval refCode)
                                 | Num n -> int64 n))
                            0L
                        |> int

                cache.[c] <- result
                result

        eval code
