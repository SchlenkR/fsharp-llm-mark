module Solution

open Given

/// Checks a condition. If it does not hold, the check fails with the given
/// problem at the empty path; otherwise it succeeds with unit.
let ensure (problem: 'problem) (condition: bool) : Check<unit, 'problem> =
    if condition then
        Ok ()
    else
        Error [ { Path = []; Problem = problem } ]

/// Puts `Field name` in front of the path of every issue in the check.
let field (name: string) (check: Check<'value, 'problem>) : Check<'value, 'problem> =
    match check with
    | Ok value ->
        Ok value
    | Error issues ->
        issues
        |> List.map (fun issue -> { Path = Field name :: issue.Path; Problem = issue.Problem })
        |> Error

/// Applies the check to every item of the list, in order, also after an item
/// has failed. Gives the list of all values, or the issues of all items in the
/// order of the items, with `Item index` in front of the path of an item's
/// issues. The first item has index 0.
let each (check: 'item -> Check<'value, 'problem>) (items: 'item list) : Check<'value list, 'problem> =
    let folder (valuesRev: 'value list, issuesRev: Issue<'problem> list) (index: int, item: 'item) =
        match check item with
        | Ok value ->
            (value :: valuesRev, issuesRev)
        | Error issues ->
            let itemIssues =
                issues
                |> List.map (fun issue -> { Path = Item index :: issue.Path; Problem = issue.Problem })

            (valuesRev, List.rev itemIssues @ issuesRev)

    let valuesRev, issuesRev =
        items
        |> List.indexed
        |> List.fold folder ([], [])

    match issuesRev with
    | [] ->
        Ok(List.rev valuesRev)
    | _ ->
        Error(List.rev issuesRev)

/// Builder for `Check<'value, 'problem>`.
///
/// Sequential steps (`let!`, `do!` following another one) depend on each other
/// and stop at the first failure. Independent steps (`let! ... and! ...`) all
/// run once, in the order in which they are written, also if an earlier one
/// fails; their issues are collected, left before right.
type ValidateBuilder() =

    member _.Return(value: 'value) : Check<'value, 'problem> =
        Ok value

    member _.ReturnFrom(check: Check<'value, 'problem>) : Check<'value, 'problem> =
        check

    member _.Bind(check: Check<'value, 'problem>, next: 'value -> Check<'result, 'problem>) : Check<'result, 'problem> =
        match check with
        | Ok value ->
            next value
        | Error issues ->
            Error issues

    member _.BindReturn(check: Check<'value, 'problem>, convert: 'value -> 'result) : Check<'result, 'problem> =
        match check with
        | Ok value ->
            Ok(convert value)
        | Error issues ->
            Error issues

    member _.MergeSources(left: Check<'left, 'problem>, right: Check<'right, 'problem>) : Check<'left * 'right, 'problem> =
        match left, right with
        | Ok leftValue, Ok rightValue ->
            Ok(leftValue, rightValue)
        | Error leftIssues, Ok _ ->
            Error leftIssues
        | Ok _, Error rightIssues ->
            Error rightIssues
        | Error leftIssues, Error rightIssues ->
            Error(leftIssues @ rightIssues)

    member _.Zero() : Check<unit, 'problem> =
        Ok ()

    member _.Delay(body: unit -> Check<'value, 'problem>) : unit -> Check<'value, 'problem> =
        body

    member _.Run(body: unit -> Check<'value, 'problem>) : Check<'value, 'problem> =
        body ()

    member _.Combine(first: Check<unit, 'problem>, rest: unit -> Check<'value, 'problem>) : Check<'value, 'problem> =
        match first with
        | Ok () ->
            rest ()
        | Error issues ->
            Error issues

/// The computation expression for checks.
let validate = ValidateBuilder()
