module Solution

open Given

let private both first second =
    match first, second with
    | Ok a, Ok b -> Ok (a, b)
    | Error a, Error b -> Error (a @ b)
    | Error issues, Ok _
    | Ok _, Error issues -> Error issues

type ValidateBuilder() =
    member _.Return value : Result<'a, Issue<'problem> list> = Ok value
    member _.ReturnFrom(check: Result<'a, Issue<'problem> list>) = check
    member _.Zero() : Result<unit, Issue<'problem> list> = Ok ()
    member _.Delay(create: unit -> Result<'a, Issue<'problem> list>) = create
    member _.Run(create: unit -> Result<'a, Issue<'problem> list>) = create ()
    member _.Bind(check: Result<'a, Issue<'problem> list>, next: 'a -> Result<'b, Issue<'problem> list>) = Result.bind next check
    member _.Combine(first: Result<unit, Issue<'problem> list>, second: unit -> Result<'a, Issue<'problem> list>) = Result.bind second first
    member _.MergeSources(first: Result<'a, Issue<'problem> list>, second: Result<'b, Issue<'problem> list>) = both first second

let validate = ValidateBuilder()

let ensure problem condition =
    if condition then Ok () else Error [{ Path = []; Problem = problem }]

let field name check =
    check |> Result.mapError (List.map (fun issue -> { issue with Path = name :: issue.Path }))

let each check items =
    let results = items |> List.mapi (fun index item -> field (string index) (check item))
    List.foldBack (fun result rest -> both result rest |> Result.map List.Cons) results (Ok [])
