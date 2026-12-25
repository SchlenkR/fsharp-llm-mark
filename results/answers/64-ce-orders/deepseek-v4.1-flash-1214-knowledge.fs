module Solution

open Given

type ValidateBuilder() =
    member _.Bind(check: Check<'a, 'p>, continuation: 'a -> Check<'b, 'p>) : Check<'b, 'p> =
        match check with
        | Ok value -> continuation value
        | Error issues -> Error issues

    member _.Return(value: 'a) : Check<'a, 'p> =
        Ok value

    member _.ReturnFrom(check: Check<'a, 'p>) : Check<'a, 'p> =
        check

    member _.MergeSources(check1: Check<'a, 'p>, check2: Check<'b, 'p>) : Check<'a * 'b, 'p> =
        match check1, check2 with
        | Ok value1, Ok value2 -> Ok (value1, value2)
        | Error issues1, Ok _ -> Error issues1
        | Ok _, Error issues2 -> Error issues2
        | Error issues1, Error issues2 -> Error (issues1 @ issues2)

let validate = ValidateBuilder()

let ensure (problem: 'p) (condition: bool) : Check<unit, 'p> =
    if condition then
        Ok ()
    else
        Error [{ Path = []; Problem = problem }]

let field (name: string) (check: Check<'a, 'p>) : Check<'a, 'p> =
    match check with
    | Ok value -> Ok value
    | Error issues ->
        Error (issues |> List.map (fun issue -> { issue with Path = Field name :: issue.Path }))

let each (f: 'a -> Check<'b, 'p>) (items: 'a list) : Check<'b list, 'p> =
    let rec loop (index: int) (values: 'b list) (issues: Issue<'p> list) (failed: bool) (remaining: 'a list) : Check<'b list, 'p> =
        match remaining with
        | [] ->
            if failed then
                Error (List.rev issues)
            else
                Ok (List.rev values)
        | item :: rest ->
            match f item with
            | Ok value ->
                loop (index + 1) (value :: values) issues failed rest
            | Error itemIssues ->
                let prefixed =
                    itemIssues
                    |> List.map (fun issue -> { issue with Path = Item index :: issue.Path })
                let issues' = (List.rev prefixed) @ issues
                loop (index + 1) values issues' true rest
    loop 0 [] [] false items
