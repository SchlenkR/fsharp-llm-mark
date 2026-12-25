module Solution

open FsCheck
open Given

let private mkPeriod (first: int) (last: int) : Period =
    { First = first; Last = last }

let private allPeriods : Period list =
    [ for first in 1 .. 20 do
        for last in first .. 20 do
          yield mkPeriod first last ]

let private boundaryPeriods : Period list =
    [ mkPeriod 1 1; mkPeriod 1 2; mkPeriod 1 3; mkPeriod 1 5; mkPeriod 1 10; mkPeriod 1 19; mkPeriod 1 20;
      mkPeriod 2 2; mkPeriod 2 3; mkPeriod 5 5; mkPeriod 5 10; mkPeriod 10 10; mkPeriod 10 20;
      mkPeriod 18 20; mkPeriod 19 19; mkPeriod 19 20; mkPeriod 20 20;
      mkPeriod 1 9; mkPeriod 10 20; mkPeriod 1 10; mkPeriod 10 19 ]

let private smallPeriodsWithin (limit: int) : Period list =
    allPeriods |> List.filter (fun p -> p.Last <= limit)

let private boundarySingletons : Period list list =
    boundaryPeriods |> List.map (fun p -> [ p ])

let private smallPairCases : Period list list =
    [ for a in smallPeriodsWithin 5 do
        for b in smallPeriodsWithin 5 do
          yield [ a; b ] ]

let private patternCases : Period list list =
    [ [ mkPeriod 1 3; mkPeriod 4 6 ]
      [ mkPeriod 4 6; mkPeriod 1 3 ]
      [ mkPeriod 1 3; mkPeriod 3 5 ]
      [ mkPeriod 3 5; mkPeriod 1 3 ]
      [ mkPeriod 1 1; mkPeriod 2 2 ]
      [ mkPeriod 2 2; mkPeriod 1 1 ]
      [ mkPeriod 19 19; mkPeriod 20 20 ]
      [ mkPeriod 20 20; mkPeriod 19 19 ]
      [ mkPeriod 1 10; mkPeriod 11 20 ]
      [ mkPeriod 11 20; mkPeriod 1 10 ]
      [ mkPeriod 1 10; mkPeriod 10 20 ]
      [ mkPeriod 10 20; mkPeriod 1 10 ]
      [ mkPeriod 1 9; mkPeriod 10 20 ]
      [ mkPeriod 10 20; mkPeriod 1 9 ]
      [ mkPeriod 1 19; mkPeriod 20 20 ]
      [ mkPeriod 20 20; mkPeriod 1 19 ]
      [ mkPeriod 1 5; mkPeriod 16 20 ]
      [ mkPeriod 16 20; mkPeriod 1 5 ]
      [ mkPeriod 1 20; mkPeriod 1 20 ]
      [ mkPeriod 1 3; mkPeriod 4 6; mkPeriod 7 9 ]
      [ mkPeriod 7 9; mkPeriod 4 6; mkPeriod 1 3 ]
      [ mkPeriod 4 6; mkPeriod 1 3; mkPeriod 7 9 ]
      [ mkPeriod 1 3; mkPeriod 7 9; mkPeriod 4 6 ]
      [ mkPeriod 1 5; mkPeriod 4 8; mkPeriod 7 10 ]
      [ mkPeriod 7 10; mkPeriod 4 8; mkPeriod 1 5 ]
      [ mkPeriod 1 3; mkPeriod 5 6; mkPeriod 8 10 ]
      [ mkPeriod 8 10; mkPeriod 5 6; mkPeriod 1 3 ]
      [ mkPeriod 1 20; mkPeriod 5 10; mkPeriod 15 18 ]
      [ mkPeriod 15 18; mkPeriod 5 10; mkPeriod 1 20 ]
      [ mkPeriod 1 2; mkPeriod 3 4; mkPeriod 5 6; mkPeriod 7 8 ]
      [ mkPeriod 7 8; mkPeriod 5 6; mkPeriod 3 4; mkPeriod 1 2 ]
      [ mkPeriod 1 2; mkPeriod 5 6; mkPeriod 3 4; mkPeriod 7 8 ]
      [ mkPeriod 1 3; mkPeriod 4 6; mkPeriod 7 9; mkPeriod 10 12; mkPeriod 13 15; mkPeriod 16 18 ]
      [ mkPeriod 16 18; mkPeriod 13 15; mkPeriod 10 12; mkPeriod 7 9; mkPeriod 4 6; mkPeriod 1 3 ]
      [ mkPeriod 1 3; mkPeriod 10 12; mkPeriod 4 6; mkPeriod 16 18; mkPeriod 7 9; mkPeriod 13 15 ]
      [ mkPeriod 1 5; mkPeriod 4 8; mkPeriod 7 11; mkPeriod 10 14; mkPeriod 13 17; mkPeriod 16 20 ]
      [ mkPeriod 16 20; mkPeriod 13 17; mkPeriod 10 14; mkPeriod 7 11; mkPeriod 4 8; mkPeriod 1 5 ]
      [ mkPeriod 1 1; mkPeriod 3 3; mkPeriod 5 5; mkPeriod 7 7; mkPeriod 9 9; mkPeriod 20 20 ]
      [ mkPeriod 20 20; mkPeriod 9 9; mkPeriod 7 7; mkPeriod 5 5; mkPeriod 3 3; mkPeriod 1 1 ]
      [ mkPeriod 1 20; mkPeriod 1 20; mkPeriod 1 20; mkPeriod 1 20; mkPeriod 1 20; mkPeriod 1 20 ] ]

let private curatedInputs : Period list array =
    [| yield []
       yield! boundarySingletons
       yield! smallPairCases
       yield! patternCases |]

let private clamp (lo: int) (hi: int) (x: int) : int =
    min hi (max lo x)

let private periodGen : Gen<Period> =
    Gen.frequency [ (1, Gen.elements boundaryPeriods); (4, Gen.elements allPeriods) ]

let private randomListGen : Gen<Period list> =
    gen {
        let! length = Gen.choose (0, 6)
        return! Gen.listOfLength length periodGen
    }

let private shuffleGen (xs: 'a list) : Gen<'a list> =
    gen {
        let! keys = Gen.listOfLength xs.Length (Gen.choose (0, 1000000))
        return
            xs
            |> List.zip keys
            |> List.sortBy fst
            |> List.map snd
    }

let private reorderGen (xs: Period list) : Gen<Period list> =
    Gen.frequency
        [ (1, Gen.constant xs)
          (1, Gen.constant (List.rev xs))
          (2, shuffleGen xs) ]

let private nextPeriodGen (prev: Period) : Gen<Period> =
    let spanGen = Gen.choose (1, 5)
    Gen.frequency
        [ (4,
           gen {
               let! first = Gen.choose (prev.First, min 20 prev.Last)
               let! span = spanGen
               let last = clamp first 20 (max prev.Last (first + span - 1))
               return mkPeriod first last
           })
          (4,
           gen {
               let! span = spanGen
               let first = clamp 1 20 (prev.Last + 1)
               let last = clamp first 20 (first + span - 1)
               return mkPeriod first last
           })
          (2,
           gen {
               let! gap = Gen.choose (2, 4)
               let! span = spanGen
               let first = clamp 1 20 (prev.Last + gap)
               let last = clamp first 20 (first + span - 1)
               return mkPeriod first last
           }) ]

let rec buildChain (prev: Period) (remaining: int) : Gen<Period list> =
    if remaining = 0 then
        Gen.constant []
    else
        gen {
            let! next = nextPeriodGen prev
            let! rest = buildChain next (remaining - 1)
            return next :: rest
        }

let private chainListGen : Gen<Period list> =
    gen {
        let! length = Gen.choose (1, 6)
        let! first = periodGen
        let! rest = buildChain first (length - 1)
        return! reorderGen (first :: rest)
    }

let private variedInputGen : Gen<Period list> =
    Gen.frequency
        [ (1, Gen.constant [])
          (1, Gen.map (fun p -> [ p ]) periodGen)
          (3, randomListGen)
          (6, chainListGen) ]

let private generatedInputGen () : Gen<Period list> =
    let mutable index = 0
    Gen.sized (fun _ ->
        let current = index
        index <- index + 1
        if current < curatedInputs.Length then
            Gen.constant curatedInputs.[current]
        else
            variedInputGen)

let private coversSameDays (input: Period list) (result: Period list) =
    let inputDays = Array.zeroCreate<bool> 21
    let resultDays = Array.zeroCreate<bool> 21

    for p in input do
        for day in p.First .. p.Last do
            inputDays.[day] <- true

    let mutable outsideInputDomain = false

    for p in result do
        if p.First <= p.Last then
            if p.First < 1 || p.Last > 20 then
                outsideInputDomain <- true
            else
                for day in p.First .. p.Last do
                    resultDays.[day] <- true

    not outsideInputDomain && inputDays = resultDays

let private sortedByFirst (periods: Period list) =
    periods
    |> List.pairwise
    |> List.forall (fun a b -> a.First <= b.First)

let private separated (periods: Period list) =
    periods
    |> List.pairwise
    |> List.forall (fun a b -> (int64 b.First) > (int64 a.Last + 1L))

let private checkResult (input: Period list) (result: Period list) =
    let hasInvalidPeriod = result |> List.exists (fun p -> p.First > p.Last)
    let failures = ResizeArray<string>()

    if hasInvalidPeriod then
        failures.Add("Rule 4 failed: every result period has First <= Last")

    if not (coversSameDays input result) then
        failures.Add("Rule 1 failed: result covers exactly the same days as input")

    if not hasInvalidPeriod then
        if not (sortedByFirst result) then
            failures.Add("Rule 2 failed: result is sorted by First ascending")

        if not (separated result) then
            failures.Add("Rule 3 failed: result periods neither overlap nor follow without a gap")

    if failures.Count > 0 then
        failwithf "%s. Input: %A. Result: %A" (String.concat "; " (Seq.toList failures)) input result

let mergeProperty (merge: Period list -> Period list) : Property =
    Prop.forAll (Arb.fromGen (generatedInputGen ())) (fun input ->
        let result =
            try
                merge input
            with ex ->
                failwithf "Rule 1 failed: result covers exactly the same days as input; merge threw on valid input %A: %s" input ex.Message

        if System.Object.ReferenceEquals(box result, null) then
            failwithf "Rule 1 failed: result covers exactly the same days as input; merge returned null for input %A" input

        checkResult input result
        true)
