module Solution

open Given

/// What the desk knows about a single camera it has registered.
///
/// A camera is either on the shelf, waiting to be lent, or on loan to a
/// person. The two cases are mutually exclusive, so a camera can never be
/// available and lent at the same time.
type private Holding =
    | OnShelf
    | OnLoan of Person

/// The desk's knowledge of the cameras it knows.
///
/// The only case is private, so a Desk can be created only by Desk.empty and
/// changed only by Desk.evolve. No other file can build or modify one.
type Desk =
    private
    | State of Map<Camera, Holding>

/// The operations on a desk.
module Desk =

    /// A desk that knows no camera.
    let empty : Desk = State Map.empty

    /// The holdings recorded in a desk.
    let private holdings (desk: Desk) : Map<Camera, Holding> =
        match desk with
        | State h -> h

    /// The current holding of a camera, if the desk knows it.
    let private holdingOf (desk: Desk) (camera: Camera) : Holding option =
        Map.tryFind camera (holdings desk)

    /// The events that follow from a command, or the reason it is rejected.
    ///
    /// This is a pure decision: the desk is not changed.
    let decide (command: Command) (desk: Desk) : Result<Event list, Rejection> =
        match command with
        | Register camera ->
            match holdingOf desk camera with
            | Some _ -> Error AlreadyRegistered
            | None -> Ok [ Registered camera ]
        | Lend (camera, borrower) ->
            match holdingOf desk camera with
            | None -> Error UnknownCamera
            | Some OnShelf -> Ok [ Lent (camera, borrower) ]
            | Some (OnLoan holder) -> Error (LentTo holder)
        | Return (camera, returner) ->
            match holdingOf desk camera with
            | None -> Error UnknownCamera
            | Some OnShelf -> Error NotLent
            | Some (OnLoan holder) when holder = returner -> Ok [ Returned camera ]
            | Some (OnLoan holder) -> Error (LentTo holder)
        | HandOver (camera, fromPerson, recipient) ->
            match holdingOf desk camera with
            | None -> Error UnknownCamera
            | Some OnShelf -> Error NotLent
            | Some (OnLoan holder) when holder = fromPerson ->
                Ok [ Returned camera; Lent (camera, recipient) ]
            | Some (OnLoan holder) -> Error (LentTo holder)

    /// The desk after an event has taken place.
    ///
    /// It receives only events that decide has produced, in their order, and
    /// it never fails.
    let evolve (desk: Desk) (event: Event) : Desk =
        let current = holdings desk
        let updated =
            match event with
            | Registered camera -> Map.add camera OnShelf current
            | Lent (camera, borrower) -> Map.add camera (OnLoan borrower) current
            | Returned camera ->
                Map.change camera (function Some _ -> Some OnShelf | None -> None) current
        State updated
