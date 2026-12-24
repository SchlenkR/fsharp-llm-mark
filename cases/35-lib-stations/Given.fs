module Given

type Station = {
    Name: string
    Height: int option
}

type ReadError =
    | NotJson
    | InvalidStation of position: int
