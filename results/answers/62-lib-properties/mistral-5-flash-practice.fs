module Solution

open FsCheck
open FsCheck.FSharp
open Given

// Generate only valid periods, with both singleton and multi-day ranges.
let private periodGen : Gen<Period> =
    gen {
        let! first = Gen.choose (1, 20)
        let! last = Gen.choose (first, 20)
        return { First = first; Last = last }
    }

let private periodsGen : Gen<Period list> =
    gen {
        let! length = Gen.choose (0, 6)
        return! Gen.listOfLength length periodGen
    }

let private periodsArb : Arbitrary<Period list> = Arb.fromGen periodsGen

let private coveredDays (periods: Period list) : Set<int> =
    [ for period in periods do
        if period.First <= period.Last then
            yield! [ period.First .. period.Last ] ]
    |> Set.ofList

// Check coverage by membership rather than by constructing a second merged
// result.  The length guard keeps even a faulty, very large output interval
// from causing an equally large enumeration.
let private sameCoverage (input: Period list) (result: Period list) : bool =
    let inputDays = coveredDays input

    let inputDaysAreCovered =
        inputDays
        |> Set.forall (fun day ->
            result
            |> List.exists (fun period -> period.First <= day && day <= period.Last))

    let resultDaysAreInputDays =
        result
        |> List.forall (fun period ->
            if period.First > period.Last then
                false
            else
                let length = int64 period.Last - int64 period.First + 1L
                length <= int64 inputDays.Count
                && [ period.First .. period.Last ]
                   |> List.forall (fun day -> Set.contains day inputDays))

    inputDaysAreCovered && resultDaysAreInputDays

let private sortedByFirst (periods: Period list) : bool =
    let rec loop remaining =
        match remaining with
        | [] | [ _ ] -> true
        | first :: second :: rest ->
            first.First <= second.First && loop (second :: rest)
    loop periods

let private separated (periods: Period list) : bool =
    let incompatible first second =
        // Expanded by one day on each side, the intervals must be disjoint.
        // int64 avoids overflow at the extremes of the int range.
        not (int64 first.First <= int64 second.Last + 1L
             && int64 second.First <= int64 first.Last + 1L)

    let rec loop remaining =
        match remaining with
        | [] -> true
        | first :: rest ->
            (rest |> List.forall (incompatible first)) && loop rest
    loop periods

let private validPeriods (periods: Period list) : bool =
    periods |> List.forall (fun period -> period.First <= period.Last)

let mergeProperty (merge: Period list -> Period list) : Property =
    Prop.forAll periodsArb (fun input ->
        let result = merge input

        Prop.label "Rule 1 (coverage): result covers exactly the input days" (sameCoverage input result)
        .&.
        Prop.label "Rule 2 (sorted): result is sorted by First ascending" (sortedByFirst result)
        .&.
        Prop.label "Rule 3 (separation): result periods neither overlap nor follow without a gap" (separated result)
        .&.
        Prop.label "Rule 4 (validity): every result period has First <= Last" (validPeriods result))
