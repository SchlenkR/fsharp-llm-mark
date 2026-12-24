module Solution

open FsCheck
open Given

/// Reduce an arbitrary generated integer to a day in the range 1..20.
let private day (x: int) : int =
    1 + (((x % 20) + 20) % 20)

/// Turn an arbitrary generated integer list into a list of valid periods.
/// Every period lies within the days 1..20 and satisfies First <= Last.
/// At most six periods are produced, keeping the arbitrary generated order.
let private periodsOf (raw: int list) : Period list =
    raw
    |> List.take 6
    |> List.map (fun x ->
        let f = day x
        let g = day (x / 3 + 7)
        { First = min f g; Last = max f g })

/// Mark the days 1..20 covered by the given (already valid) periods.
let private covered (ps: Period list) : bool array =
    let days = Array.create 20 false
    for p in ps do
        if p.First <= p.Last then
            let lo = max 1 p.First
            let hi = min 20 p.Last
            for d in lo .. hi do
                days.[d - 1] <- true
    days

let private sameCoverage (a: bool array) (b: bool array) : bool =
    Seq.zip a b |> Seq.forall (fun (x, y) -> x = y)

/// Two valid periods overlap or follow each other without a gap.
let private touching (a: Period) (b: Period) : bool =
    a.First <= b.Last + 1 && b.First <= a.Last + 1

/// Return the first rule that the result of `merge` breaks, or None when all hold.
let private brokenRule (merge: Period list -> Period list) (ps: Period list) : string option =
    let rs = merge ps
    if rs |> List.exists (fun p -> p.First > p.Last) then
        Some "Rule 4 broken: a result period has First greater than Last."
    elif rs |> List.exists (fun p -> p.First < 1 || p.Last > 20)
         || not (sameCoverage (covered ps) (covered rs)) then
        Some "Rule 1 broken: the result does not cover exactly the days of the input."
    elif rs |> List.pairwise |> List.exists (fun (a, b) -> a.First > b.First) then
        Some "Rule 2 broken: the result is not sorted by First ascending."
    else
        let indexed = rs |> List.mapi (fun i p -> (i, p))
        if indexed |> List.exists (fun (i, a) ->
               indexed |> List.exists (fun (j, b) -> i < j && touching a b)) then
            Some "Rule 3 broken: two result periods overlap or follow each other without a gap."
        else
            None

/// Property-based test for `merge`. It is fed only valid periods (First <= Last,
/// within the days 1..20, zero to six of them in arbitrary order) and checks the
/// four rules on the result. A broken rule fails the test with a message naming it.
let mergeProperty (merge: Period list -> Period list) : Property =
    Prop.forall (fun (raw: int list) ->
        let ps = periodsOf raw
        match brokenRule merge ps with
        | Some message -> failwith (sprintf "%s (input: %A)" message ps)
        | None -> true)
