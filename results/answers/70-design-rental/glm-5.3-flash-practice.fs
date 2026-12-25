module Solution

open Given

/// The state of one camera that the desk knows.
type CameraState =
    /// The camera is at the desk and can be lent.
    | Available
    /// The camera is on loan to a person.
    | OnLoan of Person

/// What the desk knows. A camera is either available or on loan,
/// never both; a camera the desk does not know is simply absent.
type Desk =
    private
    | Cameras of Map<Camera, CameraState>

/// The lending desk.
[<RequireQualifiedAccess>]
module Desk =

    /// A desk that knows no camera.
    let empty: Desk =
        Cameras Map.empty

    /// Applies one event that decide has produced and returns the
    /// resulting desk. Never fails.
    let evolve (desk: Desk) (event: Event): Desk =
        let (Cameras cameras) = desk
        Cameras (
            match event with
            | Registered camera -> Map.add camera Available cameras
            | Lent (camera, borrower) -> Map.add camera (OnLoan borrower) cameras
            | Returned camera -> Map.add camera Available cameras
        )

    /// Decides a command against the desk without changing it, and
    /// returns the events that follow, or why the command is rejected.
    let decide (command: Command) (desk: Desk): Result<Event list, Rejection> =
        let (Cameras cameras) = desk
        match command with
        | Register camera ->
            match Map.tryFind camera cameras with
            | Some _ -> Error AlreadyRegistered
            | None -> Ok [ Registered camera ]
        | Lend (camera, person) ->
            match Map.tryFind camera cameras with
            | None -> Error UnknownCamera
            | Some Available -> Ok [ Lent (camera, person) ]
            | Some (OnLoan holder) -> Error (LentTo holder)
        | Return (camera, person) ->
            match Map.tryFind camera cameras with
            | None -> Error UnknownCamera
            | Some Available -> Error NotLent
            | Some (OnLoan holder) ->
                if holder = person then
                    Ok [ Returned camera ]
                else
                    Error (LentTo holder)
        | HandOver (camera, from, recipient) ->
            match Map.tryFind camera cameras with
            | None -> Error UnknownCamera
            | Some Available -> Error NotLent
            | Some (OnLoan holder) ->
                if holder = from then
                    Ok [ Returned camera; Lent (camera, recipient) ]
                else
                    Error (LentTo holder)
