module Solution

open Given

/// Fails with `problem` and an empty path when `condition` is false.
/// Otherwise it gives unit.
let ensure (problem: 'problem) (condition: bool) : Check<unit, 'problem> =
    if condition then
        Ok ()
    else
        Error [ { Path = []; Problem = problem } ]

/// Puts `Field name` in front of the path of every issue of `check`.
let field (name: string) (check: Check<'value, 'problem>) : Check<'value, 'problem> =
    match check with
    | Ok _ -> check
    | Error issues ->
        Error (List.map (fun issue -> { issue with Path = Field name :: issue.Path }) issues)

/// Applies `check` to every item, in order, also after an item has failed.
/// It gives the list of all values, or the issues of all items in the order of the items,
/// with `Item index` in front of the path of an item's issues. The first item has index 0.
let each (check: 'item -> Check<'value, 'problem>) (items: 'item list) : Check<'value list, 'problem> =
    let values = ResizeArray<'value>()
    let issues = ResizeArray<Issue<'problem>>()

    items
    |> List.iteri (fun index item ->
        match check item with
        | Ok value -> values.Add value
        | Error itemIssues ->
            itemIssues
            |> List.iter (fun issue -> issues.Add { issue with Path = Item index :: issue.Path }))

    if issues.Count = 0 then
        Ok (List.ofSeq values)
    else
        Error (List.ofSeq issues)

/// The builder behind the `validate` computation expression.
type ValidateBuilder() =
    /// `return value`
    member _.Return(value: 'value) : Check<'value, 'problem> = Ok value

    /// `return! check`
    member _.ReturnFrom(check: Check<'value, 'problem>) : Check<'value, 'problem> = check

    /// An empty branch of a block.
    member _.Zero() : Check<unit, 'problem> = Ok ()

    /// `let!` and `do!`. A step that depends on the one before it, so after a failure
    /// the rest of the block does not run.
    member _.Bind(check: Check<'value, 'problem>, next: 'value -> Check<'other, 'problem>) : Check<'other, 'problem> =
        match check with
        | Ok value -> next value
        | Error issues -> Error issues

    /// `let! ... return`. The same as `Bind` followed by `Return`.
    member _.BindReturn(check: Check<'value, 'problem>, convert: 'value -> 'other) : Check<'other, 'problem> =
        match check with
        | Ok value -> Ok (convert value)
        | Error issues -> Error issues

    /// `and!`. Independent checks: both run once, in the order in which they are written,
    /// also when the left one fails. Their issues are joined, left before right.
    member _.MergeSources(left: Check<'left, 'problem>, right: Check<'right, 'problem>) : Check<'left * 'right, 'problem> =
        match left, right with
        | Ok leftValue, Ok rightValue -> Ok (leftValue, rightValue)
        | Error issues, Ok _ -> Error issues
        | Ok _, Error issues -> Error issues
        | Error leftIssues, Error rightIssues -> Error (leftIssues @ rightIssues)

/// The computation expression for checks with nested parts.
let validate = ValidateBuilder()
