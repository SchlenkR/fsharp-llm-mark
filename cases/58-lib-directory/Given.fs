module Given

type Contact = {
    Id: int
    Name: string
    Mail: string option
}

type Page = {
    Search: string
    Number: int
    HasMore: bool
    Total: int
    Contacts: Contact list
}
