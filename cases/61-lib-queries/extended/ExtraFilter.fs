module Given

[<RequireQualifiedAccess>]
type Literal =
    | Number of int
    | Text of string

type Comparison =
    | Equal
    | Less
    | Greater

type Filter =
    | Compare of field: string * Comparison * Literal
    | Not of Filter
    | And of Filter * Filter
    | Or of Filter * Filter
    | ExtraFilter of Filter

type FilterError =
    | UnknownField of string
    | TypeMismatch of field: string
