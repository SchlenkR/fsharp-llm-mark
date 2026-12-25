module Solution

open System.Threading

let traverseParallel (limit: int) (check: 'a -> Async<Result<'b, 'e>>) (items: 'a list) : Async<Result<'b list, 'e>> =
    async {
        let work = items |> List.chunkBySize limit |> List.map (List.map check >> Async.Parallel)

        return
            (Ok [], work)
            ||> List.fold (fun sofar chunk ->
                match sofar with
                | Error _ -> sofar
                | Ok values ->
                    (Ok values, Async.RunSynchronously chunk)
                    ||> Array.fold (fun state result -> Result.bind (fun values -> Result.map (fun value -> values @ [value]) result) state))
    }
