module Solution

open Given

type Desk = private Desk of Map<Camera, Person option>

module Desk =
    let empty : Desk = Desk Map.empty

    let private state (Desk map) = map

    let decide (command: Command) (desk: Desk) : Result<Event list, Rejection> =
        let map = state desk
        match command with
        | Register camera ->
            if Map.containsKey camera map then
                Error AlreadyRegistered
            else
                Ok [ Registered camera ]
        | Lend (camera, person) ->
            match Map.tryFind camera map with
            | None -> Error UnknownCamera
            | Some None -> Ok [ Lent (camera, person) ]
            | Some (Some borrower) -> Error (LentTo borrower)
        | Return (camera, person) ->
            match Map.tryFind camera map with
            | None -> Error UnknownCamera
            | Some None -> Error NotLent
            | Some (Some borrower) ->
                if borrower = person then
                    Ok [ Returned camera ]
                else
                    Error (LentTo borrower)
        | HandOver (camera, from, recipient) ->
            match Map.tryFind camera map with
            | None -> Error UnknownCamera
            | Some None -> Error NotLent
            | Some (Some borrower) ->
                if borrower = from then
                    Ok [ Returned camera; Lent (camera, recipient) ]
                else
                    Error (LentTo borrower)

    let evolve (desk: Desk) (event: Event) : Desk =
        let map = state desk
        match event with
        | Registered camera -> Desk (Map.add camera None map)
        | Lent (camera, person) -> Desk (Map.add camera (Some person) map)
        | Returned camera -> Desk (Map.add camera None map)
