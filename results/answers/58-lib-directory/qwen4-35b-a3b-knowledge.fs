module Solution

open System
open Giraffe.ViewEngine
open Given

let private nextPageUrl (page: Page) =
    sprintf "/contacts?search=%s&page=%d" (Uri.EscapeDataString page.Search) (page.Number + 1)

let private contactRow (extra: XmlAttribute list) (contact: Contact) =
    tr ([ _attr "id" (sprintf "contact-%d" contact.Id) ] @ extra) [
        td [] [ str contact.Name ]
        td [] [
            match contact.Mail with
            | Some mail -> a [ _attr "href" ("mailto:" + mail) ] [ str mail ]
            | None -> []
        ]
        td [] [
            button [
                _attr "type" "button"
                _attr "hx-delete" (sprintf "/contacts/%d" contact.Id)
                _attr "hx-confirm" (sprintf "Delete %s?" contact.Name)
                _attr "hx-target" "closest tr"
                _attr "hx-swap" "outerHTML"
            ] [ str "Delete" ]
        ]
    ]

let private scrollAttributes (page: Page) =
    [ _attr "hx-get" (nextPageUrl page)
      _attr "hx-trigger" "revealed"
      _attr "hx-swap" "afterend" ]

let private emptyRow (page: Page) =
    tr [] [
        td [ _attr "colspan" "3" ] [ str (sprintf "No contacts for \"%s\"" page.Search) ]
    ]

let private totalCounter (page: Page) =
    let text = if page.Total = 1 then "1 contact" else sprintf "%d contacts" page.Total
    span [ _attr "id" "total"; _attr "hx-swap-oob" "true" ] [ str text ]

let contactRows (page: Page) : XmlNode list =
    let last = List.length page.Contacts - 1

    let body =
        page.Contacts
        |> List.mapi (fun index contact ->
            let extra =
                if page.HasMore && index = last then scrollAttributes page else []
            contactRow extra contact)

    match body with
    | [] -> [ emptyRow page; totalCounter page ]
    | rows -> rows @ [ totalCounter page ]
