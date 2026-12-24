module Solution

open System
open Giraffe.ViewEngine
open Given

let private contactRow (page: Page) (isLast: bool) (contact: Contact) =
    let mutable attributes = [ attr "id" $"contact-{contact.Id}" ]

    if isLast && page.HasMore then
        let search = Uri.EscapeDataString(page.Search)
        let nextPage = page.Number + 1

        attributes <-
            attributes
            @ [
                attr "hx-get" $"/contacts?search={search}&page={nextPage}"
                attr "hx-trigger" "revealed"
                attr "hx-swap" "afterend"
            ]

    let address =
        match contact.Mail with
        | Some value ->
            a [ attr "href" $"mailto:{value}" ] [ str value ]
        | None ->
            str ""

    tr attributes [
        td [] [ str contact.Name ]
        td [] [ address ]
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
            let lastIndex = List.length contacts - 1

            contacts
            |> List.mapi (fun index contact ->
                contactRow page (index = lastIndex) contact
            )

    let totalText =
        if page.Total = 1 then "1 contact"
        else $"{page.Total} contacts"

    rows
    @ [
        span [
            attr "id" "total"
            attr "hx-swap-oob" "true"
        ] [ str totalText ]
    ]
