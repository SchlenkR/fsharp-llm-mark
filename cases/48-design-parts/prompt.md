Write a parts catalog for a machine builder: a type Catalog and a module Catalog. A part is either bought for a price or assembled from other parts.

- Catalog.empty has no parts.
- Catalog.buy takes a price, a part and a catalog and enters the part as bought.
- Catalog.assemble takes the components, a part and a catalog and enters the part as assembled. The components are a list of PartNumber * int, the number is the quantity. If a component appears twice, its quantities add up.
- Both return a Result with the new catalog or a CatalogError. The catalog passed in stays as it was. If the part exists already, its entry is replaced, and the cost of everything that uses it changes too.
- Catalog.cost takes a part and a catalog and returns a decimal option: None for a part that is not in the catalog, otherwise the price, or the sum over the components of quantity times cost.

All arguments are curried. The errors:

- buy: NegativePrice for a price below zero.
- assemble checks in this order: NoComponents for an empty list, InvalidQuantity with the first component whose quantity is below one, UnknownPart with the first component that is not in the catalog yet, Cycle if the part would contain itself, directly or through other parts.
- Cycle names the parts on the cycle, each once. The first is the part to enter, every part contains the next one, and the last contains the first. If there are several cycles, any of them will do.

A Catalog never contains a cycle or a missing component. Other files get one only from the functions above and can neither build nor change one in another way. Parts are shared by many assemblies, so cost and the search for cycles must not follow the same part again and again: 40 levels with two parts each, where both use both parts of the level below, take less than a second. The representation is up to you.

This file is compiled before yours. Open it and do not repeat its types:

```fsharp
module Given

type PartNumber = PartNumber of string

type CatalogError =
    | NegativePrice
    | NoComponents
    | InvalidQuantity of PartNumber
    | UnknownPart of PartNumber
    | Cycle of PartNumber list
```
