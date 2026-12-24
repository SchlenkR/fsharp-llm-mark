module Solution

open Given

type private CameraState =
    | CameraAvailable
    | CameraLent of Person

type Desk = private
    { cameras: Map<Camera, CameraState> }

module Desk =
    let empty =
        { cameras = Map.empty }

    let decide command desk =
        match command with
        | Register camera ->
            match Map.tryFind camera desk.cameras with
            | Some _ -> Error AlreadyRegistered
            | None -> Ok [ Registered camera ]
        | Lend(camera, borrower) ->
            match Map.tryFind camera desk.cameras with
            | None -> Error UnknownCamera
            | Some CameraAvailable -> Ok [ Lent(camera, borrower) ]
            | Some(CameraLent presentBorrower) -> Error(LentTo presentBorrower)
        | Return(camera, person) ->
            match Map.tryFind camera desk.cameras with
            | None -> Error UnknownCamera
            | Some CameraAvailable -> Error NotLent
            | Some(CameraLent presentBorrower) when presentBorrower <> person ->
                Error(LentTo presentBorrower)
            | Some(CameraLent _) -> Ok [ Returned camera ]
        | HandOver(camera, from, recipient) ->
            match Map.tryFind camera desk.cameras with
            | None -> Error UnknownCamera
            | Some CameraAvailable -> Error NotLent
            | Some(CameraLent presentBorrower) when presentBorrower <> from ->
                Error(LentTo presentBorrower)
            | Some(CameraLent _) ->
                Ok [ Returned camera; Lent(camera, recipient) ]

    let evolve desk event =
        match event with
        | Registered camera ->
            { desk with
                cameras = Map.add camera CameraAvailable desk.cameras }
        | Lent(camera, person) ->
            { desk with
                cameras = Map.add camera (CameraLent person) desk.cameras }
        | Returned camera ->
            { desk with
                cameras = Map.add camera CameraAvailable desk.cameras }
