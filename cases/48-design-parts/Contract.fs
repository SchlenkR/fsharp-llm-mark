module Contract

open Given
open Solution

let wheel, spoke, rim = PartNumber "wheel", PartNumber "spoke", PartNumber "rim"

let workshop: Result<Catalog, CatalogError> =
    Catalog.empty
    |> Catalog.buy 0.25m spoke
    |> Result.bind (Catalog.buy 30m rim)
    |> Result.bind (Catalog.assemble [spoke, 32; rim, 1] wheel)

let costs (parts: PartNumber list) (catalog: Catalog) : decimal option list =
    parts |> List.map (fun part -> Catalog.cost part catalog)
