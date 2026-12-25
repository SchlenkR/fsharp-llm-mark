Write the core of a warehouse that sets goods aside for orders: a type Warehouse and a module Warehouse.

- Warehouse.empty has no pieces and no reservations.
- Warehouse.receive takes a quantity, an item and a warehouse and adds the pieces.
- Warehouse.reserve takes an order, a quantity, an item and a warehouse and sets free pieces aside for the order. An order can reserve several items, and the same item more than once.
- Warehouse.ship takes an order and a warehouse. All pieces reserved for the order leave the warehouse.
- Warehouse.cancel takes an order and a warehouse. All pieces reserved for the order are free again.
- Warehouse.undo takes a warehouse and takes back the latest receive, reserve, ship or cancel that has not been taken back yet. Repeated calls go further back.
- Warehouse.stock takes an item and a warehouse and returns a Stock: Total counts all pieces in the warehouse, Free those that are not reserved. An item that was never received has none.

All arguments are curried. The functions that change something return a Result with the new warehouse or a Problem. The warehouse passed in stays as it was. The problems:

- receive and reserve: InvalidQuantity for a quantity below one.
- reserve: NotEnough with the number of free pieces if there are fewer than asked for.
- ship and cancel: NothingReserved for an order without reservations.
- undo: NothingToUndo if nothing is left to take back.

All quantities and totals fit into an int. Other files get a Warehouse only from the functions above. They can neither build nor change one in another way. The representation is up to you. Choose one in which every fact is stored only once.

This file is compiled before yours. Open it and do not repeat its types:

```fsharp
module Given

type Item = Item of string
type Order = Order of string

type Stock = { Total: int; Free: int }

type Problem =
    | InvalidQuantity
    | NotEnough of free: int
    | NothingReserved
    | NothingToUndo
```
