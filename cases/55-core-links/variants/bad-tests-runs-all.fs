module Solution

let traverseParallel limit (check: 'a -> Async<Result<'b, 'e>>) (items: 'a list) : Async<Result<'b list, 'e>> =
    async {
        let! results = Async.Parallel(List.map check items, limit)

        return
            List.foldBack
                (fun result rest -> Result.bind (fun value -> Result.map (fun values -> value :: values) rest) result)
                (List.ofArray results)
                (Ok [])
    }
