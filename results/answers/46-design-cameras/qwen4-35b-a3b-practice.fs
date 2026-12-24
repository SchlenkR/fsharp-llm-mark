module Solution

open Given

/// Where a registered camera currently is.
type private LoanState =
    | Available
    | OnLoan of Person

/// A desk knows every registered camera and where it is.
/// The representation is private: desks are built only by Desk.empty and Desk.evolve.
type Desk = private { cameras: Map<Camera, LoanState> }

module Desk =

    /// A desk that knows no camera.
    let empty : Desk = { cameras = Map.empty }

    /// Decide which events follow from a command. Changes nothing.
    let decide (command: Command) (desk: Desk) : Result<Event list, Rejection> =
        match command with
        | Register camera ->
            match Map.containsKey camera desk.cameras with
            | true -> Error AlreadyRegistered
            | false -> Ok [ Registered camera ]
        | Lend (camera, person) ->
            match Map.tryFind camera desk.cameras with
            | None -> Error UnknownCamera
            | Some (OnLoan borrower) -> Error (LentTo borrower)
            | Some Available -> Ok [ Lent (camera, person) ]
        | Return (camera, person) ->
            match Map.tryFind camera desk.cameras with
            | None -> Error UnknownCamera
            | Some Available -> Error NotLent
            | Some (OnLoan borrower) when borrower <> person -> Error (LentTo borrower)
            | Some (OnLoan _) -> Ok [ Returned camera ]
        | HandOver (camera, fromPerson, recipient) ->
            match Map.tryFind camera desk.cameras with
            | None -> Error UnknownCamera
            | Some Available -> Error NotLent
            | Some (OnLoan borrower) when borrower <> fromPerson -> Error (LentTo borrower)
            | Some (OnLoan _) -> Ok [ Returned camera; Lent (camera, recipient) ]

    /// Apply an event produced by decide. Never fails.
    let evolve (desk: Desk) (event: Event) : Desk =
        match event with
        | Registered camera ->
            { desk with cameras = Map.add camera Available desk.cameras }
        | Lent (camera, person) ->
            { desk with cameras = Map.change camera (fun _ -> Some (OnLoan person)) desk.cameras }
        | Returned camera ->
            { desk with cameras = Map.change camera (fun _ -> Some Available) desk.cameras }
