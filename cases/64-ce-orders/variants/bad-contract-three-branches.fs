module Solution

open Given

type ValidateBuilder() =
    member _.Return value : Check<'a, 'problem> = Ok value
    member _.ReturnFrom(check: Check<'a, 'problem>) = check
    member _.Bind(check: Check<'a, 'problem>, next: 'a -> Check<'b, 'problem>) = Result.bind next check

    member _.Bind3(first: Check<'a, 'problem>, second: Check<'b, 'problem>, third: Check<'c, 'problem>, next: 'a * 'b * 'c -> Check<'d, 'problem>) : Check<'d, 'problem> =
        match first, second, third with
        | Ok a, Ok b, Ok c -> next (a, b, c)
        | _ -> [Result.map ignore first; Result.map ignore second; Result.map ignore third] |> List.collect (function Ok _ -> [] | Error issues -> issues) |> Error

    member _.Bind2(first: Check<'a, 'problem>, second: Check<'b, 'problem>, next: 'a * 'b -> Check<'c, 'problem>) : Check<'c, 'problem> =
        match first, second with
        | Ok a, Ok b -> next (a, b)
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
