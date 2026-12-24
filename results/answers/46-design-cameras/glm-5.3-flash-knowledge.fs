module Solution

open Given

type Desk =
    private { cameras: Map<Camera, LendState> }

and LendState =
    | Available
    | LentTo of Person

module Desk =

    let empty : Desk = { cameras = Map.empty }

    let evolve (desk: Desk) (event: Event) : Desk =
        match event with
        | Registered camera -> { desk with cameras = desk.cameras |> Map.add camera Available }
        | Lent (camera, person) ->
            { desk with cameras = desk.cameras |> Map.add camera (LentTo person) }
        | Returned camera -> { desk with cameras = desk.cameras |> Map.add camera Available }

    let decide (command: Command) (desk: Desk) : Result<Event list, Rejection> =
        let known camera = desk.cameras |> Map.tryFind camera
        match command with
        | Register camera ->
            match known camera with
            | Some _ -> Error AlreadyRegistered
            | None -> Ok [ Registered camera ]
        | Lend (camera, person) ->
            match known camera with
            | None -> Error UnknownCamera
            | Some Available -> Ok [ Lent (camera, person) ]
            | Some (LentTo borrower) -> Error (LentTo borrower)
        | Return (camera, person) ->
            match known camera with
            | None -> Error UnknownCamera
            | Some Available -> Error NotLent
            | Some (LentTo borrower) ->
                if borrower = person then Ok [ Returned camera ]
                else Error (LentTo borrower)
        | HandOver (camera, from, recipient) ->
            match known camera with
            | None -> Error UnknownCamera
            | Some Available -> Error NotLent
            | Some (LentTo borrower) ->
                if borrower = from then Ok [ Returned camera; Lent (camera, recipient) ]
                else Error (LentTo borrower)
