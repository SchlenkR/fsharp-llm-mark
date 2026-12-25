module Solution

open System
open Giraffe.ViewEngine
open Giraffe.ViewEngine.Htmx
open Given

let contactRows (page: Page) : XmlNode list =
    let nextUrl =
        $"/contacts?search={Uri.EscapeDataString page.Search}&page={page.Number + 1}"

    let contactRow (extra: XmlAttribute list) (contact: Contact) : XmlNode =
        tr ([ _id $"contact-{contact.Id}" ] @ extra) [
            td [] [ str contact.Name ]
            td [] (
                match contact.Mail with
                | Some mail -> [ a [ _href $"mailto:{mail}" ] [ str mail ] ]
                | None -> []
            )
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

    let rows =
        match page.Contacts with
        | [] -> [
            tr [] [ td [ _colspan "3" ] [ str $"No contacts for \"{page.Search}\"" ] ] ]
        | contacts ->
            let last = List.length contacts - 1
            contacts
            |> List.mapi (fun index contact ->
                if page.HasMore && index = last then
                    contactRow
                        [ _hxGet nextUrl; _hxTrigger "revealed"; _hxSwap "afterend" ]
                        contact
                else
                    contactRow [] contact)

    let total =
        match page.Total with
        | 1 -> "1 contact"
        | total -> $"{total} contacts"

    rows @ [ span [ _id "total"; _hxSwapOob "true" ] [ str total ] ]
