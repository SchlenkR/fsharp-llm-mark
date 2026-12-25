module Solution

open FsCheck
open FsCheck.FSharp
open Given

let private clamp (lo: int) (hi: int) (x: int) =
    max lo (min hi x)

let private buildFromDeltas (initial: Period) (deltas: int list) (lens: int list) : Period list =
    let rec loop remaining deltas lens prevLast acc =
        match remaining, deltas, lens with
        | 0, _, _ -> List.rev acc
        | _, d :: ds, l :: ls ->
            let nextFirst = clamp 1 20 (prevLast + d)
            let nextLast = min 20 (nextFirst + l)
            loop (remaining - 1) ds ls nextLast ({ First = nextFirst; Last = nextLast } :: acc)
        | _, _, _ -> List.rev acc

    loop (List.length deltas) deltas lens initial.Last [ initial ]

let private independentPeriod : Gen<Period> =
    gen {
        let! first = Gen.choose (1, 20)
        let! last = Gen.choose (first, 20)
        return { First = first; Last = last }
    }

let private independentList : Gen<Period list> =
    gen {
        let! n = Gen.choose (0, 6)
        return! Gen.listOfLength n independentPeriod
    }

let private chainList : Gen<Period list> =
    gen {
        let! n = Gen.choose (0, 6)
        let! startFirst = Gen.choose (1, 15)
        let! startLen = Gen.choose (0, 3)
        let initial = { First = startFirst; Last = min 20 (startFirst + startLen) }
        let! deltas = Gen.listOfLength (max 0 (n - 1)) (Gen.choose (-2, 3))
        let! lens = Gen.listOfLength (max 0 (n - 1)) (Gen.choose (0, 3))
        let baseList = if n = 0 then [] else buildFromDeltas initial deltas lens
        let! shuffleIt = Gen.choose (0, 1)
        let! shuffled = Gen.shuffle baseList
        return if n = 0 then [] else if shuffleIt = 0 then baseList else Array.toList shuffled
    }

let private singletonWalk : Gen<Period list> =
    gen {
        let! n = Gen.choose (0, 6)
        let! start = Gen.choose (1, 20)
        let! deltas = Gen.listOfLength (max 0 (n - 1)) (Gen.choose (-2, 2))
        let lens = List.replicate (max 0 (n - 1)) 0
        let initial = { First = start; Last = start }
        let baseList = if n = 0 then [] else buildFromDeltas initial deltas lens
        let! shuffleIt = Gen.choose (0, 1)
        let! shuffled = Gen.shuffle baseList
        return if n = 0 then [] else if shuffleIt = 0 then baseList else Array.toList shuffled
    }

let private separatedList : Gen<Period list> =
    gen {
        let! n = Gen.choose (0, 6)
        let! startFirst = Gen.choose (1, 5)
        let! startLen = Gen.choose (0, 2)
        let initial = { First = startFirst; Last = min 20 (startFirst + startLen) }
        let! deltas = Gen.listOfLength (max 0 (n - 1)) (Gen.choose (2, 4))
        let! lens = Gen.listOfLength (max 0 (n - 1)) (Gen.choose (0, 3))
        let baseList = if n = 0 then [] else buildFromDeltas initial deltas lens
        let! shuffleIt = Gen.choose (0, 1)
        let! shuffled = Gen.shuffle baseList
        return if n = 0 then [] else if shuffleIt = 0 then baseList else Array.toList shuffled
    }

let private gapPairList : Gen<Period list> =
    gen {
        let! n = Gen.choose (2, 6)
        let! startFirst = Gen.choose (1, 12)
        let! startLen = Gen.choose (0, 3)
        let initial = { First = startFirst; Last = min 20 (startFirst + startLen) }
        let! deltas = Gen.listOfLength (n - 1) (Gen.elements [ 1; 1; 2; 2; 0; 3; -1 ])
        let! lens = Gen.listOfLength (n - 1) (Gen.choose (0, 3))
        let baseList = buildFromDeltas initial deltas lens
        let! shuffleIt = Gen.choose (0, 1)
        let! shuffled = Gen.shuffle baseList
        return if shuffleIt = 0 then baseList else Array.toList shuffled
    }

let private clusteredList : Gen<Period list> =
    gen {
        let! n = Gen.choose (0, 6)
        let! center = Gen.choose (1, 20)
        let! periods =
            Gen.listOfLength
                n
                (gen {
                    let! offset = Gen.choose (-3, 3)
                    let first = clamp 1 20 (center + offset)
                    let! len = Gen.choose (0, 4)
                    return { First = first; Last = min 20 (first + len) }
                })

        return periods
    }

let private nestedList : Gen<Period list> =
    gen {
        let! n = Gen.choose (0, 6)
        let! outerFirst = Gen.choose (1, 15)
        let! outerLast = Gen.choose (outerFirst + 1, 20)
        let outer = { First = outerFirst; Last = outerLast }
        let! inners =
            Gen.listOfLength
                (max 0 (n - 1))
                (gen {
                    let! first = Gen.choose (outerFirst, outerLast)
                    let! last = Gen.choose (first, outerLast)
                    return { First = first; Last = last }
                })

        let baseList = outer :: inners
        let! shuffleIt = Gen.choose (0, 1)
        let! shuffled = Gen.shuffle baseList
        return if n = 0 then [] else if shuffleIt = 0 then baseList else Array.toList shuffled
    }

let private duplicateList : Gen<Period list> =
    gen {
        let! baseCount = Gen.choose (1, 3)
        let! basePeriods = Gen.listOfLength baseCount independentPeriod
        let! reps = Gen.listOfLength baseCount (Gen.choose (1, 3))
        let expanded =
            List.zip basePeriods reps
            |> List.collect (fun (p, r) -> List.replicate r p)

        let truncated = List.truncate 6 expanded
        let! shuffled = Gen.shuffle truncated
        return Array.toList shuffled
    }

let private identicalList : Gen<Period list> =
    gen {
        let! n = Gen.choose (0, 6)
        let! p = independentPeriod
        return List.replicate n p
    }

let private longList : Gen<Period list> =
    gen {
        let! n = Gen.choose (0, 6)
        let! periods =
            Gen.listOfLength
                n
                (gen {
                    let! first = Gen.choose (1, 10)
                    let! last = Gen.choose (min 20 (first + 5), 20)
                    return { First = first; Last = last }
                })

        return periods
    }

let private edgeList : Gen<Period list> =
    gen {
        let! n = Gen.choose (0, 6)
        let! periods =
            Gen.listOfLength
                n
                (Gen.oneof
                    [ gen {
                        let! first = Gen.elements [ 1; 1; 2; 3; 19; 20 ]
                        let! len = Gen.choose (0, 3)
                        return { First = first; Last = min 20 (first + len) }
                      }
                      gen {
                        let! last = Gen.elements [ 1; 2; 19; 20; 20 ]
                        let! len = Gen.choose (0, 3)
                        return { First = max 1 (last - len); Last = last }
                      }
                      gen {
                        let! first = Gen.choose (1, 20)
                        return { First = first; Last = first }
                      } ])

        return periods
    }

let private reverseSortedList : Gen<Period list> =
    gen {
        let! n = Gen.choose (0, 6)
        let! periods = Gen.listOfLength n independentPeriod
        return periods |> List.sortBy _.First |> List.rev
    }

let private fullRangeList : Gen<Period list> =
    gen {
        let! n = Gen.choose (1, 6)
        let! others = Gen.listOfLength (n - 1) independentPeriod
        let baseList = { First = 1; Last = 20 } :: others
        let! shuffled = Gen.shuffle baseList
        return Array.toList shuffled
    }

let private boundariesList : Gen<Period list> =
    gen {
        let! n = Gen.choose (2, 6)
        let! others = Gen.listOfLength (n - 2) independentPeriod
        let baseList = [ { First = 1; Last = 1 }; { First = 20; Last = 20 } ] @ others
        let! shuffled = Gen.shuffle baseList
        return Array.toList shuffled
    }

let private listGen : Gen<Period list> =
    Gen.frequency
        [ (3, independentList)
          (3, chainList)
          (2, clusteredList)
          (2, singletonWalk)
          (2, nestedList)
          (1, duplicateList)
          (1, identicalList)
          (2, longList)
          (2, edgeList)
          (2, gapPairList)
          (2, separatedList)
          (2, reverseSortedList)
          (1, fullRangeList)
          (1, boundariesList) ]

let private periodsArb : Arbitrary<Period list> = Arb.fromGen listGen

let private daysOf (periods: Period list) : Set<int> =
    periods
    |> List.collect (fun p -> if p.First <= p.Last then [ p.First .. p.Last ] else [])
    |> Set.ofList

let private coversExactly (input: Period list) (result: Period list) : bool =
    if result |> List.exists (fun p -> int64 p.Last - int64 p.First > 100L) then
        false
    else
        daysOf input = daysOf result

let private isSortedByFirst (result: Period list) : bool =
    result |> List.pairwise |> List.forall (fun (a, b) -> a.First <= b.First)

let private isSeparated (result: Period list) : bool =
    let indexed = result |> List.mapi (fun i p -> (i, p))

    indexed
    |> List.collect (fun (i, a) ->
        indexed
        |> List.filter (fun (j, _) -> j > i)
        |> List.map (fun (_, b) -> (a, b)))
    |> List.forall (fun (a, b) ->
        int64 a.Last + 1L < int64 b.First || int64 b.Last + 1L < int64 a.First)

let private allValid (result: Period list) : bool =
    result |> List.forall (fun p -> p.First <= p.Last)

let mergeProperty (merge: Period list -> Period list) : Property =
    Prop.forAll periodsArb (fun periods ->
        let result = merge periods
        let rule1 = coversExactly periods result
        let rule2 = isSortedByFirst result
        let rule3 = isSeparated result
        let rule4 = allValid result

        (rule1
         |> Prop.label "Rule 1: result covers exactly the same days as the input (no more, no fewer)")
        .&. (rule2 |> Prop.label "Rule 2: result is sorted by First, ascending")
        .&. (rule3
             |> Prop.label
                    "Rule 3: result periods neither overlap nor are adjacent (at least one day gap between any two periods)")
        .&. (rule4 |> Prop.label "Rule 4: every result period has First <= Last"))
