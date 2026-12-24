module Solution

open FsCheck
open FsCheck.FSharp
open Given

// Generates a single valid period: 1 <= First <= Last <= 20.
let private periodGen : Gen<Period> =
    gen {
        let! first = Gen.choose (1, 20)
        let! last = Gen.choose (first, 20)
        return { First = first; Last = last }
    }

// Lists of zero to six valid periods, in any order, with shrinking by removal.
let private inputArb : Arbitrary<Period list> =
    let gen : Gen<Period list> =
        gen {
            let! n = Gen.choose (0, 6)
            return! Gen.listOfLength n periodGen
        }
    let shrink (xs: Period list) : seq<Period list> =
        seq { for i in 0 .. xs.Length - 1 -> List.removeAt i xs }
    Arb.fromGenShrink (gen, shrink)

let private daysOf (periods: Period list) : Set<int> =
    periods |> List.collect (fun p -> [p.First .. p.Last]) |> Set.ofList

/// Property-based specification of merge. Each rule is labelled so that a
/// counterexample names the rule that was broken.
let mergeProperty (merge: Period list -> Period list) : Property =
    Prop.forAll inputArb (fun (input: Period list) ->
        let result : Period list = merge input

        // Rule 1: the result covers exactly the days the input covers.
        let coversExactly : bool = daysOf result = daysOf input

        // Rule 2: the result is sorted by First, ascending.
        let sortedAscending : bool =
            List.pairwise result |> List.forall (fun (a, b) -> a.First <= b.First)

        // Rule 3: consecutive periods neither overlap nor touch without a gap.
        let separated : bool =
            List.pairwise result |> List.forall (fun (a, b) -> b.First > a.Last + 1)

        // Rule 4: every period has First <= Last.
        let wellFormed : bool = List.forall (fun (p: Period) -> p.First <= p.Last) result

        (coversExactly
         |> Prop.label "rule 1: result covers exactly the input days")
        .&. (sortedAscending
             |> Prop.label "rule 2: result is sorted by First ascending")
        .&. (separated
             |> Prop.label "rule 3: result periods are disjoint and gapped")
        .&. (wellFormed
             |> Prop.label "rule 4: every result period has First <= Last"))
