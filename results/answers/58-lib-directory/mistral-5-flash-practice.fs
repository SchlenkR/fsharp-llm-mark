module Solution

open System
open Giraffe.ViewEngine
open Giraffe.ViewEngine.Htmx.Attributes
open Given

let private nextPageUrl (page: Page) =
    let search = Uri.EscapeDataString(page.Search)
    $"/contacts?search={search}&page={page.Number + 1}"

let private contactRow (page: Page) (loadNext: bool) (contact: Contact) : XmlNode =
    let nextPageAttributes =
        if loadNext then
            [ _hxGet (nextPageUrl page)
              _hxTrigger "revealed"
              _hxSwap "afterend" ]
        else
            []

    let deleteButton =
        button [
            _type "button"
            _hxDelete $"/contacts/{contact.Id}"
            _hxConfirm $"Delete {contact.Name}?"
            _hxTarget "closest tr"
            _hxSwap "outerHTML"
        ] [ str "Delete" ]

    let addressCell =
        match contact.Mail with
        | Some address ->
            td [] [
                a [ _href $"mailto:{address}" ] [ str address ]
            ]
        | None -> td [] []

    tr (_id $"contact-{contact.Id}" :: nextPageAttributes) [
        td [] [ str contact.Name ]
        addressCell
        td [] [ deleteButton ]
    ]

let private emptyRow (search: string) =
    tr [] [
        td [ _colspan "3" ] [ str $"No contacts for \"{search}\"" ]
    ]

let private totalCounter (total: int) =
    let noun = if total = 1 then "contact" else "contacts"
    span [ _id "total"; _hxSwapOob "true" ] [ str $"{total} {noun}" ]

let contactRows (page: Page) : XmlNode list =
    let rows =
        match page.Contacts with
        | [] -> [ emptyRow page.Search ]
        | contacts ->
            let lastIndex = List.length contacts - 1
            contacts
            |> List.mapi (fun index contact ->
                contactRow page (page.HasMore && index = lastIndex) contact)

    rows @ [ totalCounter page.Total ]
