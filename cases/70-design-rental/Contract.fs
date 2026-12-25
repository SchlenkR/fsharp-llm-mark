module Contract

open Given
open Solution

let handle (desk: Desk) (command: Command) : Result<Desk * Event list, Rejection> =
    Desk.decide command desk
    |> Result.map (fun events -> List.fold Desk.evolve desk events, events)

let replay (events: Event list) : Desk =
    List.fold Desk.evolve Desk.empty events
