module Solution

open Given

/// A desk knows each registered camera and, if it is currently out, who has it.
/// A camera is either available (None) or lent to exactly one person (Some person).
type Desk = private { Cameras: Map<Camera, Person option> }

module Desk =
    /// A desk that knows no camera.
    let empty : Desk = { Cameras = Map.empty }

    /// Decide which events follow from a command, or reject it.
    let decide (command: Command) (desk: Desk) : Result<Event list, Rejection> =
        match command with
        | Register camera ->
            if Map.containsKey camera desk.Cameras then
                Error AlreadyRegistered
            else
                Ok [ Registered camera ]
        | Lend (camera, person) ->
            match Map.tryFind camera desk.Cameras with
            | None -> Error UnknownCamera
            | Some None -> Ok [ Lent (camera, person) ]
            | Some (Some borrower) -> Error (LentTo borrower)
        | Return (camera, person) ->
            match Map.tryFind camera desk.Cameras with
            | None -> Error UnknownCamera
            | Some None -> Error NotLent
            | Some (Some borrower) ->
                if borrower = person then
                    Ok [ Returned camera ]
                else
                    Error (LentTo borrower)
        | HandOver (camera, from, recipient) ->
            match Map.tryFind camera desk.Cameras with
            | None -> Error UnknownCamera
            | Some None -> Error NotLent
            | Some (Some borrower) ->
                if borrower = from then
                    Ok [ Returned camera; Lent (camera, recipient) ]
                else
                    Error (LentTo borrower)

    /// Apply an event to a desk.
    let evolve (desk: Desk) (event: Event) : Desk =
        match event with
        | Registered camera ->
            { desk with Cameras = Map.add camera None desk.Cameras }
        | Lent (camera, person) ->
            { desk with Cameras = Map.add camera (Some person) desk.Cameras }
        | Returned camera ->
            { desk with
                Cameras =
                    Map.change camera (function
                        | Some _ -> Some None
                        | None -> None) desk.Cameras }
