module Solution

open Given

/// Applies a checked function to a checked value and keeps the issues of both.
let private apply (convert: Check<'a -> 'b, 'problem>) (check: Check<'a, 'problem>) : Check<'b, 'problem> =
    match convert, check with
    | Ok convert, _ -> Result.map convert check
    | Error issues, Ok _ -> Error issues
    | Error first, Error second -> Error (first @ second)

type ValidateBuilder() =
    member _.Delay(create: unit -> Check<'a, 'problem>) = create
    member _.Run(create: unit -> Check<'a, 'problem>) = create ()
    member _.Return value : Check<'a, 'problem> = Ok value
    member _.ReturnFrom(check: Check<'a, 'problem>) = check
    member _.Bind(check: Check<'a, 'problem>, next: 'a -> Check<'b, 'problem>) = Result.bind next check
    member _.MergeSources(first: Check<'a, 'problem>, second: Check<'b, 'problem>) = apply (Result.map (fun a b -> a, b) first) second

let validate = ValidateBuilder()

let ensure problem condition : Check<unit, 'problem> =
    if condition then Ok () else Error [{ Path = []; Problem = problem }]

let private prefix part check =
    let extend issue = { issue with Path = part :: issue.Path }
    Result.mapError (List.map extend) check

let field name check = prefix (Field name) check

let each check items =
    let rec from index items =
        match items with
        | [] -> Ok []
        | item :: rest ->
            validate {
                let! value = prefix (Item index) (check item)
                and! values = from (index + 1) rest
                return value :: values
            }

    from 0 items
