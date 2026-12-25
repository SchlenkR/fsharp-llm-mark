module Solution

open Given

type private CameraState =
    | Available
    | LentOutTo of Person

type Desk =
    private
    | Desk of Map<Camera, CameraState>

module Desk =
    let empty : Desk = Desk Map.empty

    let decide (command: Command) (desk: Desk) : Result<Event list, Rejection> =
        let (Desk cameras) = desk
        match command with
        | Register camera ->
            if Map.containsKey camera cameras then
                Error AlreadyRegistered
            else
                Ok [ Registered camera ]

        | Lend (camera, borrower) ->
            match Map.tryFind camera cameras with
            | None -> Error UnknownCamera
            | Some Available -> Ok [ Lent (camera, borrower) ]
            | Some (LentOutTo current) -> Error (LentTo current)

        | Return (camera, borrower) ->
            match Map.tryFind camera cameras with
            | None -> Error UnknownCamera
            | Some Available -> Error NotLent
            | Some (LentOutTo current) when current = borrower -> Ok [ Returned camera ]
            | Some (LentOutTo current) -> Error (LentTo current)

        | HandOver (camera, from, recipient) ->
            match Map.tryFind camera cameras with
            | None -> Error UnknownCamera
            | Some Available -> Error NotLent
            | Some (LentOutTo current) when current = from ->
                Ok [ Returned camera; Lent (camera, recipient) ]
            | Some (LentOutTo current) -> Error (LentTo current)

    let evolve (desk: Desk) (event: Event) : Desk =
        let (Desk cameras) = desk
        let updated =
            match event with
            | Registered camera -> Map.add camera Available cameras
            | Lent (camera, borrower) -> Map.add camera (LentOutTo borrower) cameras
            | Returned camera -> Map.add camera Available cameras
        Desk updated
