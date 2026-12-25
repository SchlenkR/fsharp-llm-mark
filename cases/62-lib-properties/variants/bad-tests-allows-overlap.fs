module Solution

open FsCheck
open FsCheck.FSharp
open Given

let private anyPeriod =
    gen {
        let! first = Gen.choose (1, 20)
        let! last = Gen.choose (first, min 20 (first + 6))
        return { First = first; Last = last }
    }

let private anyPeriods =
    gen {
        let! count = Gen.choose (0, 6)
        return! Gen.listOfLength count anyPeriod
    }

let private days periods =
    periods
    |> List.collect (fun period -> [period.First .. period.Last])
    |> set

let private hasGap (earlier, later) = later.First <> earlier.Last + 1 && later.First > earlier.First

let mergeProperty (merge: Period list -> Period list) =
    Prop.forAll (Arb.fromGen anyPeriods) (fun periods ->
        let merged = merge periods

        [
            days merged = days periods |> Prop.label "same days"
            merged |> List.forall (fun it -> it.First <= it.Last) |> Prop.label "valid periods"
            merged |> List.pairwise |> List.forall hasGap |> Prop.label "sorted with gaps"
        ]
        |> List.reduce (.&.))
