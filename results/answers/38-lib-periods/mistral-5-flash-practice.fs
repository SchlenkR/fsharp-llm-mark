module Solution

open FsCheck
open FsCheck.FSharp
open Given

let private periodGenerator =
    Gen.map2
        (fun a b -> { First = min a b; Last = max a b })
        (Gen.choose (1, 20))
        (Gen.choose (1, 20))

let private inputGenerator =
    gen {
        let! length = Gen.choose (0, 6)
        return! Gen.listOfLength length periodGenerator
    }

let private coveredDays periods =
    periods
    |> Seq.collect (fun p -> seq { p.First .. p.Last })
    |> Set.ofSeq

let private sortedByFirst periods =
    periods
    |> List.pairwise
    |> List.forall (fun (a, b) -> a.First <= b.First)

let private separated periods =
    periods
    |> List.pairwise
    |> List.forall (fun (a, b) -> int64 a.Last + 1L < int64 b.First)

let mergeProperty (merge: Period list -> Period list) : Property =
    Prop.forAll (Arb.fromGen inputGenerator) (fun input ->
        let result = merge input

        let coverage =
            coveredDays result = coveredDays input
            |> Prop.label "Rule 1: the result must cover exactly the input days"

        let ordering =
            sortedByFirst result
            |> Prop.label "Rule 2: the result must be sorted by First ascending"

        let separation =
            separated result
            |> Prop.label "Rule 3: result periods must neither overlap nor be adjacent"

        let validity =
            result |> List.forall (fun p -> p.First <= p.Last)
            |> Prop.label "Rule 4: every result period must have First <= Last"

        coverage .&. ordering .&. separation .&. validity)
