module Solution

open Given

let private errorsOf<'value, 'problem> (check: Check<'value, 'problem>) : Issue<'problem> list =
    match check with
    | Ok _ -> []
    | Error issues -> issues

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

let each (f: 'item -> Check<'value, 'problem>) (items: 'item list) : Check<'value list, 'problem> =
    let rec go index items values issues =
        match items with
        | [] ->
            if List.isEmpty issues then
                Ok (List.rev values)
            else
                Error (List.rev issues)
        | item :: rest ->
            match f item with
            | Ok value -> go (index + 1) rest (value :: values) issues
            | Error itemIssues ->
                let prefixed =
                    itemIssues
                    |> List.map (fun issue -> { issue with Path = Item index :: issue.Path })
                    |> List.rev
                go (index + 1) rest values (prefixed @ issues)
    go 0 items [] []

type ValidateBuilder() =
    member _.Bind<'value, 'problem, 'result> (check: Check<'value, 'problem>, f: 'value -> Check<'result, 'problem>) : Check<'result, 'problem> =
        match check with
        | Ok value -> f value
        | Error issues -> Error issues

    member _.Return<'value, 'problem> (value: 'value) : Check<'value, 'problem> = Ok value

    member _.ReturnFrom<'value, 'problem> (check: Check<'value, 'problem>) : Check<'value, 'problem> = check

    member _.Let<'value, 'problem, 'result> (value: 'value, f: 'value -> Check<'result, 'problem>) : Check<'result, 'problem> = f value

    member _.And<'a1, 'a2, 'problem, 'result> (computations: Check<'a1, 'problem> * Check<'a2, 'problem>, f: 'a1 -> 'a2 -> Check<'result, 'problem>) : Check<'result, 'problem> =
        let (first, second) = computations
        let allErrors = errorsOf first @ errorsOf second
        if List.isEmpty allErrors then
            match (first, second) with
            | (Ok a1, Ok a2) -> f a1 a2
            | _ -> Error allErrors
        else
            Error allErrors

    member _.And<'a1, 'a2, 'a3, 'problem, 'result> (computations: Check<'a1, 'problem> * Check<'a2, 'problem> * Check<'a3, 'problem>, f: 'a1 -> 'a2 -> 'a3 -> Check<'result, 'problem>) : Check<'result, 'problem> =
        let (first, second, third) = computations
        let allErrors = errorsOf first @ errorsOf second @ errorsOf third
        if List.isEmpty allErrors then
            match (first, second, third) with
            | (Ok a1, Ok a2, Ok a3) -> f a1 a2 a3
            | _ -> Error allErrors
        else
            Error allErrors

    member _.And<'a1, 'a2, 'a3, 'a4, 'problem, 'result> (computations: Check<'a1, 'problem> * Check<'a2, 'problem> * Check<'a3, 'problem> * Check<'a4, 'problem>, f: 'a1 -> 'a2 -> 'a3 -> 'a4 -> Check<'result, 'problem>) : Check<'result, 'problem> =
        let (first, second, third, fourth) = computations
        let allErrors = errorsOf first @ errorsOf second @ errorsOf third @ errorsOf fourth
        if List.isEmpty allErrors then
            match (first, second, third, fourth) with
            | (Ok a1, Ok a2, Ok a3, Ok a4) -> f a1 a2 a3 a4
            | _ -> Error allErrors
        else
            Error allErrors

    member _.And<'a1, 'a2, 'a3, 'a4, 'a5, 'problem, 'result> (computations: Check<'a1, 'problem> * Check<'a2, 'problem> * Check<'a3, 'problem> * Check<'a4, 'problem> * Check<'a5, 'problem>, f: 'a1 -> 'a2 -> 'a3 -> 'a4 -> 'a5 -> Check<'result, 'problem>) : Check<'result, 'problem> =
        let (first, second, third, fourth, fifth) = computations
        let allErrors = errorsOf first @ errorsOf second @ errorsOf third @ errorsOf fourth @ errorsOf fifth
        if List.isEmpty allErrors then
            match (first, second, third, fourth, fifth) with
            | (Ok a1, Ok a2, Ok a3, Ok a4, Ok a5) -> f a1 a2 a3 a4 a5
            | _ -> Error allErrors
        else
            Error allErrors

    member _.And<'a1, 'a2, 'a3, 'a4, 'a5, 'a6, 'problem, 'result> (computations: Check<'a1, 'problem> * Check<'a2, 'problem> * Check<'a3, 'problem> * Check<'a4, 'problem> * Check<'a5, 'problem> * Check<'a6, 'problem>, f: 'a1 -> 'a2 -> 'a3 -> 'a4 -> 'a5 -> 'a6 -> Check<'result, 'problem>) : Check<'result, 'problem> =
        let (first, second, third, fourth, fifth, sixth) = computations
        let allErrors = errorsOf first @ errorsOf second @ errorsOf third @ errorsOf fourth @ errorsOf fifth @ errorsOf sixth
        if List.isEmpty allErrors then
            match (first, second, third, fourth, fifth, sixth) with
            | (Ok a1, Ok a2, Ok a3, Ok a4, Ok a5, Ok a6) -> f a1 a2 a3 a4 a5 a6
            | _ -> Error allErrors
        else
            Error allErrors

    member _.And<'a1, 'a2, 'a3, 'a4, 'a5, 'a6, 'a7, 'problem, 'result> (computations: Check<'a1, 'problem> * Check<'a2, 'problem> * Check<'a3, 'problem> * Check<'a4, 'problem> * Check<'a5, 'problem> * Check<'a6, 'problem> * Check<'a7, 'problem>, f: 'a1 -> 'a2 -> 'a3 -> 'a4 -> 'a5 -> 'a6 -> 'a7 -> Check<'result, 'problem>) : Check<'result, 'problem> =
        let (first, second, third, fourth, fifth, sixth, seventh) = computations
        let allErrors = errorsOf first @ errorsOf second @ errorsOf third @ errorsOf fourth @ errorsOf fifth @ errorsOf sixth @ errorsOf seventh
        if List.isEmpty allErrors then
            match (first, second, third, fourth, fifth, sixth, seventh) with
            | (Ok a1, Ok a2, Ok a3, Ok a4, Ok a5, Ok a6, Ok a7) -> f a1 a2 a3 a4 a5 a6 a7
            | _ -> Error allErrors
        else
            Error allErrors

    member _.And<'a1, 'a2, 'a3, 'a4, 'a5, 'a6, 'a7, 'a8, 'problem, 'result> (computations: Check<'a1, 'problem> * Check<'a2, 'problem> * Check<'a3, 'problem> * Check<'a4, 'problem> * Check<'a5, 'problem> * Check<'a6, 'problem> * Check<'a7, 'problem> * Check<'a8, 'problem>, f: 'a1 -> 'a2 -> 'a3 -> 'a4 -> 'a5 -> 'a6 -> 'a7 -> 'a8 -> Check<'result, 'problem>) : Check<'result, 'problem> =
        let (first, second, third, fourth, fifth, sixth, seventh, eighth) = computations
        let allErrors = errorsOf first @ errorsOf second @ errorsOf third @ errorsOf fourth @ errorsOf fifth @ errorsOf sixth @ errorsOf seventh @ errorsOf eighth
        if List.isEmpty allErrors then
            match (first, second, third, fourth, fifth, sixth, seventh, eighth) with
            | (Ok a1, Ok a2, Ok a3, Ok a4, Ok a5, Ok a6, Ok a7, Ok a8) -> f a1 a2 a3 a4 a5 a6 a7 a8
            | _ -> Error allErrors
        else
            Error allErrors

    member _.And<'a1, 'a2, 'a3, 'a4, 'a5, 'a6, 'a7, 'a8, 'a9, 'problem, 'result> (computations: Check<'a1, 'problem> * Check<'a2, 'problem> * Check<'a3, 'problem> * Check<'a4, 'problem> * Check<'a5, 'problem> * Check<'a6, 'problem> * Check<'a7, 'problem> * Check<'a8, 'problem> * Check<'a9, 'problem>, f: 'a1 -> 'a2 -> 'a3 -> 'a4 -> 'a5 -> 'a6 -> 'a7 -> 'a8 -> 'a9 -> Check<'result, 'problem>) : Check<'result, 'problem> =
        let (first, second, third, fourth, fifth, sixth, seventh, eighth, ninth) = computations
        let allErrors = errorsOf first @ errorsOf second @ errorsOf third @ errorsOf fourth @ errorsOf fifth @ errorsOf sixth @ errorsOf seventh @ errorsOf eighth @ errorsOf ninth
        if List.isEmpty allErrors then
            match (first, second, third, fourth, fifth, sixth, seventh, eighth, ninth) with
            | (Ok a1, Ok a2, Ok a3, Ok a4, Ok a5, Ok a6, Ok a7, Ok a8, Ok a9) -> f a1 a2 a3 a4 a5 a6 a7 a8 a9
            | _ -> Error allErrors
        else
            Error allErrors

    member _.And<'a1, 'a2, 'a3, 'a4, 'a5, 'a6, 'a7, 'a8, 'a9, 'a10, 'problem, 'result> (computations: Check<'a1, 'problem> * Check<'a2, 'problem> * Check<'a3, 'problem> * Check<'a4, 'problem> * Check<'a5, 'problem> * Check<'a6, 'problem> * Check<'a7, 'problem> * Check<'a8, 'problem> * Check<'a9, 'problem> * Check<'a10, 'problem>, f: 'a1 -> 'a2 -> 'a3 -> 'a4 -> 'a5 -> 'a6 -> 'a7 -> 'a8 -> 'a9 -> 'a10 -> Check<'result, 'problem>) : Check<'result, 'problem> =
        let (first, second, third, fourth, fifth, sixth, seventh, eighth, ninth, tenth) = computations
        let allErrors = errorsOf first @ errorsOf second @ errorsOf third @ errorsOf fourth @ errorsOf fifth @ errorsOf sixth @ errorsOf seventh @ errorsOf eighth @ errorsOf ninth @ errorsOf tenth
        if List.isEmpty allErrors then
            match (first, second, third, fourth, fifth, sixth, seventh, eighth, ninth, tenth) with
            | (Ok a1, Ok a2, Ok a3, Ok a4, Ok a5, Ok a6, Ok a7, Ok a8, Ok a9, Ok a10) -> f a1 a2 a3 a4 a5 a6 a7 a8 a9 a10
            | _ -> Error allErrors
        else
            Error allErrors

    member _.And<'a1, 'a2, 'a3, 'a4, 'a5, 'a6, 'a7, 'a8, 'a9, 'a10, 'a11, 'problem, 'result> (computations: Check<'a1, 'problem> * Check<'a2, 'problem> * Check<'a3, 'problem> * Check<'a4, 'problem> * Check<'a5, 'problem> * Check<'a6, 'problem> * Check<'a7, 'problem> * Check<'a8, 'problem> * Check<'a9, 'problem> * Check<'a10, 'problem> * Check<'a11, 'problem>, f: 'a1 -> 'a2 -> 'a3 -> 'a4 -> 'a5 -> 'a6 -> 'a7 -> 'a8 -> 'a9 -> 'a10 -> 'a11 -> Check<'result, 'problem>) : Check<'result, 'problem> =
        let (first, second, third, fourth, fifth, sixth, seventh, eighth, ninth, tenth, eleventh) = computations
        let allErrors = errorsOf first @ errorsOf second @ errorsOf third @ errorsOf fourth @ errorsOf fifth @ errorsOf sixth @ errorsOf seventh @ errorsOf eighth @ errorsOf ninth @ errorsOf tenth @ errorsOf eleventh
        if List.isEmpty allErrors then
            match (first, second, third, fourth, fifth, sixth, seventh, eighth, ninth, tenth, eleventh) with
            | (Ok a1, Ok a2, Ok a3, Ok a4, Ok a5, Ok a6, Ok a7, Ok a8, Ok a9, Ok a10, Ok a11) -> f a1 a2 a3 a4 a5 a6 a7 a8 a9 a10 a11
            | _ -> Error allErrors
        else
            Error allErrors

    member _.And<'a1, 'a2, 'a3, 'a4, 'a5, 'a6, 'a7, 'a8, 'a9, 'a10, 'a11, 'a12, 'problem, 'result> (computations: Check<'a1, 'problem> * Check<'a2, 'problem> * Check<'a3, 'problem> * Check<'a4, 'problem> * Check<'a5, 'problem> * Check<'a6, 'problem> * Check<'a7, 'problem> * Check<'a8, 'problem> * Check<'a9, 'problem> * Check<'a10, 'problem> * Check<'a11, 'problem> * Check<'a12, 'problem>, f: 'a1 -> 'a2 -> 'a3 -> 'a4 -> 'a5 -> 'a6 -> 'a7 -> 'a8 -> 'a9 -> 'a10 -> 'a11 -> 'a12 -> Check<'result, 'problem>) : Check<'result, 'problem> =
        let (first, second, third, fourth, fifth, sixth, seventh, eighth, ninth, tenth, eleventh, twelfth) = computations
        let allErrors = errorsOf first @ errorsOf second @ errorsOf third @ errorsOf fourth @ errorsOf fifth @ errorsOf sixth @ errorsOf seventh @ errorsOf eighth @ errorsOf ninth @ errorsOf tenth @ errorsOf eleventh @ errorsOf twelfth
        if List.isEmpty allErrors then
            match (first, second, third, fourth, fifth, sixth, seventh, eighth, ninth, tenth, eleventh, twelfth) with
            | (Ok a1, Ok a2, Ok a3, Ok a4, Ok a5, Ok a6, Ok a7, Ok a8, Ok a9, Ok a10, Ok a11, Ok a12) -> f a1 a2 a3 a4 a5 a6 a7 a8 a9 a10 a11 a12
            | _ -> Error allErrors
        else
            Error allErrors

    member _.And<'a1, 'a2, 'a3, 'a4, 'a5, 'a6, 'a7, 'a8, 'a9, 'a10, 'a11, 'a12, 'a13, 'problem, 'result> (computations: Check<'a1, 'problem> * Check<'a2, 'problem> * Check<'a3, 'problem> * Check<'a4, 'problem> * Check<'a5, 'problem> * Check<'a6, 'problem> * Check<'a7, 'problem> * Check<'a8, 'problem> * Check<'a9, 'problem> * Check<'a10, 'problem> * Check<'a11, 'problem> * Check<'a12, 'problem> * Check<'a13, 'problem>, f: 'a1 -> 'a2 -> 'a3 -> 'a4 -> 'a5 -> 'a6 -> 'a7 -> 'a8 -> 'a9 -> 'a10 -> 'a11 -> 'a12 -> 'a13 -> Check<'result, 'problem>) : Check<'result, 'problem> =
        let (first, second, third, fourth, fifth, sixth, seventh, eighth, ninth, tenth, eleventh, twelfth, thirteenth) = computations
        let allErrors = errorsOf first @ errorsOf second @ errorsOf third @ errorsOf fourth @ errorsOf fifth @ errorsOf sixth @ errorsOf seventh @ errorsOf eighth @ errorsOf ninth @ errorsOf tenth @ errorsOf eleventh @ errorsOf twelfth @ errorsOf thirteenth
        if List.isEmpty allErrors then
            match (first, second, third, fourth, fifth, sixth, seventh, eighth, ninth, tenth, eleventh, twelfth, thirteenth) with
            | (Ok a1, Ok a2, Ok a3, Ok a4, Ok a5, Ok a6, Ok a7, Ok a8, Ok a9, Ok a10, Ok a11, Ok a12, Ok a13) -> f a1 a2 a3 a4 a5 a6 a7 a8 a9 a10 a11 a12 a13
            | _ -> Error allErrors
        else
            Error allErrors

    member _.And<'a1, 'a2, 'a3, 'a4, 'a5, 'a6, 'a7, 'a8, 'a9, 'a10, 'a11, 'a12, 'a13, 'a14, 'problem, 'result> (computations: Check<'a1, 'problem> * Check<'a2, 'problem> * Check<'a3, 'problem> * Check<'a4, 'problem> * Check<'a5, 'problem> * Check<'a6, 'problem> * Check<'a7, 'problem> * Check<'a8, 'problem> * Check<'a9, 'problem> * Check<'a10, 'problem> * Check<'a11, 'problem> * Check<'a12, 'problem> * Check<'a13, 'problem> * Check<'a14, 'problem>, f: 'a1 -> 'a2 -> 'a3 -> 'a4 -> 'a5 -> 'a6 -> 'a7 -> 'a8 -> 'a9 -> 'a10 -> 'a11 -> 'a12 -> 'a13 -> 'a14 -> Check<'result, 'problem>) : Check<'result, 'problem> =
        let (first, second, third, fourth, fifth, sixth, seventh, eighth, ninth, tenth, eleventh, twelfth, thirteenth, fourteenth) = computations
        let allErrors = errorsOf first @ errorsOf second @ errorsOf third @ errorsOf fourth @ errorsOf fifth @ errorsOf sixth @ errorsOf seventh @ errorsOf eighth @ errorsOf ninth @ errorsOf tenth @ errorsOf eleventh @ errorsOf twelfth @ errorsOf thirteenth @ errorsOf fourteenth
        if List.isEmpty allErrors then
            match (first, second, third, fourth, fifth, sixth, seventh, eighth, ninth, tenth, eleventh, twelfth, thirteenth, fourteenth) with
            | (Ok a1, Ok a2, Ok a3, Ok a4, Ok a5, Ok a6, Ok a7, Ok a8, Ok a9, Ok a10, Ok a11, Ok a12, Ok a13, Ok a14) -> f a1 a2 a3 a4 a5 a6 a7 a8 a9 a10 a11 a12 a13 a14
            | _ -> Error allErrors
        else
            Error allErrors

    member _.And<'a1, 'a2, 'a3, 'a4, 'a5, 'a6, 'a7, 'a8, 'a9, 'a10, 'a11, 'a12, 'a13, 'a14, 'a15, 'problem, 'result> (computations: Check<'a1, 'problem> * Check<'a2, 'problem> * Check<'a3, 'problem> * Check<'a4, 'problem> * Check<'a5, 'problem> * Check<'a6, 'problem> * Check<'a7, 'problem> * Check<'a8, 'problem> * Check<'a9, 'problem> * Check<'a10, 'problem> * Check<'a11, 'problem> * Check<'a12, 'problem> * Check<'a13, 'problem> * Check<'a14, 'problem> * Check<'a15, 'problem>, f: 'a1 -> 'a2 -> 'a3 -> 'a4 -> 'a5 -> 'a6 -> 'a7 -> 'a8 -> 'a9 -> 'a10 -> 'a11 -> 'a12 -> 'a13 -> 'a14 -> 'a15 -> Check<'result, 'problem>) : Check<'result, 'problem> =
        let (first, second, third, fourth, fifth, sixth, seventh, eighth, ninth, tenth, eleventh, twelfth, thirteenth, fourteenth, fifteenth) = computations
        let allErrors = errorsOf first @ errorsOf second @ errorsOf third @ errorsOf fourth @ errorsOf fifth @ errorsOf sixth @ errorsOf seventh @ errorsOf eighth @ errorsOf ninth @ errorsOf tenth @ errorsOf eleventh @ errorsOf twelfth @ errorsOf thirteenth @ errorsOf fourteenth @ errorsOf fifteenth
        if List.isEmpty allErrors then
            match (first, second, third, fourth, fifth, sixth, seventh, eighth, ninth, tenth, eleventh, twelfth, thirteenth, fourteenth, fifteenth) with
            | (Ok a1, Ok a2, Ok a3, Ok a4, Ok a5, Ok a6, Ok a7, Ok a8, Ok a9, Ok a10, Ok a11, Ok a12, Ok a13, Ok a14, Ok a15) -> f a1 a2 a3 a4 a5 a6 a7 a8 a9 a10 a11 a12 a13 a14 a15
            | _ -> Error allErrors
        else
            Error allErrors

    member _.And<'a1, 'a2, 'a3, 'a4, 'a5, 'a6, 'a7, 'a8, 'a9, 'a10, 'a11, 'a12, 'a13, 'a14, 'a15, 'a16, 'problem, 'result> (computations: Check<'a1, 'problem> * Check<'a2, 'problem> * Check<'a3, 'problem> * Check<'a4, 'problem> * Check<'a5, 'problem> * Check<'a6, 'problem> * Check<'a7, 'problem> * Check<'a8, 'problem> * Check<'a9, 'problem> * Check<'a10, 'problem> * Check<'a11, 'problem> * Check<'a12, 'problem> * Check<'a13, 'problem> * Check<'a14, 'problem> * Check<'a15, 'problem> * Check<'a16, 'problem>, f: 'a1 -> 'a2 -> 'a3 -> 'a4 -> 'a5 -> 'a6 -> 'a7 -> 'a8 -> 'a9 -> 'a10 -> 'a11 -> 'a12 -> 'a13 -> 'a14 -> 'a15 -> 'a16 -> Check<'result, 'problem>) : Check<'result, 'problem> =
        let (first, second, third, fourth, fifth, sixth, seventh, eighth, ninth, tenth, eleventh, twelfth, thirteenth, fourteenth, fifteenth, sixteenth) = computations
        let allErrors = errorsOf first @ errorsOf second @ errorsOf third @ errorsOf fourth @ errorsOf fifth @ errorsOf sixth @ errorsOf seventh @ errorsOf eighth @ errorsOf ninth @ errorsOf tenth @ errorsOf eleventh @ errorsOf twelfth @ errorsOf thirteenth @ errorsOf fourteenth @ errorsOf fifteenth @ errorsOf sixteenth
        if List.isEmpty allErrors then
            match (first, second, third, fourth, fifth, sixth, seventh, eighth, ninth, tenth, eleventh, twelfth, thirteenth, fourteenth, fifteenth, sixteenth) with
            | (Ok a1, Ok a2, Ok a3, Ok a4, Ok a5, Ok a6, Ok a7, Ok a8, Ok a9, Ok a10, Ok a11, Ok a12, Ok a13, Ok a14, Ok a15, Ok a16) -> f a1 a2 a3 a4 a5 a6 a7 a8 a9 a10 a11 a12 a13 a14 a15 a16
            | _ -> Error allErrors
        else
            Error allErrors

    member _.And<'a1, 'a2, 'problem, 'result> (first: Check<'a1, 'problem>, second: Check<'a2, 'problem>, f: 'a1 -> 'a2 -> Check<'result, 'problem>) : Check<'result, 'problem> =
        let allErrors = errorsOf first @ errorsOf second
        if List.isEmpty allErrors then
            match (first, second) with
            | (Ok a1, Ok a2) -> f a1 a2
            | _ -> Error allErrors
        else
            Error allErrors

    member _.And<'a1, 'a2, 'a3, 'problem, 'result> (first: Check<'a1, 'problem>, second: Check<'a2, 'problem>, third: Check<'a3, 'problem>, f: 'a1 -> 'a2 -> 'a3 -> Check<'result, 'problem>) : Check<'result, 'problem> =
        let allErrors = errorsOf first @ errorsOf second @ errorsOf third
        if List.isEmpty allErrors then
            match (first, second, third) with
            | (Ok a1, Ok a2, Ok a3) -> f a1 a2 a3
            | _ -> Error allErrors
        else
            Error allErrors

    member _.And<'a1, 'a2, 'a3, 'a4, 'problem, 'result> (first: Check<'a1, 'problem>, second: Check<'a2, 'problem>, third: Check<'a3, 'problem>, fourth: Check<'a4, 'problem>, f: 'a1 -> 'a2 -> 'a3 -> 'a4 -> Check<'result, 'problem>) : Check<'result, 'problem> =
        let allErrors = errorsOf first @ errorsOf second @ errorsOf third @ errorsOf fourth
        if List.isEmpty allErrors then
            match (first, second, third, fourth) with
            | (Ok a1, Ok a2, Ok a3, Ok a4) -> f a1 a2 a3 a4
            | _ -> Error allErrors
        else
            Error allErrors

    member _.And<'a1, 'a2, 'a3, 'a4, 'a5, 'problem, 'result> (first: Check<'a1, 'problem>, second: Check<'a2, 'problem>, third: Check<'a3, 'problem>, fourth: Check<'a4, 'problem>, fifth: Check<'a5, 'problem>, f: 'a1 -> 'a2 -> 'a3 -> 'a4 -> 'a5 -> Check<'result, 'problem>) : Check<'result, 'problem> =
        let allErrors = errorsOf first @ errorsOf second @ errorsOf third @ errorsOf fourth @ errorsOf fifth
        if List.isEmpty allErrors then
            match (first, second, third, fourth, fifth) with
            | (Ok a1, Ok a2, Ok a3, Ok a4, Ok a5) -> f a1 a2 a3 a4 a5
            | _ -> Error allErrors
        else
            Error allErrors

    member _.And<'a1, 'a2, 'a3, 'a4, 'a5, 'a6, 'problem, 'result> (first: Check<'a1, 'problem>, second: Check<'a2, 'problem>, third: Check<'a3, 'problem>, fourth: Check<'a4, 'problem>, fifth: Check<'a5, 'problem>, sixth: Check<'a6, 'problem>, f: 'a1 -> 'a2 -> 'a3 -> 'a4 -> 'a5 -> 'a6 -> Check<'result, 'problem>) : Check<'result, 'problem> =
        let allErrors = errorsOf first @ errorsOf second @ errorsOf third @ errorsOf fourth @ errorsOf fifth @ errorsOf sixth
        if List.isEmpty allErrors then
            match (first, second, third, fourth, fifth, sixth) with
            | (Ok a1, Ok a2, Ok a3, Ok a4, Ok a5, Ok a6) -> f a1 a2 a3 a4 a5 a6
            | _ -> Error allErrors
        else
            Error allErrors

    member _.And<'a1, 'a2, 'a3, 'a4, 'a5, 'a6, 'a7, 'problem, 'result> (first: Check<'a1, 'problem>, second: Check<'a2, 'problem>, third: Check<'a3, 'problem>, fourth: Check<'a4, 'problem>, fifth: Check<'a5, 'problem>, sixth: Check<'a6, 'problem>, seventh: Check<'a7, 'problem>, f: 'a1 -> 'a2 -> 'a3 -> 'a4 -> 'a5 -> 'a6 -> 'a7 -> Check<'result, 'problem>) : Check<'result, 'problem> =
        let allErrors = errorsOf first @ errorsOf second @ errorsOf third @ errorsOf fourth @ errorsOf fifth @ errorsOf sixth @ errorsOf seventh
        if List.isEmpty allErrors then
            match (first, second, third, fourth, fifth, sixth, seventh) with
            | (Ok a1, Ok a2, Ok a3, Ok a4, Ok a5, Ok a6, Ok a7) -> f a1 a2 a3 a4 a5 a6 a7
            | _ -> Error allErrors
        else
            Error allErrors

    member _.And<'a1, 'a2, 'a3, 'a4, 'a5, 'a6, 'a7, 'a8, 'problem, 'result> (first: Check<'a1, 'problem>, second: Check<'a2, 'problem>, third: Check<'a3, 'problem>, fourth: Check<'a4, 'problem>, fifth: Check<'a5, 'problem>, sixth: Check<'a6, 'problem>, seventh: Check<'a7, 'problem>, eighth: Check<'a8, 'problem>, f: 'a1 -> 'a2 -> 'a3 -> 'a4 -> 'a5 -> 'a6 -> 'a7 -> 'a8 -> Check<'result, 'problem>) : Check<'result, 'problem> =
        let allErrors = errorsOf first @ errorsOf second @ errorsOf third @ errorsOf fourth @ errorsOf fifth @ errorsOf sixth @ errorsOf seventh @ errorsOf eighth
        if List.isEmpty allErrors then
            match (first, second, third, fourth, fifth, sixth, seventh, eighth) with
            | (Ok a1, Ok a2, Ok a3, Ok a4, Ok a5, Ok a6, Ok a7, Ok a8) -> f a1 a2 a3 a4 a5 a6 a7 a8
            | _ -> Error allErrors
        else
            Error allErrors

    member _.And<'a1, 'a2, 'a3, 'a4, 'a5, 'a6, 'a7, 'a8, 'a9, 'problem, 'result> (first: Check<'a1, 'problem>, second: Check<'a2, 'problem>, third: Check<'a3, 'problem>, fourth: Check<'a4, 'problem>, fifth: Check<'a5, 'problem>, sixth: Check<'a6, 'problem>, seventh: Check<'a7, 'problem>, eighth: Check<'a8, 'problem>, ninth: Check<'a9, 'problem>, f: 'a1 -> 'a2 -> 'a3 -> 'a4 -> 'a5 -> 'a6 -> 'a7 -> 'a8 -> 'a9 -> Check<'result, 'problem>) : Check<'result, 'problem> =
        let allErrors = errorsOf first @ errorsOf second @ errorsOf third @ errorsOf fourth @ errorsOf fifth @ errorsOf sixth @ errorsOf seventh @ errorsOf eighth @ errorsOf ninth
        if List.isEmpty allErrors then
            match (first, second, third, fourth, fifth, sixth, seventh, eighth, ninth) with
            | (Ok a1, Ok a2, Ok a3, Ok a4, Ok a5, Ok a6, Ok a7, Ok a8, Ok a9) -> f a1 a2 a3 a4 a5 a6 a7 a8 a9
            | _ -> Error allErrors
        else
            Error allErrors

    member _.And<'a1, 'a2, 'a3, 'a4, 'a5, 'a6, 'a7, 'a8, 'a9, 'a10, 'problem, 'result> (first: Check<'a1, 'problem>, second: Check<'a2, 'problem>, third: Check<'a3, 'problem>, fourth: Check<'a4, 'problem>, fifth: Check<'a5, 'problem>, sixth: Check<'a6, 'problem>, seventh: Check<'a7, 'problem>, eighth: Check<'a8, 'problem>, ninth: Check<'a9, 'problem>, tenth: Check<'a10, 'problem>, f: 'a1 -> 'a2 -> 'a3 -> 'a4 -> 'a5 -> 'a6 -> 'a7 -> 'a8 -> 'a9 -> 'a10 -> Check<'result, 'problem>) : Check<'result, 'problem> =
        let allErrors = errorsOf first @ errorsOf second @ errorsOf third @ errorsOf fourth @ errorsOf fifth @ errorsOf sixth @ errorsOf seventh @ errorsOf eighth @ errorsOf ninth @ errorsOf tenth
        if List.isEmpty allErrors then
            match (first, second, third, fourth, fifth, sixth, seventh, eighth, ninth, tenth) with
            | (Ok a1, Ok a2, Ok a3, Ok a4, Ok a5, Ok a6, Ok a7, Ok a8, Ok a9, Ok a10) -> f a1 a2 a3 a4 a5 a6 a7 a8 a9 a10
            | _ -> Error allErrors
        else
            Error allErrors

    member _.And<'a1, 'a2, 'a3, 'a4, 'a5, 'a6, 'a7, 'a8, 'a9, 'a10, 'a11, 'problem, 'result> (first: Check<'a1, 'problem>, second: Check<'a2, 'problem>, third: Check<'a3, 'problem>, fourth: Check<'a4, 'problem>, fifth: Check<'a5, 'problem>, sixth: Check<'a6, 'problem>, seventh: Check<'a7, 'problem>, eighth: Check<'a8, 'problem>, ninth: Check<'a9, 'problem>, tenth: Check<'a10, 'problem>, eleventh: Check<'a11, 'problem>, f: 'a1 -> 'a2 -> 'a3 -> 'a4 -> 'a5 -> 'a6 -> 'a7 -> 'a8 -> 'a9 -> 'a10 -> 'a11 -> Check<'result, 'problem>) : Check<'result, 'problem> =
        let allErrors = errorsOf first @ errorsOf second @ errorsOf third @ errorsOf fourth @ errorsOf fifth @ errorsOf sixth @ errorsOf seventh @ errorsOf eighth @ errorsOf ninth @ errorsOf tenth @ errorsOf eleventh
        if List.isEmpty allErrors then
            match (first, second, third, fourth, fifth, sixth, seventh, eighth, ninth, tenth, eleventh) with
            | (Ok a1, Ok a2, Ok a3, Ok a4, Ok a5, Ok a6, Ok a7, Ok a8, Ok a9, Ok a10, Ok a11) -> f a1 a2 a3 a4 a5 a6 a7 a8 a9 a10 a11
            | _ -> Error allErrors
        else
            Error allErrors

    member _.And<'a1, 'a2, 'a3, 'a4, 'a5, 'a6, 'a7, 'a8, 'a9, 'a10, 'a11, 'a12, 'problem, 'result> (first: Check<'a1, 'problem>, second: Check<'a2, 'problem>, third: Check<'a3, 'problem>, fourth: Check<'a4, 'problem>, fifth: Check<'a5, 'problem>, sixth: Check<'a6, 'problem>, seventh: Check<'a7, 'problem>, eighth: Check<'a8, 'problem>, ninth: Check<'a9, 'problem>, tenth: Check<'a10, 'problem>, eleventh: Check<'a11, 'problem>, twelfth: Check<'a12, 'problem>, f: 'a1 -> 'a2 -> 'a3 -> 'a4 -> 'a5 -> 'a6 -> 'a7 -> 'a8 -> 'a9 -> 'a10 -> 'a11 -> 'a12 -> Check<'result, 'problem>) : Check<'result, 'problem> =
        let allErrors = errorsOf first @ errorsOf second @ errorsOf third @ errorsOf fourth @ errorsOf fifth @ errorsOf sixth @ errorsOf seventh @ errorsOf eighth @ errorsOf ninth @ errorsOf tenth @ errorsOf eleventh @ errorsOf twelfth
        if List.isEmpty allErrors then
            match (first, second, third, fourth, fifth, sixth, seventh, eighth, ninth, tenth, eleventh, twelfth) with
            | (Ok a1, Ok a2, Ok a3, Ok a4, Ok a5, Ok a6, Ok a7, Ok a8, Ok a9, Ok a10, Ok a11, Ok a12) -> f a1 a2 a3 a4 a5 a6 a7 a8 a9 a10 a11 a12
            | _ -> Error allErrors
        else
            Error allErrors

    member _.And<'a1, 'a2, 'a3, 'a4, 'a5, 'a6, 'a7, 'a8, 'a9, 'a10, 'a11, 'a12, 'a13, 'problem, 'result> (first: Check<'a1, 'problem>, second: Check<'a2, 'problem>, third: Check<'a3, 'problem>, fourth: Check<'a4, 'problem>, fifth: Check<'a5, 'problem>, sixth: Check<'a6, 'problem>, seventh: Check<'a7, 'problem>, eighth: Check<'a8, 'problem>, ninth: Check<'a9, 'problem>, tenth: Check<'a10, 'problem>, eleventh: Check<'a11, 'problem>, twelfth: Check<'a12, 'problem>, thirteenth: Check<'a13, 'problem>, f: 'a1 -> 'a2 -> 'a3 -> 'a4 -> 'a5 -> 'a6 -> 'a7 -> 'a8 -> 'a9 -> 'a10 -> 'a11 -> 'a12 -> 'a13 -> Check<'result, 'problem>) : Check<'result, 'problem> =
        let allErrors = errorsOf first @ errorsOf second @ errorsOf third @ errorsOf fourth @ errorsOf fifth @ errorsOf sixth @ errorsOf seventh @ errorsOf eighth @ errorsOf ninth @ errorsOf tenth @ errorsOf eleventh @ errorsOf twelfth @ errorsOf thirteenth
        if List.isEmpty allErrors then
            match (first, second, third, fourth, fifth, sixth, seventh, eighth, ninth, tenth, eleventh, twelfth, thirteenth) with
            | (Ok a1, Ok a2, Ok a3, Ok a4, Ok a5, Ok a6, Ok a7, Ok a8, Ok a9, Ok a10, Ok a11, Ok a12, Ok a13) -> f a1 a2 a3 a4 a5 a6 a7 a8 a9 a10 a11 a12 a13
            | _ -> Error allErrors
        else
            Error allErrors

    member _.And<'a1, 'a2, 'a3, 'a4, 'a5, 'a6, 'a7, 'a8, 'a9, 'a10, 'a11, 'a12, 'a13, 'a14, 'problem, 'result> (first: Check<'a1, 'problem>, second: Check<'a2, 'problem>, third: Check<'a3, 'problem>, fourth: Check<'a4, 'problem>, fifth: Check<'a5, 'problem>, sixth: Check<'a6, 'problem>, seventh: Check<'a7, 'problem>, eighth: Check<'a8, 'problem>, ninth: Check<'a9, 'problem>, tenth: Check<'a10, 'problem>, eleventh: Check<'a11, 'problem>, twelfth: Check<'a12, 'problem>, thirteenth: Check<'a13, 'problem>, fourteenth: Check<'a14, 'problem>, f: 'a1 -> 'a2 -> 'a3 -> 'a4 -> 'a5 -> 'a6 -> 'a7 -> 'a8 -> 'a9 -> 'a10 -> 'a11 -> 'a12 -> 'a13 -> 'a14 -> Check<'result, 'problem>) : Check<'result, 'problem> =
        let allErrors = errorsOf first @ errorsOf second @ errorsOf third @ errorsOf fourth @ errorsOf fifth @ errorsOf sixth @ errorsOf seventh @ errorsOf eighth @ errorsOf ninth @ errorsOf tenth @ errorsOf eleventh @ errorsOf twelfth @ errorsOf thirteenth @ errorsOf fourteenth
        if List.isEmpty allErrors then
            match (first, second, third, fourth, fifth, sixth, seventh, eighth, ninth, tenth, eleventh, twelfth, thirteenth, fourteenth) with
            | (Ok a1, Ok a2, Ok a3, Ok a4, Ok a5, Ok a6, Ok a7, Ok a8, Ok a9, Ok a10, Ok a11, Ok a12, Ok a13, Ok a14) -> f a1 a2 a3 a4 a5 a6 a7 a8 a9 a10 a11 a12 a13 a14
            | _ -> Error allErrors
        else
            Error allErrors

    member _.And<'a1, 'a2, 'a3, 'a4, 'a5, 'a6, 'a7, 'a8, 'a9, 'a10, 'a11, 'a12, 'a13, 'a14, 'a15, 'problem, 'result> (first: Check<'a1, 'problem>, second: Check<'a2, 'problem>, third: Check<'a3, 'problem>, fourth: Check<'a4, 'problem>, fifth: Check<'a5, 'problem>, sixth: Check<'a6, 'problem>, seventh: Check<'a7, 'problem>, eighth: Check<'a8, 'problem>, ninth: Check<'a9, 'problem>, tenth: Check<'a10, 'problem>, eleventh: Check<'a11, 'problem>, twelfth: Check<'a12, 'problem>, thirteenth: Check<'a13, 'problem>, fourteenth: Check<'a14, 'problem>, fifteenth: Check<'a15, 'problem>, f: 'a1 -> 'a2 -> 'a3 -> 'a4 -> 'a5 -> 'a6 -> 'a7 -> 'a8 -> 'a9 -> 'a10 -> 'a11 -> 'a12 -> 'a13 -> 'a14 -> 'a15 -> Check<'result, 'problem>) : Check<'result, 'problem> =
        let allErrors = errorsOf first @ errorsOf second @ errorsOf third @ errorsOf fourth @ errorsOf fifth @ errorsOf sixth @ errorsOf seventh @ errorsOf eighth @ errorsOf ninth @ errorsOf tenth @ errorsOf eleventh @ errorsOf twelfth @ errorsOf thirteenth @ errorsOf fourteenth @ errorsOf fifteenth
        if List.isEmpty allErrors then
            match (first, second, third, fourth, fifth, sixth, seventh, eighth, ninth, tenth, eleventh, twelfth, thirteenth, fourteenth, fifteenth) with
            | (Ok a1, Ok a2, Ok a3, Ok a4, Ok a5, Ok a6, Ok a7, Ok a8, Ok a9, Ok a10, Ok a11, Ok a12, Ok a13, Ok a14, Ok a15) -> f a1 a2 a3 a4 a5 a6 a7 a8 a9 a10 a11 a12 a13 a14 a15
            | _ -> Error allErrors
        else
            Error allErrors

    member _.And<'a1, 'a2, 'a3, 'a4, 'a5, 'a6, 'a7, 'a8, 'a9, 'a10, 'a11, 'a12, 'a13, 'a14, 'a15, 'a16, 'problem, 'result> (first: Check<'a1, 'problem>, second: Check<'a2, 'problem>, third: Check<'a3, 'problem>, fourth: Check<'a4, 'problem>, fifth: Check<'a5, 'problem>, sixth: Check<'a6, 'problem>, seventh: Check<'a7, 'problem>, eighth: Check<'a8, 'problem>, ninth: Check<'a9, 'problem>, tenth: Check<'a10, 'problem>, eleventh: Check<'a11, 'problem>, twelfth: Check<'a12, 'problem>, thirteenth: Check<'a13, 'problem>, fourteenth: Check<'a14, 'problem>, fifteenth: Check<'a15, 'problem>, sixteenth: Check<'a16, 'problem>, f: 'a1 -> 'a2 -> 'a3 -> 'a4 -> 'a5 -> 'a6 -> 'a7 -> 'a8 -> 'a9 -> 'a10 -> 'a11 -> 'a12 -> 'a13 -> 'a14 -> 'a15 -> 'a16 -> Check<'result, 'problem>) : Check<'result, 'problem> =
        let allErrors = errorsOf first @ errorsOf second @ errorsOf third @ errorsOf fourth @ errorsOf fifth @ errorsOf sixth @ errorsOf seventh @ errorsOf eighth @ errorsOf ninth @ errorsOf tenth @ errorsOf eleventh @ errorsOf twelfth @ errorsOf thirteenth @ errorsOf fourteenth @ errorsOf fifteenth @ errorsOf sixteenth
        if List.isEmpty allErrors then
            match (first, second, third, fourth, fifth, sixth, seventh, eighth, ninth, tenth, eleventh, twelfth, thirteenth, fourteenth, fifteenth, sixteenth) with
            | (Ok a1, Ok a2, Ok a3, Ok a4, Ok a5, Ok a6, Ok a7, Ok a8, Ok a9, Ok a10, Ok a11, Ok a12, Ok a13, Ok a14, Ok a15, Ok a16) -> f a1 a2 a3 a4 a5 a6 a7 a8 a9 a10 a11 a12 a13 a14 a15 a16
            | _ -> Error allErrors
        else
            Error allErrors

    member _.And<'a1, 'a2, 'problem> (first: Check<'a1, 'problem>, second: Check<'a2, 'problem>) : Check<'a1 * 'a2, 'problem> =
        let allErrors = errorsOf first @ errorsOf second
        if List.isEmpty allErrors then
            match (first, second) with
            | (Ok a1, Ok a2) -> Ok (a1, a2)
            | _ -> Error allErrors
        else
            Error allErrors

    member _.And<'a1, 'a2, 'a3, 'problem> (first: Check<'a1, 'problem>, second: Check<'a2, 'problem>, third: Check<'a3, 'problem>) : Check<'a1 * 'a2 * 'a3, 'problem> =
        let allErrors = errorsOf first @ errorsOf second @ errorsOf third
        if List.isEmpty allErrors then
            match (first, second, third) with
            | (Ok a1, Ok a2, Ok a3) -> Ok (a1, a2, a3)
            | _ -> Error allErrors
        else
            Error allErrors

    member _.And<'a1, 'a2, 'a3, 'a4, 'problem> (first: Check<'a1, 'problem>, second: Check<'a2, 'problem>, third: Check<'a3, 'problem>, fourth: Check<'a4, 'problem>) : Check<'a1 * 'a2 * 'a3 * 'a4, 'problem> =
        let allErrors = errorsOf first @ errorsOf second @ errorsOf third @ errorsOf fourth
        if List.isEmpty allErrors then
            match (first, second, third, fourth) with
            | (Ok a1, Ok a2, Ok a3, Ok a4) -> Ok (a1, a2, a3, a4)
            | _ -> Error allErrors
        else
            Error allErrors

    member _.And<'a1, 'a2, 'a3, 'a4, 'a5, 'problem> (first: Check<'a1, 'problem>, second: Check<'a2, 'problem>, third: Check<'a3, 'problem>, fourth: Check<'a4, 'problem>, fifth: Check<'a5, 'problem>) : Check<'a1 * 'a2 * 'a3 * 'a4 * 'a5, 'problem> =
        let allErrors = errorsOf first @ errorsOf second @ errorsOf third @ errorsOf fourth @ errorsOf fifth
        if List.isEmpty allErrors then
            match (first, second, third, fourth, fifth) with
            | (Ok a1, Ok a2, Ok a3, Ok a4, Ok a5) -> Ok (a1, a2, a3, a4, a5)
            | _ -> Error allErrors
        else
            Error allErrors

    member _.And<'a1, 'a2, 'a3, 'a4, 'a5, 'a6, 'problem> (first: Check<'a1, 'problem>, second: Check<'a2, 'problem>, third: Check<'a3, 'problem>, fourth: Check<'a4, 'problem>, fifth: Check<'a5, 'problem>, sixth: Check<'a6, 'problem>) : Check<'a1 * 'a2 * 'a3 * 'a4 * 'a5 * 'a6, 'problem> =
        let allErrors = errorsOf first @ errorsOf second @ errorsOf third @ errorsOf fourth @ errorsOf fifth @ errorsOf sixth
        if List.isEmpty allErrors then
            match (first, second, third, fourth, fifth, sixth) with
            | (Ok a1, Ok a2, Ok a3, Ok a4, Ok a5, Ok a6) -> Ok (a1, a2, a3, a4, a5, a6)
            | _ -> Error allErrors
        else
            Error allErrors

    member _.And<'a1, 'a2, 'a3, 'a4, 'a5, 'a6, 'a7, 'problem> (first: Check<'a1, 'problem>, second: Check<'a2, 'problem>, third: Check<'a3, 'problem>, fourth: Check<'a4, 'problem>, fifth: Check<'a5, 'problem>, sixth: Check<'a6, 'problem>, seventh: Check<'a7, 'problem>) : Check<'a1 * 'a2 * 'a3 * 'a4 * 'a5 * 'a6 * 'a7, 'problem> =
        let allErrors = errorsOf first @ errorsOf second @ errorsOf third @ errorsOf fourth @ errorsOf fifth @ errorsOf sixth @ errorsOf seventh
        if List.isEmpty allErrors then
            match (first, second, third, fourth, fifth, sixth, seventh) with
            | (Ok a1, Ok a2, Ok a3, Ok a4, Ok a5, Ok a6, Ok a7) -> Ok (a1, a2, a3, a4, a5, a6, a7)
            | _ -> Error allErrors
        else
            Error allErrors

    member _.And<'a1, 'a2, 'a3, 'a4, 'a5, 'a6, 'a7, 'a8, 'problem> (first: Check<'a1, 'problem>, second: Check<'a2, 'problem>, third: Check<'a3, 'problem>, fourth: Check<'a4, 'problem>, fifth: Check<'a5, 'problem>, sixth: Check<'a6, 'problem>, seventh: Check<'a7, 'problem>, eighth: Check<'a8, 'problem>) : Check<'a1 * 'a2 * 'a3 * 'a4 * 'a5 * 'a6 * 'a7 * 'a8, 'problem> =
        let allErrors = errorsOf first @ errorsOf second @ errorsOf third @ errorsOf fourth @ errorsOf fifth @ errorsOf sixth @ errorsOf seventh @ errorsOf eighth
        if List.isEmpty allErrors then
            match (first, second, third, fourth, fifth, sixth, seventh, eighth) with
            | (Ok a1, Ok a2, Ok a3, Ok a4, Ok a5, Ok a6, Ok a7, Ok a8) -> Ok (a1, a2, a3, a4, a5, a6, a7, a8)
            | _ -> Error allErrors
        else
            Error allErrors

    member _.And<'a1, 'a2, 'a3, 'a4, 'a5, 'a6, 'a7, 'a8, 'a9, 'problem> (first: Check<'a1, 'problem>, second: Check<'a2, 'problem>, third: Check<'a3, 'problem>, fourth: Check<'a4, 'problem>, fifth: Check<'a5, 'problem>, sixth: Check<'a6, 'problem>, seventh: Check<'a7, 'problem>, eighth: Check<'a8, 'problem>, ninth: Check<'a9, 'problem>) : Check<'a1 * 'a2 * 'a3 * 'a4 * 'a5 * 'a6 * 'a7 * 'a8 * 'a9, 'problem> =
        let allErrors = errorsOf first @ errorsOf second @ errorsOf third @ errorsOf fourth @ errorsOf fifth @ errorsOf sixth @ errorsOf seventh @ errorsOf eighth @ errorsOf ninth
        if List.isEmpty allErrors then
            match (first, second, third, fourth, fifth, sixth, seventh, eighth, ninth) with
            | (Ok a1, Ok a2, Ok a3, Ok a4, Ok a5, Ok a6, Ok a7, Ok a8, Ok a9) -> Ok (a1, a2, a3, a4, a5, a6, a7, a8, a9)
            | _ -> Error allErrors
        else
            Error allErrors

    member _.And<'a1, 'a2, 'a3, 'a4, 'a5, 'a6, 'a7, 'a8, 'a9, 'a10, 'problem> (first: Check<'a1, 'problem>, second: Check<'a2, 'problem>, third: Check<'a3, 'problem>, fourth: Check<'a4, 'problem>, fifth: Check<'a5, 'problem>, sixth: Check<'a6, 'problem>, seventh: Check<'a7, 'problem>, eighth: Check<'a8, 'problem>, ninth: Check<'a9, 'problem>, tenth: Check<'a10, 'problem>) : Check<'a1 * 'a2 * 'a3 * 'a4 * 'a5 * 'a6 * 'a7 * 'a8 * 'a9 * 'a10, 'problem> =
        let allErrors = errorsOf first @ errorsOf second @ errorsOf third @ errorsOf fourth @ errorsOf fifth @ errorsOf sixth @ errorsOf seventh @ errorsOf eighth @ errorsOf ninth @ errorsOf tenth
        if List.isEmpty allErrors then
            match (first, second, third, fourth, fifth, sixth, seventh, eighth, ninth, tenth) with
            | (Ok a1, Ok a2, Ok a3, Ok a4, Ok a5, Ok a6, Ok a7, Ok a8, Ok a9, Ok a10) -> Ok (a1, a2, a3, a4, a5, a6, a7, a8, a9, a10)
            | _ -> Error allErrors
        else
            Error allErrors

    member _.And<'a1, 'a2, 'a3, 'a4, 'a5, 'a6, 'a7, 'a8, 'a9, 'a10, 'a11, 'problem> (first: Check<'a1, 'problem>, second: Check<'a2, 'problem>, third: Check<'a3, 'problem>, fourth: Check<'a4, 'problem>, fifth: Check<'a5, 'problem>, sixth: Check<'a6, 'problem>, seventh: Check<'a7, 'problem>, eighth: Check<'a8, 'problem>, ninth: Check<'a9, 'problem>, tenth: Check<'a10, 'problem>, eleventh: Check<'a11, 'problem>) : Check<'a1 * 'a2 * 'a3 * 'a4 * 'a5 * 'a6 * 'a7 * 'a8 * 'a9 * 'a10 * 'a11, 'problem> =
        let allErrors = errorsOf first @ errorsOf second @ errorsOf third @ errorsOf fourth @ errorsOf fifth @ errorsOf sixth @ errorsOf seventh @ errorsOf eighth @ errorsOf ninth @ errorsOf tenth @ errorsOf eleventh
        if List.isEmpty allErrors then
            match (first, second, third, fourth, fifth, sixth, seventh, eighth, ninth, tenth, eleventh) with
            | (Ok a1, Ok a2, Ok a3, Ok a4, Ok a5, Ok a6, Ok a7, Ok a8, Ok a9, Ok a10, Ok a11) -> Ok (a1, a2, a3, a4, a5, a6, a7, a8, a9, a10, a11)
            | _ -> Error allErrors
        else
            Error allErrors

    member _.And<'a1, 'a2, 'a3, 'a4, 'a5, 'a6, 'a7, 'a8, 'a9, 'a10, 'a11, 'a12, 'problem> (first: Check<'a1, 'problem>, second: Check<'a2, 'problem>, third: Check<'a3, 'problem>, fourth: Check<'a4, 'problem>, fifth: Check<'a5, 'problem>, sixth: Check<'a6, 'problem>, seventh: Check<'a7, 'problem>, eighth: Check<'a8, 'problem>, ninth: Check<'a9, 'problem>, tenth: Check<'a10, 'problem>, eleventh: Check<'a11, 'problem>, twelfth: Check<'a12, 'problem>) : Check<'a1 * 'a2 * 'a3 * 'a4 * 'a5 * 'a6 * 'a7 * 'a8 * 'a9 * 'a10 * 'a11 * 'a12, 'problem> =
        let allErrors = errorsOf first @ errorsOf second @ errorsOf third @ errorsOf fourth @ errorsOf fifth @ errorsOf sixth @ errorsOf seventh @ errorsOf eighth @ errorsOf ninth @ errorsOf tenth @ errorsOf eleventh @ errorsOf twelfth
        if List.isEmpty allErrors then
            match (first, second, third, fourth, fifth, sixth, seventh, eighth, ninth, tenth, eleventh, twelfth) with
            | (Ok a1, Ok a2, Ok a3, Ok a4, Ok a5, Ok a6, Ok a7, Ok a8, Ok a9, Ok a10, Ok a11, Ok a12) -> Ok (a1, a2, a3, a4, a5, a6, a7, a8, a9, a10, a11, a12)
            | _ -> Error allErrors
        else
            Error allErrors

    member _.And<'a1, 'a2, 'a3, 'a4, 'a5, 'a6, 'a7, 'a8, 'a9, 'a10, 'a11, 'a12, 'a13, 'problem> (first: Check<'a1, 'problem>, second: Check<'a2, 'problem>, third: Check<'a3, 'problem>, fourth: Check<'a4, 'problem>, fifth: Check<'a5, 'problem>, sixth: Check<'a6, 'problem>, seventh: Check<'a7, 'problem>, eighth: Check<'a8, 'problem>, ninth: Check<'a9, 'problem>, tenth: Check<'a10, 'problem>, eleventh: Check<'a11, 'problem>, twelfth: Check<'a12, 'problem>, thirteenth: Check<'a13, 'problem>) : Check<'a1 * 'a2 * 'a3 * 'a4 * 'a5 * 'a6 * 'a7 * 'a8 * 'a9 * 'a10 * 'a11 * 'a12 * 'a13, 'problem> =
        let allErrors = errorsOf first @ errorsOf second @ errorsOf third @ errorsOf fourth @ errorsOf fifth @ errorsOf sixth @ errorsOf seventh @ errorsOf eighth @ errorsOf ninth @ errorsOf tenth @ errorsOf eleventh @ errorsOf twelfth @ errorsOf thirteenth
        if List.isEmpty allErrors then
            match (first, second, third, fourth, fifth, sixth, seventh, eighth, ninth, tenth, eleventh, twelfth, thirteenth) with
            | (Ok a1, Ok a2, Ok a3, Ok a4, Ok a5, Ok a6, Ok a7, Ok a8, Ok a9, Ok a10, Ok a11, Ok a12, Ok a13) -> Ok (a1, a2, a3, a4, a5, a6, a7, a8, a9, a10, a11, a12, a13)
            | _ -> Error allErrors
        else
            Error allErrors

    member _.And<'a1, 'a2, 'a3, 'a4, 'a5, 'a6, 'a7, 'a8, 'a9, 'a10, 'a11, 'a12, 'a13, 'a14, 'problem> (first: Check<'a1, 'problem>, second: Check<'a2, 'problem>, third: Check<'a3, 'problem>, fourth: Check<'a4, 'problem>, fifth: Check<'a5, 'problem>, sixth: Check<'a6, 'problem>, seventh: Check<'a7, 'problem>, eighth: Check<'a8, 'problem>, ninth: Check<'a9, 'problem>, tenth: Check<'a10, 'problem>, eleventh: Check<'a11, 'problem>, twelfth: Check<'a12, 'problem>, thirteenth: Check<'a13, 'problem>, fourteenth: Check<'a14, 'problem>) : Check<'a1 * 'a2 * 'a3 * 'a4 * 'a5 * 'a6 * 'a7 * 'a8 * 'a9 * 'a10 * 'a11 * 'a12 * 'a13 * 'a14, 'problem> =
        let allErrors = errorsOf first @ errorsOf second @ errorsOf third @ errorsOf fourth @ errorsOf fifth @ errorsOf sixth @ errorsOf seventh @ errorsOf eighth @ errorsOf ninth @ errorsOf tenth @ errorsOf eleventh @ errorsOf twelfth @ errorsOf thirteenth @ errorsOf fourteenth
        if List.isEmpty allErrors then
            match (first, second, third, fourth, fifth, sixth, seventh, eighth, ninth, tenth, eleventh, twelfth, thirteenth, fourteenth) with
            | (Ok a1, Ok a2, Ok a3, Ok a4, Ok a5, Ok a6, Ok a7, Ok a8, Ok a9, Ok a10, Ok a11, Ok a12, Ok a13, Ok a14) -> Ok (a1, a2, a3, a4, a5, a6, a7, a8, a9, a10, a11, a12, a13, a14)
            | _ -> Error allErrors
        else
            Error allErrors

    member _.And<'a1, 'a2, 'a3, 'a4, 'a5, 'a6, 'a7, 'a8, 'a9, 'a10, 'a11, 'a12, 'a13, 'a14, 'a15, 'problem> (first: Check<'a1, 'problem>, second: Check<'a2, 'problem>, third: Check<'a3, 'problem>, fourth: Check<'a4, 'problem>, fifth: Check<'a5, 'problem>, sixth: Check<'a6, 'problem>, seventh: Check<'a7, 'problem>, eighth: Check<'a8, 'problem>, ninth: Check<'a9, 'problem>, tenth: Check<'a10, 'problem>, eleventh: Check<'a11, 'problem>, twelfth: Check<'a12, 'problem>, thirteenth: Check<'a13, 'problem>, fourteenth: Check<'a14, 'problem>, fifteenth: Check<'a15, 'problem>) : Check<'a1 * 'a2 * 'a3 * 'a4 * 'a5 * 'a6 * 'a7 * 'a8 * 'a9 * 'a10 * 'a11 * 'a12 * 'a13 * 'a14 * 'a15, 'problem> =
        let allErrors = errorsOf first @ errorsOf second @ errorsOf third @ errorsOf fourth @ errorsOf fifth @ errorsOf sixth @ errorsOf seventh @ errorsOf eighth @ errorsOf ninth @ errorsOf tenth @ errorsOf eleventh @ errorsOf twelfth @ errorsOf thirteenth @ errorsOf fourteenth @ errorsOf fifteenth
        if List.isEmpty allErrors then
            match (first, second, third, fourth, fifth, sixth, seventh, eighth, ninth, tenth, eleventh, twelfth, thirteenth, fourteenth, fifteenth) with
            | (Ok a1, Ok a2, Ok a3, Ok a4, Ok a5, Ok a6, Ok a7, Ok a8, Ok a9, Ok a10, Ok a11, Ok a12, Ok a13, Ok a14, Ok a15) -> Ok (a1, a2, a3, a4, a5, a6, a7, a8, a9, a10, a11, a12, a13, a14, a15)
            | _ -> Error allErrors
        else
            Error allErrors

    member _.And<'a1, 'a2, 'a3, 'a4, 'a5, 'a6, 'a7, 'a8, 'a9, 'a10, 'a11, 'a12, 'a13, 'a14, 'a15, 'a16, 'problem> (first: Check<'a1, 'problem>, second: Check<'a2, 'problem>, third: Check<'a3, 'problem>, fourth: Check<'a4, 'problem>, fifth: Check<'a5, 'problem>, sixth: Check<'a6, 'problem>, seventh: Check<'a7, 'problem>, eighth: Check<'a8, 'problem>, ninth: Check<'a9, 'problem>, tenth: Check<'a10, 'problem>, eleventh: Check<'a11, 'problem>, twelfth: Check<'a12, 'problem>, thirteenth: Check<'a13, 'problem>, fourteenth: Check<'a14, 'problem>, fifteenth: Check<'a15, 'problem>, sixteenth: Check<'a16, 'problem>) : Check<'a1 * 'a2 * 'a3 * 'a4 * 'a5 * 'a6 * 'a7 * 'a8 * 'a9 * 'a10 * 'a11 * 'a12 * 'a13 * 'a14 * 'a15 * 'a16, 'problem> =
        let allErrors = errorsOf first @ errorsOf second @ errorsOf third @ errorsOf fourth @ errorsOf fifth @ errorsOf sixth @ errorsOf seventh @ errorsOf eighth @ errorsOf ninth @ errorsOf tenth @ errorsOf eleventh @ errorsOf twelfth @ errorsOf thirteenth @ errorsOf fourteenth @ errorsOf fifteenth @ errorsOf sixteenth
        if List.isEmpty allErrors then
            match (first, second, third, fourth, fifth, sixth, seventh, eighth, ninth, tenth, eleventh, twelfth, thirteenth, fourteenth, fifteenth, sixteenth) with
            | (Ok a1, Ok a2, Ok a3, Ok a4, Ok a5, Ok a6, Ok a7, Ok a8, Ok a9, Ok a10, Ok a11, Ok a12, Ok a13, Ok a14, Ok a15, Ok a16) -> Ok (a1, a2, a3, a4, a5, a6, a7, a8, a9, a10, a11, a12, a13, a14, a15, a16)
            | _ -> Error allErrors
        else
            Error allErrors

    member _.And<'a1, 'a2, 'problem> (computations: Check<'a1, 'problem> * Check<'a2, 'problem>) : Check<'a1 * 'a2, 'problem> =
        let (first, second) = computations
        let allErrors = errorsOf first @ errorsOf second
        if List.isEmpty allErrors then
            match (first, second) with
            | (Ok a1, Ok a2) -> Ok (a1, a2)
            | _ -> Error allErrors
        else
            Error allErrors

    member _.And<'a1, 'a2, 'a3, 'problem> (computations: Check<'a1, 'problem> * Check<'a2, 'problem> * Check<'a3, 'problem>) : Check<'a1 * 'a2 * 'a3, 'problem> =
        let (first, second, third) = computations
        let allErrors = errorsOf first @ errorsOf second @ errorsOf third
        if List.isEmpty allErrors then
            match (first, second, third) with
            | (Ok a1, Ok a2, Ok a3) -> Ok (a1, a2, a3)
            | _ -> Error allErrors
        else
            Error allErrors

    member _.And<'a1, 'a2, 'a3, 'a4, 'problem> (computations: Check<'a1, 'problem> * Check<'a2, 'problem> * Check<'a3, 'problem> * Check<'a4, 'problem>) : Check<'a1 * 'a2 * 'a3 * 'a4, 'problem> =
        let (first, second, third, fourth) = computations
        let allErrors = errorsOf first @ errorsOf second @ errorsOf third @ errorsOf fourth
        if List.isEmpty allErrors then
            match (first, second, third, fourth) with
            | (Ok a1, Ok a2, Ok a3, Ok a4) -> Ok (a1, a2, a3, a4)
            | _ -> Error allErrors
        else
            Error allErrors

    member _.And<'a1, 'a2, 'a3, 'a4, 'a5, 'problem> (computations: Check<'a1, 'problem> * Check<'a2, 'problem> * Check<'a3, 'problem> * Check<'a4, 'problem> * Check<'a5, 'problem>) : Check<'a1 * 'a2 * 'a3 * 'a4 * 'a5, 'problem> =
        let (first, second, third, fourth, fifth) = computations
        let allErrors = errorsOf first @ errorsOf second @ errorsOf third @ errorsOf fourth @ errorsOf fifth
        if List.isEmpty allErrors then
            match (first, second, third, fourth, fifth) with
            | (Ok a1, Ok a2, Ok a3, Ok a4, Ok a5) -> Ok (a1, a2, a3, a4, a5)
            | _ -> Error allErrors
        else
            Error allErrors

    member _.And<'a1, 'a2, 'a3, 'a4, 'a5, 'a6, 'problem> (computations: Check<'a1, 'problem> * Check<'a2, 'problem> * Check<'a3, 'problem> * Check<'a4, 'problem> * Check<'a5, 'problem> * Check<'a6, 'problem>) : Check<'a1 * 'a2 * 'a3 * 'a4 * 'a5 * 'a6, 'problem> =
        let (first, second, third, fourth, fifth, sixth) = computations
        let allErrors = errorsOf first @ errorsOf second @ errorsOf third @ errorsOf fourth @ errorsOf fifth @ errorsOf sixth
        if List.isEmpty allErrors then
            match (first, second, third, fourth, fifth, sixth) with
            | (Ok a1, Ok a2, Ok a3, Ok a4, Ok a5, Ok a6) -> Ok (a1, a2, a3, a4, a5, a6)
            | _ -> Error allErrors
        else
            Error allErrors

    member _.And<'a1, 'a2, 'a3, 'a4, 'a5, 'a6, 'a7, 'problem> (computations: Check<'a1, 'problem> * Check<'a2, 'problem> * Check<'a3, 'problem> * Check<'a4, 'problem> * Check<'a5, 'problem> * Check<'a6, 'problem> * Check<'a7, 'problem>) : Check<'a1 * 'a2 * 'a3 * 'a4 * 'a5 * 'a6 * 'a7, 'problem> =
        let (first, second, third, fourth, fifth, sixth, seventh) = computations
        let allErrors = errorsOf first @ errorsOf second @ errorsOf third @ errorsOf fourth @ errorsOf fifth @ errorsOf sixth @ errorsOf seventh
        if List.isEmpty allErrors then
            match (first, second, third, fourth, fifth, sixth, seventh) with
            | (Ok a1, Ok a2, Ok a3, Ok a4, Ok a5, Ok a6, Ok a7) -> Ok (a1, a2, a3, a4, a5, a6, a7)
            | _ -> Error allErrors
        else
            Error allErrors

    member _.And<'a1, 'a2, 'a3, 'a4, 'a5, 'a6, 'a7, 'a8, 'problem> (computations: Check<'a1, 'problem> * Check<'a2, 'problem> * Check<'a3, 'problem> * Check<'a4, 'problem> * Check<'a5, 'problem> * Check<'a6, 'problem> * Check<'a7, 'problem> * Check<'a8, 'problem>) : Check<'a1 * 'a2 * 'a3 * 'a4 * 'a5 * 'a6 * 'a7 * 'a8, 'problem> =
        let (first, second, third, fourth, fifth, sixth, seventh, eighth) = computations
        let allErrors = errorsOf first @ errorsOf second @ errorsOf third @ errorsOf fourth @ errorsOf fifth @ errorsOf sixth @ errorsOf seventh @ errorsOf eighth
        if List.isEmpty allErrors then
            match (first, second, third, fourth, fifth, sixth, seventh, eighth) with
            | (Ok a1, Ok a2, Ok a3, Ok a4, Ok a5, Ok a6, Ok a7, Ok a8) -> Ok (a1, a2, a3, a4, a5, a6, a7, a8)
            | _ -> Error allErrors
        else
            Error allErrors

    member _.And<'a1, 'a2, 'a3, 'a4, 'a5, 'a6, 'a7, 'a8, 'a9, 'problem> (computations: Check<'a1, 'problem> * Check<'a2, 'problem> * Check<'a3, 'problem> * Check<'a4, 'problem> * Check<'a5, 'problem> * Check<'a6, 'problem> * Check<'a7, 'problem> * Check<'a8, 'problem> * Check<'a9, 'problem>) : Check<'a1 * 'a2 * 'a3 * 'a4 * 'a5 * 'a6 * 'a7 * 'a8 * 'a9, 'problem> =
        let (first, second, third, fourth, fifth, sixth, seventh, eighth, ninth) = computations
        let allErrors = errorsOf first @ errorsOf second @ errorsOf third @ errorsOf fourth @ errorsOf fifth @ errorsOf sixth @ errorsOf seventh @ errorsOf eighth @ errorsOf ninth
        if List.isEmpty allErrors then
            match (first, second, third, fourth, fifth, sixth, seventh, eighth, ninth) with
            | (Ok a1, Ok a2, Ok a3, Ok a4, Ok a5, Ok a6, Ok a7, Ok a8, Ok a9) -> Ok (a1, a2, a3, a4, a5, a6, a7, a8, a9)
            | _ -> Error allErrors
        else
            Error allErrors

    member _.And<'a1, 'a2, 'a3, 'a4, 'a5, 'a6, 'a7, 'a8, 'a9, 'a10, 'problem> (computations: Check<'a1, 'problem> * Check<'a2, 'problem> * Check<'a3, 'problem> * Check<'a4, 'problem> * Check<'a5, 'problem> * Check<'a6, 'problem> * Check<'a7, 'problem> * Check<'a8, 'problem> * Check<'a9, 'problem> * Check<'a10, 'problem>) : Check<'a1 * 'a2 * 'a3 * 'a4 * 'a5 * 'a6 * 'a7 * 'a8 * 'a9 * 'a10, 'problem> =
        let (first, second, third, fourth, fifth, sixth, seventh, eighth, ninth, tenth) = computations
        let allErrors = errorsOf first @ errorsOf second @ errorsOf third @ errorsOf fourth @ errorsOf fifth @ errorsOf sixth @ errorsOf seventh @ errorsOf eighth @ errorsOf ninth @ errorsOf tenth
        if List.isEmpty allErrors then
            match (first, second, third, fourth, fifth, sixth, seventh, eighth, ninth, tenth) with
            | (Ok a1, Ok a2, Ok a3, Ok a4, Ok a5, Ok a6, Ok a7, Ok a8, Ok a9, Ok a10) -> Ok (a1, a2, a3, a4, a5, a6, a7, a8, a9, a10)
            | _ -> Error allErrors
        else
            Error allErrors

    member _.And<'a1, 'a2, 'a3, 'a4, 'a5, 'a6, 'a7, 'a8, 'a9, 'a10, 'a11, 'problem> (computations: Check<'a1, 'problem> * Check<'a2, 'problem> * Check<'a3, 'problem> * Check<'a4, 'problem> * Check<'a5, 'problem> * Check<'a6, 'problem> * Check<'a7, 'problem> * Check<'a8, 'problem> * Check<'a9, 'problem> * Check<'a10, 'problem> * Check<'a11, 'problem>) : Check<'a1 * 'a2 * 'a3 * 'a4 * 'a5 * 'a6 * 'a7 * 'a8 * 'a9 * 'a10 * 'a11, 'problem> =
        let (first, second, third, fourth, fifth, sixth, seventh, eighth, ninth, tenth, eleventh) = computations
        let allErrors = errorsOf first @ errorsOf second @ errorsOf third @ errorsOf fourth @ errorsOf fifth @ errorsOf sixth @ errorsOf seventh @ errorsOf eighth @ errorsOf ninth @ errorsOf tenth @ errorsOf eleventh
        if List.isEmpty allErrors then
            match (first, second, third, fourth, fifth, sixth, seventh, eighth, ninth, tenth, eleventh) with
            | (Ok a1, Ok a2, Ok a3, Ok a4, Ok a5, Ok a6, Ok a7, Ok a8, Ok a9, Ok a10, Ok a11) -> Ok (a1, a2, a3, a4, a5, a6, a7, a8, a9, a10, a11)
            | _ -> Error allErrors
        else
            Error allErrors

    member _.And<'a1, 'a2, 'a3, 'a4, 'a5, 'a6, 'a7, 'a8, 'a9, 'a10, 'a11, 'a12, 'problem> (computations: Check<'a1, 'problem> * Check<'a2, 'problem> * Check<'a3, 'problem> * Check<'a4, 'problem> * Check<'a5, 'problem> * Check<'a6, 'problem> * Check<'a7, 'problem> * Check<'a8, 'problem> * Check<'a9, 'problem> * Check<'a10, 'problem> * Check<'a11, 'problem> * Check<'a12, 'problem>) : Check<'a1 * 'a2 * 'a3 * 'a4 * 'a5 * 'a6 * 'a7 * 'a8 * 'a9 * 'a10 * 'a11 * 'a12, 'problem> =
        let (first, second, third, fourth, fifth, sixth, seventh, eighth, ninth, tenth, eleventh, twelfth) = computations
        let allErrors = errorsOf first @ errorsOf second @ errorsOf third @ errorsOf fourth @ errorsOf fifth @ errorsOf sixth @ errorsOf seventh @ errorsOf eighth @ errorsOf ninth @ errorsOf tenth @ errorsOf eleventh @ errorsOf twelfth
        if List.isEmpty allErrors then
            match (first, second, third, fourth, fifth, sixth, seventh, eighth, ninth, tenth, eleventh, twelfth) with
            | (Ok a1, Ok a2, Ok a3, Ok a4, Ok a5, Ok a6, Ok a7, Ok a8, Ok a9, Ok a10, Ok a11, Ok a12) -> Ok (a1, a2, a3, a4, a5, a6, a7, a8, a9, a10, a11, a12)
            | _ -> Error allErrors
        else
            Error allErrors

    member _.And<'a1, 'a2, 'a3, 'a4, 'a5, 'a6, 'a7, 'a8, 'a9, 'a10, 'a11, 'a12, 'a13, 'problem> (computations: Check<'a1, 'problem> * Check<'a2, 'problem> * Check<'a3, 'problem> * Check<'a4, 'problem> * Check<'a5, 'problem> * Check<'a6, 'problem> * Check<'a7, 'problem> * Check<'a8, 'problem> * Check<'a9, 'problem> * Check<'a10, 'problem> * Check<'a11, 'problem> * Check<'a12, 'problem> * Check<'a13, 'problem>) : Check<'a1 * 'a2 * 'a3 * 'a4 * 'a5 * 'a6 * 'a7 * 'a8 * 'a9 * 'a10 * 'a11 * 'a12 * 'a13, 'problem> =
        let (first, second, third, fourth, fifth, sixth, seventh, eighth, ninth, tenth, eleventh, twelfth, thirteenth) = computations
        let allErrors = errorsOf first @ errorsOf second @ errorsOf third @ errorsOf fourth @ errorsOf fifth @ errorsOf sixth @ errorsOf seventh @ errorsOf eighth @ errorsOf ninth @ errorsOf tenth @ errorsOf eleventh @ errorsOf twelfth @ errorsOf thirteenth
        if List.isEmpty allErrors then
            match (first, second, third, fourth, fifth, sixth, seventh, eighth, ninth, tenth, eleventh, twelfth, thirteenth) with
            | (Ok a1, Ok a2, Ok a3, Ok a4, Ok a5, Ok a6, Ok a7, Ok a8, Ok a9, Ok a10, Ok a11, Ok a12, Ok a13) -> Ok (a1, a2, a3, a4, a5, a6, a7, a8, a9, a10, a11, a12, a13)
            | _ -> Error allErrors
        else
            Error allErrors

    member _.And<'a1, 'a2, 'a3, 'a4, 'a5, 'a6, 'a7, 'a8, 'a9, 'a10, 'a11, 'a12, 'a13, 'a14, 'problem> (computations: Check<'a1, 'problem> * Check<'a2, 'problem> * Check<'a3, 'problem> * Check<'a4, 'problem> * Check<'a5, 'problem> * Check<'a6, 'problem> * Check<'a7, 'problem> * Check<'a8, 'problem> * Check<'a9, 'problem> * Check<'a10, 'problem> * Check<'a11, 'problem> * Check<'a12, 'problem> * Check<'a13, 'problem> * Check<'a14, 'problem>) : Check<'a1 * 'a2 * 'a3 * 'a4 * 'a5 * 'a6 * 'a7 * 'a8 * 'a9 * 'a10 * 'a11 * 'a12 * 'a13 * 'a14, 'problem> =
        let (first, second, third, fourth, fifth, sixth, seventh, eighth, ninth, tenth, eleventh, twelfth, thirteenth, fourteenth) = computations
        let allErrors = errorsOf first @ errorsOf second @ errorsOf third @ errorsOf fourth @ errorsOf fifth @ errorsOf sixth @ errorsOf seventh @ errorsOf eighth @ errorsOf ninth @ errorsOf tenth @ errorsOf eleventh @ errorsOf twelfth @ errorsOf thirteenth @ errorsOf fourteenth
        if List.isEmpty allErrors then
            match (first, second, third, fourth, fifth, sixth, seventh, eighth, ninth, tenth, eleventh, twelfth, thirteenth, fourteenth) with
            | (Ok a1, Ok a2, Ok a3, Ok a4, Ok a5, Ok a6, Ok a7, Ok a8, Ok a9, Ok a10, Ok a11, Ok a12, Ok a13, Ok a14) -> Ok (a1, a2, a3, a4, a5, a6, a7, a8, a9, a10, a11, a12, a13, a14)
            | _ -> Error allErrors
        else
            Error allErrors

    member _.And<'a1, 'a2, 'a3, 'a4, 'a5, 'a6, 'a7, 'a8, 'a9, 'a10, 'a11, 'a12, 'a13, 'a14, 'a15, 'problem> (computations: Check<'a1, 'problem> * Check<'a2, 'problem> * Check<'a3, 'problem> * Check<'a4, 'problem> * Check<'a5, 'problem> * Check<'a6, 'problem> * Check<'a7, 'problem> * Check<'a8, 'problem> * Check<'a9, 'problem> * Check<'a10, 'problem> * Check<'a11, 'problem> * Check<'a12, 'problem> * Check<'a13, 'problem> * Check<'a14, 'problem> * Check<'a15, 'problem>) : Check<'a1 * 'a2 * 'a3 * 'a4 * 'a5 * 'a6 * 'a7 * 'a8 * 'a9 * 'a10 * 'a11 * 'a12 * 'a13 * 'a14 * 'a15, 'problem> =
        let (first, second, third, fourth, fifth, sixth, seventh, eighth, ninth, tenth, eleventh, twelfth, thirteenth, fourteenth, fifteenth) = computations
        let allErrors = errorsOf first @ errorsOf second @ errorsOf third @ errorsOf fourth @ errorsOf fifth @ errorsOf sixth @ errorsOf seventh @ errorsOf eighth @ errorsOf ninth @ errorsOf tenth @ errorsOf eleventh @ errorsOf twelfth @ errorsOf thirteenth @ errorsOf fourteenth @ errorsOf fifteenth
        if List.isEmpty allErrors then
            match (first, second, third, fourth, fifth, sixth, seventh, eighth, ninth, tenth, eleventh, twelfth, thirteenth, fourteenth, fifteenth) with
            | (Ok a1, Ok a2, Ok a3, Ok a4, Ok a5, Ok a6, Ok a7, Ok a8, Ok a9, Ok a10, Ok a11, Ok a12, Ok a13, Ok a14, Ok a15) -> Ok (a1, a2, a3, a4, a5, a6, a7, a8, a9, a10, a11, a12, a13, a14, a15)
            | _ -> Error allErrors
        else
            Error allErrors

    member _.And<'a1, 'a2, 'a3, 'a4, 'a5, 'a6, 'a7, 'a8, 'a9, 'a10, 'a11, 'a12, 'a13, 'a14, 'a15, 'a16, 'problem> (computations: Check<'a1, 'problem> * Check<'a2, 'problem> * Check<'a3, 'problem> * Check<'a4, 'problem> * Check<'a5, 'problem> * Check<'a6, 'problem> * Check<'a7, 'problem> * Check<'a8, 'problem> * Check<'a9, 'problem> * Check<'a10, 'problem> * Check<'a11, 'problem> * Check<'a12, 'problem> * Check<'a13, 'problem> * Check<'a14, 'problem> * Check<'a15, 'problem> * Check<'a16, 'problem>) : Check<'a1 * 'a2 * 'a3 * 'a4 * 'a5 * 'a6 * 'a7 * 'a8 * 'a9 * 'a10 * 'a11 * 'a12 * 'a13 * 'a14 * 'a15 * 'a16, 'problem> =
        let (first, second, third, fourth, fifth, sixth, seventh, eighth, ninth, tenth, eleventh, twelfth, thirteenth, fourteenth, fifteenth, sixteenth) = computations
        let allErrors = errorsOf first @ errorsOf second @ errorsOf third @ errorsOf fourth @ errorsOf fifth @ errorsOf sixth @ errorsOf seventh @ errorsOf eighth @ errorsOf ninth @ errorsOf tenth @ errorsOf eleventh @ errorsOf twelfth @ errorsOf thirteenth @ errorsOf fourteenth @ errorsOf fifteenth @ errorsOf sixteenth
        if List.isEmpty allErrors then
            match (first, second, third, fourth, fifth, sixth, seventh, eighth, ninth, tenth, eleventh, twelfth, thirteenth, fourteenth, fifteenth, sixteenth) with
            | (Ok a1, Ok a2, Ok a3, Ok a4, Ok a5, Ok a6, Ok a7, Ok a8, Ok a9, Ok a10, Ok a11, Ok a12, Ok a13, Ok a14, Ok a15, Ok a16) -> Ok (a1, a2, a3, a4, a5, a6, a7, a8, a9, a10, a11, a12, a13, a14, a15, a16)
            | _ -> Error allErrors
        else
            Error allErrors

let validate = ValidateBuilder()
