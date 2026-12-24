module Solution

open Given

type private Status =
    | Available
    | Borrowed of Person

type Desk = private | Desk of Map<Camera, Status>

module Desk =

    let empty : Desk = Desk Map.empty

    let decide (command: Command) (desk: Desk) : Result<Event list, Rejection> =
        let (Desk state) = desk
        match command with
        | Register camera ->
            if Map.containsKey camera state then Error AlreadyRegistered
            else Ok [ Registered camera ]
        | Lend (camera, person) ->
            match Map.tryFind camera state with
            | None -> Error UnknownCamera
            | Some Available -> Ok [ Lent (camera, person) ]
            | Some (Borrowed borrower) -> Error (LentTo borrower)
        | Return (camera, person) ->
            match Map.tryFind camera state with
            | None -> Error UnknownCamera
            | Some Available -> Error NotLent
            | Some (Borrowed borrower) ->
                if borrower = person then Ok [ Returned camera ]
                else Error (LentTo borrower)
        | HandOver (camera, fromPerson, recipient) ->
            match Map.tryFind camera state with
            | None -> Error UnknownCamera
            | Some Available -> Error NotLent
            | Some (Borrowed borrower) ->
                if borrower = fromPerson then Ok [ Returned camera; Lent (camera, recipient) ]
                else Error (LentTo borrower)

    let evolve (desk: Desk) (event: Event) : Desk =
        let (Desk state) = desk
        match event with
        | Registered camera -> Desk (Map.add camera Available state)
        | Lent (camera, person) -> Desk (Map.add camera (Borrowed person) state)
        | Returned camera -> Desk (Map.add camera Available state)
