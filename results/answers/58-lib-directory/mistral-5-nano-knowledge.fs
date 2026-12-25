module Solution

open Giraffe.ViewEngine
open Given

let private mailCell (mail: string option) =
    match mail with
    | Some address ->
        td [] [ a [ _href $"mailto:{address}" ] [ str address ] ]
    | None ->
        td [] []

let private contactRow extraAttributes (contact: Contact) =
    tr ([ _id $"contact-{contact.Id}" ] @ extraAttributes) [
        td [] [ str contact.Name ]
        mailCell contact.Mail
        td [] [
            button [
                _type "button"
                attr "hx-delete" $"/contacts/{contact.Id}"
                attr "hx-confirm" $"Delete {contact.Name}?"
                attr "hx-target" "closest tr"
                attr "hx-swap" "outerHTML"
            ] [ str "Delete" ]
        ]
    ]

let contactRows (page: Page) : XmlNode list =
    let nextPageUrl =
        let encodedSearch = System.Uri.EscapeDataString(page.Search)
        let nextPage = page.Number + 1
        $"/contacts?search={encodedSearch}&page={nextPage}"

    let rows =
        match page.Contacts with
        | [] ->
            let emptyRow =
                tr [] [
                    td [ attr "colspan" "3" ] [
                        str $"No contacts for \"{page.Search}\""
                    ]
                ]
            [ emptyRow ]
        | contacts ->
            let lastIndex = contacts.Length - 1
            contacts
            |> List.mapi (fun index contact ->
                let extraAttributes =
                    if page.HasMore && index = lastIndex then
                        [ attr "hx-get" nextPageUrl
                          attr "hx-trigger" "revealed"
                          attr "hx-swap" "afterend" ]
                    else
                        []
                contactRow extraAttributes contact)

    let totalText =
        if page.Total = 1 then
            "1 contact"
        else
            $"{page.Total} contacts"

    rows @ [
        span [ _id "total"; attr "hx-swap-oob" "true" ] [ str totalText ]
    ]
