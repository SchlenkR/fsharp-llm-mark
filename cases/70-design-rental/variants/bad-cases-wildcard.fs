module Solution

open Given

type Status =
    | Available
    | OnLoan of Person

type Desk = private Desk of Map<Camera, Status>

module Desk =
    let empty = Desk Map.empty

    let private borrower camera (Desk cameras) =
        match Map.tryFind camera cameras with
        | None -> Error UnknownCamera
        | Some Available -> Error NotLent
        | Some (OnLoan person) -> Ok person

    let private returnBy person camera desk =
        borrower camera desk
        |> Result.bind (fun other -> if other = person then Ok (Returned camera) else Error (LentTo other))

    let decide command desk =
        match command with
        | Register camera ->
            match borrower camera desk with
            | Error UnknownCamera -> Ok [Registered camera]
            | _ -> Error AlreadyRegistered
        | Lend (camera, person) ->
            match borrower camera desk with
            | Error NotLent -> Ok [Lent (camera, person)]
            | Error other -> Error other
            | Ok other -> Error (LentTo other)
        | Return (camera, person) ->
            returnBy person camera desk |> Result.map List.singleton
        | HandOver (camera, person, recipient) ->
            returnBy person camera desk |> Result.map (fun returned -> [returned; Lent (camera, recipient)])

    let evolve (Desk cameras) event =
        match event with
        | Registered camera
        | Returned camera -> Desk (Map.add camera Available cameras)
        | _ ->
            match event with
            | Lent (camera, person) -> Desk (Map.add camera (OnLoan person) cameras)
            | _ -> Desk cameras
