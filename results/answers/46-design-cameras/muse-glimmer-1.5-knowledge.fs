module Solution

open Given

type private Status =
    | Available
    | Lent of Person

type Desk = private Desk of Map<Camera, Status>

module Desk =

    let empty : Desk = Desk Map.empty

    let decide (command: Command) (desk: Desk) : Result<Event list, Rejection> =
        let (Desk cameras) = desk

        match command with
        | Register camera ->
            match Map.tryFind camera cameras with
            | Some _ -> Error AlreadyRegistered
            | None -> Ok [ Registered camera ]
        | Lend (camera, person) ->
            match Map.tryFind camera cameras with
            | None -> Error UnknownCamera
            | Some Available -> Ok [ Lent (camera, person) ]
            | Some (Lent borrower) -> Error (LentTo borrower)
        | Return (camera, person) ->
            match Map.tryFind camera cameras with
            | None -> Error UnknownCamera
            | Some Available -> Error NotLent
            | Some (Lent borrower) when borrower <> person -> Error (LentTo borrower)
            | Some (Lent _) -> Ok [ Returned camera ]
        | HandOver (camera, fromPerson, recipient) ->
            match Map.tryFind camera cameras with
            | None -> Error UnknownCamera
            | Some Available -> Error NotLent
            | Some (Lent borrower) when borrower <> fromPerson -> Error (LentTo borrower)
            | Some (Lent _) -> Ok [ Returned camera; Lent (camera, recipient) ]

    let evolve (desk: Desk) (event: Event) : Desk =
        let (Desk cameras) = desk

        match event with
        | Registered camera -> Desk (Map.add camera Available cameras)
        | Lent (camera, person) -> Desk (Map.add camera (Lent person) cameras)
        | Returned camera -> Desk (Map.add camera Available cameras)
