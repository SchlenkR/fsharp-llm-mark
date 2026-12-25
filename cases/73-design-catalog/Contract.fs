module Contract

open Given
open Solution

let wheel, spoke, rim = PartNumber "wheel", PartNumber "spoke", PartNumber "rim"

let workshop: Result<Catalog, CatalogError> =
    Catalog.empty
    |> Catalog.buy spoke 0.25m
    |> Result.bind (Catalog.buy rim 30m)
    |> Result.bind (Catalog.assemble wheel [spoke, 32; rim, 1])
