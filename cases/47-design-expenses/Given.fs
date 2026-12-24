module Given

type ItemForm = {
    Amount: string
    Currency: string
}

type ClaimForm = {
    Account: string
    Items: ItemForm list
}

type FormProblem =
    | InvalidAccount
    | NoItems
    | InvalidAmount of item: int
    | InvalidCurrency of item: int

type Receipt = {
    Number: string
    Total: decimal
}
