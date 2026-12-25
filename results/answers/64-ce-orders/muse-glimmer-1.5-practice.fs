module Solution

open Given

let ensure (problem: 'problem) (condition: bool) : Check<unit, 'problem> =
    if condition then
        Ok ()
    else
        Error [{ Path = []; Problem = problem }]

let field (name: string) (check: Check<'value, 'problem>) : Check<'value, 'problem> =
    match check with
    | Ok value -> Ok value
    | Error issues ->
        Error
            (issues
             |> List.map (fun issue -> { issue with Path = Field name :: issue.Path }))

let each
    (f: 'item -> Check<'value, 'problem>)
    (items: 'item list)
    : Check<'value list, 'problem> =
    let rec loop
        (index: int)
        (remaining: 'item list)
        (valuesRev: 'value list)
        (issues: Issue<'problem> list)
        : Check<'value list, 'problem> =
        match remaining with
        | [] ->
            if List.isEmpty issues then
                Ok (List.rev valuesRev)
            else
                Error issues
        | item :: rest ->
            match f item with
            | Ok value -> loop (index + 1) rest (value :: valuesRev) issues
            | Error itemIssues ->
                let prefixed =
                    itemIssues
                    |> List.map (fun issue -> { issue with Path = Item index :: issue.Path })

                loop (index + 1) rest valuesRev (issues @ prefixed)

    loop 0 items [] []

type ValidateBuilder() =
    member _.Return(value: 'a) : Check<'a, 'problem> = Ok value

    member _.ReturnFrom(check: Check<'a, 'problem>) : Check<'a, 'problem> = check

    member _.Bind
        (check: Check<'a, 'problem>, next: 'a -> Check<'b, 'problem>)
        : Check<'b, 'problem> =
        match check with
        | Ok value -> next value
        | Error issues -> Error issues

    member _.BindReturn
        (check: Check<'a, 'problem>, convert: 'a -> 'b)
        : Check<'b, 'problem> =
        match check with
        | Ok value -> Ok (convert value)
        | Error issues -> Error issues

    member _.MergeSources
        (left: Check<'a, 'problem>, right: Check<'b, 'problem>)
        : Check<'a * 'b, 'problem> =
        match left, right with
        | Ok a, Ok b -> Ok (a, b)
        | Error issues, Ok _ -> Error issues
        | Ok _, Error issues -> Error issues
        | Error leftIssues, Error rightIssues -> Error (leftIssues @ rightIssues)

    member _.Delay(body: unit -> Check<'a, 'problem>) : unit -> Check<'a, 'problem> = body

    member _.Run(body: unit -> Check<'a, 'problem>) : Check<'a, 'problem> = body ()

    member _.Zero() : Check<unit, 'problem> = Ok ()

    member _.Combine
        (first: Check<'first, 'problem>, rest: unit -> Check<'a, 'problem>)
        : Check<'a, 'problem> =
        match first with
        | Ok _ -> rest ()
        | Error issues -> Error issues

    member _.For
        (items: seq<'a>, body: 'a -> Check<'body, 'problem>)
        : Check<unit, 'problem> =
        let mutable result: Check<unit, 'problem> = Ok ()
        let mutable failed = false

        for item in items do
            if not failed then
                match body item with
                | Ok _ -> ()
                | Error issues ->
                    result <- Error issues
                    failed <- true

        result

    member _.While
        (condition: unit -> bool, body: unit -> Check<'body, 'problem>)
        : Check<unit, 'problem> =
        let mutable result: Check<unit, 'problem> = Ok ()
        let mutable running = true

        while running do
            if not (condition ()) then
                running <- false
            else
                match body () with
                | Ok _ -> ()
                | Error issues ->
                    result <- Error issues
                    running <- false

        result

    member _.TryWith
        (body: unit -> Check<'a, 'problem>, handler: exn -> Check<'a, 'problem>)
        : Check<'a, 'problem> =
        try
            body ()
        with error ->
            handler error

    member _.TryFinally
        (body: unit -> Check<'a, 'problem>, cleanup: unit -> unit)
        : Check<'a, 'problem> =
        try
            body ()
        finally
            cleanup ()

    member _.Using
        (resource: 'r, body: 'r -> Check<'a, 'problem>)
        : Check<'a, 'problem> when 'r :> System.IDisposable =
        try
            body resource
        finally
            if not (isNull (resource :> System.IDisposable)) then
                (resource :> System.IDisposable).Dispose()

let validate = ValidateBuilder()
