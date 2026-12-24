module Solution

open FsCheck
open Given

let private genPeriod : Gen<Period> =
    gen {
        let! first = Gen.choose (1, 20)
        let! last = Gen.choose (first, 20)
        return { First = first; Last = last }
    }

let private genPeriods : Gen<Period list> =
    gen {
        let! count = Gen.choose (0, 6)
        return! Gen.listOfLength count genPeriod
    }

let private daysOf (p: Period) = seq { p.First .. p.Last }

let private coverage (periods: Period list) =
    periods |> Seq.collect daysOf |> Set.ofSeq

let private overlapOrTouch (a: Period) (b: Period) =
    not (a.Last + 1 < b.First || b.Last + 1 < a.First)

let rec private hasBadPair =
    function
    | [] -> false
    | x :: xs -> List.exists (overlapOrTouch x) xs || hasBadPair xs

let mergeProperty (merge: Period list -> Period list) : Property =
    Prop.forAll (Arb.fromGen genPeriods) (fun periods ->
        let result = merge periods

        match result |> List.tryFind (fun p -> p.First > p.Last) with
        | Some p ->
            failwithf "Rule 4 broken: result contains a period with First > Last: %A. Input: %A Result: %A" p periods result
        | None -> ()

        let expected = coverage periods
        let actual = coverage result

        if expected <> actual then
            failwithf "Rule 1 broken: result covers different days. Input: %A Result: %A" periods result

        if not (result |> List.pairwise |> List.forall (fun (a, b) -> a.First <= b.First)) then
            failwithf "Rule 2 broken: result is not sorted by First ascending. Input: %A Result: %A" periods result

        if hasBadPair result then
            failwithf "Rule 3 broken: result contains overlapping or adjacent periods. Input: %A Result: %A" periods result

        Prop.ofTestable true)
