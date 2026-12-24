module Solution

open FsCheck
open Given

let private arbitraryPeriod : Gen<Period> =
    gen {
        let! first = Gen.choose (1, 20)
        let! last = Gen.choose (first, 20)
        return { First = first; Last = last }
    }

let private arbitraryPeriodList =
    Gen.choose (0, 6)
    |> Gen.bind (fun count -> Gen.listOfLength count arbitraryPeriod)

let private overlappingPeriods =
    gen {
        let! count = Gen.choose (2, 6)
        let! start = Gen.choose (1, 4)

        return
            [ 0 .. count - 1 ]
            |> List.map (fun i ->
                let first = start + i
                { First = first; Last = first + 2 })
    }

let private adjacentPeriods =
    gen {
        let! count = Gen.choose (2, 6)
        let! start = Gen.choose (1, 4)

        return
            [ 0 .. count - 1 ]
            |> List.map (fun i ->
                let first = start + 2 * i
                { First = first; Last = first + 1 })
    }

let private reversedSeparatedPeriods =
    gen {
        let! count = Gen.choose (2, 6)

        return
            [ 0 .. count - 1 ]
            |> List.map (fun i ->
                let day = 1 + 3 * i
                { First = day; Last = day })
            |> List.rev
    }

let private periodList : Gen<Period list> =
    Gen.frequency [
        1, Gen.constant []
        2, Gen.listOfLength 1 arbitraryPeriod
        4, arbitraryPeriodList
        3, overlappingPeriods
        3, adjacentPeriods
        3, reversedSeparatedPeriods
    ]

let private coversDay day periods =
    periods
    |> List.exists (fun period ->
        period.First <= day && day <= period.Last)

let private sameCoverage input output =
    let sameDays =
        [ 1 .. 20 ]
        |> List.forall (fun day ->
            coversDay day input = coversDay day output)

    let noDaysOutsideInputDomain =
        output
        |> List.forall (fun period ->
            period.First <= period.Last
            && period.First >= 1
            && period.Last <= 20)

    sameDays && noDaysOutsideInputDomain

let private sortedByFirst periods =
    periods
    |> List.pairwise
    |> List.forall (fun (left, right) -> left.First <= right.First)

let private separated left right =
    int64 left.Last + 1L < int64 right.First
    || int64 right.Last + 1L < int64 left.First

let rec private pairwiseSeparated periods =
    match periods with
    | [] -> true
    | period :: rest ->
        rest |> List.forall (fun other -> separated period other)
        && pairwiseSeparated rest

let mergeProperty (merge: Period list -> Period list) : Property =
    propX {
        let! input = periodList
        let output = merge input

        let failure =
            if not (output |> List.forall (fun period -> period.First <= period.Last)) then
                Some "Rule 4: a result period has First greater than Last"
            elif not (sameCoverage input output) then
                Some "Rule 1: the result does not cover exactly the input days"
            elif not (sortedByFirst output) then
                Some "Rule 2: the result is not sorted by First ascending"
            elif not (pairwiseSeparated output) then
                Some "Rule 3: result periods overlap or are adjacent without a gap"
            else
                None

        match failure with
        | Some message -> failwith message
        | None -> ()

        return true
    }
