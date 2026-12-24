module Solution

open System
open System.Text
open Giraffe.ViewEngine
open Given

module private Safe =

    /// Encodes a value so that it can never be read back as markup.
    let encode (value: string) : string =
        if isNull value then
            String.Empty
        else
            let builder = StringBuilder(value.Length)

            for c in value do
                match c with
                | '&' -> builder.Append("&amp;") |> ignore
                | '<' -> builder.Append("&lt;") |> ignore
                | '>' -> builder.Append("&gt;") |> ignore
                | '"' -> builder.Append("&quot;") |> ignore
                | _ -> builder.Append(c) |> ignore

            builder.ToString()

    /// A text node that is always rendered as text, never as markup.
    let txt (value: string) : XmlNode = str (encode value)

    /// An attribute whose value is escaped before it is written.
    let attr (name: string) (value: string) : XmlNodeAttr = _attr name (encode value)

    /// Escapes a value so that it can be used as a query parameter.
    let url (value: string) : string =
        if isNull value then String.Empty else Uri.EscapeDataString value

module private Htmx =

    let get (url: string) : XmlNodeAttr = Safe.attr "hx-get" url

    let delete (url: string) : XmlNodeAttr = Safe.attr "hx-delete" url

    let confirm (message: string) : XmlNodeAttr = Safe.attr "hx-confirm" message

    let target (value: string) : XmlNodeAttr = Safe.attr "hx-target" value

    let swap (value: string) : XmlNodeAttr = Safe.attr "hx-swap" value

    let trigger (value: string) : XmlNodeAttr = Safe.attr "hx-trigger" value

    let swapOob (value: string) : XmlNodeAttr = Safe.attr "hx-swap-oob" value

module private Rows =

    let private contactId (contact: Contact) : string =
        sprintf "contact-%d" contact.Id

    let private deleteUrl (contact: Contact) : string =
        sprintf "/contacts/%d" contact.Id

    let private nextPageUrl (page: Page) : string =
        sprintf "/contacts?search=%s&page=%d" (Safe.url page.Search) (page.Number + 1)

    let private mailCell (contact: Contact) : XmlNode list =
        match contact.Mail with
        | Some mail -> [ a [_href ("mailto:" + mail)] [ Safe.txt mail ] ]
        | None -> []

    let private contactRow (extra: XmlNodeAttr list) (contact: Contact) : XmlNode =
        tr (_id (contactId contact) :: extra) [
            td [] [ Safe.txt contact.Name ]
            td [] (mailCell contact)
            td [] [
                button [
                    _type "button"
                    Htmx.delete (deleteUrl contact)
                    Htmx.confirm (sprintf "Delete %s?" contact.Name)
                    Htmx.target "closest tr"
                    Htmx.swap "outerHTML"
                ] [ Safe.txt "Delete" ]
            ]
        ]

    /// Attributes that turn a contact row into the loader for the next page.
    let private loadMore (page: Page) : XmlNodeAttr list =
        [ Htmx.get (nextPageUrl page)
          Htmx.trigger "revealed"
          Htmx.swap "afterend" ]

    let private emptyRow (page: Page) : XmlNode =
        tr [] [
            td [ Safe.attr "colspan" "3" ] [
                Safe.txt (sprintf "No contacts for \"%s\"" page.Search)
            ]
        ]

    let private totalText (total: int) : string =
        if total = 1 then "1 contact" else sprintf "%d contacts" total

    let private totalRow (page: Page) : XmlNode =
        span [ _id "total"; Htmx.swapOob "true" ] [ Safe.txt (totalText page.Total) ]

    let rows (page: Page) : XmlNode list =
        let body =
            match page.Contacts with
            | [] -> [ emptyRow page ]
            | contacts ->
                let last = List.length contacts - 1

                contacts
                |> List.mapi (fun index contact ->
                    if page.HasMore && index = last then
                        contactRow (loadMore page) contact
                    else
                        contactRow [] contact)

        body @ [ totalRow page ]

/// The rows of the table body, followed by the out of band counter.
let contactRows (page: Page) : XmlNode list = Rows.rows page
