module Solution

open System
open Giraffe.ViewEngine
open Giraffe.ViewEngine.Htmx.Attributes
open Given

let private rowCells (contact: Contact) : XmlNode list =
    let addressCell =
        match contact.Mail with
        | Some mail -> td [] [ a [ _href $"mailto:{mail}" ] [ str mail ] ]
        | None -> td [] []

    [
        td [] [ str contact.Name ]
        addressCell
        td [] [
            button [
                _type "button"
                _hxDelete $"/contacts/{contact.Id}"
                _hxConfirm $"Delete {contact.Name}?"
                _hxTarget "closest tr"
                _hxSwap "outerHTML"
            ] [ str "Delete" ]
        ]
    ]

let private contactRow (contact: Contact) : XmlNode =
    tr [ _id $"contact-{contact.Id}" ] (rowCells contact)

let private nextPageRow (page: Page) (contact: Contact) : XmlNode =
    let search = Uri.EscapeDataString page.Search
    let url = $"/contacts?search={search}&page={page.Number + 1}"
    tr [
        _id $"contact-{contact.Id}"
        _hxGet url
        _hxTrigger "revealed"
        _hxSwap "afterend"
    ] (rowCells contact)

let contactRows (page: Page) : XmlNode list =
    let rows =
        match page.Contacts with
        | [] ->
            [
                tr [] [
                    td [ _colspan "3" ] [ str $"No contacts for \"{page.Search}\"" ]
                ]
            ]
        | contacts ->
            let lastIndex = List.length contacts - 1
            contacts
            |> List.mapi (fun index contact ->
                if page.HasMore && index = lastIndex then
                    nextPageRow page contact
                else
                    contactRow contact)

    let totalText =
        if page.Total = 1 then "1 contact"
        else $"{page.Total} contacts"

    rows @ [
        span [ _hxSwapOob "true"; _id "total" ] [ str totalText ]
    ]
