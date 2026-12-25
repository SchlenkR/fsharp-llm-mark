module Solution

open System
open Giraffe.ViewEngine
open Giraffe.ViewEngine.Htmx
open Given

let private contactRow (contact: Contact) (extra: XmlAttribute list) : XmlNode =
    let mailNodes =
        match contact.Mail with
        | Some mail -> [ a [ _href $"mailto:{mail}" ] [ str mail ] ]
        | None -> []
    tr ([ _id $"contact-{contact.Id}" ] @ extra) [
        td [] [ str contact.Name ]
        td [] mailNodes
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

let private loadMoreAttributes (page: Page) : XmlAttribute list =
    let search = Uri.EscapeDataString page.Search
    let nextPage = page.Number + 1
    [
        _hxGet $"/contacts?search={search}&page={nextPage}"
        _hxTrigger "revealed"
        _hxSwap "afterend"
    ]

let contactRows (page: Page) : XmlNode list =
    let rows =
        match page.Contacts with
        | [] ->
            [ tr [] [ td [ _colspan "3" ] [ str $"No contacts for \"{page.Search}\"" ] ] ]
        | contacts ->
            let lastIndex = List.length contacts - 1
            contacts
            |> List.mapi (fun index contact ->
                let extra =
                    if page.HasMore && index = lastIndex then
                        loadMoreAttributes page
                    else
                        []
                contactRow contact extra)
    let totalText =
        if page.Total = 1 then "1 contact"
        else $"{page.Total} contacts"
    let totalSpan =
        span [ _id "total"; _hxSwapOob "true" ] [ str totalText ]
    rows @ [ totalSpan ]
