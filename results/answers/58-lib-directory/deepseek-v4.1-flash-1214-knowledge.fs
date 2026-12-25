module Solution

open Giraffe.ViewEngine
open Given

let private hx (name: string) (value: string) : XmlAttribute =
    attr ("hx-" + name) value

let private contactRow (extraAttrs: XmlAttribute list) (c: Contact) : XmlNode =
    tr (attr "id" ("contact-" + string c.Id) :: extraAttrs) [
        td [] [ str c.Name ]
        td [] (
            match c.Mail with
            | Some mail -> [ a [ attr "href" ("mailto:" + mail) ] [ str mail ] ]
            | None -> []
        )
        td [] [
            button [
                attr "type" "button"
                hx "delete" ("/contacts/" + string c.Id)
                hx "confirm" ("Delete " + c.Name + "?")
                hx "target" "closest tr"
                hx "swap" "outerHTML"
            ] [ str "Delete" ]
        ]
    ]

let private noContactsRow (search: string) : XmlNode =
    tr [] [
        td [ attr "colspan" "3" ] [
            str ("No contacts for \"" + search + "\"")
        ]
    ]

let private totalSpan (total: int) : XmlNode =
    let text =
        if total = 1 then "1 contact"
        else string total + " contacts"
    span [
        attr "id" "total"
        hx "swap-oob" "true"
    ] [ str text ]

let contactRows (page: Page) : XmlNode list =
    let rows =
        match page.Contacts with
        | [] -> [ noContactsRow page.Search ]
        | contacts ->
            let lastIndex = List.length contacts - 1
            contacts
            |> List.mapi (fun i c ->
                let extra =
                    if page.HasMore && i = lastIndex then
                        [
                            hx "get" (sprintf "/contacts?search=%s&page=%d" (System.Uri.EscapeDataString page.Search) (page.Number + 1))
                            hx "trigger" "revealed"
                            hx "swap" "afterend"
                        ]
                    else []
                contactRow extra c
            )
    rows @ [ totalSpan page.Total ]
