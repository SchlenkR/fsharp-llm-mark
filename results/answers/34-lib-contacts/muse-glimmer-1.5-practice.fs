module Solution

open Giraffe.ViewEngine
open Giraffe.ViewEngine.Htmx.Attributes
open Given
open System

let private contactRow (extra: XmlAttribute list) (contact: Contact) : XmlNode =
    let mailCell =
        match contact.Mail with
        | Some mail -> td [] [ a [ _href $"mailto:{mail}" ] [ str mail ] ]
        | None -> td [] []
    tr ([ _id $"contact-{contact.Id}" ] @ extra) [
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
        if page.Contacts.IsEmpty then
            [ tr [] [ td [ _colspan "3" ] [ str $"No contacts for \"{page.Search}\"" ] ] ]
        else
            let url =
                $"/contacts?search={Uri.EscapeDataString page.Search}&page={page.Number + 1}"
            let extra =
                if page.HasMore then
                    [
                        _hxGet url
                        _hxTrigger "revealed once"
                        _hxSwap "afterend"
                        _hxTarget "this"
                    ]
                else
                    []
            page.Contacts
            |> List.mapi (fun i contact ->
                contactRow (if i = page.Contacts.Length - 1 then extra else []) contact)
    let totalText =
        match page.Total with
        | 1 -> "1 contact"
        | n -> $"{n} contacts"
    rows @ [ span [ _id "total"; _hxSwapOob "true" ] [ str totalText ] ]
