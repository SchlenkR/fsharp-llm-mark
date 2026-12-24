module Solution

open FsCheck
open FsCheck.FSharp
open Given

let private periods =
    gen {
        let! first = Gen.choose (1, 20)
        let! length = Gen.choose (0, 5)
        return { First = first; Last = first + length }
    }
    |> Gen.listOf
    |> Arb.fromGen

let mergeProperty (merge: Period list -> Period list) =
    Prop.forAll periods (fun input ->
        let merged = merge input
        merged.Length <= input.Length && merged = List.sortBy _.First merged)
