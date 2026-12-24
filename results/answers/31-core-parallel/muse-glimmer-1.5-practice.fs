module Solution

exception private CheckError of obj

let traverseParallel (limit: int) (check: 'a -> Async<Result<'b, 'e>>) (items: 'a list) : Async<Result<'b list, 'e>> =
    async {
        let computations =
            items
            |> List.map (fun item ->
                async {
                    let! r = check item
                    match r with
                    | Ok v -> return v
                    | Error e -> return raise (CheckError (box e))
                })
        try
            let! results = Async.Parallel(computations, maxDegreeOfParallelism = limit)
            return Ok (List.ofArray results)
        with
        | CheckError (e: obj) -> return Error (unbox<'e> e)
    }
