module Solution

open Giraffe.ViewEngine
open Given
open System

let private deleteButton (contact: Contact) : XmlNode =
    button
        [ attr "type" "button"
          attr "hx-delete" (sprintf "/contacts/%d" contact.Id)
          attr "hx-confirm" (sprintf "Delete %s?" contact.Name)
          attr "hx-target" "closest tr"
          attr "hx-swap" "outerHTML" ]
        [ Text "Delete" ]

let private mailCell (contact: Contact) : XmlNode =
    match contact.Mail with
    | Some mail ->
        td [] [ a [ attr "href" ("mailto:" + mail) ] [ Text mail ] ]
    | None -> td [] []

let private contactRow (page: Page) (isLast: bool) (contact: Contact) : XmlNode =
    let extraAttrs =
        if isLast && page.HasMore then
            [ attr "hx-get" (sprintf "/contacts?search=%s&page=%d" (Uri.EscapeDataString page.Search) (page.Number + 1))
              attr "hx-trigger" "intersect once"
              attr "hx-target" "this"
              attr "hx-swap" "afterend" ]
        else
            []
    let attrs = [ attr "id" (sprintf "contact-%d" contact.Id) ] @ extraAttrs
    tr attrs
        [ td [] [ Text contact.Name ]
          mailCell contact
          td [] [ deleteButton contact ] ]

let private emptyRow (page: Page) : XmlNode =
    tr [] [ td [ attr "colspan" "3" ] [ Text (sprintf "No contacts for \"%s\"" page.Search) ] ]

let private totalSpan (page: Page) : XmlNode =
    let text =
        if page.Total = 1 then
            "1 contact"
        else
            sprintf "%d contacts" page.Total
    span
        [ attr "id" "total"
          attr "hx-swap-oob" "true" ]
        [ Text text ]

let contactRows (page: Page) : XmlNode list =
    let rows =
        match page.Contacts with
        | [] -> [ emptyRow page ]
        | contacts ->
            contacts
            |> List.mapi (fun index contact -> contactRow page (index = contacts.Length - 1) contact)
    rows @ [ totalSpan page ]
