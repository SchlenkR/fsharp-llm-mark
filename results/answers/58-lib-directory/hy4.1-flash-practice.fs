module Solution

open System
open Giraffe.ViewEngine
open Giraffe.ViewEngine.Htmx
open Given

let private contactRow (extra: XmlAttribute list) (contact: Contact) : XmlNode =
    tr ([ _id $"contact-{contact.Id}" ] @ extra) [
        td [] [ str contact.Name ]
        td [] [
            match contact.Mail with
            | Some mail -> a [ _href $"mailto:{mail}" ] [ str mail ]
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

let private nextPageAttributes (page: Page) : XmlAttribute list =
    [
        _hxGet $"/contacts?search={Uri.EscapeDataString page.Search}&page={page.Number + 1}"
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
            let lastIndex = List.length contacts - 1
            contacts
            |> List.mapi (fun i contact ->
                let extra = if page.HasMore && i = lastIndex then nextPageAttributes page else []
                contactRow extra contact)

    let totalText =
        match page.Total with
        | 1 -> "1 contact"
        | n -> $"{n} contacts"

    rows @ [
        span [ _id "total"; _hxSwapOob "true" ] [ str totalText ]
    ]
