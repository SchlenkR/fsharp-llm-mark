open System.IO
open System.Threading.Tasks
open Contract

type Event =
    | Opened of path: string
    | Read
    | BackedUp
    | Saved of Price list
    | Notified of string
    | Closed

type Ending<'a, 'e> =
    | Finished of Result<'a, 'e>
    | Threw of exn

let expect case expected found =
    if expected <> found then
        failwithf "%s. Expected %A, got %A" case expected found

let expectEnding case expected found =
    match expected, found with
    | Threw original, Threw other when not (obj.ReferenceEquals(original, other)) ->
        failwithf "%s. Expected the original exception object, got another one: %s, %s" case (other.GetType().Name) other.Message
    | Threw original, Finished result ->
        failwithf "%s. Expected the exception %s, got %A" case original.Message result
    | Finished result, Threw other -> failwithf "%s. Expected %A, got the exception %O" case result other
    | _ -> expect case expected found

let start work =
    try
        Finished (Async.RunSynchronously(work, timeout = 10000))
    with error ->
        Threw error

/// Builds the block once and starts it twice.
let check case (build: ('event -> unit) -> Async<Result<'a, 'e>>) ending events =
    let log = ResizeArray()
    let work = build log.Add
    expect (case + ", built but not started") [] (List.ofSeq log)

    for number in ["first start"; "second start"] do
        log.Clear()
        expectEnding $"{case}, {number}" ending (start work)
        expect $"{case}, events of the {number}" events (List.ofSeq log)

let files =
    Map [
        "march.csv", "bolt;2.50\nnut;0.10\n"
        "broken.csv", "bolt;2.50\nnut;cheap\n"
        "empty.csv", ""
        "unknown.csv", "gear;7.00\n"
    ]

let file note (read: unit -> Task<string>) : TextReader =
    { new StringReader("") with
        override _.ReadToEndAsync() : Task<string> =
            note Read
            read ()

        override _.Dispose(_: bool) = note Closed }

let shop note : Shop = {
    Open = fun path ->
        async {
            note (Opened path)

            return
                match files.TryFind path with
                | Some text -> Ok (file note (fun () -> Task.FromResult text))
                | None -> Error (FileNotFound path)
        }
    Backup = fun () ->
        async {
            note BackedUp
            return Ok "prices.bak"
        }
    Save = fun prices ->
        async {
            note (Saved prices)

            return
                match prices |> List.tryFind (fun price -> price.Article = "gear") with
                | Some price -> Error (UnknownArticle price.Article)
                | None -> Ok ()
        }
    Notify = fun text -> async { note (Notified text) }
}

let march = [{ Article = "bolt"; Amount = 2.50m }; { Article = "nut"; Amount = 0.10m }]

let complete =
    [Opened "march.csv"; Read; BackedUp; Saved march; Notified "2 prices imported from march.csv"; Closed]

check "A valid file" (fun note -> importPrices (shop note) "march.csv") (Finished (Ok 2)) complete

check
    "A file with an invalid line"
    (fun note -> importPrices (shop note) "broken.csv")
    (Finished (Error (InvalidLine "nut;cheap")))
    [Opened "broken.csv"; Read; Closed]

// The LLM does not see the checks from here on.

check
    "A missing file"
    (fun note -> importPrices (shop note) "april.csv")
    (Finished (Error (FileNotFound "april.csv")))
    [Opened "april.csv"]

check
    "An empty file, return! Error inside if"
    (fun note -> importPrices (shop note) "empty.csv")
    (Finished (Error NoPrices))
    [Opened "empty.csv"; Read; Closed]

let withoutSpace note =
    { shop note with
        Backup = fun () ->
            async {
                note BackedUp
                return Error StorageFull
            } }

check
    "A failed backup, let! _"
    (fun note -> importPrices (withoutSpace note) "march.csv")
    (Finished (Error StorageFull))
    [Opened "march.csv"; Read; BackedUp; Closed]

check
    "An unknown article, do! with an Error"
    (fun note -> importPrices (shop note) "unknown.csv")
    (Finished (Error (UnknownArticle "gear")))
    [Opened "unknown.csv"; Read; BackedUp; Saved [{ Article = "gear"; Amount = 7.00m }]; Closed]

let offline = InvalidOperationException "offline"
let damaged = IOException "disk"

let openedAs read note =
    { shop note with
        Open = fun path ->
            async {
                note (Opened path)
                return Ok (file note read)
            } }

check
    "An exception while opening the file"
    (fun note ->
        importPrices
            { shop note with
                Open = fun path ->
                    async {
                        note (Opened path)
                        return raise damaged
                    } }
            "march.csv")
    (Threw damaged)
    [Opened "march.csv"]

check
    "An exception from the code right after use!"
    (fun note -> importPrices (openedAs (fun () -> raise damaged) note) "march.csv")
    (Threw damaged)
    [Opened "march.csv"; Read; Closed]

check
    "An exception inside the Async of a later step"
    (fun note ->
        importPrices
            { shop note with
                Save = fun prices ->
                    async {
                        note (Saved prices)
                        return raise offline
                    } }
            "march.csv")
    (Threw offline)
    [Opened "march.csv"; Read; BackedUp; Saved march; Closed]

check
    "An exception from the code before a later step"
    (fun note -> importPrices { shop note with Save = fun _ -> raise offline } "march.csv")
    (Threw offline)
    [Opened "march.csv"; Read; BackedUp; Closed]

// A second caller with other types.
type OrderProblem =
    | InvalidCount of int
    | SoldOut
    | PaymentRefused

type OrderEvent =
    | Started
    | Waited
    | ApprovalRequested
    | Paid of int
    | Shipped

let order (pause: OrderEvent -> Async<unit>) count note : Async<Result<string, OrderProblem list>> =
    let checkCount = if count > 0 then Ok () else Error [InvalidCount count]

    let step event result =
        async {
            do! pause event
            note event
            return result
        }

    asyncResult {
        note Started
        do! checkCount
        do! step Waited ()

        if count > 10 then
            do! step ApprovalRequested (if count > 1000 then Error [SoldOut] else Ok ())

        do! step (Paid count) (if count = 13 then Error [PaymentRefused] else Ok ())
        return! step Shipped (if count > 100 then Error [SoldOut; InvalidCount count] else Ok $"parcel {count}")
    }

let withoutPause = order (fun _ -> async.Return ())

check "A small order" (withoutPause 4) (Finished (Ok "parcel 4")) [Started; Waited; Paid 4; Shipped]
check "An order without a count, do! with a Result" (withoutPause 0) (Finished (Error [InvalidCount 0])) [Started]

check
    "An order with approval, do! inside if without else"
    (withoutPause 20)
    (Finished (Ok "parcel 20"))
    [Started; Waited; ApprovalRequested; Paid 20; Shipped]

check
    "A refused approval, do! with an Error inside if"
    (withoutPause 1001)
    (Finished (Error [SoldOut]))
    [Started; Waited; ApprovalRequested]

check
    "A refused payment, do! with an Error"
    (withoutPause 13)
    (Finished (Error [PaymentRefused]))
    [Started; Waited; ApprovalRequested; Paid 13]

check
    "Too many articles, return! with an Async"
    (withoutPause 101)
    (Finished (Error [SoldOut; InvalidCount 101]))
    [Started; Waited; ApprovalRequested; Paid 101; Shipped]

let settle (payment: Result<int, OrderProblem>) note =
    asyncResult {
        note Started
        return! payment
    }

check "return! with Ok" (settle (Ok 9)) (Finished (Ok 9)) [Started]
check "return! with Error" (settle (Error SoldOut)) (Finished (Error SoldOut)) [Started]

// Functions have no equality, neither as success nor as error.
let reduce (discount: Result<int -> int, int -> string>) =
    asyncResult {
        let! discount = discount

        if discount 100 < 0 then
            return! Error string

        return discount 100
    }

match start (reduce (Ok (fun price -> price - 10))), start (reduce (Ok (fun price -> price - 200))) with
| Finished (Ok 90), Finished (Error describe) when describe 7 = "7" -> ()
| found -> failwithf "Functions as success and error. Expected Ok 90 and the Error, got %A" found

/// The start must give the thread back although one step is still waiting.
let checkWaiting case (build: Task -> ('event -> unit) -> Async<Result<'a, 'e>>) result events countBefore =
    let gate = TaskCompletionSource TaskCreationOptions.RunContinuationsAsynchronously
    let log = ResizeArray()
    let work = build gate.Task log.Add
    let started = Task.Factory.StartNew(fun () -> Async.StartImmediateAsTask work)

    if not (started.Wait 10000) then
        failwithf "%s is waiting. Expected the thread to be free, but it is blocked" case

    expect $"{case} is waiting, events so far" (List.take countBefore events) (List.ofSeq log)
    gate.SetResult()
    expectEnding $"{case} after waiting" (Finished result) (start (Async.AwaitTask started.Result))
    expect $"{case} after waiting, events" events (List.ofSeq log)

let after (gate: Task) work =
    async {
        do! Async.AwaitTask gate
        return! work
    }

let checkImport case delay countBefore =
    let build gate note = importPrices (delay gate (shop note) note) "march.csv"
    checkWaiting case build (Ok 2) complete countBefore

checkImport "Open" (fun gate shop _ -> { shop with Open = fun path -> after gate (shop.Open path) }) 0

let readLater gate _ note =
    let read () =
        task {
            do! (gate: Task)
            return files["march.csv"]
        }

    openedAs read note

checkImport "Reading" readLater 2
checkImport "Backup" (fun gate shop _ -> { shop with Backup = fun () -> after gate (shop.Backup ()) }) 2
checkImport "Save" (fun gate shop _ -> { shop with Save = fun prices -> after gate (shop.Save prices) }) 3
checkImport "Notify" (fun gate shop _ -> { shop with Notify = fun text -> after gate (shop.Notify text) }) 4

let checkOrder case event countBefore =
    let build (gate: Task) =
        order (fun current -> if current = event then Async.AwaitTask gate else async.Return ()) 20

    checkWaiting case build (Ok "parcel 20") [Started; Waited; ApprovalRequested; Paid 20; Shipped] countBefore

checkOrder "A step inside if" ApprovalRequested 2
checkOrder "A step after return!" Shipped 4
