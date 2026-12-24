module Solution

open Giraffe.ViewEngine
open Giraffe.ViewEngine.Htmx
open Given

let private addressCell (contact: Contact) =
    match contact.Mail with
    | Some mail -> a [ _href $"mailto:{mail}" ] [ str mail ]
    | None -> emptyText

let private deleteButton (contact: Contact) =
    button [
        _type "button"
        _hxDelete $"/contacts/{contact.Id}"
        _hxConfirm $"Delete {contact.Name}?"
        _hxTarget "closest tr"
        _hxSwap "outerHTML"
    ] [ str "Delete" ]

let private contactRow extra (contact: Contact) =
    tr ([ _id $"contact-{contact.Id}" ] @ extra) [
        td [] [ str contact.Name ]
        td [] [ addressCell contact ]
        td [] [ deleteButton contact ]
    ]

let contactRows (page: Page) : XmlNode list =
    let rows =
        if List.isEmpty page.Contacts then
            [
                tr [] [
                    td [ _colspan "3" ] [ str ("No contacts for \"" + page.Search + "\"") ]
                ]
            ]
        else
            let rows = page.Contacts |> List.map (contactRow [])

            if page.HasMore then
                let amp = string (char 38)
                let extra =
                    [
                        _hxGet ("/contacts?search=" + System.Uri.EscapeDataString page.Search + amp + "page=" + string (page.Number + 1))
                        _hxTrigger "revealed once"
                        _hxSwap "afterend"
                    ]

                let last = List.last page.Contacts
                List.removeAt (List.length rows - 1) rows @ [ contactRow extra last ]
            else rows

    let noun = if page.Total = 1 then "contact" else "contacts"
    let total = span [ _id "total"; _hxSwapOob "true" ] [ str $"{page.Total} {noun}" ]
    rows @ [ total ]
