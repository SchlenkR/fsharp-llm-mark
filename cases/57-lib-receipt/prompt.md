Describe an HTTP request with FsHttp 15.0.3 that uploads a receipt. Write uploadRequest, which takes the address of the server, an access token and a Receipt as curried arguments and returns the finished request. It is not sent.

- The method is PUT. The address is the server address followed by /receipts/ and the number of the receipt, for example `https://api.example.org/receipts/2026-17`. The server address has no slash at the end. The number may contain any characters, such as a slash or a space, and stays one segment of the path.
- The query has shop with the name of the shop, then one tag for every tag, in the order of the list. Shop and tags may contain any characters, such as & or umlauts.
- The header Authorization carries the token as a Bearer token, Accept is application/json. Idempotency-Key is the number of the receipt with every character that is not a letter a to z, A to Z or a digit replaced by a hyphen.
- The body is multipart form data. The first part is called file. It has the bytes of the receipt, its file name and the content type application/pdf. The second part is called note and has the text of the note. It is missing if there is no note.

This file is compiled before yours. Open it and do not repeat its types:

```fsharp
module Given

type Receipt = {
    Number: string
    Shop: string
    Tags: string list
    Note: string option
    FileName: string
    Content: byte array
}
```
