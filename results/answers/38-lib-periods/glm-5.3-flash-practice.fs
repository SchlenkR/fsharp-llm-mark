module Solution

open FsCheck
open FsCheck.FSharp
open Given

/// All days covered by a list of periods, as a sorted list of distinct days.
let daysOf (periods: Period list) =
    periods
    |> List.collect (fun p -> [ p.First .. p.Last ])
    |> List.distinct
    |> List.sort

let periodGen =
    gen {
        let! first = Gen.choose (1, 20)
        let! last = Gen.choose (first, 20)
        return { First = first; Last = last }
    }

let periodListGen =
    gen {
        let! n = Gen.choose (0, 6)
        return! Gen.listOfLength n periodGen
    }

/// Property that any correct implementation of merge must satisfy.
let mergeProperty (merge: Period list -> Period list) : Property =
    let prop periods =
        let result = merge periods

        let rule1 =
            daysOf result = daysOf periods
            |> Prop.label "Rule 1: the result covers exactly the days that the input covers"

        let rule2 =
            result = List.sortBy (fun p -> p.First) result
            |> Prop.label "Rule 2: the result is sorted by First, ascending"

        let rule3 =
            result
            |> List.pairwise
            |> List.forall (fun (a, b) -> b.First > a.Last + 1)
            |> Prop.label "Rule 3: two periods of the result neither overlap nor follow each other without a gap"

        let rule4 =
            result |> List.forall (fun p -> p.First <= p.Last)
            |> Prop.label "Rule 4: in every period of the result First is not greater than Last"

        rule1 .&. rule2 .&. rule3 .&. rule4

    Prop.forAll (Arb.fromGen periodListGen) prop
