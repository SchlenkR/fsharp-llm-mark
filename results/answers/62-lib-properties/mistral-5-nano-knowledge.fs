module Solution

open FsCheck
open Given

let private minDay = 1
let private maxDay = 20

let private makePeriod (first: int) (last: int) : Period =
    { First = first; Last = last }

let private periodGen : Gen<Period> =
    Gen.choose (minDay, maxDay)
    |> Gen.bind (fun first ->
        Gen.choose (first, maxDay)
        |> Gen.map (fun last -> makePeriod first last))

let private randomInputGen : Gen<Period list> =
    Gen.choose (0, 6)
    |> Gen.bind (fun count ->
        Gen.listOfLength count periodGen)

let private edgeInputs : Period list list =
    [ [];
      [ (makePeriod 1 1) ];
      [ (makePeriod 7 9) ];
      [ (makePeriod 20 20) ];
      [ (makePeriod 10 12); (makePeriod 1 3) ];
      [ (makePeriod 1 3); (makePeriod 4 6) ];
      [ (makePeriod 4 6); (makePeriod 1 3) ];
      [ (makePeriod 1 5); (makePeriod 3 8) ];
      [ (makePeriod 1 2); (makePeriod 4 5) ];
      [ (makePeriod 17 18); (makePeriod 1 2); (makePeriod 10 12);
        (makePeriod 3 4); (makePeriod 13 14); (makePeriod 6 8) ] ]

let private inputGen : Gen<Period list> =
    Gen.choose (0, 31)
    |> Gen.bind (fun choice ->
        if choice < List.length edgeInputs then
            Gen.constant (List.item choice edgeInputs)
        else
            randomInputGen)

let private coversDay (periods: Period list) (day: int) =
    periods
    |> List.exists (fun p -> p.First <= day && day <= p.Last)

let private coverageOk (input: Period list) (output: Period list) =
    let sameDays =
        [ minDay .. maxDay ]
        |> List.forall (fun day ->
            coversDay input day = coversDay output day)

    let noExtraDaysOutside =
        output
        |> List.forall (fun p ->
            p.First > p.Last
            || (p.First >= minDay && p.Last <= maxDay))

    sameDays && noExtraDaysOutside

let private sortedByFirst (output: Period list) =
    output
    |> List.pairwise
    |> List.forall (fun (left, right) -> left.First <= right.First)

let private overlapsOrAdjacent (left: Period) (right: Period) =
    let overlaps =
        left.First <= right.Last && right.First <= left.Last

    let adjacent =
        (int64 (left.Last) + 1L = int64 (right.First))
        || (int64 (right.Last) + 1L = int64 (left.First))

    overlaps || adjacent

let private separated (output: Period list) =
    let rec check remaining =
        match remaining with
        | [] -> true
        | first :: rest ->
            let noConflict =
                rest
                |> List.forall (fun other ->
                    not (overlapsOrAdjacent first other))

            noConflict && check rest

    check output

let private validPeriods (output: Period list) =
    output
    |> List.forall (fun p -> p.First <= p.Last)

let private violations
    (input: Period list)
    (output: Period list)
    : (int * string) list =
    [ if not (coverageOk input output) then
          yield (1, "the result covers a different set of days")
      if not (sortedByFirst output) then
          yield (2, "the result is not sorted by First in ascending order")
      if not (separated output) then
          yield (3, "two result periods overlap or are adjacent without a gap")
      if not (validPeriods output) then
          yield (4, "a result period has First greater than Last") ]

let private formatViolations (failures: (int * string) list) : string =
    failures
    |> List.map (fun (rule, description) ->
        sprintf "Rule %d: %s" rule description)
    |> String.concat " | "

let mergeProperty (merge: Period list -> Period list) : Property =
    property {
        let! input = inputGen
        let output = merge input
        let failures = violations input output

        if List.isEmpty failures then
            return true
        else
            return (Property.Fail (formatViolations failures))
    }
