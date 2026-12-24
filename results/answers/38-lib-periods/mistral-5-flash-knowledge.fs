module Solution

open FsCheck
open Given

let mergeProperty (merge: Period list -> Period list) : Property =
    let periodGen =
        gen {
            let! kind = Gen.choose (0, 3)

            match kind with
            | 0 ->
                let! day = Gen.choose (1, 20)
                return { First = day; Last = day }
            | 1 ->
                let! first = Gen.choose (1, 20)
                let! last = Gen.choose (first, min 20 (first + 2))
                return { First = first; Last = last }
            | _ ->
                let! a = Gen.choose (1, 20)
                let! b = Gen.choose (1, 20)
                return { First = min a b; Last = max a b }
        }

    let inputGen =
        gen {
            let! length = Gen.choose (0, 6)
            return! Gen.listOfLength length periodGen
        }

    let coveredDays periods =
        [
            for period in periods do
                for day in period.First .. period.Last do
                    yield day
        ]
        |> Set.ofList

    let rec sortedByFirst periods =
        match periods with
        | [] | [ _ ] -> true
        | first :: second :: rest ->
            first.First <= second.First
            && sortedByFirst (second :: rest)

    let separated a b =
        // There must be at least one uncovered day between the periods.
        int64 a.Last + 1L < int64 b.First
        || int64 b.Last + 1L < int64 a.First

    let rec pairwiseSeparated periods =
        match periods with
        | [] | [ _ ] -> true
        | period :: rest ->
            (rest |> List.forall (separated period))
            && pairwiseSeparated rest

    Prop.forAll (Arb.fromGen inputGen) (fun input ->
        let result = merge input

        if isNull result then
            false
            |@ "Rule 1: the result must cover exactly the input days, but merge returned null."
        else
            let validPeriods =
                result |> List.forall (fun period -> period.First <= period.Last)

            // A correct result cannot contain days outside 1..20. Checking this
            // before expanding periods also keeps faulty huge ranges manageable.
            let resultWithinInputBounds =
                result
                |> List.forall (fun period ->
                    period.First >= 1 && period.Last <= 20)

            let exactCoverage =
                resultWithinInputBounds
                && coveredDays result = coveredDays input

            let failure =
                if not validPeriods then
                    Some "Rule 4: every result period must satisfy First <= Last."
                elif not exactCoverage then
                    Some "Rule 1: the result must cover exactly the input days, no more and no fewer."
                elif not (sortedByFirst result) then
                    Some "Rule 2: the result must be sorted by First, ascending."
                elif not (pairwiseSeparated result) then
                    Some "Rule 3: result periods must neither overlap nor be adjacent without a gap."
                else
                    None

            let message =
                match failure with
                | Some rule ->
                    sprintf "%s Input: %A. Result: %A" rule input result
                | None ->
                    sprintf "All four rules hold. Input: %A. Result: %A" input result

            Option.isNone failure |@ message)
