module Solution

open Given

type private CameraState =
    | Available
    | LentToPerson of Person

type Desk = private DeskRepresentation of Map<Camera, CameraState>

module Desk =
    let empty : Desk = DeskRepresentation Map.empty

    let decide (command: Command) (desk: Desk) : Result<Event list, Rejection> =
        let (DeskRepresentation cameras) = desk
        match command with
        | Register camera ->
            match Map.tryFind camera cameras with
            | None -> Ok [ Registered camera ]
            | Some _ -> Error AlreadyRegistered
        | Lend (camera, borrower) ->
            match Map.tryFind camera cameras with
            | None -> Error UnknownCamera
            | Some Available -> Ok [ Lent (camera, borrower) ]
            | Some (LentToPerson holder) -> Error (LentTo holder)
        | Return (camera, person) ->
            match Map.tryFind camera cameras with
            | None -> Error UnknownCamera
            | Some Available -> Error NotLent
            | Some (LentToPerson holder) ->
                if holder = person then Ok [ Returned camera ]
                else Error (LentTo holder)
        | HandOver (camera, source, recipient) ->
            match Map.tryFind camera cameras with
            | None -> Error UnknownCamera
            | Some Available -> Error NotLent
            | Some (LentToPerson holder) ->
                if holder = source then
                    Ok [ Returned camera; Lent (camera, recipient) ]
                else
                    Error (LentTo holder)

    let evolve (desk: Desk) (event: Event) : Desk =
        let (DeskRepresentation cameras) = desk
        match event with
        | Registered camera ->
            DeskRepresentation (Map.add camera Available cameras)
        | Lent (camera, borrower) ->
            DeskRepresentation (Map.add camera (LentToPerson borrower) cameras)
        | Returned camera ->
            DeskRepresentation (Map.add camera Available cameras)
