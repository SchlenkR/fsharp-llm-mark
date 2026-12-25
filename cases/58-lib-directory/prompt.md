Render one page of a contact list for HTMX with Giraffe.ViewEngine 1.4.0 and Oneiro.Giraffe.ViewEngine.Htmx 1.0.0. Write contactRows, which takes a Page and returns an XmlNode list: the rows of a table body, followed by an update of the counter outside the table.

- Every contact gets a tr with the id contact-7 for the Id 7 and three td: the name, the address and a button. The address is a link to mailto: with the address as its text. Without an address the cell is empty.
- The button has the text Delete and the type button. It sends DELETE to /contacts/7 and asks first with `Delete Ada?`, with the name of the contact. The answer replaces the whole row of the button. The row is found as the nearest tr around the button, not by its id.
- If there are more pages, the last tr of the list loads the next page once it scrolls into view, and the new rows are added after it. This row is a contact row with the additional HTMX attributes. The request is a GET to /contacts with the query parameters search and page, in this order. The search text may contain any characters.
- If the page has no contacts, there is a single tr with one td that spans all three columns and has the text `No contacts for "xyz"`, with the search text.
- At the end there is a span with the id total and the text `1 contact`, `0 contacts` or `12 contacts` for Total. HTMX swaps it in out of band, in place of the element with the same id.

Names, addresses and search texts come from users. They must appear on the page as they are, never as markup.

This file is compiled before yours. Open it and do not repeat its types:

```fsharp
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
```
