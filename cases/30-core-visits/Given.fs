module Given

type Event = {
    User: string
    At: int
    Page: string
}

type Visit = {
    User: string
    First: int
    Last: int
    Pages: string list
}
