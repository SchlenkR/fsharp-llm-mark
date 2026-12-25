module Solution

open FsCheck
open FsCheck.FSharp
open Given

// Generator for a single valid period: days 1..20, First <= Last.
let private periodGen =
    gen {
        let! first = Gen.choose (1, 20)
        let! last = Gen.choose (first, 20)
        return { First = first; Last = last }
    }

let private periodShrink (p: Period) =
    seq {
        if p.Last > p.First then
            yield { p with Last = p.Last - 1 }
            yield { p with First = p.First + 1 }
    }

let private periodArb = Arb.fromGenShrink (periodGen, periodShrink)

// Generator for lists of 0..6 valid periods, in any order.
let private periodListGen =
    gen {
        let! n = Gen.choose (0, 6)
        return! Gen.listOfLength n periodGen
    }

let private periodListShrink (xs: Period list) =
    seq {
        // drop one period at a time
        for i in 0 .. xs.Length - 1 do
            yield List.removeAt i xs
        // shrink one period at a time
        for i in 0 .. xs.Length - 1 do
            for s in periodShrink (List.item i xs) do
                yield List.mapi (fun j p -> if j = i then s else p) xs
    }

let private periodListArb = Arb.fromGenShrink (periodListGen, periodListShrink)

let private coveredDays (periods: Period list) =
    periods |> List.collect (fun p -> [ p.First .. p.Last ]) |> Set.ofList

let mergeProperty (merge: Period list -> Period list) : Property =
    Prop.forAll periodListArb (fun input ->
        let result = merge input

        let inputDays = coveredDays input
        let resultDays = coveredDays result

        let sorted =
            List.pairwise result |> List.forall (fun (a, b) -> a.First <= b.First)

        let separated =
            List.pairwise result |> List.forall (fun (a, b) -> b.First > a.Last + 1)

        let valid = result |> List.forall (fun p -> p.First <= p.Last)

        (inputDays = resultDays)
        |> Prop.label "rule 1: the result covers exactly the days of the input, no more and no fewer"
        .&. (sorted
             |> Prop.label "rule 2: the result is sorted by First, ascending")
        .&. (separated
             |> Prop.label "rule 3: two periods of the result neither overlap nor follow each other without a gap")
        .&. (valid
             |> Prop.label "rule 4: in every period of the result First is not greater than Last"))
