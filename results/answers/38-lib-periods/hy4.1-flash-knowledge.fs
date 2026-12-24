module Solution

open FsCheck
open Given

let private dayMin = 1
let private dayMax = 20
let private maxPeriods = 6
let private days = [ dayMin .. dayMax ]

let private constGen (value: 'a) : Gen<'a> =
    gen { return value }

let private validPeriodGen : Gen<Period> =
    gen {
        let! first = Gen.choose(dayMin, dayMax)
        let! last = Gen.choose(first, dayMax)
        return { First = first; Last = last }
    }

let private shortPeriodGen : Gen<Period> =
    gen {
        let! span = Gen.choose(0, 4)
        let! first = Gen.choose(dayMin, dayMax - span)
        return { First = first; Last = first + span }
    }

let private pointPeriodGen : Gen<Period> =
    gen {
        let! day = Gen.choose(dayMin, dayMax)
        return { First = day; Last = day }
    }

let private boundaryPeriodGen : Gen<Period> =
    Gen.elements [
        { First = 1; Last = 1 }
        { First = 1; Last = 2 }
        { First = 2; Last = 3 }
        { First = 10; Last = 10 }
        { First = 19; Last = 20 }
        { First = 20; Last = 20 }
        { First = 1; Last = 20 }
    ]

let private periodGen : Gen<Period> =
    Gen.frequency [
        (5, shortPeriodGen)
        (3, validPeriodGen)
        (2, pointPeriodGen)
        (1, boundaryPeriodGen)
    ]

let private lengthGen : Gen<int> =
    Gen.frequency [
        (1, constGen 0)
        (3, constGen 1)
        (4, constGen 2)
        (4, constGen 3)
        (4, constGen 4)
        (3, constGen 5)
        (2, constGen 6)
    ]

let private shuffleGen (xs: 'a list) : Gen<'a list> =
    let rec loop remaining acc =
        gen {
            if List.isEmpty remaining then
                return List.rev acc
            else
                let! i = Gen.choose(0, List.length remaining - 1)
                let picked = List.item i remaining
                let rest = List.take i remaining @ List.skip (i + 1) remaining
                return! loop rest (picked :: acc)
        }
    loop xs []

let private randomListGen (genPeriod: Gen<Period>) : Gen<Period list> =
    gen {
        let! n = lengthGen
        let! ps = Gen.listOfLength n genPeriod
        return! shuffleGen ps
    }

let private pointListGen : Gen<Period list> =
    randomListGen pointPeriodGen

let private positiveLengthsGen (count: int) (total: int) : Gen<int list> =
    let rec loop k remaining acc =
        gen {
            if k = 1 then
                return List.rev (remaining :: acc)
            else
                let! part = Gen.choose(1, remaining - (k - 1))
                return! loop (k - 1) (remaining - part) (part :: acc)
        }

    if count <= 0 then constGen [] else loop count total []

let private buildAdjacentPeriods (start: int) (lengths: int list) : Period list =
    let rec loop first lens acc =
        match lens with
        | [] -> List.rev acc
        | len :: rest ->
            let p = { First = first; Last = first + len - 1 }
            loop (p.Last + 1) rest (p :: acc)
    loop start lengths []

let private maybeShuffleGen (ps: Period list) : Gen<Period list> =
    gen {
        let! shouldShuffle = Gen.choose(0, 1)
        if shouldShuffle = 0 then
            return ps
        else
            return! shuffleGen ps
    }

let private adjacentChainGen : Gen<Period list> =
    gen {
        let! n = Gen.choose(2, maxPeriods)
        let! span = Gen.choose(n, dayMax)
        let! start = Gen.choose(dayMin, dayMax - span + 1)
        let! lengths = positiveLengthsGen n span
        let periods = buildAdjacentPeriods start lengths
        return! maybeShuffleGen periods
    }

let private buildSeparatedPeriods (start: int) (components: int list) : Period list =
    let rec loop first comps acc =
        match comps with
        | periodLength :: gapLength :: rest ->
            let p = { First = first; Last = first + periodLength - 1 }
            let nextFirst = p.Last + gapLength + 1
            loop nextFirst rest (p :: acc)
        | [ periodLength ] ->
            let p = { First = first; Last = first + periodLength - 1 }
            List.rev (p :: acc)
        | [] -> List.rev acc
    loop start components []

let private separatedChainGen : Gen<Period list> =
    gen {
        let! n = Gen.choose(2, maxPeriods)
        let minSpan = 2 * n - 1
        let! span = Gen.choose(minSpan, dayMax)
        let! start = Gen.choose(dayMin, dayMax - span + 1)
        let! components = positiveLengthsGen minSpan span
        let periods = buildSeparatedPeriods start components
        return! maybeShuffleGen periods
    }

let private fixedInputs : Period list list =
    [
        []
        [ { First = 1; Last = 1 } ]
        [ { First = 20; Last = 20 } ]
        [ { First = 1; Last = 20 } ]
        [ { First = 1; Last = 3 }; { First = 4; Last = 6 } ]
        [ { First = 4; Last = 6 }; { First = 1; Last = 3 } ]
        [ { First = 1; Last = 3 }; { First = 5; Last = 7 } ]
        [ { First = 5; Last = 7 }; { First = 1; Last = 3 } ]
        [ { First = 1; Last = 5 }; { First = 3; Last = 7 } ]
        [ { First = 3; Last = 7 }; { First = 1; Last = 5 } ]
        [ { First = 1; Last = 10 }; { First = 11; Last = 20 } ]
        [ { First = 1; Last = 9 }; { First = 11; Last = 20 } ]
        [ { First = 10; Last = 10 }; { First = 11; Last = 11 }; { First = 12; Last = 12 } ]
        [ { First = 20; Last = 20 }; { First = 1; Last = 1 } ]
        [ { First = 1; Last = 2 }; { First = 2; Last = 3 } ]
        [ { First = 1; Last = 20 }; { First = 5; Last = 6 } ]
        [ { First = 1; Last = 2 }; { First = 4; Last = 5 }; { First = 7; Last = 8 }; { First = 10; Last = 11 }; { First = 13; Last = 14 }; { First = 16; Last = 17 } ]
        [ { First = 2; Last = 3 }; { First = 3; Last = 4 }; { First = 6; Last = 7 }; { First = 8; Last = 9 } ]
    ]

let private inputGen : Gen<Period list> =
    Gen.frequency [
        (4, Gen.elements fixedInputs)
        (3, constGen [])
        (2, gen {
            let! p = periodGen
            return [ p ]
        })
        (4, adjacentChainGen)
        (4, separatedChainGen)
        (4, randomListGen periodGen)
        (3, randomListGen shortPeriodGen)
        (3, pointListGen)
    ]

let private inputArb : Arbitrary<Period list> =
    Arb.fromGenShrink inputGen (fun _ -> Seq.empty<Period list>)

let private coversDay (periods: Period list) (day: int) : bool =
    periods |> List.exists (fun p -> p.First <= day && day <= p.Last)

let private sortedByFirst (periods: Period list) : bool =
    periods
    |> List.pairwise (fun a b -> a.First <= b.First)
    |> List.forall id

let private separated (periods: Period list) : bool =
    periods
    |> List.pairwise (fun a b -> int64 (b.First) - int64 (a.Last) > 1L)
    |> List.forall id

let mergeProperty (merge: Period list -> Period list) : Property =
    Prop.forAll inputArb (fun input ->
        let output =
            try
                merge input
            with ex ->
                failwithf "Rule 1 (coverage): merge threw for valid input %A: %s" input ex.Message

        match output |> List.tryFind (fun p -> p.First > p.Last) with
        | Some bad ->
            failwithf "Rule 4 (valid periods): First must not be greater than Last; offending period %A; input %A; output %A" bad input output
        | None ->
            if output |> List.exists (fun p -> p.First < dayMin || p.Last > dayMax) then
                failwithf "Rule 1 (coverage): result covers days outside %d..%d; input %A; output %A" dayMin dayMax input output
            elif days |> List.exists (fun day -> coversDay input day <> coversDay output day) then
                failwithf "Rule 1 (coverage): result does not cover exactly the same days as input; input %A; output %A" input output
            elif not (sortedByFirst output) then
                failwithf "Rule 2 (sorted by First): result is not sorted ascending by First; input %A; output %A" input output
            elif not (separated output) then
                failwithf "Rule 3 (no overlap or adjacency): result has overlapping or adjacent periods; input %A; output %A" input output
            else
                true)
