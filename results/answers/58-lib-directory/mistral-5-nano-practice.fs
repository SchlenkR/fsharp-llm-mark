module Solution

open System
open Giraffe.ViewEngine
open Giraffe.ViewEngine.Htmx
open Given

let private contactRow (page: Page) (contact: Contact) loadNext =
    let loadingAttributes =
        if loadNext then
            [ _hxGet $"/contacts?search={Uri.EscapeDataString page.Search}&page={page.Number + 1}"
              _hxTrigger "revealed once"
              _hxSwap "afterend"
              _hxTarget "this" ]
        else
            []

    tr ([ _id $"contact-{contact.Id}" ] @ loadingAttributes) [
        td [] [ str contact.Name ]
        td [] [
            match contact.Mail with
            | Some mail -> yield a [ _href $"mailto:{mail}" ] [ str mail ]
            | None -> ()
        ]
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
        if List.isEmpty page.Contacts then
            [ tr [] [
                td [ _colspan "3" ] [ str $"No contacts for \"{page.Search}\"" ]
            ] ]
        else
            let lastIndex = page.Contacts.Length - 1
            page.Contacts
            |> List.mapi (fun index contact ->
                contactRow page contact (page.HasMore && index = lastIndex))

    let countText =
        if page.Total = 1 then "1 contact" else $"{page.Total} contacts"

    rows @ [ span [ _id "total"; _hxSwapOob "true" ] [ str countText ] ]
