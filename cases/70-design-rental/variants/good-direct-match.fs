module Solution

open Given

[<NoComparison>]
type Desk = private { Loans: Map<Camera, Person option> } with
    static member empty = { Loans = Map.empty }

    static member decide command desk =
        let loan camera = Map.tryFind camera desk.Loans

        let giveBack camera person next =
            match loan camera with
            | None -> Error UnknownCamera
            | Some None -> Error NotLent
            | Some (Some other) when other <> person -> Error (LentTo other)
            | Some (Some _) -> Ok (Returned camera :: next)

        match command with
        | Register camera when desk.Loans.ContainsKey camera -> Error AlreadyRegistered
        | Register camera -> Ok [Registered camera]
        | Return (camera, person) -> giveBack camera person []
        | HandOver (camera, person, recipient) -> giveBack camera person [Lent (camera, recipient)]
        | Lend (camera, person) ->
            match loan camera with
            | None -> Error UnknownCamera
            | Some None -> Ok [Lent (camera, person)]
            | Some (Some other) -> Error (LentTo other)

    static member evolve desk event =
        let set camera loan = { Loans = Map.add camera loan desk.Loans }

        match event with
        | Registered camera -> set camera None
        | Returned camera -> set camera None
        | Lent (camera, person) -> set camera (Some person)
