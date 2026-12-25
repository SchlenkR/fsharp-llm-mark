module Solution

open Given

// A camera the desk knows is in exactly one of these states, so it can
// never be available and lent at the same time.
type Status = private Available | OnLoan of Person

// What the desk knows. The representation is private: other files can only
// obtain a Desk from Desk.empty and change one through Desk.evolve.
type Desk = private { cameras: Map<Camera, Status> }

module Desk =

    // A desk that knows no camera.
    let empty: Desk = { cameras = Map.empty }

    // Decides which events follow from a command, or why it is rejected.
    // Pure: the given desk is left unchanged.
    let decide (command: Command) (desk: Desk) : Result<Event list, Rejection> =
        match command with
        | Register camera ->
            if Map.containsKey camera desk.cameras then
                Error AlreadyRegistered
            else
                Ok [ Registered camera ]

        | Lend (camera, person) ->
            match Map.tryFind camera desk.cameras with
            | None -> Error UnknownCamera
            | Some Available -> Ok [ Lent (camera, person) ]
            | Some (OnLoan borrower) -> Error (LentTo borrower)

        | Return (camera, person) ->
            match Map.tryFind camera desk.cameras with
            | None -> Error UnknownCamera
            | Some Available -> Error NotLent
            | Some (OnLoan borrower) ->
                if borrower = person then
                    Ok [ Returned camera ]
                else
                    Error (LentTo borrower)

        // Checked like a return by the first person. Handing over to oneself
        // is allowed and still yields a return and a new loan.
        | HandOver (camera, from, recipient) ->
            match Map.tryFind camera desk.cameras with
            | None -> Error UnknownCamera
            | Some Available -> Error NotLent
            | Some (OnLoan borrower) ->
                if borrower = from then
                    Ok [ Returned camera; Lent (camera, recipient) ]
                else
                    Error (LentTo borrower)

    // Applies one event produced by decide, in their order. Never fails.
    let evolve (desk: Desk) (event: Event) : Desk =
        match event with
        | Registered camera ->
            { desk with cameras = Map.add camera Available desk.cameras }
        | Lent (camera, person) ->
            { desk with cameras = Map.add camera (OnLoan person) desk.cameras }
        | Returned camera ->
            { desk with cameras = Map.add camera Available desk.cameras }
