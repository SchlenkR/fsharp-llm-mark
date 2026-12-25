module Given

type Node =
    | Value of string
    | Group of Map<string, Node>

type Conflict = {
    Path: string list
    Mine: Node option
    Theirs: Node option
}
