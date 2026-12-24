module Solution

open Given

type private Status =
    | Available
    | Out of Person

type Desk =
    private { cameras: Map<Camera, Status> }

module Desk =

    let empty = { cameras = Map.empty }

    let decide (command: Command) (desk: Desk) : Result<Event list, Rejection> =
        match command with
        | Register camera ->
            if desk.cameras.ContainsKey camera then
                Error AlreadyRegistered
            else
                Ok [ Registered camera ]
        | Lend (camera, person) ->
            match Map.tryFind camera desk.cameras with
            | None -> Error UnknownCamera
            | Some Available -> Ok [ Lent (camera, person) ]
            | Some (Out borrower) -> Error (LentTo borrower)
        | Return (camera, _) ->
            match Map.tryFind camera desk.cameras with
            | None -> Error UnknownCamera
            | Some Available -> Error NotLent
            | Some (Out borrower) -> Error (LentTo borrower)
        | HandOver (camera, from, recipient) ->
            match Map.tryFind camera desk.cameras with
            | None -> Error UnknownCamera
            | Some Available -> Error NotLent
            | Some (Out borrower) ->
                if borrower = from then
                    Ok [ Returned camera; Lent (camera, recipient) ]
                else
                    Error (LentTo borrower)

    let evolve (desk: Desk) (event: Event) : Desk =
        match event with
        | Registered camera -> { desk with cameras = Map.add camera Available desk.cameras }
        | Lent (camera, person) -> { desk with cameras = Map.add camera (Out person) desk.cameras }
        | Returned camera -> { desk with cameras = Map.add camera Available desk.cameras }
