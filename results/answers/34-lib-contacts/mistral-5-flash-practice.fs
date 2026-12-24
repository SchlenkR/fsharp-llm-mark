module Solution

open System
open Giraffe.ViewEngine
open Giraffe.ViewEngine.Htmx
open Given

let private contactRow (page: Page) (isLast: bool) (contact: Contact) =
    let paginationAttributes =
        if isLast && page.HasMore then
            let search = Uri.EscapeDataString page.Search
            [ _hxGet $"/contacts?search={search}&page={page.Number + 1}"
              _hxTrigger "revealed once"
              _hxTarget "this"
              _hxSwap "afterend" ]
        else
            []

    let mailCell =
        match contact.Mail with
        | Some address -> td [] [ a [ _href $"mailto:{address}" ] [ str address ] ]
        | None -> td [] []

    tr (_id $"contact-{contact.Id}" :: paginationAttributes) [
        td [] [ str contact.Name ]
        mailCell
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

let contactRows (page: Page) : XmlNode list =
    let rows =
        match page.Contacts with
        | [] ->
            [ tr [] [
                td [ _colspan "3" ] [ str $"No contacts for \"{page.Search}\"" ]
              ] ]
        | contacts ->
            contacts
            |> List.mapi (fun index contact ->
                contactRow page (index = contacts.Length - 1) contact)

    let totalText =
        if page.Total = 1 then "1 contact"
        else $"{page.Total} contacts"

    rows @ [
        span [ _id "total"; _hxSwapOob "true" ] [ str totalText ]
    ]
