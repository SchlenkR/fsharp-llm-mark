module Solution

open Given

/// The issues of a check, or nothing at all if the check succeeded.
let private issuesOf (check: Check<'value, 'problem>) : Issue<'problem> list =
    match check with
    | Error issues -> issues
    | Ok _ -> []

/// Builds a check out of independent parts, joined with and!, and dependent
/// parts, which run in order and stop at the first failure.
type ValidateBuilder() =

    /// Runs the rest of the block only if this check succeeded.
    member _.Bind(value: Check<'value, 'problem>, binder: 'value -> Check<'result, 'problem>) : Check<'result, 'problem> =
        match value with
        | Ok v -> binder v
        | Error issues -> Error issues

    /// Joins two independent checks; the issues of both are kept, in order.
    member _.MergeSources(first: Check<'a, 'problem>, second: Check<'b, 'problem>) : Check<'a * 'b, 'problem> =
        match first, second with
        | Ok a, Ok b -> Ok(a, b)
        | _ -> Error(List.concat [ issuesOf first; issuesOf second ])

    /// Joins three independent checks; the issues of all are kept, in order.
    member _.MergeSources3(first: Check<'a, 'problem>, second: Check<'b, 'problem>, third: Check<'c, 'problem>) : Check<'a * 'b * 'c, 'problem> =
        match first, second, third with
        | Ok a, Ok b, Ok c -> Ok(a, b, c)
        | _ -> Error(List.concat [ issuesOf first; issuesOf second; issuesOf third ])

    /// Joins four independent checks; the issues of all are kept, in order.
    /// Five or more branches reuse this method in a nested way, so any number works.
    member _.MergeSources4(first: Check<'a, 'problem>, second: Check<'b, 'problem>, third: Check<'c, 'problem>, fourth: Check<'d, 'problem>) : Check<'a * 'b * 'c * 'd, 'problem> =
        match first, second, third, fourth with
        | Ok a, Ok b, Ok c, Ok d -> Ok(a, b, c, d)
        | _ -> Error(List.concat [ issuesOf first; issuesOf second; issuesOf third; issuesOf fourth ])

    /// Finishes a group of joined checks with a return.
    member _.BindReturn(value: Check<'value, 'problem>, mapping: 'value -> 'result) : Check<'result, 'problem> =
        match value with
        | Ok v -> Ok(mapping v)
        | Error issues -> Error issues

    member _.Return(value: 'value) : Check<'value, 'problem> = Ok value

    member _.ReturnFrom(value: Check<'value, 'problem>) : Check<'value, 'problem> = value

    member _.Delay(body: unit -> Check<'value, 'problem>) : unit -> Check<'value, 'problem> = body

    member _.Run(body: unit -> Check<'value, 'problem>) : Check<'value, 'problem> = body ()

/// The computation expression for checks.
let validate = ValidateBuilder()

/// Fails with the given problem and an empty path if the condition does not
/// hold, and gives unit otherwise.
let ensure (problem: 'problem) (condition: bool) : Check<unit, 'problem> =
    if condition then
        Ok ()
    else
        Error [ { Path = []; Problem = problem } ]

/// Puts the field name in front of the path of every issue of the check.
let field (name: string) (check: Check<'value, 'problem>) : Check<'value, 'problem> =
    match check with
    | Ok value -> Ok value
    | Error issues ->
        Error(
            issues
            |> List.map (fun issue -> { issue with Path = Field name :: issue.Path })
        )

/// Applies the function to every item of the list, in order, also after an item
/// has failed. Gives the list of all values, or the issues of all items in the
/// order of the items, with the item index in front of the path of an item's issues.
let each (checkItem: 'item -> Check<'value, 'problem>) (items: 'item list) : Check<'value list, 'problem> =
    let rec loop
        (index: int)
        (remaining: 'item list)
        (valuesRev: 'value list)
        (issuesRev: Issue<'problem> list list)
        : Check<'value list, 'problem> =
        match remaining with
        | [] ->
            match issuesRev with
            | [] -> Ok(List.rev valuesRev)
            | _ -> Error(List.rev issuesRev |> List.concat)
        | item :: rest ->
            match checkItem item with
            | Ok value -> loop (index + 1) rest (value :: valuesRev) issuesRev
            | Error issues ->
                let shifted =
                    issues
                    |> List.map (fun issue -> { issue with Path = Item index :: issue.Path })

                loop (index + 1) rest valuesRev (shifted :: issuesRev)

    loop 0 items [] []
