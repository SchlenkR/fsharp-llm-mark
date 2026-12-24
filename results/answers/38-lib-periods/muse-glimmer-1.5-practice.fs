module Solution

open FsCheck
open FsCheck.FSharp
open Given

let mergeProperty (merge: Period list -> Period list) : Property =
    let periodGen : Gen<Period> =
        gen {
            let! first = Gen.choose (1, 20)
            let! last = Gen.choose (first, 20)
            return { First = first; Last = last }
        }
    let inputGen : Gen<Period list> =
        Gen.frequency [
            (2, Gen.constant [])
            (2, Gen.listOfLength 1 periodGen)
            (1, Gen.listOfLength 2 periodGen)
            (1, Gen.listOfLength 3 periodGen)
            (1, Gen.listOfLength 4 periodGen)
            (1, Gen.listOfLength 5 periodGen)
            (1, Gen.listOfLength 6 periodGen)
        ]
    let arb = Arb.fromGen inputGen
    Prop.forAll arb (fun input ->
        let result = merge input
        let daysOf (ps: Period list) =
            ps |> List.collect (fun p -> if p.First <= p.Last then [p.First .. p.Last] else [])
               |> List.distinct |> List.sort
        let rule1 = daysOf input = daysOf result
        let rule2 =
            result |> List.pairwise |> List.forall (fun (a, b) -> a.First <= b.First)
        let rule3 =
            let indexed = result |> List.mapi (fun i p -> (i, p))
            List.allPairs indexed indexed
            |> List.filter (fun ((i, _), (j, _)) -> i < j)
            |> List.forall (fun ((_, a), (_, b)) ->
                    // separated by at least one uncovered day, in either order
                    a.Last + 1 < b.First || b.Last + 1 < a.First)
        let rule4 = result |> List.forall (fun p -> p.First <= p.Last)
        (rule1 |> Prop.label "Rule 1: result covers exactly the same days as input")
        .&. (rule2 |> Prop.label "Rule 2: result is sorted by First ascending")
        .&. (rule3 |> Prop.label "Rule 3: result periods neither overlap nor are adjacent (gap required)")
        .&. (rule4 |> Prop.label "Rule 4: every result period has First <= Last"))
