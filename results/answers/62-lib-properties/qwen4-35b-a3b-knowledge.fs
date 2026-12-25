module Solution

open Given
open FsCheck
open FsCheck.Gen

let private daysCovered (periods: Period list) : Set<int> =
    periods
    |> List.collect (fun p -> [p.First .. p.Last])
    |> Set.ofList

let private requireRule (rule: int) (name: string) (ok: bool) (input: Period list) (result: Period list) =
    if not ok then
        failwithf "Rule %d (%s) is broken. input: %A result: %A" rule name input result

let private rulesHold (merge: Period list -> Period list) (input: Period list) : bool =
    let result = merge input

    let validPeriods = result |> List.forall (fun p -> p.First <= p.Last)
    requireRule 4 "First is not greater than Last" validPeriods input result

    let inputDays = daysCovered input
    let resultDays = if validPeriods then daysCovered result else Set.empty
    requireRule 1 "result covers exactly the input days" (resultDays = inputDays) input result

    let ascending = result |> List.pairwise |> List.forall (fun (a, b) -> a.First <= b.First)
    requireRule 2 "result is sorted by First" ascending input result

    let disjointWithGap = result |> List.pairwise |> List.forall (fun (a, b) -> b.First > a.Last + 1)
    requireRule 3 "result periods do not overlap and do not touch without a gap" disjointWithGap input result

    true

let private periodGenerator =
    gen {
        let! first = choose (1, 20)
        let! last = choose (first, 20)
        return { First = first; Last = last }
    }

let private periodListGenerator =
    gen {
        let! count = choose (0, 6)
        return! listOfLength count periodGenerator
    }

let mergeProperty (merge: Period list -> Period list) : Property =
    Prop.forAll (Arb.fromGen periodListGenerator) (fun input -> rulesHold merge input)
