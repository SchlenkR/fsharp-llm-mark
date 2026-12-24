module Solution

open Given

let ensure (problem: 'problem) (condition: bool) : Result<unit, Issue<'problem> list> =
    if condition then
        Ok ()
    else
        Error [ { Path = []; Problem = problem } ]

let field (name: string) (check: Result<'a, Issue<'problem> list>) : Result<'a, Issue<'problem> list> =
    match check with
    | Ok value -> Ok value
    | Error issues ->
        Error [ for issue in issues -> { issue with Path = name :: issue.Path } ]

let each (checkItem: 'input -> Result<'output, Issue<'problem> list>) (items: 'input list) : Result<'output list, Issue<'problem> list> =
    let values = ResizeArray<'output>()
    let issues = ResizeArray<Issue<'problem>>()
    let mutable hasError = false

    items
    |> List.iteri (fun index item ->
        match checkItem item with
        | Ok value -> values.Add value
        | Error itemIssues ->
            hasError <- true
            for issue in itemIssues do
                issues.Add({ issue with Path = string index :: issue.Path }))

    if hasError then
        Error (List.ofSeq issues)
    else
        Ok (List.ofSeq values)

let private failures (check: Result<'a, Issue<'problem> list>) : Issue<'problem> list =
    match check with
    | Ok _ -> []
    | Error issues -> issues

let private collectIssues (groups: Issue<'problem> list list) : Issue<'problem> list =
    List.collect id groups

type ValidateBuilder() =
    member _.Return<'a, 'problem>(value: 'a) : Result<'a, Issue<'problem> list> =
        Ok value

    member _.ReturnFrom<'a, 'problem>(check: Result<'a, Issue<'problem> list>) : Result<'a, Issue<'problem> list> =
        check

    member _.Zero<'problem>() : Result<unit, Issue<'problem> list> =
        Ok ()

    member _.Delay<'a, 'problem>(f: unit -> Result<'a, Issue<'problem> list>) : unit -> Result<'a, Issue<'problem> list> =
        f

    member _.Run<'a, 'problem>(f: unit -> Result<'a, Issue<'problem> list>) : Result<'a, Issue<'problem> list> =
        f ()

    member _.Combine<'a, 'problem>(
        first: Result<unit, Issue<'problem> list>,
        second: unit -> Result<'a, Issue<'problem> list>
    ) : Result<'a, Issue<'problem> list> =
        match first with
        | Ok () -> second ()
        | Error issues -> Error issues

    member _.Combine<'a, 'problem>(
        first: Result<unit, Issue<'problem> list>,
        second: Result<'a, Issue<'problem> list>
    ) : Result<'a, Issue<'problem> list> =
        match first with
        | Ok () -> second
        | Error issues -> Error issues

    member _.Combine<'a, 'problem>(
        first: unit -> Result<unit, Issue<'problem> list>,
        second: unit -> Result<'a, Issue<'problem> list>
    ) : Result<'a, Issue<'problem> list> =
        match first () with
        | Ok () -> second ()
        | Error issues -> Error issues

    member _.Combine<'a, 'problem>(
        first: unit -> Result<unit, Issue<'problem> list>,
        second: Result<'a, Issue<'problem> list>
    ) : Result<'a, Issue<'problem> list> =
        match first () with
        | Ok () -> second
        | Error issues -> Error issues

    member _.Bind<'a, 'b, 'problem>(
        check: Result<'a, Issue<'problem> list>,
        next: 'a -> Result<'b, Issue<'problem> list>
    ) : Result<'b, Issue<'problem> list> =
        match check with
        | Ok value -> next value
        | Error issues -> Error issues

    member _.Bind<'a1, 'a2, 'r, 'problem>(
        check1: Result<'a1, Issue<'problem> list>,
        check2: Result<'a2, Issue<'problem> list>,
        next: 'a1 * 'a2 -> Result<'r, Issue<'problem> list>
    ) : Result<'r, Issue<'problem> list> =
        match check1, check2 with
        | Ok x1, Ok x2 -> next (x1, x2)
        | _ -> Error (collectIssues [ failures check1; failures check2 ])

    member _.Bind<'a1, 'a2, 'a3, 'r, 'problem>(
        check1: Result<'a1, Issue<'problem> list>,
        check2: Result<'a2, Issue<'problem> list>,
        check3: Result<'a3, Issue<'problem> list>,
        next: 'a1 * 'a2 * 'a3 -> Result<'r, Issue<'problem> list>
    ) : Result<'r, Issue<'problem> list> =
        match check1, check2, check3 with
        | Ok x1, Ok x2, Ok x3 -> next (x1, x2, x3)
        | _ -> Error (collectIssues [ failures check1; failures check2; failures check3 ])

    member _.Bind<'a1, 'a2, 'a3, 'a4, 'r, 'problem>(
        check1: Result<'a1, Issue<'problem> list>,
        check2: Result<'a2, Issue<'problem> list>,
        check3: Result<'a3, Issue<'problem> list>,
        check4: Result<'a4, Issue<'problem> list>,
        next: 'a1 * 'a2 * 'a3 * 'a4 -> Result<'r, Issue<'problem> list>
    ) : Result<'r, Issue<'problem> list> =
        match check1, check2, check3, check4 with
        | Ok x1, Ok x2, Ok x3, Ok x4 -> next (x1, x2, x3, x4)
        | _ -> Error (collectIssues [ failures check1; failures check2; failures check3; failures check4 ])

    member _.Bind<'a1, 'a2, 'a3, 'a4, 'a5, 'r, 'problem>(
        check1: Result<'a1, Issue<'problem> list>,
        check2: Result<'a2, Issue<'problem> list>,
        check3: Result<'a3, Issue<'problem> list>,
        check4: Result<'a4, Issue<'problem> list>,
        check5: Result<'a5, Issue<'problem> list>,
        next: 'a1 * 'a2 * 'a3 * 'a4 * 'a5 -> Result<'r, Issue<'problem> list>
    ) : Result<'r, Issue<'problem> list> =
        match check1, check2, check3, check4, check5 with
        | Ok x1, Ok x2, Ok x3, Ok x4, Ok x5 -> next (x1, x2, x3, x4, x5)
        | _ -> Error (collectIssues [ failures check1; failures check2; failures check3; failures check4; failures check5 ])

    member _.Bind<'a1, 'a2, 'a3, 'a4, 'a5, 'a6, 'r, 'problem>(
        check1: Result<'a1, Issue<'problem> list>,
        check2: Result<'a2, Issue<'problem> list>,
        check3: Result<'a3, Issue<'problem> list>,
        check4: Result<'a4, Issue<'problem> list>,
        check5: Result<'a5, Issue<'problem> list>,
        check6: Result<'a6, Issue<'problem> list>,
        next: 'a1 * 'a2 * 'a3 * 'a4 * 'a5 * 'a6 -> Result<'r, Issue<'problem> list>
    ) : Result<'r, Issue<'problem> list> =
        match check1, check2, check3, check4, check5, check6 with
        | Ok x1, Ok x2, Ok x3, Ok x4, Ok x5, Ok x6 -> next (x1, x2, x3, x4, x5, x6)
        | _ ->
            Error (collectIssues [
                failures check1;
                failures check2;
                failures check3;
                failures check4;
                failures check5;
                failures check6
            ])

    member _.Bind<'a1, 'a2, 'a3, 'a4, 'a5, 'a6, 'a7, 'r, 'problem>(
        check1: Result<'a1, Issue<'problem> list>,
        check2: Result<'a2, Issue<'problem> list>,
        check3: Result<'a3, Issue<'problem> list>,
        check4: Result<'a4, Issue<'problem> list>,
        check5: Result<'a5, Issue<'problem> list>,
        check6: Result<'a6, Issue<'problem> list>,
        check7: Result<'a7, Issue<'problem> list>,
        next: 'a1 * 'a2 * 'a3 * 'a4 * 'a5 * 'a6 * 'a7 -> Result<'r, Issue<'problem> list>
    ) : Result<'r, Issue<'problem> list> =
        match check1, check2, check3, check4, check5, check6, check7 with
        | Ok x1, Ok x2, Ok x3, Ok x4, Ok x5, Ok x6, Ok x7 -> next (x1, x2, x3, x4, x5, x6, x7)
        | _ ->
            Error (collectIssues [
                failures check1;
                failures check2;
                failures check3;
                failures check4;
                failures check5;
                failures check6;
                failures check7
            ])

    member _.Bind<'a1, 'a2, 'a3, 'a4, 'a5, 'a6, 'a7, 'a8, 'r, 'problem>(
        check1: Result<'a1, Issue<'problem> list>,
        check2: Result<'a2, Issue<'problem> list>,
        check3: Result<'a3, Issue<'problem> list>,
        check4: Result<'a4, Issue<'problem> list>,
        check5: Result<'a5, Issue<'problem> list>,
        check6: Result<'a6, Issue<'problem> list>,
        check7: Result<'a7, Issue<'problem> list>,
        check8: Result<'a8, Issue<'problem> list>,
        next: 'a1 * 'a2 * 'a3 * 'a4 * 'a5 * 'a6 * 'a7 * 'a8 -> Result<'r, Issue<'problem> list>
    ) : Result<'r, Issue<'problem> list> =
        match check1, check2, check3, check4, check5, check6, check7, check8 with
        | Ok x1, Ok x2, Ok x3, Ok x4, Ok x5, Ok x6, Ok x7, Ok x8 -> next (x1, x2, x3, x4, x5, x6, x7, x8)
        | _ ->
            Error (collectIssues [
                failures check1;
                failures check2;
                failures check3;
                failures check4;
                failures check5;
                failures check6;
                failures check7;
                failures check8
            ])

    member _.Bind<'a1, 'a2, 'a3, 'a4, 'a5, 'a6, 'a7, 'a8, 'a9, 'r, 'problem>(
        check1: Result<'a1, Issue<'problem> list>,
        check2: Result<'a2, Issue<'problem> list>,
        check3: Result<'a3, Issue<'problem> list>,
        check4: Result<'a4, Issue<'problem> list>,
        check5: Result<'a5, Issue<'problem> list>,
        check6: Result<'a6, Issue<'problem> list>,
        check7: Result<'a7, Issue<'problem> list>,
        check8: Result<'a8, Issue<'problem> list>,
        check9: Result<'a9, Issue<'problem> list>,
        next: 'a1 * 'a2 * 'a3 * 'a4 * 'a5 * 'a6 * 'a7 * 'a8 * 'a9 -> Result<'r, Issue<'problem> list>
    ) : Result<'r, Issue<'problem> list> =
        match check1, check2, check3, check4, check5, check6, check7, check8, check9 with
        | Ok x1, Ok x2, Ok x3, Ok x4, Ok x5, Ok x6, Ok x7, Ok x8, Ok x9 -> next (x1, x2, x3, x4, x5, x6, x7, x8, x9)
        | _ ->
            Error (collectIssues [
                failures check1;
                failures check2;
                failures check3;
                failures check4;
                failures check5;
                failures check6;
                failures check7;
                failures check8;
                failures check9
            ])

    member _.Bind<'a1, 'a2, 'a3, 'a4, 'a5, 'a6, 'a7, 'a8, 'a9, 'a10, 'r, 'problem>(
        check1: Result<'a1, Issue<'problem> list>,
        check2: Result<'a2, Issue<'problem> list>,
        check3: Result<'a3, Issue<'problem> list>,
        check4: Result<'a4, Issue<'problem> list>,
        check5: Result<'a5, Issue<'problem> list>,
        check6: Result<'a6, Issue<'problem> list>,
        check7: Result<'a7, Issue<'problem> list>,
        check8: Result<'a8, Issue<'problem> list>,
        check9: Result<'a9, Issue<'problem> list>,
        check10: Result<'a10, Issue<'problem> list>,
        next: 'a1 * 'a2 * 'a3 * 'a4 * 'a5 * 'a6 * 'a7 * 'a8 * 'a9 * 'a10 -> Result<'r, Issue<'problem> list>
    ) : Result<'r, Issue<'problem> list> =
        match check1, check2, check3, check4, check5, check6, check7, check8, check9, check10 with
        | Ok x1, Ok x2, Ok x3, Ok x4, Ok x5, Ok x6, Ok x7, Ok x8, Ok x9, Ok x10 -> next (x1, x2, x3, x4, x5, x6, x7, x8, x9, x10)
        | _ ->
            Error (collectIssues [
                failures check1;
                failures check2;
                failures check3;
                failures check4;
                failures check5;
                failures check6;
                failures check7;
                failures check8;
                failures check9;
                failures check10
            ])

    member _.Bind<'a1, 'a2, 'a3, 'a4, 'a5, 'a6, 'a7, 'a8, 'a9, 'a10, 'a11, 'r, 'problem>(
        check1: Result<'a1, Issue<'problem> list>,
        check2: Result<'a2, Issue<'problem> list>,
        check3: Result<'a3, Issue<'problem> list>,
        check4: Result<'a4, Issue<'problem> list>,
        check5: Result<'a5, Issue<'problem> list>,
        check6: Result<'a6, Issue<'problem> list>,
        check7: Result<'a7, Issue<'problem> list>,
        check8: Result<'a8, Issue<'problem> list>,
        check9: Result<'a9, Issue<'problem> list>,
        check10: Result<'a10, Issue<'problem> list>,
        check11: Result<'a11, Issue<'problem> list>,
        next: 'a1 * 'a2 * 'a3 * 'a4 * 'a5 * 'a6 * 'a7 * 'a8 * 'a9 * 'a10 * 'a11 -> Result<'r, Issue<'problem> list>
    ) : Result<'r, Issue<'problem> list> =
        match check1, check2, check3, check4, check5, check6, check7, check8, check9, check10, check11 with
        | Ok x1, Ok x2, Ok x3, Ok x4, Ok x5, Ok x6, Ok x7, Ok x8, Ok x9, Ok x10, Ok x11 -> next (x1, x2, x3, x4, x5, x6, x7, x8, x9, x10, x11)
        | _ ->
            Error (collectIssues [
                failures check1;
                failures check2;
                failures check3;
                failures check4;
                failures check5;
                failures check6;
                failures check7;
                failures check8;
                failures check9;
                failures check10;
                failures check11
            ])

    member _.Bind<'a1, 'a2, 'a3, 'a4, 'a5, 'a6, 'a7, 'a8, 'a9, 'a10, 'a11, 'a12, 'r, 'problem>(
        check1: Result<'a1, Issue<'problem> list>,
        check2: Result<'a2, Issue<'problem> list>,
        check3: Result<'a3, Issue<'problem> list>,
        check4: Result<'a4, Issue<'problem> list>,
        check5: Result<'a5, Issue<'problem> list>,
        check6: Result<'a6, Issue<'problem> list>,
        check7: Result<'a7, Issue<'problem> list>,
        check8: Result<'a8, Issue<'problem> list>,
        check9: Result<'a9, Issue<'problem> list>,
        check10: Result<'a10, Issue<'problem> list>,
        check11: Result<'a11, Issue<'problem> list>,
        check12: Result<'a12, Issue<'problem> list>,
        next: 'a1 * 'a2 * 'a3 * 'a4 * 'a5 * 'a6 * 'a7 * 'a8 * 'a9 * 'a10 * 'a11 * 'a12 -> Result<'r, Issue<'problem> list>
    ) : Result<'r, Issue<'problem> list> =
        match check1, check2, check3, check4, check5, check6, check7, check8, check9, check10, check11, check12 with
        | Ok x1, Ok x2, Ok x3, Ok x4, Ok x5, Ok x6, Ok x7, Ok x8, Ok x9, Ok x10, Ok x11, Ok x12 -> next (x1, x2, x3, x4, x5, x6, x7, x8, x9, x10, x11, x12)
        | _ ->
            Error (collectIssues [
                failures check1;
                failures check2;
                failures check3;
                failures check4;
                failures check5;
                failures check6;
                failures check7;
                failures check8;
                failures check9;
                failures check10;
                failures check11;
                failures check12
            ])

    member _.Bind<'a1, 'a2, 'a3, 'a4, 'a5, 'a6, 'a7, 'a8, 'a9, 'a10, 'a11, 'a12, 'a13, 'r, 'problem>(
        check1: Result<'a1, Issue<'problem> list>,
        check2: Result<'a2, Issue<'problem> list>,
        check3: Result<'a3, Issue<'problem> list>,
        check4: Result<'a4, Issue<'problem> list>,
        check5: Result<'a5, Issue<'problem> list>,
        check6: Result<'a6, Issue<'problem> list>,
        check7: Result<'a7, Issue<'problem> list>,
        check8: Result<'a8, Issue<'problem> list>,
        check9: Result<'a9, Issue<'problem> list>,
        check10: Result<'a10, Issue<'problem> list>,
        check11: Result<'a11, Issue<'problem> list>,
        check12: Result<'a12, Issue<'problem> list>,
        check13: Result<'a13, Issue<'problem> list>,
        next: 'a1 * 'a2 * 'a3 * 'a4 * 'a5 * 'a6 * 'a7 * 'a8 * 'a9 * 'a10 * 'a11 * 'a12 * 'a13 -> Result<'r, Issue<'problem> list>
    ) : Result<'r, Issue<'problem> list> =
        match check1, check2, check3, check4, check5, check6, check7, check8, check9, check10, check11, check12, check13 with
        | Ok x1, Ok x2, Ok x3, Ok x4, Ok x5, Ok x6, Ok x7, Ok x8, Ok x9, Ok x10, Ok x11, Ok x12, Ok x13 -> next (x1, x2, x3, x4, x5, x6, x7, x8, x9, x10, x11, x12, x13)
        | _ ->
            Error (collectIssues [
                failures check1;
                failures check2;
                failures check3;
                failures check4;
                failures check5;
                failures check6;
                failures check7;
                failures check8;
                failures check9;
                failures check10;
                failures check11;
                failures check12;
                failures check13
            ])

    member _.Bind<'a1, 'a2, 'a3, 'a4, 'a5, 'a6, 'a7, 'a8, 'a9, 'a10, 'a11, 'a12, 'a13, 'a14, 'r, 'problem>(
        check1: Result<'a1, Issue<'problem> list>,
        check2: Result<'a2, Issue<'problem> list>,
        check3: Result<'a3, Issue<'problem> list>,
        check4: Result<'a4, Issue<'problem> list>,
        check5: Result<'a5, Issue<'problem> list>,
        check6: Result<'a6, Issue<'problem> list>,
        check7: Result<'a7, Issue<'problem> list>,
        check8: Result<'a8, Issue<'problem> list>,
        check9: Result<'a9, Issue<'problem> list>,
        check10: Result<'a10, Issue<'problem> list>,
        check11: Result<'a11, Issue<'problem> list>,
        check12: Result<'a12, Issue<'problem> list>,
        check13: Result<'a13, Issue<'problem> list>,
        check14: Result<'a14, Issue<'problem> list>,
        next: 'a1 * 'a2 * 'a3 * 'a4 * 'a5 * 'a6 * 'a7 * 'a8 * 'a9 * 'a10 * 'a11 * 'a12 * 'a13 * 'a14 -> Result<'r, Issue<'problem> list>
    ) : Result<'r, Issue<'problem> list> =
        match check1, check2, check3, check4, check5, check6, check7, check8, check9, check10, check11, check12, check13, check14 with
        | Ok x1, Ok x2, Ok x3, Ok x4, Ok x5, Ok x6, Ok x7, Ok x8, Ok x9, Ok x10, Ok x11, Ok x12, Ok x13, Ok x14 -> next (x1, x2, x3, x4, x5, x6, x7, x8, x9, x10, x11, x12, x13, x14)
        | _ ->
            Error (collectIssues [
                failures check1;
                failures check2;
                failures check3;
                failures check4;
                failures check5;
                failures check6;
                failures check7;
                failures check8;
                failures check9;
                failures check10;
                failures check11;
                failures check12;
                failures check13;
                failures check14
            ])

    member _.Bind<'a1, 'a2, 'a3, 'a4, 'a5, 'a6, 'a7, 'a8, 'a9, 'a10, 'a11, 'a12, 'a13, 'a14, 'a15, 'r, 'problem>(
        check1: Result<'a1, Issue<'problem> list>,
        check2: Result<'a2, Issue<'problem> list>,
        check3: Result<'a3, Issue<'problem> list>,
        check4: Result<'a4, Issue<'problem> list>,
        check5: Result<'a5, Issue<'problem> list>,
        check6: Result<'a6, Issue<'problem> list>,
        check7: Result<'a7, Issue<'problem> list>,
        check8: Result<'a8, Issue<'problem> list>,
        check9: Result<'a9, Issue<'problem> list>,
        check10: Result<'a10, Issue<'problem> list>,
        check11: Result<'a11, Issue<'problem> list>,
        check12: Result<'a12, Issue<'problem> list>,
        check13: Result<'a13, Issue<'problem> list>,
        check14: Result<'a14, Issue<'problem> list>,
        check15: Result<'a15, Issue<'problem> list>,
        next: 'a1 * 'a2 * 'a3 * 'a4 * 'a5 * 'a6 * 'a7 * 'a8 * 'a9 * 'a10 * 'a11 * 'a12 * 'a13 * 'a14 * 'a15 -> Result<'r, Issue<'problem> list>
    ) : Result<'r, Issue<'problem> list> =
        match check1, check2, check3, check4, check5, check6, check7, check8, check9, check10, check11, check12, check13, check14, check15 with
        | Ok x1, Ok x2, Ok x3, Ok x4, Ok x5, Ok x6, Ok x7, Ok x8, Ok x9, Ok x10, Ok x11, Ok x12, Ok x13, Ok x14, Ok x15 -> next (x1, x2, x3, x4, x5, x6, x7, x8, x9, x10, x11, x12, x13, x14, x15)
        | _ ->
            Error (collectIssues [
                failures check1;
                failures check2;
                failures check3;
                failures check4;
                failures check5;
                failures check6;
                failures check7;
                failures check8;
                failures check9;
                failures check10;
                failures check11;
                failures check12;
                failures check13;
                failures check14;
                failures check15
            ])

    member _.Bind<'a1, 'a2, 'a3, 'a4, 'a5, 'a6, 'a7, 'a8, 'a9, 'a10, 'a11, 'a12, 'a13, 'a14, 'a15, 'a16, 'r, 'problem>(
        check1: Result<'a1, Issue<'problem> list>,
        check2: Result<'a2, Issue<'problem> list>,
        check3: Result<'a3, Issue<'problem> list>,
        check4: Result<'a4, Issue<'problem> list>,
        check5: Result<'a5, Issue<'problem> list>,
        check6: Result<'a6, Issue<'problem> list>,
        check7: Result<'a7, Issue<'problem> list>,
        check8: Result<'a8, Issue<'problem> list>,
        check9: Result<'a9, Issue<'problem> list>,
        check10: Result<'a10, Issue<'problem> list>,
        check11: Result<'a11, Issue<'problem> list>,
        check12: Result<'a12, Issue<'problem> list>,
        check13: Result<'a13, Issue<'problem> list>,
        check14: Result<'a14, Issue<'problem> list>,
        check15: Result<'a15, Issue<'problem> list>,
        check16: Result<'a16, Issue<'problem> list>,
        next: 'a1 * 'a2 * 'a3 * 'a4 * 'a5 * 'a6 * 'a7 * 'a8 * 'a9 * 'a10 * 'a11 * 'a12 * 'a13 * 'a14 * 'a15 * 'a16 -> Result<'r, Issue<'problem> list>
    ) : Result<'r, Issue<'problem> list> =
        match check1, check2, check3, check4, check5, check6, check7, check8, check9, check10, check11, check12, check13, check14, check15, check16 with
        | Ok x1, Ok x2, Ok x3, Ok x4, Ok x5, Ok x6, Ok x7, Ok x8, Ok x9, Ok x10, Ok x11, Ok x12, Ok x13, Ok x14, Ok x15, Ok x16 -> next (x1, x2, x3, x4, x5, x6, x7, x8, x9, x10, x11, x12, x13, x14, x15, x16)
        | _ ->
            Error (collectIssues [
                failures check1;
                failures check2;
                failures check3;
                failures check4;
                failures check5;
                failures check6;
                failures check7;
                failures check8;
                failures check9;
                failures check10;
                failures check11;
                failures check12;
                failures check13;
                failures check14;
                failures check15;
                failures check16
            ])

    member _.Bind<'a1, 'a2, 'a3, 'a4, 'a5, 'a6, 'a7, 'a8, 'a9, 'a10, 'a11, 'a12, 'a13, 'a14, 'a15, 'a16, 'a17, 'r, 'problem>(
        check1: Result<'a1, Issue<'problem> list>,
        check2: Result<'a2, Issue<'problem> list>,
        check3: Result<'a3, Issue<'problem> list>,
        check4: Result<'a4, Issue<'problem> list>,
        check5: Result<'a5, Issue<'problem> list>,
        check6: Result<'a6, Issue<'problem> list>,
        check7: Result<'a7, Issue<'problem> list>,
        check8: Result<'a8, Issue<'problem> list>,
        check9: Result<'a9, Issue<'problem> list>,
        check10: Result<'a10, Issue<'problem> list>,
        check11: Result<'a11, Issue<'problem> list>,
        check12: Result<'a12, Issue<'problem> list>,
        check13: Result<'a13, Issue<'problem> list>,
        check14: Result<'a14, Issue<'problem> list>,
        check15: Result<'a15, Issue<'problem> list>,
        check16: Result<'a16, Issue<'problem> list>,
        check17: Result<'a17, Issue<'problem> list>,
        next: 'a1 * 'a2 * 'a3 * 'a4 * 'a5 * 'a6 * 'a7 * 'a8 * 'a9 * 'a10 * 'a11 * 'a12 * 'a13 * 'a14 * 'a15 * 'a16 * 'a17 -> Result<'r, Issue<'problem> list>
    ) : Result<'r, Issue<'problem> list> =
        match check1, check2, check3, check4, check5, check6, check7, check8, check9, check10, check11, check12, check13, check14, check15, check16, check17 with
        | Ok x1, Ok x2, Ok x3, Ok x4, Ok x5, Ok x6, Ok x7, Ok x8, Ok x9, Ok x10, Ok x11, Ok x12, Ok x13, Ok x14, Ok x15, Ok x16, Ok x17 -> next (x1, x2, x3, x4, x5, x6, x7, x8, x9, x10, x11, x12, x13, x14, x15, x16, x17)
        | _ ->
            Error (collectIssues [
                failures check1;
                failures check2;
                failures check3;
                failures check4;
                failures check5;
                failures check6;
                failures check7;
                failures check8;
                failures check9;
                failures check10;
                failures check11;
                failures check12;
                failures check13;
                failures check14;
                failures check15;
                failures check16;
                failures check17
            ])

    member _.Bind<'a1, 'a2, 'a3, 'a4, 'a5, 'a6, 'a7, 'a8, 'a9, 'a10, 'a11, 'a12, 'a13, 'a14, 'a15, 'a16, 'a17, 'a18, 'r, 'problem>(
        check1: Result<'a1, Issue<'problem> list>,
        check2: Result<'a2, Issue<'problem> list>,
        check3: Result<'a3, Issue<'problem> list>,
        check4: Result<'a4, Issue<'problem> list>,
        check5: Result<'a5, Issue<'problem> list>,
        check6: Result<'a6, Issue<'problem> list>,
        check7: Result<'a7, Issue<'problem> list>,
        check8: Result<'a8, Issue<'problem> list>,
        check9: Result<'a9, Issue<'problem> list>,
        check10: Result<'a10, Issue<'problem> list>,
        check11: Result<'a11, Issue<'problem> list>,
        check12: Result<'a12, Issue<'problem> list>,
        check13: Result<'a13, Issue<'problem> list>,
        check14: Result<'a14, Issue<'problem> list>,
        check15: Result<'a15, Issue<'problem> list>,
        check16: Result<'a16, Issue<'problem> list>,
        check17: Result<'a17, Issue<'problem> list>,
        check18: Result<'a18, Issue<'problem> list>,
        next: 'a1 * 'a2 * 'a3 * 'a4 * 'a5 * 'a6 * 'a7 * 'a8 * 'a9 * 'a10 * 'a11 * 'a12 * 'a13 * 'a14 * 'a15 * 'a16 * 'a17 * 'a18 -> Result<'r, Issue<'problem> list>
    ) : Result<'r, Issue<'problem> list> =
        match check1, check2, check3, check4, check5, check6, check7, check8, check9, check10, check11, check12, check13, check14, check15, check16, check17, check18 with
        | Ok x1, Ok x2, Ok x3, Ok x4, Ok x5, Ok x6, Ok x7, Ok x8, Ok x9, Ok x10, Ok x11, Ok x12, Ok x13, Ok x14, Ok x15, Ok x16, Ok x17, Ok x18 -> next (x1, x2, x3, x4, x5, x6, x7, x8, x9, x10, x11, x12, x13, x14, x15, x16, x17, x18)
        | _ ->
            Error (collectIssues [
                failures check1;
                failures check2;
                failures check3;
                failures check4;
                failures check5;
                failures check6;
                failures check7;
                failures check8;
                failures check9;
                failures check10;
                failures check11;
                failures check12;
                failures check13;
                failures check14;
                failures check15;
                failures check16;
                failures check17;
                failures check18
            ])

    member _.Bind<'a1, 'a2, 'a3, 'a4, 'a5, 'a6, 'a7, 'a8, 'a9, 'a10, 'a11, 'a12, 'a13, 'a14, 'a15, 'a16, 'a17, 'a18, 'a19, 'r, 'problem>(
        check1: Result<'a1, Issue<'problem> list>,
        check2: Result<'a2, Issue<'problem> list>,
        check3: Result<'a3, Issue<'problem> list>,
        check4: Result<'a4, Issue<'problem> list>,
        check5: Result<'a5, Issue<'problem> list>,
        check6: Result<'a6, Issue<'problem> list>,
        check7: Result<'a7, Issue<'problem> list>,
        check8: Result<'a8, Issue<'problem> list>,
        check9: Result<'a9, Issue<'problem> list>,
        check10: Result<'a10, Issue<'problem> list>,
        check11: Result<'a11, Issue<'problem> list>,
        check12: Result<'a12, Issue<'problem> list>,
        check13: Result<'a13, Issue<'problem> list>,
        check14: Result<'a14, Issue<'problem> list>,
        check15: Result<'a15, Issue<'problem> list>,
        check16: Result<'a16, Issue<'problem> list>,
        check17: Result<'a17, Issue<'problem> list>,
        check18: Result<'a18, Issue<'problem> list>,
        check19: Result<'a19, Issue<'problem> list>,
        next: 'a1 * 'a2 * 'a3 * 'a4 * 'a5 * 'a6 * 'a7 * 'a8 * 'a9 * 'a10 * 'a11 * 'a12 * 'a13 * 'a14 * 'a15 * 'a16 * 'a17 * 'a18 * 'a19 -> Result<'r, Issue<'problem> list>
    ) : Result<'r, Issue<'problem> list> =
        match check1, check2, check3, check4, check5, check6, check7, check8, check9, check10, check11, check12, check13, check14, check15, check16, check17, check18, check19 with
        | Ok x1, Ok x2, Ok x3, Ok x4, Ok x5, Ok x6, Ok x7, Ok x8, Ok x9, Ok x10, Ok x11, Ok x12, Ok x13, Ok x14, Ok x15, Ok x16, Ok x17, Ok x18, Ok x19 -> next (x1, x2, x3, x4, x5, x6, x7, x8, x9, x10, x11, x12, x13, x14, x15, x16, x17, x18, x19)
        | _ ->
            Error (collectIssues [
                failures check1;
                failures check2;
                failures check3;
                failures check4;
                failures check5;
                failures check6;
                failures check7;
                failures check8;
                failures check9;
                failures check10;
                failures check11;
                failures check12;
                failures check13;
                failures check14;
                failures check15;
                failures check16;
                failures check17;
                failures check18;
                failures check19
            ])

    member _.Bind<'a1, 'a2, 'a3, 'a4, 'a5, 'a6, 'a7, 'a8, 'a9, 'a10, 'a11, 'a12, 'a13, 'a14, 'a15, 'a16, 'a17, 'a18, 'a19, 'a20, 'r, 'problem>(
        check1: Result<'a1, Issue<'problem> list>,
        check2: Result<'a2, Issue<'problem> list>,
        check3: Result<'a3, Issue<'problem> list>,
        check4: Result<'a4, Issue<'problem> list>,
        check5: Result<'a5, Issue<'problem> list>,
        check6: Result<'a6, Issue<'problem> list>,
        check7: Result<'a7, Issue<'problem> list>,
        check8: Result<'a8, Issue<'problem> list>,
        check9: Result<'a9, Issue<'problem> list>,
        check10: Result<'a10, Issue<'problem> list>,
        check11: Result<'a11, Issue<'problem> list>,
        check12: Result<'a12, Issue<'problem> list>,
        check13: Result<'a13, Issue<'problem> list>,
        check14: Result<'a14, Issue<'problem> list>,
        check15: Result<'a15, Issue<'problem> list>,
        check16: Result<'a16, Issue<'problem> list>,
        check17: Result<'a17, Issue<'problem> list>,
        check18: Result<'a18, Issue<'problem> list>,
        check19: Result<'a19, Issue<'problem> list>,
        check20: Result<'a20, Issue<'problem> list>,
        next: 'a1 * 'a2 * 'a3 * 'a4 * 'a5 * 'a6 * 'a7 * 'a8 * 'a9 * 'a10 * 'a11 * 'a12 * 'a13 * 'a14 * 'a15 * 'a16 * 'a17 * 'a18 * 'a19 * 'a20 -> Result<'r, Issue<'problem> list>
    ) : Result<'r, Issue<'problem> list> =
        match check1, check2, check3, check4, check5, check6, check7, check8, check9, check10, check11, check12, check13, check14, check15, check16, check17, check18, check19, check20 with
        | Ok x1, Ok x2, Ok x3, Ok x4, Ok x5, Ok x6, Ok x7, Ok x8, Ok x9, Ok x10, Ok x11, Ok x12, Ok x13, Ok x14, Ok x15, Ok x16, Ok x17, Ok x18, Ok x19, Ok x20 -> next (x1, x2, x3, x4, x5, x6, x7, x8, x9, x10, x11, x12, x13, x14, x15, x16, x17, x18, x19, x20)
        | _ ->
            Error (collectIssues [
                failures check1;
                failures check2;
                failures check3;
                failures check4;
                failures check5;
                failures check6;
                failures check7;
                failures check8;
                failures check9;
                failures check10;
                failures check11;
                failures check12;
                failures check13;
                failures check14;
                failures check15;
                failures check16;
                failures check17;
                failures check18;
                failures check19;
                failures check20
            ])

let validate = ValidateBuilder()
