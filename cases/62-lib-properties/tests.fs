open Given

let period first last = { First = first; Last = last }

let merge gap (periods: Period list) =
    let add result period =
        match result with
        | top :: rest when period.First <= top.Last + gap -> { top with Last = max top.Last period.Last } :: rest
        | _ -> period :: result

    periods |> List.sortBy _.First |> List.fold add [] |> List.rev

let days (periods: Period list) = [for it in periods do yield! [it.First .. it.Last]] |> List.distinct |> List.sort

let byDays periods =
    let add result day =
        match result with
        | top :: rest when top.Last + 1 = day -> { top with Last = day } :: rest
        | _ -> period day day :: result

    days periods |> List.fold add [] |> List.rev

let strict work (periods: Period list) =
    if periods |> List.exists (fun it -> it.First > it.Last) then invalidArg "periods" "First is after Last"
    work periods

let sizes = Collections.Generic.HashSet<int>()

let counting work (periods: Period list) =
    sizes.Add periods.Length |> ignore
    work periods

Contract.check (strict (counting (merge 1)))
Contract.check (strict byDays)
equal (true, true, true) (sizes.Contains 0, sizes.Contains 1, sizes.Contains 3)

// The LLM does not see the checks from here on.

let hull (periods: Period list) =
    match periods with
    | [] -> []
    | _ -> [period (periods |> List.map _.First |> List.min) (periods |> List.map _.Last |> List.max)]

let lastWins (periods: Period list) =
    let add result period =
        match result with
        | top :: rest when period.First <= top.Last + 1 -> { top with Last = period.Last } :: rest
        | _ -> period :: result

    periods |> List.sortBy _.First |> List.fold add [] |> List.rev

let onlyWhen condition broken periods =
    if condition periods then broken (merge 1 periods) else merge 1 periods

let mutants: (string * (Period list -> Period list)) list = [
    "returns its input", id
    "only sorts", List.sortBy _.First
    "keeps neighbours apart", merge 0
    "closes a gap of one day", merge 2
    "returns one period for everything", hull
    "forgets the longer period", lastWins
    "returns nothing", fun _ -> []
    "sorts descending", merge 1 >> List.rev
    "does not sort first", List.fold (fun result period -> match result with top :: rest when period.First <= top.Last + 1 && period.First >= top.First -> { top with Last = max top.Last period.Last } :: rest | _ -> period :: result) [] >> List.rev
    "loses the last of several", onlyWhen (fun it -> it.Length > 1) (fun it -> List.truncate (max 1 (it.Length - 1)) it)
    "adds a day at the end", onlyWhen (fun it -> it.Length > 2) (List.map (fun it -> { it with Last = it.Last + 1 }))
    "adds an empty period", onlyWhen (fun it -> it.IsEmpty |> not) (fun it -> it @ [period 50 49])
    "moves a single period by a day", onlyWhen (fun it -> it.Length = 1) (List.map (fun it -> { First = it.First + 1; Last = it.Last + 1 }))
    "lets two halves overlap", List.collect (fun it -> if it.Last - it.First > 2 then [{ it with Last = it.Last - 1 }; { it with First = it.First + 1 }] else [it]) << merge 1
    "repeats a period", onlyWhen (fun it -> it.Length = 1) (fun it -> it @ it)
]

let survivors =
    mutants
    |> List.filter (fun (_, broken) ->
        try
            Contract.check (strict broken)
            true
        with _ -> false)
    |> List.map fst

equal [] survivors
