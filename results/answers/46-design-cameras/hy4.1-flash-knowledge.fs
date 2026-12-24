module Solution

open Given

type private CameraState =
    | Available
    | OnLoan of Person

type Desk = private { Cameras : Map<Camera, CameraState> }

module Desk =
    let empty : Desk = { Cameras = Map.empty }

    let private stateOf (camera: Camera) (desk: Desk) : CameraState option =
        Map.tryFind camera desk.Cameras

    let private update (camera: Camera) (change: CameraState option -> CameraState option) (desk: Desk) : Desk =
        { desk with Cameras = Map.change camera change desk.Cameras }

    let decide (command: Command) (desk: Desk) : Result<Event list, Rejection> =
        match command with
        | Register camera ->
            match stateOf camera desk with
            | None -> Ok [ Registered camera ]
            | Some Available -> Error AlreadyRegistered
            | Some (OnLoan _) -> Error AlreadyRegistered

        | Lend (camera, person) ->
            match stateOf camera desk with
            | None -> Error UnknownCamera
            | Some Available -> Ok [ Lent (camera, person) ]
            | Some (OnLoan borrower) -> Error (LentTo borrower)

        | Return (camera, person) ->
            match stateOf camera desk with
            | None -> Error UnknownCamera
            | Some Available -> Error NotLent
            | Some (OnLoan borrower) ->
                if borrower = person then Ok [ Returned camera ]
                else Error (LentTo borrower)

        | HandOver (camera, source, recipient) ->
            match stateOf camera desk with
            | None -> Error UnknownCamera
            | Some Available -> Error NotLent
            | Some (OnLoan borrower) ->
                if borrower = source then Ok [ Returned camera; Lent (camera, recipient) ]
                else Error (LentTo borrower)

    let evolve (desk: Desk) (event: Event) : Desk =
        match event with
        | Registered camera ->
            update camera
                (fun current ->
                    match current with
                    | None -> Some Available
                    | Some Available -> Some Available
                    | Some (OnLoan borrower) -> Some (OnLoan borrower))
                desk

        | Lent (camera, person) ->
            update camera
                (fun current ->
                    match current with
                    | None -> None
                    | Some Available -> Some (OnLoan person)
                    | Some (OnLoan _) -> Some (OnLoan person))
                desk

        | Returned camera ->
            update camera
                (fun current ->
                    match current with
                    | None -> None
                    | Some Available -> Some Available
                    | Some (OnLoan _) -> Some Available)
                desk
