module Solution

open Given

type ValidateBuilder() =
    member _.Return value : Check<'a, 'problem> = Ok value
    member _.ReturnFrom(check: Check<'a, 'problem>) = check
    member _.Bind(check: Check<'a, 'problem>, next: 'a -> Check<'b, 'problem>) = Result.bind next check

let validate = ValidateBuilder()

let ensure problem condition : Check<unit, 'problem> =
    if condition then Ok () else Error [{ Path = []; Problem = problem }]

let private under part (check: Check<'a, 'problem>) : Check<'a, 'problem> =
    check |> Result.mapError (List.map (fun issue -> { issue with Path = part :: issue.Path }))

let field name check = under (Field name) check

let each check items =
    let results = items |> List.mapi (fun index item -> under (Item index) (check item))

    let prepend (result: Check<'a, 'problem>) (rest: Check<'a list, 'problem>) =
        match result, rest with
        | Ok value, Ok values -> Ok (value :: values)
        | Error a, Error b -> Error (a @ b)
        | Error issues, Ok _
        | Ok _, Error issues -> Error issues

    List.foldBack prepend results (Ok [])
