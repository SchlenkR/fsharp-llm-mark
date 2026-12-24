module Solution

open System
open Giraffe.ViewEngine
open Given

let private safeString (value: string) =
    if isNull value then String.Empty else value

let private totalText total =
    if total = 1 then "1 contact" else sprintf "%d contacts" total

let private nextPageUrl (page: Page) =
    let search = Uri.EscapeDataString(safeString page.Search)
    "/contacts?search=" + search + "&page=" + string (page.Number + 1)

let private loaderAttributes (page: Page) =
    [ attr "hx-get" (nextPageUrl page)
      attr "hx-trigger" "revealed once"
      attr "hx-swap" "afterend" ]

let private contactRow extraAttributes (contact: Contact) : XmlNode =
    let name = safeString contact.Name

    let mailCell =
        match contact.Mail with
        | Some mail ->
            let mail = safeString mail
            td [] [ a [ attr "href" ("mailto:" + mail) ] [ str mail ] ]
        | None ->
            td [] []

    let deleteButton =
        button
            [ attr "type" "button"
              attr "hx-delete" ("/contacts/" + string contact.Id)
              attr "hx-confirm" ("Delete " + name + "?")
              attr "hx-target" "closest tr"
              attr "hx-swap" "outerHTML"
              attr "hx-trigger" "click" ]
            [ str "Delete" ]

    tr (attr "id" ("contact-" + string contact.Id) :: extraAttributes) [
        td [] [ str name ]
        mailCell
        td [] [ deleteButton ]
    ]

let contactRows (page: Page) : XmlNode list =
    let rows =
        match page.Contacts with
        | [] ->
            [ tr [] [
                td [ attr "colspan" "3" ] [
                    str (sprintf "No contacts for \"%s\"" (safeString page.Search))
                ]
              ] ]
        | contacts ->
            let lastIndex = List.length contacts - 1
            contacts
            |> List.mapi (fun index contact ->
                let extra =
                    if page.HasMore && index = lastIndex then loaderAttributes page else []
                contactRow extra contact)

    rows @ [
        span [ attr "id" "total"; attr "hx-swap-oob" "true" ] [ str (totalText page.Total) ]
    ]
