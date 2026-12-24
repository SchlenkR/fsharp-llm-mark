module Solution

open FsCheck
open FsCheck.FSharp
open Given

let private periodGen : Gen<Period> =
    gen {
        let! first = Gen.choose (1, 20)
        let! last = Gen.choose (first, 20)
        return { First = first; Last = last }
    }

let private periodsGen : Gen<Period list> =
    gen {
        let! length = Gen.choose (0, 6)
        return! Gen.listOfLength length periodGen
    }

let private coversExactly (input: Period list) (result: Period list) =
    let inInput = Array.zeroCreate<bool> 21
    for p in input do
        for d in p.First .. p.Last do
            inInput.[d] <- true

    let inResult = Array.zeroCreate<bool> 21
    let mutable outside = false
    for p in result do
        if p.First <= p.Last then
            if p.First < 1 || p.Last > 20 then
                outside <- true
            else
                for d in p.First .. p.Last do
                    inResult.[d] <- true

    not outside && Array.forall2 (=) inInput inResult

let private isSorted (result: Period list) =
    result
    |> List.pairwise
    |> List.forall (fun (a, b) -> a.First <= b.First)

let private noOverlapOrAdjacent (result: Period list) =
    let arr = List.toArray result
    let mutable ok = true
    for i in 0 .. arr.Length - 1 do
        for j in i + 1 .. arr.Length - 1 do
            let a = arr.[i]
            let b = arr.[j]
            if not (a.Last + 1 < b.First || b.Last + 1 < a.First) then
                ok <- false
    ok

let private allValid (result: Period list) =
    result |> List.forall (fun p -> p.First <= p.Last)

let mergeProperty (merge: Period list -> Period list) : Property =
    Prop.forAll (Arb.fromGen periodsGen) (fun periods ->
        let result = merge periods

        let rule1 =
            coversExactly periods result
            |> Prop.label "Rule 1: result covers exactly the days of the input"

        let rule2 =
            isSorted result
            |> Prop.label "Rule 2: result is sorted by First ascending"

        let rule3 =
            noOverlapOrAdjacent result
            |> Prop.label "Rule 3: result periods neither overlap nor are adjacent"

        let rule4 =
            allValid result
            |> Prop.label "Rule 4: every result period has First <= Last"

        rule1 .&. rule2 .&. rule3 .&. rule4)
