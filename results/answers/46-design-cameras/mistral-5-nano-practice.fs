module Solution

open Given

type private CameraState =
    | Available
    | OnLoanTo of Person

type Desk = private { cameras: Map<Camera, CameraState> }

module Desk =
    let empty : Desk =
        { cameras = Map.empty }

    let decide (command: Command) (desk: Desk) : Result<Event list, Rejection> =
        match command with
        | Register camera ->
            match Map.tryFind camera desk.cameras with
            | Some _ -> Error AlreadyRegistered
            | None -> Ok [ Registered camera ]
        | Lend (camera, person) ->
            match Map.tryFind camera desk.cameras with
            | None -> Error UnknownCamera
            | Some Available -> Ok [ Lent (camera, person) ]
            | Some (OnLoanTo borrower) -> Error (LentTo borrower)
        | Return (camera, person) ->
            match Map.tryFind camera desk.cameras with
            | None -> Error UnknownCamera
            | Some Available -> Error NotLent
            | Some (OnLoanTo borrower) when borrower = person -> Ok [ Returned camera ]
            | Some (OnLoanTo borrower) -> Error (LentTo borrower)
        | HandOver (camera, fromPerson, recipient) ->
            match Map.tryFind camera desk.cameras with
            | None -> Error UnknownCamera
            | Some Available -> Error NotLent
            | Some (OnLoanTo borrower) when borrower = fromPerson ->
                Ok [ Returned camera; Lent (camera, recipient) ]
            | Some (OnLoanTo borrower) -> Error (LentTo borrower)

    let evolve (desk: Desk) (event: Event) : Desk =
        let setState camera state =
            { desk with cameras = Map.add camera state desk.cameras }

        match event with
        | Registered camera -> setState camera Available
        | Lent (camera, person) -> setState camera (OnLoanTo person)
        | Returned camera -> setState camera Available
