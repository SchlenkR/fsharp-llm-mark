module Contract

open Given
open Solution

let event user at page : Event = { User = user; At = at; Page = page }

let sample: Visit list =
    [event "ada" 0 "/"; event "bo" 20 "/"; event "ada" 30 "/shop"; event "bo" 100 "/help"]
    |> visits 60
    |> List.ofSeq

let firstOf (count: int) (events: seq<Event>) : Visit list = events |> visits 60 |> Seq.take count |> List.ofSeq
