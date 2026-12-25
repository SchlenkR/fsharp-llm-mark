module Solution

open FsCheck
open FsCheck.FSharp
open Given

let private daysOf (periods: Period list) : Set<int> =
    periods
    |> List.collect (fun p -> [ p.First .. p.Last ])
    |> Set.ofList

let private rule1 (input: Period list) (result: Period list) =
    let inputDays = daysOf input
    let resultWithin = result |> List.forall (fun p -> p.First >= 1 && p.Last <= 20)
    resultWithin && daysOf result = inputDays

let private rule2 (result: Period list) =
    result
    |> List.pairwise
    |> List.forall (fun (a, b) -> a.First <= b.First)

let private rule3 (result: Period list) =
    let rec check = function
        | [] -> true
        | p :: rest ->
            rest |> List.forall (fun q ->
                int64 p.Last + 1L < int64 q.First || int64 q.Last + 1L < int64 p.First)
            && check rest
    check result

let private rule4 (result: Period list) =
    result |> List.forall (fun p -> p.First <= p.Last)

let private periodGen : Gen<Period> =
    Gen.frequency [
        (1, gen {
            let! first = Gen.choose (1, 20)
            let! last = Gen.choose (first, 20)
            return { First = first; Last = last }
        })
        (1, gen {
            let! a = Gen.choose (1, 20)
            let! b = Gen.choose (1, 20)
            return { First = min a b; Last = max a b }
        })
        (1, gen {
            let! first = Gen.choose (1, 20)
            let! len = Gen.choose (0, 3)
            return { First = first; Last = min 20 (first + len) }
        })
    ]

let private randomPeriodsGen : Gen<Period list> =
    gen {
        let! length = Gen.choose (0, 6)
        let! periods = Gen.listOfLength length periodGen
        if length = 0 then
            return []
        else
            let! shuffled = Gen.shuffle periods
            return Array.toList shuffled
    }

let private canonicalCases : Period list list = [
    []
    [ { First = 1; Last = 1 } ]
    [ { First = 1; Last = 3 }; { First = 4; Last = 6 } ]
    [ { First = 4; Last = 6 }; { First = 1; Last = 3 } ]
    [ { First = 1; Last = 3 }; { First = 3; Last = 5 } ]
    [ { First = 1; Last = 5 }; { First = 2; Last = 3 } ]
    [ { First = 1; Last = 2 }; { First = 4; Last = 5 } ]
    [ { First = 1; Last = 1 }; { First = 1; Last = 1 } ]
    [ { First = 1; Last = 20 } ]
    [ { First = 20; Last = 20 }; { First = 1; Last = 1 } ]
    [ { First = 1; Last = 1 }; { First = 2; Last = 2 }; { First = 3; Last = 3 }; { First = 4; Last = 4 }; { First = 5; Last = 5 }; { First = 6; Last = 6 } ]
    [ { First = 1; Last = 2 }; { First = 4; Last = 5 }; { First = 7; Last = 8 }; { First = 10; Last = 11 }; { First = 13; Last = 14 }; { First = 16; Last = 17 } ]
    [ { First = 1; Last = 10 }; { First = 5; Last = 15 }; { First = 10; Last = 20 } ]
    [ { First = 1; Last = 20 }; { First = 1; Last = 20 } ]
    [ { First = 1; Last = 10 }; { First = 11; Last = 20 } ]
    [ { First = 1; Last = 1 }; { First = 20; Last = 20 } ]
]

let private canonicalPeriodsGen : Gen<Period list> =
    Gen.elements canonicalCases

let private periodsGen : Gen<Period list> =
    Gen.frequency [
        (4, randomPeriodsGen)
        (1, canonicalPeriodsGen)
    ]

let mergeProperty (merge: Period list -> Period list) : Property =
    let arb = Arb.fromGen periodsGen
    Prop.forAll arb (fun input ->
        let result = merge input
        let broken =
            [
                if not (rule1 input result) then
                    yield "Rule 1: result covers exactly the days that the input covers"
                if not (rule2 result) then
                    yield "Rule 2: result is sorted by First, ascending"
                if not (rule3 result) then
                    yield "Rule 3: result periods neither overlap nor follow each other without a gap"
                if not (rule4 result) then
                    yield "Rule 4: in every period of the result First is not greater than Last"
            ]
        if List.isEmpty broken then
            Prop.ofTestable true
        else
            Prop.label (String.concat "; " broken) false)
