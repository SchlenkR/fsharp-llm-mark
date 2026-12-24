module Solution

open Given

type Check<'a, 'problem> = Result<'a, Issue<'problem> list>

let ensure (problem: 'problem) (condition: bool) : Check<unit, 'problem> =
    if condition then
        Ok ()
    else
        Error [ { Path = []; Problem = problem } ]

let field (name: string) (check: Check<'a, 'problem>) : Check<'a, 'problem> =
    match check with
    | Ok value -> Ok value
    | Error issues ->
        issues
        |> List.map (fun issue -> { issue with Path = name :: issue.Path })
        |> Error

let each (check: 'item -> Check<'a, 'problem>) (items: 'item list) : Check<'a list, 'problem> =
    let rec loop index values issues remaining =
        match remaining with
        | [] ->
            if List.isEmpty issues then
                Ok (List.rev values)
            else
                Error (List.rev issues)
        | item :: rest ->
            match check item with
            | Ok value ->
                loop (index + 1) (value :: values) issues rest
            | Error itemIssues ->
                let indexed =
                    itemIssues
                    |> List.map (fun issue ->
                        { issue with Path = string index :: issue.Path })
                loop (index + 1) values (List.rev indexed @ issues) rest

    loop 0 [] [] items

type ValidateBuilder() =
    member _.Return(value: 'a) : Check<'a, 'problem> =
        Ok value

    member _.ReturnFrom(check: Check<'a, 'problem>) : Check<'a, 'problem> =
        check

    member _.Bind(check: Check<'a, 'problem>, next: 'a -> Check<'b, 'problem>) : Check<'b, 'problem> =
        match check with
        | Ok value -> next value
        | Error issues -> Error issues

    member _.BindReturn(check: Check<'a, 'problem>, mapping: 'a -> 'b) : Check<'b, 'problem> =
        match check with
        | Ok value -> Ok (mapping value)
        | Error issues -> Error issues

    member _.MergeSources(left: Check<'a, 'problem>, right: Check<'b, 'problem>) : Check<'a * 'b, 'problem> =
        match left, right with
        | Ok leftValue, Ok rightValue -> Ok (leftValue, rightValue)
        | Error issues, Ok _ -> Error issues
        | Ok _, Error issues -> Error issues
        | Error leftIssues, Error rightIssues -> Error (leftIssues @ rightIssues)

    member _.Zero() : Check<unit, 'problem> =
        Ok ()

    member _.Delay(body: unit -> Check<'a, 'problem>) =
        body

    member _.Run(body: unit -> Check<'a, 'problem>) : Check<'a, 'problem> =
        body ()

    member _.Combine(first: Check<unit, 'problem>, rest: unit -> Check<'a, 'problem>) : Check<'a, 'problem> =
        match first with
        | Ok () -> rest ()
        | Error issues -> Error issues

let validate = ValidateBuilder()
