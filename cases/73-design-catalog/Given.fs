module Given

type PartNumber = PartNumber of string

type CatalogError =
    | NegativePrice
    | NoComponents
    | InvalidQuantity of PartNumber
    | UnknownPart of PartNumber
    | Cycle of PartNumber list
