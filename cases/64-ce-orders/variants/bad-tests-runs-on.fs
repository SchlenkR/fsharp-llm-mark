module Solution

open Given

type ValidateBuilder() =
    member _.Return value : Check<'a, 'problem> = Ok value
    member _.ReturnFrom(check: Check<'a, 'problem>) = check
    member _.Bind(check: Check<'a, 'problem>, next: 'a -> Check<'b, 'problem>) =
        match check with
        | Ok value -> next value
        | Error issues ->
            match next Unchecked.defaultof<'a> with
            | Ok _ -> Error issues
            | Error more -> Error (issues @ more)

    member _.MergeSources(first: Check<'a, 'problem>, second: Check<'b, 'problem>) : Check<'a * 'b, 'problem> =
        match first, second with
        | Ok a, Ok b -> Ok (a, b)
        | Error a, Error b -> Error (a @ b)
        | Error issues, Ok _
        | Ok _, Error issues -> Error issues

let validate = ValidateBuilder()

let ensure problem condition : Check<unit, 'problem> =
    if condition then Ok () else Error [{ Path = []; Problem = problem }]

let private under part (check: Check<'a, 'problem>) : Check<'a, 'problem> =
    check |> Result.mapError (List.map (fun issue -> { issue with Path = part :: issue.Path }))

let field name check = under (Field name) check

let each check items =
    let results = items |> List.mapi (fun index item -> under (Item index) (check item))

    let prepend result rest =
        validate {
            let! value = result
            and! values = rest
            return value :: values
        }

    List.foldBack prepend results (Ok [])
