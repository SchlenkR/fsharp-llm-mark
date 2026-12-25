module Solution

open Given

module private Rep =
    type Desk =
        { Registered: Camera list
          OnLoan: (Camera * Person) list }

type Desk = Rep.Desk

module Desk =
    let empty : Desk =
        { Registered = []
          OnLoan = [] }

    let private isRegistered (desk: Desk) (camera: Camera) : bool =
        desk.Registered |> List.exists (fun c -> c = camera)

    let private tryBorrower (desk: Desk) (camera: Camera) : Person option =
        desk.OnLoan
        |> List.tryPick (fun (c, p) -> if c = camera then Some p else None)

    let decide (command: Command) (desk: Desk) : Result<Event list, Rejection> =
        match command with
        | Register camera ->
            if isRegistered desk camera then
                Error AlreadyRegistered
            else
                Ok [ Registered camera ]
        | Lend (camera, person) ->
            if not (isRegistered desk camera) then
                Error UnknownCamera
            else
                match tryBorrower desk camera with
                | Some borrower -> Error (LentTo borrower)
                | None -> Ok [ Lent (camera, person) ]
        | Return (camera, person) ->
            if not (isRegistered desk camera) then
                Error UnknownCamera
            else
                match tryBorrower desk camera with
                | None -> Error NotLent
                | Some borrower ->
                    if borrower = person then
                        Ok [ Returned camera ]
                    else
                        Error (LentTo borrower)
        | HandOver (camera, fromPerson, toPerson) ->
            if not (isRegistered desk camera) then
                Error UnknownCamera
            else
                match tryBorrower desk camera with
                | None -> Error NotLent
                | Some borrower ->
                    if borrower = fromPerson then
                        Ok [ Returned camera; Lent (camera, toPerson) ]
                    else
                        Error (LentTo borrower)

    let evolve (desk: Desk) (event: Event) : Desk =
        match event with
        | Registered camera ->
            { desk with Registered = camera :: desk.Registered }
        | Lent (camera, person) ->
            { desk with OnLoan = (camera, person) :: desk.OnLoan }
        | Returned camera ->
            { desk with OnLoan = List.filter (fun (c, _) -> c <> camera) desk.OnLoan }
