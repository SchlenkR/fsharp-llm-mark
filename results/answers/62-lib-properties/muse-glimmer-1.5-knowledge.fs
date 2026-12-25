module Solution

open FsCheck
open Given

let private mk first last =
    { First = first; Last = last }

let private genPeriod : Gen<Period> =
    Gen.bind
        (fun first ->
            let lastGen =
                Gen.frequency
                    [ (3, Gen.constant first)
                      (2, Gen.choose (first, min 20 (first + 1)))
                      (2, Gen.choose (first, min 20 (first + 2)))
                      (3, Gen.choose (first, 20)) ]
            Gen.map (fun last -> mk first last) lastGen)
        (Gen.choose (1, 20))

let private shuffleGen (gen: Gen<Period list>) : Gen<Period list> =
    Gen.bind
        (fun xs ->
            Gen.map
                (fun keys ->
                    xs
                    |> List.zip keys
                    |> List.sortBy fst
                    |> List.map snd)
                (Gen.listOfLength (List.length xs) (Gen.choose (0, 1000000))))
        gen

let private genRandomList : Gen<Period list> =
    Gen.bind (fun n -> Gen.listOfLength n genPeriod) (Gen.choose (0, 6))

let private genAdjacentPair : Gen<Period list> =
    Gen.bind
        (fun s ->
            Gen.bind
                (fun l1 ->
                    Gen.bind
                        (fun l2 -> Gen.constant [ mk s (s + l1); mk (s + l1 + 1) (s + l1 + 1 + l2) ])
                        (Gen.choose (0, 2)))
                (Gen.choose (0, 2)))
        (Gen.choose (1, 15))

let private genOverlappingPair : Gen<Period list> =
    Gen.bind
        (fun s ->
            Gen.bind
                (fun l1 ->
                    Gen.bind
                        (fun offset ->
                            Gen.bind
                                (fun l2 -> Gen.constant [ mk s (s + l1); mk (s + offset) (s + offset + l2) ])
                                (Gen.choose (0, 3)))
                        (Gen.choose (1, 3)))
                (Gen.choose (3, 6)))
        (Gen.choose (1, 12))

let private genGapOnePair : Gen<Period list> =
    Gen.bind
        (fun s ->
            Gen.bind
                (fun l1 ->
                    Gen.bind
                        (fun l2 -> Gen.constant [ mk s (s + l1); mk (s + l1 + 2) (s + l1 + 2 + l2) ])
                        (Gen.choose (0, 2)))
                (Gen.choose (0, 2)))
        (Gen.choose (1, 14))

let private genNestedPair : Gen<Period list> =
    Gen.bind
        (fun s ->
            Gen.bind
                (fun l1 ->
                    Gen.bind
                        (fun offset ->
                            Gen.bind
                                (fun l2 -> Gen.constant [ mk s (s + l1); mk (s + offset) (s + offset + l2) ])
                                (Gen.choose (0, 2)))
                        (Gen.choose (1, 2)))
                (Gen.choose (4, 7)))
        (Gen.choose (1, 12))

let private genChainAdjacent : Gen<Period list> =
    Gen.bind
        (fun s ->
            Gen.bind
                (fun l1 ->
                    Gen.bind
                        (fun l2 ->
                            Gen.bind
                                (fun l3 ->
                                    let s2 = s + l1 + 1
                                    let s3 = s2 + l2 + 1
                                    Gen.constant [ mk s (s + l1); mk s2 (s2 + l2); mk s3 (s3 + l3) ])
                                (Gen.choose (0, 1)))
                        (Gen.choose (0, 1)))
                (Gen.choose (0, 1)))
        (Gen.choose (1, 12))

let private genChainOverlapping : Gen<Period list> =
    Gen.bind
        (fun s ->
            Gen.bind
                (fun l1 ->
                    Gen.bind
                        (fun l2 ->
                            Gen.bind
                                (fun l3 -> Gen.constant [ mk s (s + l1); mk (s + 1) (s + 1 + l2); mk (s + 2) (s + 2 + l3) ])
                                (Gen.choose (2, 4)))
                        (Gen.choose (2, 4)))
                (Gen.choose (2, 4)))
        (Gen.choose (1, 14))

let private genDuplicate : Gen<Period list> =
    Gen.bind (fun p -> Gen.bind (fun n -> Gen.constant (List.replicate n p)) (Gen.choose (2, 3))) genPeriod

let private genBoundary : Gen<Period list> =
    Gen.oneof
        [ Gen.constant [ mk 1 1; mk 20 20 ]
          Gen.constant [ mk 1 1; mk 2 2 ]
          Gen.constant [ mk 19 19; mk 20 20 ]
          Gen.constant [ mk 1 1; mk 20 20; mk 10 10 ]
          Gen.constant [ mk 1 20 ]
          Gen.constant [ mk 1 20; mk 1 20 ]
          Gen.constant [ mk 1 10; mk 11 20 ]
          Gen.constant [ mk 1 5; mk 6 20 ]
          Gen.constant [ mk 1 1 ]
          Gen.constant [ mk 20 20 ]
          Gen.constant [ mk 1 1; mk 1 1; mk 1 1 ]
          Gen.constant [ mk 5 5; mk 5 5; mk 5 5 ]
          Gen.constant [ mk 1 2; mk 3 4; mk 5 6 ]
          Gen.constant [ mk 1 3; mk 4 6 ]
          Gen.constant [ mk 1 2; mk 4 5 ]
          Gen.constant [ mk 1 2; mk 5 6 ]
          Gen.constant [ mk 1 3; mk 3 5 ]
          Gen.constant [ mk 1 5; mk 2 3 ]
          Gen.constant [] ]

let private genEmptyOrSingleton : Gen<Period list> =
    Gen.oneof
        [ Gen.constant []
          Gen.map (fun p -> [ p ]) genPeriod
          Gen.constant [ mk 1 1 ]
          Gen.constant [ mk 20 20 ] ]

let private genDisjointFar : Gen<Period list> =
    Gen.bind
        (fun s1 ->
            Gen.bind
                (fun l1 ->
                    Gen.bind
                        (fun s2 ->
                            Gen.bind
                                (fun l2 -> Gen.constant [ mk s1 (s1 + l1); mk s2 (s2 + l2) ])
                                (Gen.choose (0, 2)))
                        (Gen.choose (15, 18)))
                (Gen.choose (0, 2)))
        (Gen.choose (1, 4))

let private genClustered : Gen<Period list> =
    Gen.bind
        (fun n ->
            Gen.bind
                (fun baseStart ->
                    let genClusterPeriod =
                        Gen.bind
                            (fun first ->
                                Gen.map (fun last -> mk first last) (Gen.choose (first, min 20 (first + 3))))
                            (Gen.choose (baseStart, min 20 (baseStart + 4)))
                    Gen.listOfLength n genClusterPeriod)
                (Gen.choose (1, 16)))
        (Gen.choose (2, 6))

let private genSmallWindow : Gen<Period list> =
    Gen.bind
        (fun n ->
            let genSmallPeriod =
                Gen.bind
                    (fun first -> Gen.map (fun last -> mk first last) (Gen.choose (first, min 6 (first + 2))))
                    (Gen.choose (1, 6))
            Gen.listOfLength n genSmallPeriod)
        (Gen.choose (0, 6))

let private genInput : Gen<Period list> =
    shuffleGen
        (Gen.frequency
            [ (5, genRandomList)
              (3, genClustered)
              (3, genSmallWindow)
              (2, genAdjacentPair)
              (2, genOverlappingPair)
              (2, genGapOnePair)
              (2, genNestedPair)
              (2, genChainAdjacent)
              (2, genChainOverlapping)
              (2, genDuplicate)
              (2, genBoundary)
              (1, genEmptyOrSingleton)
              (1, genDisjointFar) ])

let mergeProperty (merge: Period list -> Period list) : Property =
    Prop.forAll genInput (fun input ->
        let result = merge input

        // Rule 4: every result period must satisfy First <= Last.
        match result |> List.tryFind (fun p -> p.First > p.Last) with
        | Some p ->
            failwithf "Rule 4 violated: result period %A has First > Last. Input: %A. Result: %A" p input result
        | None -> ()

        // Rule 1: the result must cover exactly the same days as the input.
        if result |> List.exists (fun p -> p.Last - p.First > 1000 || p.First < -1000 || p.Last > 1000) then
            failwithf "Rule 1 violated: result period covers days far outside the input coverage. Input: %A. Result: %A" input result
        let inputDays = input |> List.collect (fun p -> [ p.First .. p.Last ]) |> Set.ofList
        let resultDays = result |> List.collect (fun p -> [ p.First .. p.Last ]) |> Set.ofList
        if inputDays <> resultDays then
            failwithf "Rule 1 violated: result does not cover exactly the same days as the input. Input days: %A. Result days: %A. Input: %A. Result: %A" inputDays resultDays input result

        // Rule 2: the result must be sorted by First, ascending.
        match result |> List.pairwise |> List.tryFind (fun (a, b) -> b.First < a.First) with
        | Some (a, b) ->
            failwithf "Rule 2 violated: result is not sorted by First ascending: %A follows %A. Input: %A. Result: %A" b a input result
        | None -> ()

        // Rule 3: consecutive result periods must neither overlap nor be adjacent.
        match result |> List.pairwise |> List.tryFind (fun (a, b) -> b.First <= a.Last + 1) with
        | Some (a, b) ->
            failwithf "Rule 3 violated: result periods %A and %A overlap or follow each other without a gap. Input: %A. Result: %A" a b input result
        | None -> ()

        true)
