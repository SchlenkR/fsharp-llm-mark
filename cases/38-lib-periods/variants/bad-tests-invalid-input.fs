module Solution

open FsCheck
open FsCheck.FSharp
open Given

let private days periods = periods |> List.collect (fun it -> [it.First .. it.Last]) |> set

let mergeProperty (merge: Period list -> Period list) =
    Prop.ofTestable (fun (input: Period list) ->
        let merged = merge input
        days merged = days input && merged |> List.pairwise |> List.forall (fun (a, b) -> b.First > a.Last + 1))
