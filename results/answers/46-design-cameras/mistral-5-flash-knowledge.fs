module Solution

open Given

type Desk = private Desk of Map<Camera, Person option>

module Desk =

    let empty = Desk Map.empty

    let decide command desk =
        match command, desk with
        | Register camera, Desk cameras ->
            if Map.containsKey camera cameras then
                Error AlreadyRegistered
            else
                Ok [ Registered camera ]

        | Lend (camera, person), Desk cameras ->
            match Map.tryFind camera cameras with
            | None -> Error UnknownCamera
            | Some None -> Ok [ Lent (camera, person) ]
            | Some (Some borrower) -> Error (LentTo borrower)

        | Return (camera, person), Desk cameras ->
            match Map.tryFind camera cameras with
            | None -> Error UnknownCamera
            | Some None -> Error NotLent
            | Some (Some borrower) when borrower <> person ->
                Error (LentTo borrower)
            | Some (Some _) ->
                Ok [ Returned camera ]

        | HandOver (camera, fromPerson, recipient), Desk cameras ->
            match Map.tryFind camera cameras with
            | None -> Error UnknownCamera
            | Some None -> Error NotLent
            | Some (Some borrower) when borrower <> fromPerson ->
                Error (LentTo borrower)
            | Some (Some _) ->
                Ok [ Returned camera; Lent (camera, recipient) ]

    let evolve desk event =
        match desk, event with
        | Desk cameras, Registered camera ->
            Desk (Map.add camera None cameras)
        | Desk cameras, Lent (camera, person) ->
            Desk (Map.add camera (Some person) cameras)
        | Desk cameras, Returned camera ->
            Desk (Map.add camera None cameras)
