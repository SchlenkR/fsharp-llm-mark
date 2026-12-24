module Solution

open System
open FsCheck
open FsCheck.FSharp
open Given

let private dayMin = 1
let private dayMax = 20
let private maxPeriods = 6

let private p first last = { First = first; Last = last }

let private rule1 = "Rule 1 broken: result covers exactly the days that the input covers (no more and no fewer)"
let private rule2 = "Rule 2 broken: result is sorted by First ascending"
let private rule3 = "Rule 3 broken: result periods neither overlap nor follow each other without a gap"
let private rule4 = "Rule 4 broken: every result period has First <= Last"

let private periodGen =
    gen {
        let! a = Gen.choose (dayMin, dayMax)
        let! b = Gen.choose (dayMin, dayMax)
        return if a <= b then p a b else p b a
    }

let private shortPeriodGen =
    gen {
        let! first = Gen.choose (dayMin, dayMax)
        let! span = Gen.choose (0, min 5 (dayMax - first))
        return p first (first + span)
    }

let private edgeInputs : Period list list =
    [ []
      [ p 1 1 ]
      [ p 20 20 ]
      [ p 1 20 ]
      [ p 5 5; p 1 3 ]
      [ p 1 3; p 4 6 ]
      [ p 4 6; p 1 3 ]
      [ p 1 3; p 5 7 ]
      [ p 5 7; p 1 3 ]
      [ p 1 3; p 3 5 ]
      [ p 3 5; p 1 3 ]
      [ p 2 4; p 2 4 ]
      [ p 1 6; p 2 4 ]
      [ p 1 2; p 4 5; p 7 8 ]
      [ p 7 8; p 4 5; p 1 2 ]
      [ p 1 3; p 4 6; p 8 10 ]
      [ p 8 10; p 4 6; p 1 3 ]
      [ p 1 3; p 5 7; p 8 10 ]
      [ p 10 12; p 4 6; p 1 3; p 7 9 ]
      [ p 1 2; p 3 4; p 5 6; p 8 9; p 11 12; p 14 15 ]
      [ p 14 15; p 11 12; p 8 9; p 5 6; p 3 4; p 1 2 ] ]

let private inputGen =
    Gen.frequency
        [ (6,
           gen {
               let! count = Gen.choose (0, maxPeriods)
               return! Gen.listOfLength count periodGen
           })
          (3,
           gen {
               let! count = Gen.choose (2, maxPeriods)
               return! Gen.listOfLength count shortPeriodGen
           })
          (1, Gen.elements edgeInputs) ]

let private inputArb = Arb.fromGen inputGen

let private coveredWithinDayRange (periods: Period list) =
    periods
    |> Seq.collect (fun it ->
        if it.First <= it.Last then
            let lo = max dayMin it.First
            let hi = min dayMax it.Last
            if lo <= hi then seq { lo .. hi } else Seq.empty
        else
            Seq.empty)
    |> Set.ofSeq

let private coversExactly (input: Period list) (output: Period list) =
    let inputDays =
        input
        |> Seq.collect (fun it -> seq { it.First .. it.Last })
        |> Set.ofSeq

    let resultCoversOutsideDayRange =
        output
        |> List.exists (fun it -> it.First <= it.Last && (it.First < dayMin || it.Last > dayMax))

    not resultCoversOutsideDayRange && coveredWithinDayRange output = inputDays

let private sortedByFirst (periods: Period list) =
    periods
    |> List.pairwise
    |> List.forall (fun (a, b) -> a.First <= b.First)

let private separated (periods: Period list) =
    periods
    |> List.filter (fun it -> it.First <= it.Last)
    |> List.sortBy (fun it -> it.First)
    |> List.pairwise
    |> List.forall (fun (a, b) -> int64 a.Last + 1L < int64 b.First)

let private wellFormed (periods: Period list) =
    periods |> List.forall (fun it -> it.First <= it.Last)

let mergeProperty (merge: Period list -> Period list) : Property =
    Prop.forAll inputArb (fun input ->
        let output = merge input

        let failures =
            [ if not (coversExactly input output) then yield rule1
              if not (sortedByFirst output) then yield rule2
              if not (separated output) then yield rule3
              if not (wellFormed output) then yield rule4 ]

        if List.isEmpty failures then
            Prop.ofTestable true
        else
            Prop.label (String.concat "; " failures) false)
