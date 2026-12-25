module Given

type Item = Item of string
type Order = Order of string

type Stock = { Total: int; Free: int }

type Problem =
    | InvalidQuantity
    | NotEnough of free: int
    | NothingReserved
    | NothingToUndo
