module Solution

open Giraffe.ViewEngine
open Giraffe.ViewEngine.Htmx.Attributes
open Given

let private deleteButton (contact: Contact) =
    button [
        _type "button"
        _hxDelete $"/contacts/{contact.Id}"
        _hxConfirm $"Delete {contact.Name}?"
        _hxTarget "closest tr"
        _hxSwap "outerHTML"
    ] [ str "Delete" ]

let private mailCell (contact: Contact) =
    match contact.Mail with
    | Some mail -> td [] [ a [ _href $"mailto:{mail}" ] [ str mail ] ]
    | None -> td [] []

let private contactRow (extra: XmlAttribute list) (contact: Contact) =
    tr ([ _id $"contact-{contact.Id}" ] @ extra) [
        td [] [ str contact.Name ]
        mailCell contact
        td [] [ deleteButton contact ]
    ]

let private nextPageUrl (page: Page) =
    let search = System.Uri.EscapeDataString(page.Search)
    $"/contacts?search={search}&page={page.Number + 1}"

let private sentinelRow (page: Page) (contact: Contact) =
    contactRow [
        _hxGet (nextPageUrl page)
        _hxTrigger "revealed once"
        _hxTarget "this"
        _hxSwap "afterend"
    ] contact

let private emptyRow (page: Page) =
    tr [] [
        td [ _colspan "3" ] [ str $"No contacts for \"{page.Search}\"" ]
    ]

let private totalSpan (page: Page) =
    let text =
        if page.Total = 1 then "1 contact"
        else $"{page.Total} contacts"
    span [ _id "total"; _hxSwapOob "true" ] [ str text ]

let contactRows (page: Page) : XmlNode list =
    match page.Contacts with
    | [] ->
        [ emptyRow page; totalSpan page ]
    | contacts ->
        let last = contacts.Length - 1
        let rows =
            contacts
            |> List.mapi (fun i contact ->
                if page.HasMore && i = last then sentinelRow page contact
                else contactRow [] contact)
        rows @ [ totalSpan page ]
