module Solution

open Given

type private CameraState =
    | Available
    | Borrowed of Person

type Desk = private Desk of Map<Camera, CameraState>

module Desk =
    let empty: Desk = Desk Map.empty

    let decide (command: Command) (desk: Desk) : Result<Event list, Rejection> =
        let (Desk cameras) = desk

        match command with
        | Register camera ->
            if Map.containsKey camera cameras then
                Error AlreadyRegistered
            else
                Ok [ Registered camera ]

        | Lend (camera, person) ->
            match Map.tryFind camera cameras with
            | None -> Error UnknownCamera
            | Some (Borrowed borrower) -> Error(LentTo borrower)
            | Some Available -> Ok [ Lent(camera, person) ]

        | Return (camera, person) ->
            match Map.tryFind camera cameras with
            | None -> Error UnknownCamera
            | Some Available -> Error NotLent
            | Some (Borrowed borrower) when borrower <> person -> Error(LentTo borrower)
            | Some (Borrowed _) -> Ok [ Returned camera ]

        | HandOver (camera, from, recipient) ->
            match Map.tryFind camera cameras with
            | None -> Error UnknownCamera
            | Some Available -> Error NotLent
            | Some (Borrowed borrower) when borrower <> from -> Error(LentTo borrower)
            | Some (Borrowed _) -> Ok [ Returned camera; Lent(camera, recipient) ]

    let evolve (desk: Desk) (event: Event) : Desk =
        let (Desk cameras) = desk

        match event with
        | Registered camera ->
            Desk(Map.add camera Available cameras)
        | Lent (camera, person) ->
            Desk(Map.add camera (Borrowed person) cameras)
        | Returned camera ->
            Desk(Map.add camera Available cameras)
