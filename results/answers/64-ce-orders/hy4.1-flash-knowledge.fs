module Solution

open Given

type ValidateBuilder() =
    member _.Bind<'Value, 'Next, 'Problem>(
        check: Check<'Value, 'Problem>,
        continuation: 'Value -> Check<'Next, 'Problem>) : Check<'Next, 'Problem> =
        match check with
        | Ok value -> continuation value
        | Error issues -> Error issues

    member _.Return<'Value, 'Problem>(value: 'Value) : Check<'Value, 'Problem> =
        Ok value

    member _.ReturnFrom<'Value, 'Problem>(check: Check<'Value, 'Problem>) : Check<'Value, 'Problem> =
        check

    member _.Map<'Input, 'Output, 'Problem>(
        mapper: 'Input -> 'Output,
        check: Check<'Input, 'Problem>) : Check<'Output, 'Problem> =
        match check with
        | Ok value -> Ok (mapper value)
        | Error issues -> Error issues

    member _.Map<'Input, 'Output, 'Problem>(
        check: Check<'Input, 'Problem>,
        mapper: 'Input -> 'Output) : Check<'Output, 'Problem> =
        match check with
        | Ok value -> Ok (mapper value)
        | Error issues -> Error issues

    member _.Apply<'Argument, 'Output, 'Problem>(
        functionCheck: Check<('Argument -> 'Output), 'Problem>,
        valueCheck: Check<'Argument, 'Problem>) : Check<'Output, 'Problem> =
        match functionCheck, valueCheck with
        | Ok apply, Ok value -> Ok (apply value)
        | Error functionIssues, Ok _ -> Error functionIssues
        | Ok _, Error valueIssues -> Error valueIssues
        | Error functionIssues, Error valueIssues -> Error (functionIssues @ valueIssues)

let validate = ValidateBuilder()

let ensure (problem: 'Problem) (condition: bool) : Check<unit, 'Problem> =
    if condition then
        Ok ()
    else
        Error [ { Path = []; Problem = problem } ]

let field (name: string) (check: Check<'Value, 'Problem>) : Check<'Value, 'Problem> =
    match check with
    | Ok value -> Ok value
    | Error issues ->
        Error (
            issues
            |> List.map (fun issue -> { issue with Path = Field name :: issue.Path })
        )

let each (checkItem: 'Item -> Check<'Value, 'Problem>) (items: 'Item list) : Check<'Value list, 'Problem> =
    let rec loop
        (index: int)
        (valuesRev: 'Value list)
        (errorsRev: Issue<'Problem> list list)
        (remaining: 'Item list)
        : Check<'Value list, 'Problem> =
        match remaining with
        | [] ->
            match List.rev errorsRev with
            | [] -> Ok (List.rev valuesRev)
            | errorGroups -> Error (List.concat errorGroups)
        | item :: rest ->
            match checkItem item with
            | Ok value -> loop (index + 1) (value :: valuesRev) errorsRev rest
            | Error issues ->
                let located =
                    issues
                    |> List.map (fun issue -> { issue with Path = Item index :: issue.Path })
                loop (index + 1) valuesRev (located :: errorsRev) rest

    loop 0 [] [] items
