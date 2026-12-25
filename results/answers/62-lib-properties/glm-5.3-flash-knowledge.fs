module Solution

open FsCheck
open Given

// Generation of valid input for merge: lists of zero, one or more periods (at most 6) within the
// days 1 to 20, in any order. Every generated period is valid, i.e. its First is not greater than
// its Last, so merge must not throw for any generated input.

// A day between 1 and 20, both included.
let private dayGen : Gen<int> =
    Gen.elements [1..20]

// A valid period within the days 1 to 20.
let private periodGen : Gen<Period> =
    gen {
        let! first = dayGen
        let! last = Gen.elements [first..20]
        return { First = first; Last = last }
    }

// A list of zero, one or more (up to 6) valid periods, in any order.
let private inputGen : Gen<Period list> =
    let rec periodListOf (n: int) : Gen<Period list> =
        if n <= 0 then
            Gen.constant []
        else
            gen {
                let! period = periodGen
                let! rest = periodListOf (n - 1)
                return period :: rest
            }
    gen {
        let! count = Gen.elements [0..6]
        return! periodListOf count
    }

// The four rules, checked on the result of merge. No merge is computed here: the rules are
// checked on whatever list of periods merge returns.

// The days covered by a list of periods.
let private coveredDays (periods: Period list) : Set<int> =
    periods
    |> List.collect (fun p -> [p.First .. p.Last])
    |> Set.ofList

// Rule 2: the periods are sorted by First, ascending.
let private sortedByFirst (periods: Period list) : bool =
    periods
    |> List.pairwise
    |> List.forall (fun (left, right) -> left.First <= right.First)

// Rule 3: no two periods overlap and no two periods follow each other without a gap, i.e. between
// any two periods of the list there is at least one day that neither of them covers.
let private separated (periods: Period list) : bool =
    let indexed = List.indexed periods
    indexed
    |> List.allPairs indexed
    |> List.forall (fun ((i, a), (j, b)) -> i = j || b.First > a.Last + 1 || a.First > b.Last + 1)

// Rule 4: in every period First is not greater than Last.
let private wellFormed (periods: Period list) : bool =
    periods
    |> List.forall (fun p -> p.First <= p.Last)

// The names of all rules that the result breaks for the given input; empty when the result
// satisfies all four rules.
let private brokenRules (input: Period list) (result: Period list) : string list =
    [ (coveredDays input <> coveredDays result, "Rule 1: the result does not cover exactly the days that the input covers");
      (not (sortedByFirst result), "Rule 2: the result is not sorted by First, ascending");
      (not (separated result), "Rule 3: two periods of the result overlap or follow each other without a gap");
      (not (wellFormed result), "Rule 4: a period of the result has First greater than Last") ]
    |> List.filter fst
    |> List.map snd

// The property-based test for merge. It holds for every correct merge and fails, naming the
// broken rule(s), for a merge that breaks one of the four rules.
let mergeProperty (merge: Period list -> Period list) : Property =
    let property (input: Period list) : bool =
        let result = merge input
        match brokenRules input result with
        | [] -> true
        | rules -> failwithf "The result of merge breaks %s. Input: %A. Result: %A" (String.concat "; " rules) input result
    Prop.forAll (Arb.fromGen inputGen) property
