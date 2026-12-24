module Solution

open FsCheck
open FsCheck.FSharp
open Given

let private periodGenerator = gen {
    let! first = Gen.choose (1, 20)
    let! last = Gen.choose (first, 20)
    return { First = first; Last = last }
}

let private periodsGenerator = gen {
    let! count = Gen.choose (0, 6)
    return! Gen.listOfLength count periodGenerator
}

let private days periods =
    periods
    |> Seq.collect (fun period -> seq { period.First .. period.Last })
    |> Set.ofSeq

let private sortedByFirst periods =
    periods
    |> List.pairwise
    |> List.forall (fun (left, right) -> left.First <= right.First)

let private separated periods =
    let rec check = function
        | [] -> true
        | left :: rest ->
            rest
            |> List.forall (fun right ->
                int64 left.Last + 1L < int64 right.First
                || int64 right.Last + 1L < int64 left.First)
            && check rest
    check periods

let private labelled name condition =
    condition |> Prop.label name

let mergeProperty (merge: Period list -> Period list) : Property =
    Prop.forAll (Arb.fromGen periodsGenerator) (fun periods ->
        let result = merge periods

        labelled "Rule 1: result covers exactly the input days"
            (days result = days periods)
        .&. labelled "Rule 2: result is sorted by First"
            (sortedByFirst result)
        .&. labelled "Rule 3: result periods are separated by a gap"
            (separated result)
        .&. labelled "Rule 4: every result period has First <= Last"
            (result |> List.forall (fun period -> period.First <= period.Last)))
