module Solution

open Given

type Desk = private
    | MkDesk of Map<Camera, Person option>

module Desk =
    let empty : Desk =
        MkDesk Map.empty

    let decide (command: Command) (desk: Desk) : Result<Event list, Rejection> =
        match desk with
        | MkDesk cameras ->
            match command with
            | Register camera ->
                if Map.containsKey camera cameras then
                    Error AlreadyRegistered
                else
                    Ok [ Registered camera ]
            | Lend (camera, person) ->
                match Map.tryFind camera cameras with
                | None -> Error UnknownCamera
                | Some None -> Ok [ Lent (camera, person) ]
                | Some (Some borrower) -> Error (LentTo borrower)
            | Return (camera, person) ->
                match Map.tryFind camera cameras with
                | None -> Error UnknownCamera
                | Some None -> Error NotLent
                | Some (Some borrower) ->
                    if borrower = person then
                        Ok [ Returned camera ]
                    else
                        Error (LentTo borrower)
            | HandOver (camera, fromPerson, recipient) ->
                match Map.tryFind camera cameras with
                | None -> Error UnknownCamera
                | Some None -> Error NotLent
                | Some (Some borrower) ->
                    if borrower = fromPerson then
                        Ok [ Returned camera; Lent (camera, recipient) ]
                    else
                        Error (LentTo borrower)

    let evolve (desk: Desk) (event: Event) : Desk =
        match desk with
        | MkDesk cameras ->
            match event with
            | Registered camera -> MkDesk (Map.add camera None cameras)
            | Lent (camera, person) -> MkDesk (Map.add camera (Some person) cameras)
            | Returned camera -> MkDesk (Map.add camera None cameras)
