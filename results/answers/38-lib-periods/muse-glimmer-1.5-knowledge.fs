module Solution

open FsCheck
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
            15, Gen.constant []
            15, Gen.map (List.singleton) periodGen
            70, Gen.bind (Gen.choose (2, 6)) (fun n -> Gen.listOfLength n periodGen)
        ]

    let labeled (label: string) (condition: bool) : Property =
        Prop.label label (Prop.forAll (Gen.constant ()) (fun () -> condition))

    Prop.forAll inputGen (fun input ->
        let result =
            try
                Ok (merge input)
            with _ ->
                Error ()

        match result with
        | Error () ->
            labeled "merge threw an exception on valid input" false
        | Ok output ->
            let expand (periods: Period list) : Set<int> =
                periods
                |> List.collect (fun p ->
                    if p.First <= p.Last then [ p.First .. p.Last ] else [])
                |> Set.ofList

            let rule4 = output |> List.forall (fun p -> p.First <= p.Last)

            let rule1 = expand input = expand output

            let rule2 =
                output
                |> List.pairwise
                |> List.forall (fun (a, b) -> a.First <= b.First)

            let rule3 =
                output
                |> List.indexed
                |> List.collect (fun (i, a) ->
                    output
                    |> List.indexed
                    |> List.filter (fun (j, _) -> j > i)
                    |> List.map (fun (_, b) -> (a, b)))
                |> List.forall (fun (a, b) ->
                    (a.First <= a.Last && b.First <= b.Last)
                    && (a.Last + 1 < b.First || b.Last + 1 < a.First))

            labeled "Rule 4: every result period has First <= Last" rule4
            |> Prop.and' (labeled "Rule 1: result covers exactly the days covered by the input" rule1)
            |> Prop.and' (labeled "Rule 2: result is sorted by First ascending" rule2)
            |> Prop.and' (labeled "Rule 3: no two result periods overlap or are adjacent without a gap" rule3)
    )
