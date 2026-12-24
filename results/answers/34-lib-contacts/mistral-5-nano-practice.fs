module Solution

open System
open Giraffe.ViewEngine
open Giraffe.ViewEngine.Htmx
open Given

let private contactRow attributes (contact: Contact) =
    let address =
        match contact.Mail with
        | Some mail -> a [ _href ("mailto:" + mail) ] [ str mail ]
        | None -> emptyText

    tr (attributes @ [ _id $"contact-{contact.Id}" ]) [
        td [] [ str contact.Name ]
        td [] [ address ]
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

let private nextPageAttributes (page: Page) =
    let search = Uri.EscapeDataString page.Search
    [
        _hxGet $"/contacts?search={search}&page={page.Number + 1}"
        _hxTrigger "revealed once"
        _hxSwap "afterend"
    ]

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
            contacts
            |> List.mapi (fun index contact ->
                let isLast = index = contacts.Length - 1
                let attributes =
                    if page.HasMore && isLast then nextPageAttributes page else []
                contactRow attributes contact)

    let noun = if page.Total = 1 then "contact" else "contacts"
    rows @ [
        span [ _id "total"; _hxSwapOob "true" ] [ str $"{page.Total} {noun}" ]
    ]
