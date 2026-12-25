module Contract

open Solution

let finished =
    Repair.accept "tandem"
    |> Repair.quote 120.5m
    |> Repair.approve
    |> Repair.finish "new brakes"

let declined = Repair.accept "scooter" |> Repair.quote 80m |> Repair.decline "too expensive"

let board: Repair list = [
    Accepted (Repair.accept "bike")
    Quoted (Repair.accept "trailer" |> Repair.quote 45m)
    Approved (Repair.accept "racer" |> Repair.quote 0.9m |> Repair.approve)
    Declined declined
    Finished finished
]

let lines (repairs: Repair list) : string list = List.map Repair.describe repairs

let approveAll (repairs: Repair list) : Repair list =
    repairs
    |> List.map (fun repair ->
        match repair with
        | Quoted it -> Approved (Repair.approve it)
        | Accepted _
        | Approved _
        | Declined _
        | Finished _ -> repair)

let income (repairs: Repair list) : decimal =
    repairs
    |> List.sumBy (fun repair ->
        match repair with
        | Finished it -> Repair.invoice it
        | Accepted _
        | Quoted _
        | Approved _
        | Declined _ -> 0m)
