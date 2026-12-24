module Solution

open Giraffe.ViewEngine
open Given

let private contactRow (isLast: bool) (page: Page) (contact: Contact) : XmlNode =
    let mailCell : XmlNode =
        match contact.Mail with
        | Some mail ->
            td [] [ a [ "href", "mailto:" + mail ] [ text mail ] ]
        | None -> td [] []

    let deleteButton : XmlNode =
        button
            [
                "type", "button"
                "hx-delete", sprintf "/contacts/%d" contact.Id
                "hx-confirm", sprintf "Delete %s?" contact.Name
                "hx-target", "closest tr"
                "hx-swap", "outerHTML"
            ]
            [ text "Delete" ]

    let rowAttrs : (string * obj) list =
        let baseAttrs : (string * obj) list = [ "id", sprintf "contact-%d" contact.Id ]
        if isLast && page.HasMore then
            let url =
                sprintf
                    "/contacts?search=%s&page=%d"
                    (System.Uri.EscapeDataString page.Search)
                    (page.Number + 1)
            baseAttrs
            @ [
                "hx-get", url
                "hx-trigger", "intersect once"
                "hx-swap", "afterend"
              ]
        else
            baseAttrs

    tr rowAttrs [ td [] [ text contact.Name ]; mailCell; td [] [ deleteButton ] ]

let contactRows (page: Page) : XmlNode list =
    let rows : XmlNode list =
        if List.isEmpty page.Contacts then
            [
                tr [] [ td [ "colspan", "3" ] [ text (sprintf "No contacts for \"%s\"" page.Search) ] ]
            ]
        else
            page.Contacts
            |> List.indexed
            |> List.map (fun (index, contact) -> contactRow (index = page.Contacts.Length - 1) page contact)

    let totalText =
        if page.Total = 1 then "1 contact" else sprintf "%d contacts" page.Total

    rows @ [ span [ "id", "total"; "hx-swap-oob", "true" ] [ text totalText ] ]
