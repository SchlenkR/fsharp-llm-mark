module Solution

open FsCheck
open FsCheck.FSharp
open Given

// ----------------------------------------------------------------------------
// Generators
// ----------------------------------------------------------------------------

/// One valid period: First is not greater than Last, and both days lie between
/// 1 and 20.
let periodGen : Gen<Period> =
    gen {
        let! first = Gen.choose (1, 20)
        let! last = Gen.choose (first, 20)
        return { First = first; Last = last }
    }

/// A list of zero, one or more valid periods, in any order. The lists have up
/// to 6 periods within the days 1 to 20.
let periodListGen : Gen<Period list> =
    gen {
        let! count = Gen.choose (0, 6)
        return! Gen.listOfLength count periodGen
    }

// ----------------------------------------------------------------------------
// The four rules, checked on the result of merge only
// ----------------------------------------------------------------------------

/// The days covered by a list of periods, sorted and without duplicates.
let daysCovered (periods: Period list) =
    periods
    |> List.collect (fun p -> [ p.First .. p.Last ])
    |> List.distinct
    |> List.sort

/// Rule 1: the result covers exactly the days that the input covers, no more
/// and no fewer.
let coversExactlyTheInputDays (result: Period list) (input: Period list) =
    daysCovered result = daysCovered input

/// Rule 2: the result is sorted by First, ascending.
let sortedByFirst (result: Period list) =
    result
    |> List.pairwise
    |> List.forall (fun (left, right) -> left.First <= right.First)

/// Rule 3: two periods of the result neither overlap nor follow each other
/// without a gap.
let neitherOverlappingNorFollowing (result: Period list) =
    let rec allSeparated = function
        | []
        | [ _ ] -> true
        | p :: rest ->
            rest
            |> List.forall (fun q ->
                not (
                    (p.First <= q.Last && q.First <= p.Last)
                    || q.First = p.Last + 1
                    || p.First = q.Last + 1))
            && allSeparated rest
    allSeparated result

/// Rule 4: in every period of the result First is not greater than Last.
let firstNotGreaterThanLast (result: Period list) =
    result |> List.forall (fun p -> p.First <= p.Last)

// ----------------------------------------------------------------------------
// The property
// ----------------------------------------------------------------------------

/// A property for merge. It holds for every correct merge and fails, naming
/// the broken rule, when merge breaks one of the four rules. merge only gets
/// valid input: lists of zero, one or more periods in any order, where every
/// period has First not greater than Last and lies within the days 1 to 20.
let mergeProperty (merge: Period list -> Period list) : Property =
    Prop.forAll (Arb.fromGen periodListGen) (fun input ->
        let result = merge input

        let rule1 =
            coversExactlyTheInputDays result input
            |> Prop.label "rule 1 broken: the result does not cover exactly the days that the input covers"

        let rule2 =
            sortedByFirst result
            |> Prop.label "rule 2 broken: the result is not sorted by First, ascending"

        let rule3 =
            neitherOverlappingNorFollowing result
            |> Prop.label "rule 3 broken: two periods of the result overlap or follow each other without a gap"

        let rule4 =
            firstNotGreaterThanLast result
            |> Prop.label "rule 4 broken: a period of the result has First greater than Last"

        rule1 .&. rule2 .&. rule3 .&. rule4)
