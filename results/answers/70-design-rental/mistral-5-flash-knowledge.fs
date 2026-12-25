module Solution

open Given

type Desk = private DeskState of Map<Camera, Person option>

module Desk =
    let empty : Desk = DeskState Map.empty

    let decide (command: Command) (desk: Desk) : Result<Event list, Rejection> =
        let (DeskState cameras) = desk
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
        | HandOver (camera, sender, recipient) ->
            match Map.tryFind camera cameras with
            | None -> Error UnknownCamera
            | Some None -> Error NotLent
            | Some (Some borrower) ->
                if borrower = sender then
                    Ok [ Returned camera; Lent (camera, recipient) ]
                else
                    Error (LentTo borrower)

    let evolve (desk: Desk) (event: Event) : Desk =
        let (DeskState cameras) = desk
        match event with
        | Registered camera ->
            match Map.tryFind camera cameras with
            | None -> DeskState (Map.add camera None cameras)
            | Some _ -> DeskState cameras
        | Lent (camera, person) ->
            match Map.tryFind camera cameras with
            | Some None -> DeskState (Map.add camera (Some person) cameras)
            | Some (Some _) -> DeskState cameras
            | None -> DeskState cameras
        | Returned camera ->
            match Map.tryFind camera cameras with
            | Some (Some _) -> DeskState (Map.add camera None cameras)
            | Some None -> DeskState cameras
            | None -> DeskState cameras
