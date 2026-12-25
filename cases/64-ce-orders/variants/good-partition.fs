module Solution

open Given

let private issuesOf (check: Check<'a, 'problem>) =
    match check with
    | Ok _ -> []
    | Error issues -> issues

let private locate part issues =
    issues |> List.map (fun issue -> { issue with Path = part :: issue.Path })

let ensure problem condition : Check<unit, 'problem> =
    match condition with
    | true -> Ok ()
    | false -> Error [{ Path = []; Problem = problem }]

let field name (check: Check<'a, 'problem>) : Check<'a, 'problem> =
    Result.mapError (locate (Field name)) check

let each (check: 'item -> Check<'a, 'problem>) (items: 'item list) : Check<'a list, 'problem> =
    let results = List.map check items

    match results |> List.mapi (fun index result -> locate (Item index) (issuesOf result)) |> List.concat with
    | [] -> Ok (results |> List.collect (Result.toList))
    | issues -> Error issues

type ValidateBuilder() =
    member _.Return(value: 'a) : Check<'a, 'problem> = Ok value
    member _.ReturnFrom(check: Check<'a, 'problem>) : Check<'a, 'problem> = check

    member _.Bind(check: Check<'a, 'problem>, next: 'a -> Check<'b, 'problem>) : Check<'b, 'problem> =
        match check with
        | Ok value -> next value
        | Error issues -> Error issues

    member _.BindReturn(check: Check<'a, 'problem>, convert: 'a -> 'b) : Check<'b, 'problem> = Result.map convert check

    member _.MergeSources(first: Check<'a, 'problem>, second: Check<'b, 'problem>) : Check<'a * 'b, 'problem> =
        match first, second with
        | Ok a, Ok b -> Ok (a, b)
        | _ -> Error (issuesOf first @ issuesOf second)

let validate = ValidateBuilder()
