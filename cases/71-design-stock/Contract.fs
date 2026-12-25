module Contract

open Given
open Solution

let bolt, nut = Item "bolt", Item "nut"
let ada, bo = Order "ada", Order "bo"

let reserved: Result<Warehouse, Problem> =
    Warehouse.empty
    |> Warehouse.receive 10 bolt
    |> Result.bind (Warehouse.reserve ada 3 bolt)

let shippedByMistake: Result<Warehouse, Problem> =
    reserved
    |> Result.bind (Warehouse.ship ada)
    |> Result.bind Warehouse.undo

let stocks (items: Item list) (warehouse: Warehouse) : Stock list =
    items |> List.map (fun item -> Warehouse.stock item warehouse)
