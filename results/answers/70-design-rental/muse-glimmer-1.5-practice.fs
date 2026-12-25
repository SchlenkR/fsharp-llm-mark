module Solution

open Given

type private CameraStatus =
    | Available
    | Borrowed of Person

type Desk =
    private
    | PrivateDesk of Map<Camera, CameraStatus>

module Desk =

    let empty : Desk = PrivateDesk Map.empty

    let decide (command: Command) (desk: Desk) : Result<Event list, Rejection> =
        let (PrivateDesk cameras) = desk

        match command with
        | Register camera ->
            match Map.tryFind camera cameras with
            | Some Available -> Error AlreadyRegistered
            | Some (Borrowed _) -> Error AlreadyRegistered
            | None -> Ok [ Registered camera ]
        | Lend (camera, person) ->
            match Map.tryFind camera cameras with
            | None -> Error UnknownCamera
            | Some Available -> Ok [ Lent (camera, person) ]
            | Some (Borrowed borrower) -> Error (LentTo borrower)
        | Return (camera, person) ->
            match Map.tryFind camera cameras with
            | None -> Error UnknownCamera
            | Some Available -> Error NotLent
            | Some (Borrowed borrower) when borrower = person -> Ok [ Returned camera ]
            | Some (Borrowed borrower) -> Error (LentTo borrower)
        | HandOver (camera, fromPerson, recipient) ->
            match Map.tryFind camera cameras with
            | None -> Error UnknownCamera
            | Some Available -> Error NotLent
            | Some (Borrowed borrower) when borrower = fromPerson ->
                Ok [ Returned camera; Lent (camera, recipient) ]
            | Some (Borrowed borrower) -> Error (LentTo borrower)

    let evolve (desk: Desk) (event: Event) : Desk =
        let (PrivateDesk cameras) = desk

        match event with
        | Registered camera -> PrivateDesk (Map.add camera Available cameras)
        | Lent (camera, person) -> PrivateDesk (Map.add camera (Borrowed person) cameras)
        | Returned camera -> PrivateDesk (Map.add camera Available cameras)
