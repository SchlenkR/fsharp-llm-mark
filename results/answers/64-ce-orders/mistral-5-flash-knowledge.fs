module Solution

open Given

type ValidateBuilder() =
    member _.Return(value) =
        Ok value

    member _.ReturnFrom(check) =
        check

    member _.Bind(check, continuation) =
        match check with
        | Ok value -> continuation value
        | Error issues -> Error issues

    member _.BindReturn(check, mapping) =
        match check with
        | Ok value -> Ok (mapping value)
        | Error issues -> Error issues

    member _.MergeSources(left, right) =
        match left, right with
        | Ok leftValue, Ok rightValue ->
            Ok (leftValue, rightValue)
        | Error leftIssues, Error rightIssues ->
            Error (leftIssues @ rightIssues)
        | Error leftIssues, Ok _ ->
            Error leftIssues
        | Ok _, Error rightIssues ->
            Error rightIssues

let validate = ValidateBuilder()

let ensure (problem: 'problem) (condition: bool) : Check<unit, 'problem> =
    if condition then
        Ok ()
    else
        Error [ { Path = []; Problem = problem } ]

let field (name: string) (check: Check<'value, 'problem>) : Check<'value, 'problem> =
    match check with
    | Ok value -> Ok value
    | Error issues ->
        let prefixedIssues =
            issues
            |> List.map (fun issue ->
                { issue with Path = (Field name :: issue.Path) })
        Error prefixedIssues

let each (checkItem: 'item -> Check<'value, 'problem>) (items: 'item list) : Check<'value list, 'problem> =
    let rec loop index remaining reversedValues reversedIssueGroups =
        match remaining with
        | [] ->
            match reversedIssueGroups with
            | [] -> Ok (List.rev reversedValues)
            | _ -> Error (reversedIssueGroups |> List.rev |> List.concat)
        | item :: rest ->
            match checkItem item with
            | Ok value ->
                loop (index + 1) rest (value :: reversedValues) reversedIssueGroups
            | Error issues ->
                let prefixedIssues =
                    issues
                    |> List.map (fun issue ->
                        { issue with Path = (Item index :: issue.Path) })
                loop (index + 1) rest reversedValues (prefixedIssues :: reversedIssueGroups)

    loop 0 items [] []
