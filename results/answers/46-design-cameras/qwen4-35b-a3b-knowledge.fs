module Solution

open Given

type Desk private {
    Cameras: Map<Camera, CameraStatus>
}

and private CameraStatus =
    | Available
    | OnLoan of Person

module Desk =

    let empty : Desk =
        { Cameras = Map.empty }

    let private statusOf (desk: Desk) (camera: Camera) : option<CameraStatus> =
        Map.tryFind camera desk.Cameras

    let private lendable (status: option<CameraStatus>) : option<Rejection> =
        match status with
        | None -> Some UnknownCamera
        | Some(OnLoan borrower) -> Some(LentTo borrower)
        | Some Available -> None

    let decide (command: Command) (desk: Desk) : Result<Event list, Rejection> =
        match command with
        | Register camera ->
            match statusOf desk camera with
            | Some _ -> Error AlreadyRegistered
            | None -> Ok [ Registered camera ]
        | Lend(camera, borrower) ->
            match lendable (statusOf desk camera) with
            | Some rejection -> Error rejection
            | None -> Ok [ Lent(camera, borrower) ]
        | Return(camera, holder) ->
            match statusOf desk camera with
            | None -> Error UnknownCamera
            | Some Available -> Error NotLent
            | Some(OnLoan presentBorrower) when presentBorrower <> holder ->
                Error(LentTo presentBorrower)
            | Some(OnLoan _) -> Ok [ Returned camera ]
        | HandOver(camera, fromPerson, recipient) ->
            match statusOf desk camera with
            | None -> Error UnknownCamera
            | Some Available -> Error NotLent
            | Some(OnLoan presentHolder) when presentHolder <> fromPerson ->
                Error(LentTo presentHolder)
            | Some(OnLoan _) -> Ok [ Returned camera; Lent(camera, recipient) ]

    let evolve (desk: Desk) (event: Event) : Desk =
        match event with
        | Registered camera ->
            { desk with
                Cameras = desk.Cameras |> Map.add camera Available }
        | Lent(camera, borrower) ->
            { desk with
                Cameras = desk.Cameras |> Map.add camera (OnLoan borrower) }
        | Returned camera ->
            { desk with
                Cameras = desk.Cameras |> Map.change camera (fun _ -> Some Available) }
