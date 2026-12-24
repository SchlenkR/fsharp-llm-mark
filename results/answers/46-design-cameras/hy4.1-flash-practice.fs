module Solution

open Given

type private CameraState =
    | Available
    | OnLoanTo of Person

type Desk =
    private
    | Desk of Map<Camera, CameraState>

module Desk =
    let empty = Desk Map.empty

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
            | Some Available -> Ok [ Lent(camera, person) ]
            | Some(OnLoanTo borrower) -> Error(LentTo borrower)

        | Return (camera, person) ->
            match Map.tryFind camera cameras with
            | None -> Error UnknownCamera
            | Some Available -> Error NotLent
            | Some(OnLoanTo borrower) ->
                if borrower = person then
                    Ok [ Returned camera ]
                else
                    Error(LentTo borrower)

        | HandOver (camera, from, recipient) ->
            match Map.tryFind camera cameras with
            | None -> Error UnknownCamera
            | Some Available -> Error NotLent
            | Some(OnLoanTo borrower) ->
                if borrower = from then
                    Ok [ Returned camera; Lent(camera, recipient) ]
                else
                    Error(LentTo borrower)

    let evolve (desk: Desk) (event: Event) : Desk =
        let (Desk cameras) = desk
        match event with
        | Registered camera -> Desk(Map.add camera Available cameras)
        | Lent (camera, person) -> Desk(Map.add camera (OnLoanTo person) cameras)
        | Returned camera -> Desk(Map.add camera Available cameras)
