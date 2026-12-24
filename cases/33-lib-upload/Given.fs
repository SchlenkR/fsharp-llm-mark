module Given

type Receipt = {
    Number: string
    Shop: string
    Tags: string list
    Note: string option
    FileName: string
    Content: byte array
}
