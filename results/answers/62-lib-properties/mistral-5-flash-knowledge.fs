module Solution

open FsCheck
open Given

let private makePeriod (first: int) (last: int) : Period =
    { First = first; Last = last }

let private randomPeriodGen : Gen<Period> =
    Gen.choose (1, 20)
    |> Gen.bind (fun first ->
        Gen.choose (first, 20)
        |> Gen.map (fun last -> makePeriod first last))

let private singletonPeriodGen : Gen<Period> =
    Gen.choose (1, 20)
    |> Gen.map (fun day -> makePeriod day day)

let private periodGen : Gen<Period> =
    Gen.oneof [
        randomPeriodGen;
        randomPeriodGen;
        randomPeriodGen;
        randomPeriodGen;
        randomPeriodGen;
        singletonPeriodGen;
        Gen.constant (makePeriod 1 1);
        Gen.constant (makePeriod 1 20);
        Gen.constant (makePeriod 20 20)
    ]

let private randomListsGen : Gen<Period list> =
    Gen.choose (0, 6)
    |> Gen.bind (fun count -> Gen.listOfLength count periodGen)

let private emptyGen : Gen<Period list> =
    Gen.constant []

let private singlePeriodListGen : Gen<Period list> =
    periodGen
    |> Gen.map (fun p -> [ p ])

let private singletonListsGen : Gen<Period list> =
    Gen.choose (1, 6)
    |> Gen.bind (fun count -> Gen.listOfLength count singletonPeriodGen)

let private pairInEitherOrder (pairs: Gen<Period * Period>) : Gen<Period list> =
    pairs
    |> Gen.bind (fun (a, b) ->
        Gen.choose (0, 1)
        |> Gen.map (fun choice ->
            if choice = 0 then [ a; b ] else [ b; a ]))

let private adjacentPairsGen : Gen<Period list> =
    let pairs =
        Gen.choose (1, 19)
        |> Gen.bind (fun first ->
            Gen.choose (first, 19)
            |> Gen.bind (fun last ->
                Gen.choose (last + 1, 20)
                |> Gen.map (fun secondLast ->
                    (makePeriod first last, makePeriod (last + 1) secondLast))))
    pairInEitherOrder pairs

let private overlappingPairsGen : Gen<Period list> =
    let pairs =
        Gen.choose (1, 20)
        |> Gen.bind (fun first ->
            Gen.choose (first, 20)
            |> Gen.bind (fun last ->
                Gen.choose (first, last)
                |> Gen.bind (fun secondFirst ->
                    Gen.choose (secondFirst, 20)
                    |> Gen.map (fun secondLast ->
                        (makePeriod first last, makePeriod secondFirst secondLast)))))
    pairInEitherOrder pairs

let private separatedPairsGen : Gen<Period list> =
    let pairs =
        Gen.choose (1, 18)
        |> Gen.bind (fun first ->
            Gen.choose (first, 18)
            |> Gen.bind (fun last ->
                Gen.choose (last + 2, 20)
                |> Gen.bind (fun secondFirst ->
                    Gen.choose (secondFirst, 20)
                    |> Gen.map (fun secondLast ->
                        (makePeriod first last, makePeriod secondFirst secondLast)))))
    pairInEitherOrder pairs

let private adjacentChainGen : Gen<Period list> =
    Gen.choose (2, 6)
    |> Gen.bind (fun count ->
        Gen.choose (1, 21 - count)
        |> Gen.bind (fun start ->
            Gen.choose (0, 1)
            |> Gen.map (fun reverse ->
                let periods =
                    List.init count (fun index ->
                        let day = start + index
                        makePeriod day day)
                if reverse = 0 then periods else List.rev periods)))

let private separatedChainGen : Gen<Period list> =
    Gen.choose (2, 6)
    |> Gen.bind (fun count ->
        let span = 2 * count - 1
        Gen.choose (1, 21 - span)
        |> Gen.bind (fun start ->
            Gen.choose (0, 1)
            |> Gen.map (fun reverse ->
                let periods =
                    List.init count (fun index ->
                        let day = start + 2 * index
                        makePeriod day day)
                if reverse = 0 then periods else List.rev periods)))

let private inputGen : Gen<Period list> =
    Gen.oneof [
        randomListsGen;
        randomListsGen;
        randomListsGen;
        randomListsGen;
        emptyGen;
        singlePeriodListGen;
        adjacentPairsGen;
        overlappingPairsGen;
        separatedPairsGen;
        singletonListsGen;
        adjacentChainGen;
        separatedChainGen
    ]

let private isValidInput (input: Period list) =
    if List.length input > 6 then
        false
    else
        input
        |> List.forall (fun p ->
            p.First >= 1 && p.Last <= 20 && p.First <= p.Last)

let private sortedByFirst (periods: Period list) =
    periods
    |> List.pairwise
    |> List.forall (fun (a, b) -> a.First <= b.First)

let private overlapsOrAdjacent (a: Period) (b: Period) =
    let overlaps = a.First <= b.Last && b.First <= a.Last
    let adjacent =
        (int64 (a.Last) + 1L = int64 (b.First))
        || (int64 (b.Last) + 1L = int64 (a.First))
    overlaps || adjacent

let private noOverlapOrAdjacency (periods: Period list) =
    periods
    |> List.indexed
    |> List.forall (fun (i, p) ->
        periods
        |> List.indexed
        |> List.forall (fun (j, q) ->
            i = j || not (overlapsOrAdjacent p q)))

let private sameCoverage (input: Period list) (output: Period list) =
    let inputDays =
        input
        |> List.collect (fun p -> [ p.First .. p.Last ])
        |> Set.ofList

    if Set.isEmpty inputDays then
        List.isEmpty output
    else
        let days = Set.toList inputDays
        let firstDay = List.head days
        let lastDay = List.last days

        let allInputDaysCovered =
            days
            |> List.forall (fun day ->
                output
                |> List.exists (fun p -> p.First <= day && day <= p.Last))

        let noExtraDays =
            output
            |> List.forall (fun p ->
                if p.First < firstDay || p.Last > lastDay then
                    false
                else
                    [ p.First .. p.Last ]
                    |> List.forall (fun day -> Set.contains day inputDays))

        allInputDaysCovered && noExtraDays

let mergeProperty (merge: Period list -> Period list) : Property =
    Prop.forAll inputGen (fun input ->
        if not (isValidInput input) then
            true
        else
            let output = merge input
            let valid =
                output
                |> List.forall (fun p -> p.First <= p.Last)

            let coverage = not valid || sameCoverage input output
            let sorted = not valid || sortedByFirst output
            let separated = not valid || noOverlapOrAdjacency output

            let failures =
                [ (not coverage, "Rule 1 (coverage): exact input-day coverage");
                  (not sorted, "Rule 2 (sorted): ascending First order");
                  (not separated, "Rule 3 (overlap/adjacency): no overlapping or adjacent periods");
                  (not valid, "Rule 4 (validity): First <= Last for every period") ]
                |> List.choose (fun (failed, message) ->
                    if failed then Some message else None)

            if not (List.isEmpty failures) then
                raise (System.Exception(System.String.Join("; ", List.toArray failures)))

            true)
