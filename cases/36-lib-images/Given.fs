module Given

type Mode =
    | Simulate
    | Delete

type Command =
    | ResizeImages of width: int * files: string list
    | CleanUp of Mode
