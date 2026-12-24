module Contract

open Solution

let lengths: Loader<string, int> = Loader.create (fun (name: string) -> async { return name.Length })

let sum (names: string list) : Async<int> =
    async {
        let! values = names |> List.map (fun name -> Loader.get name lengths) |> Async.Parallel
        return Array.sum values
    }
