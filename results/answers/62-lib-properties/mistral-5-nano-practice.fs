module Solution

open Given
open FsCheck
open FsCheck.FSharp

// Generate only valid periods, uniformly from the day range in the
// specification.  The list generator below deliberately does not sort its
// result: input order is something merge has to handle.
let private makePeriod first last : Period =
    { First = first; Last = last }

let private periodGen : Gen<Period> =
    Gen.elements [
        for first in 1 .. 20 do
            for last in first .. 20 do
                yield makePeriod first last
    ]

let private randomPeriodsGen : Gen<Period list> =
    Gen.choose (0, 6)
    |> Gen.bind (fun length -> Gen.listOfLength length periodGen)

// Besides random inputs, include small boundary shapes.  In particular, these
// exercise adjacency, reversed input order, nesting, and the maximum list
// length without ever giving merge an invalid period.
let private edgeCases : Period list list =
    [ []
      [ makePeriod 1 1 ]
      [ makePeriod 1 3; makePeriod 4 6 ]
      [ makePeriod 4 6; makePeriod 1 3 ]
      [ makePeriod 1 3; makePeriod 5 6 ]
      [ makePeriod 5 6; makePeriod 1 3 ]
      [ makePeriod 1 10; makePeriod 3 5 ]
      [ makePeriod 3 5; makePeriod 1 10 ]
      [ makePeriod 1 2; makePeriod 3 4; makePeriod 5 6 ]
      [ makePeriod 11 11
        makePeriod 1 1
        makePeriod 7 7
        makePeriod 3 3
        makePeriod 9 9
        makePeriod 5 5 ]
      [ makePeriod 20 20; makePeriod 1 1 ] ]

let private periodsGen : Gen<Period list> =
    Gen.frequency [
        8, randomPeriodsGen
        4, Gen.elements edgeCases
    ]

let private periodsArbitrary : Arbitrary<Period list> =
    Arb.fromGen periodsGen

let private days (periods: Period list) : Set<int> =
    periods
    |> List.collect (fun period -> [ period.First .. period.Last ])
    |> Set.ofList

// Rule 1 is checked without constructing a second merged representation.  The
// first part checks that every input day occurs in the result.  The second
// checks that every day in the result occurs in the input.  The sequence
// expression lets the latter stop at the first uncovered day.
let private sameDays (input: Period list) (result: Period list) : bool =
    let inputDays = days input

    let inputIsCovered =
        inputDays
        |> Set.forall (fun day ->
            result
            |> List.exists (fun period -> period.First <= day && day <= period.Last))

    let resultHasNoExtraDays =
        result
        |> List.forall (fun period ->
            if period.First > period.Last then
                // Rule 4 reports the invalid period; it has no valid day range.
                true
            else
                let length = int64 period.Last - int64 period.First + 1L
                if length > int64 inputDays.Count then
                    false
                else
                    seq { for day = period.First to period.Last do
                            yield day }
                    |> Seq.forall (fun day -> inputDays.Contains day))

    inputIsCovered && resultHasNoExtraDays

let private sortedByFirst (periods: Period list) : bool =
    let rec loop = function
        | [] | [_] -> true
        | first :: (second :: _ as rest) ->
            first.First <= second.First && loop rest
    loop periods

// Two periods are separated exactly when at least one whole day lies between
// them.  int64 avoids overflow at the ends of the int range.
let private separated (left: Period) (right: Period) : bool =
    int64 left.Last + 1L < int64 right.First
    || int64 right.Last + 1L < int64 left.First

let rec private pairwiseSeparated (periods: Period list) : bool =
    match periods with
    | [] | [_] -> true
    | first :: rest ->
        rest |> List.forall (separated first) && pairwiseSeparated rest

let private validPeriods (periods: Period list) : bool =
    periods |> List.forall (fun period -> period.First <= period.Last)

let mergeProperty (merge: Period list -> Period list) : Property =
    Prop.forAll periodsArbitrary (fun input ->
        let result = merge input

        let rule1 =
            sameDays input result
            |> Prop.label "Rule 1 (coverage): result covers exactly the input days"

        let rule2 =
            sortedByFirst result
            |> Prop.label "Rule 2 (sorting): result is sorted by First ascending"

        let rule3 =
            pairwiseSeparated result
            |> Prop.label "Rule 3 (overlap/adjacency): result periods are separated by a gap"

        let rule4 =
            validPeriods result
            |> Prop.label "Rule 4 (valid period): First is not greater than Last"

        rule1 .&. rule2 .&. rule3 .&. rule4)
