module Solution

open FsCheck
open Given

let mergeProperty (merge: Period list -> Period list) : Property =
    let genPeriod =
        gen {
            let! first = Gen.chooseInt (1, 20)
            let! last = Gen.chooseInt (first, 20)
            return { First = first; Last = last }
        }

    let genPeriods =
        gen {
            let! n = Gen.chooseInt (0, 6)
            return! Gen.listOfLength n genPeriod
        }

    let coveredDays (periods: Period list) =
        periods
        |> List.collect (fun p -> [ p.First .. p.Last ])
        |> Set.ofList

    Prop.forAll (Arb.fromGen genPeriods) (fun periods ->
        let result = merge periods

        let coversExactly =
            coveredDays periods = coveredDays result

        let isSorted =
            result
            |> List.pairwise
            |> List.forall (fun (a, b) -> a.First <= b.First)

        let hasGaps =
            result
            |> List.pairwise
            |> List.forall (fun (a, b) -> b.First > a.Last + 1)

        let isWellFormed =
            result |> List.forall (fun p -> p.First <= p.Last)

        (coversExactly |@ "Rule 1: result must cover exactly the days the input covers")
        .&. (isSorted |@ "Rule 2: result must be sorted by First ascending")
        .&. (hasGaps |@ "Rule 3: result periods must neither overlap nor follow each other without a gap")
        .&. (isWellFormed |@ "Rule 4: in every result period First must not be greater than Last"))
