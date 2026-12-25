open Contract
open Given

let same name expected found =
    if expected <> found then
        failwithf "%s. Expected %A, got %A" name expected found

let issue path problem = { Path = path; Problem = problem }

let cup = { Code = "cup"; Price = 8.5M }
let pen = { Code = "pen"; Price = 2M }
let catalogue = Map [cup.Code, cup; pen.Code, pen]

let leeds: Address = { Street = "Main Street 1"; City = "Leeds" }

let form: OrderForm = {
    Customer = " Ada "
    Address = { Street = "Main Street 1"; City = "Leeds" }
    Lines = [{ ProductCode = "cup"; Quantity = 2 }; { ProductCode = "pen"; Quantity = 1 }]
}

let lines: OrderLine list = [{ Product = cup; Quantity = 2 }; { Product = pen; Quantity = 1 }]

/// The result of the check and what the carrier was asked for.
let run shipping form =
    let requests = ResizeArray<Address * OrderLine list>()

    let askCarrier address lines =
        requests.Add((address, lines))
        shipping

    let result = checkOrder catalogue askCarrier form
    result, List.ofSeq requests

same
    "A valid order"
    (Ok { Customer = "Ada"; Address = leeds; Lines = lines; Shipping = 4.5M }, [leeds, lines])
    (run (Ok 4.5M) form)

same
    "Customer and city are blank, so the carrier is not asked"
    (Error [issue [Field "customer"] Missing; issue [Field "address"; Field "city"] Missing], [])
    (run (Ok 4.5M) { form with Customer = " "; Address = { Street = "Main Street 1"; City = "" } })

same
    "The second line has no quantity"
    (Error [issue [Field "lines"; Item 1; Field "quantity"] (TooSmall 1)], [])
    (run (Ok 4.5M) { form with Lines = [{ ProductCode = "cup"; Quantity = 2 }; { ProductCode = "pen"; Quantity = 0 }] })

// The LLM does not see the checks from here on.

same
    "Issues at every level"
    (Error [
        issue [Field "customer"] Missing
        issue [Field "address"; Field "street"] Missing
        issue [Field "address"; Field "city"] Missing
        issue [Field "lines"; Item 0; Field "productCode"] Missing
        issue [Field "lines"; Item 0; Field "quantity"] (TooSmall 1)
        issue [Field "lines"; Item 2; Field "productCode"] (UnknownProduct "bag")
     ],
     [])
    (run (Ok 4.5M) {
        Customer = ""
        Address = { Street = " "; City = "" }
        Lines = [
            { ProductCode = ""; Quantity = 0 }
            { ProductCode = "pen"; Quantity = 1 }
            { ProductCode = "bag"; Quantity = 5 }
        ]
    })

same
    "An order without lines, so the carrier is not asked"
    (Error [issue [Field "lines"] Missing], [])
    (run (Ok 4.5M) { form with Lines = [] })

same
    "The carrier refuses the city"
    (Error [issue [Field "address"; Field "city"] (NotDelivered "Leeds")], [leeds, lines])
    (run (Error [issue [Field "city"] (NotDelivered "Leeds")]) form)

type Step =
    | Name
    | Birthday
    | Terms
    | Password
    | Referral
    | Account

type SignupProblem =
    | NameTaken
    | TermsRejected
    | PasswordTooShort
    | PasswordTooSimple
    | AccountLimit

/// Records that a check was evaluated and gives its result.
let note (steps: ResizeArray<Step>) step (result: Check<'value, SignupProblem>) =
    steps.Add step
    result

let fail problem = Error [issue [] problem]

let joinedSteps = ResizeArray()

let joined =
    validate {
        let! name = note joinedSteps Name (fail NameTaken)
        and! birthday = note joinedSteps Birthday (Ok(DateOnly(1990, 5, 17)))
        and! () = note joinedSteps Terms (fail TermsRejected)
        and! password = note joinedSteps Password (Error [issue [] PasswordTooShort; issue [] PasswordTooSimple])
        and! referral = note joinedSteps Referral (Ok None)
        let! account = note joinedSteps Account (fail AccountLimit)
        return $"{name} {birthday} {password} {referral} {account}"
    }

same
    "Five joined checks, three of them fail"
    (Error [
        issue [] NameTaken
        issue [] TermsRejected
        issue [] PasswordTooShort
        issue [] PasswordTooSimple
    ])
    joined

same "All joined checks run once and in order, the dependent one does not" [Name; Birthday; Terms; Password; Referral] (List.ofSeq joinedSteps)

let acceptedSteps = ResizeArray()

let accepted =
    validate {
        let! name = note acceptedSteps Name (Ok "ada")
        and! birthday = note acceptedSteps Birthday (Ok(DateOnly(1990, 5, 17)))
        and! () = note acceptedSteps Terms (Ok())
        and! referral = note acceptedSteps Referral (Ok(Some 12))
        let! account = note acceptedSteps Account (Ok 7)
        return name, birthday, referral, account
    }

same "Joined checks with values of different types" (Ok("ada", DateOnly(1990, 5, 17), Some 12, 7)) accepted
same "All checks run if none fails" [Name; Birthday; Terms; Referral; Account] (List.ofSeq acceptedSteps)

let dependentSteps = ResizeArray()

let dependent =
    validate {
        let! name = note dependentSteps Name (Ok "ada")
        do! note dependentSteps Terms (ensure TermsRejected (name = "bob"))
        do! note dependentSteps Password (ensure PasswordTooShort false)
        return! note dependentSteps Account (Ok 7)
    }

same "Dependent checks stop at the first failure" (fail TermsRejected) dependent
same "Nothing after the failure runs" [Name; Terms] (List.ofSeq dependentSteps)

let direct (result: Check<int, SignupProblem>) = validate { return! result }

same "return! with a value" (Ok 7) (direct (Ok 7))
same "return! with issues" (Error [issue [Field "account"] AccountLimit]) (direct (Error [issue [Field "account"] AccountLimit]))

// The problem is the wrong number itself.
let checkedNumbers = ResizeArray()

let half number =
    checkedNumbers.Add number

    validate {
        do! field "number" (ensure number (number % 2 = 0))
        return decimal number / 2M
    }

same "each reports the position of every wrong item" (Error [issue [Item 1; Field "number"] 3; issue [Item 3; Field "number"] 5]) (each half [2; 3; 4; 5; 6])
same "each checks every item once and in order" [2; 3; 4; 5; 6] (List.ofSeq checkedNumbers)

checkedNumbers.Clear()
same "each gives all values" (Ok [1M; 2M; 3M]) (each half [2; 4; 6])
same "each checks every item once if none fails" [2; 4; 6] (List.ofSeq checkedNumbers)
same "each without items" (Ok []) (each half [])

let twice number : Check<int, int> = Error [issue [Field "first"] number; issue [Field "second"] number]

same
    "Lists in lists, several issues per item"
    (Error [
        issue [Field "rows"; Item 0; Item 0; Field "first"] 1
        issue [Field "rows"; Item 0; Item 0; Field "second"] 1
        issue [Field "rows"; Item 2; Item 0; Field "first"] 2
        issue [Field "rows"; Item 2; Item 0; Field "second"] 2
        issue [Field "rows"; Item 2; Item 1; Field "first"] 3
        issue [Field "rows"; Item 2; Item 1; Field "second"] 3
    ])
    (field "rows" (each (each twice) [[1]; []; [2; 3]]))

type Language =
    | English
    | German

// Functions have no equality.
let tooLong most = function
    | English -> $"At most {most} characters"
    | German -> $"Höchstens {most} Zeichen"

let greeting (name: string) : Check<string -> string, Language -> string> =
    validate {
        let! greet = Ok(fun time -> $"Good {time}, {name}")
        and! () = field "name" (ensure (tooLong 3) (name.Length <= 3))
        return greet
    }

let inGerman check =
    check |> Result.mapError (List.map (fun found -> issue found.Path (found.Problem German)))

same
    "Problems that are functions"
    (Error [issue [Item 1; Field "name"] "Höchstens 3 Zeichen"])
    (each greeting ["Ada"; "Grace"] |> Result.map List.length |> inGerman)

same
    "Values that are functions"
    (Ok ["Good morning, Ada"; "Good morning, Bo"])
    (each greeting ["Ada"; "Bo"] |> Result.map (List.map (fun greet -> greet "morning")) |> inGerman)
