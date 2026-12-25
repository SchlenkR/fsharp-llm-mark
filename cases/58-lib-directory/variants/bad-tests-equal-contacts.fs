module Solution

open System
open Giraffe.ViewEngine
open Giraffe.ViewEngine.Htmx
open Given

let private contactRow extra contact =
    tr [ _id $"contact-{contact.Id}"; yield! extra ] [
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

let private loadNext page = [
    _hxGet $"/contacts?search={Uri.EscapeDataString page.Search}&page={page.Number + 1}"
    _hxTrigger "revealed"
    _hxSwap "afterend"
]

let private counter total =
    let noun = if total = 1 then "contact" else "contacts"
    span [ _id "total"; _hxSwapOob "true" ] [ str $"{total} {noun}" ]

let contactRows page = [
    match List.tryLast page.Contacts with
    | None -> tr [] [ td [ _colspan "3" ] [ str $"No contacts for \"{page.Search}\"" ] ]
    | Some last ->
        for contact in page.Contacts do
            contactRow (if page.HasMore && contact = last then loadNext page else []) contact

    counter page.Total
]
