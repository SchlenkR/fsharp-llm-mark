module Solution

open FsCheck
open FsCheck.FSharp
open Given

let private dayGen = Gen.choose (1, 20)

let private periodGen =
    Gen.frequency [
        (3,
            gen {
                let! first = dayGen
                let! last = Gen.choose (first, 20)
                return { First = first; Last = last }
            })
        (2,
            gen {
                let! first = dayGen
                let! length = Gen.choose (0, min 4 (20 - first))
                return { First = first; Last = first + length }
            })
    ]

let private orderGen (periods: Period list) =
    gen {
        let! sorted = Gen.choose (0, 1)
        if sorted = 0 then
            return periods |> List.sortBy (fun p -> p.First, p.Last)
        else
            let! shuffled = Gen.shuffle periods
            return shuffled |> Array.toList
    }

let private randomPeriodListGen =
    gen {
        let! count = Gen.choose (0, 6)
        let! periods = Gen.listOfLength count periodGen
        return! orderGen periods
    }

let private gapGen = Gen.elements [ -1; 0; 0; 1; 1; 2 ]

let rec private buildChain count nextStart acc =
    if count = 0 || nextStart > 20 then
        Gen.constant (List.rev acc)
    else
        gen {
            let! length = Gen.choose (0, min 4 (20 - nextStart))
            let first = nextStart
            let last = first + length
            let! gap = gapGen
            return! buildChain (count - 1) (last + 1 + gap) ({ First = first; Last = last } :: acc)
        }

let private chainPeriodListGen =
    gen {
        let! count = Gen.choose (1, 6)
        let! start = dayGen
        let! periods = buildChain count start []
        return! orderGen periods
    }

let private p first last = { First = first; Last = last }

let private cornerCases : Period list list =
    [
        []
        [ p 1 1 ]
        [ p 20 20 ]
        [ p 1 20 ]
        [ p 1 3; p 4 6 ]
        [ p 4 6; p 1 3 ]
        [ p 1 3; p 5 6 ]
        [ p 1 3; p 3 5 ]
        [ p 1 1; p 3 3; p 5 5 ]
        [ p 5 5; p 3 3; p 1 1 ]
        [ p 1 2; p 4 5; p 7 8; p 10 11; p 13 14; p 16 17 ]
        [ p 16 17; p 13 14; p 10 11; p 7 8; p 4 5; p 1 2 ]
    ]

let private cornerPeriodListGen = Gen.elements cornerCases

let private periodListGen =
    Gen.frequency [
        (3, randomPeriodListGen)
        (2, chainPeriodListGen)
        (1, cornerPeriodListGen)
    ]

let private periodListArb = Arb.fromGen periodListGen

let private coveredDays (periods: Period list) : Set<int> =
    periods
    |> Seq.collect (fun p ->
        if p.First <= p.Last then seq { p.First .. p.Last }
        else Seq.empty)
    |> Set.ofSeq

let private sortedByFirst (periods: Period list) =
    periods
    |> List.pairwise
    |> List.forall (fun (a, b) -> a.First <= b.First)

let private separatedByAtLeastOneDay (periods: Period list) =
    periods
    |> List.pairwise
    |> List.forall (fun (a, b) -> int64 b.First - int64 a.Last > 1L)

let private require rule condition =
    if not condition then failwith rule

let mergeProperty (merge: Period list -> Period list) : Property =
    Prop.forAll periodListArb (fun input ->
        let result = merge input

        require "Rule 4: First <= Last in every period of the result"
            (result |> List.forall (fun p -> p.First <= p.Last))

        require "Rule 2: result is sorted by First ascending"
            (sortedByFirst result)

        require "Rule 3: periods of the result neither overlap nor follow each other without a gap"
            (separatedByAtLeastOneDay result)

        require "Rule 1: result covers exactly the days covered by the input"
            ((result |> List.forall (fun p -> 1 <= p.First && p.Last <= 20))
             && coveredDays result = coveredDays input))
