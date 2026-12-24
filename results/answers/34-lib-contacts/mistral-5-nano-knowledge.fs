module Solution

open System
open Giraffe.ViewEngine
open Given

let private attr name value = KeyValueAttribute(name, value)

let private mailNodes (contact: Contact) =
    match contact.Mail with
    | Some address ->
        [ a [ attr "href" ("mailto:" + address) ] [ str address ] ]
    | None -> []

let private contactRow (page: Page) (loadNextPage: bool) (contact: Contact) =
    let paginationAttributes =
        if loadNextPage then
            let search = Uri.EscapeDataString page.Search
            let nextPage = page.Number + 1
            let url = $"/contacts?search={search}&page={nextPage}"

            [
                attr "hx-get" url
                attr "hx-trigger" "revealed"
                attr "hx-swap" "afterend"
            ]
        else
            []

    tr (attr "id" $"contact-{contact.Id}" :: paginationAttributes) [
        td [] [ str contact.Name ]
        td [] (mailNodes contact)
        td [] [
            button [
                attr "type" "button"
                attr "hx-delete" $"/contacts/{contact.Id}"
                attr "hx-confirm" $"Delete {contact.Name}?"
                attr "hx-target" "closest tr"
                attr "hx-swap" "outerHTML"
            ] [ str "Delete" ]
        ]
    ]

let private counter page =
    let label = if page.Total = 1 then "contact" else "contacts"

    span [
        attr "id" "total"
        attr "hx-swap-oob" "true"
    ] [ str $"{page.Total} {label}" ]

let contactRows (page: Page) : XmlNode list =
    let rows =
        match page.Contacts with
        | [] ->
            [
                tr [] [
                    td [ attr "colspan" "3" ] [
                        str $"No contacts for \"{page.Search}\""
                    ]
                ]
            ]
        | contacts ->
            let lastIndex = contacts.Length - 1

            contacts
            |> List.mapi (fun index contact ->
                contactRow page (page.HasMore && index = lastIndex) contact)

    rows @ [ counter page ]
