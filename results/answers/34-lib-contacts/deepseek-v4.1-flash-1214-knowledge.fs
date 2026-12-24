module Solution

open Giraffe.ViewEngine
open Given

let private totalText (total: int) =
    if total = 1 then "1 contact" else sprintf "%d contacts" total

let private contactRow (c: Contact) (extra: XmlAttribute list) =
    let addressCell =
        match c.Mail with
        | Some mail ->
            td [] [ a [ _href ("mailto:" + mail) ] [ str mail ] ]
        | None -> td [] []

    let deleteButton =
        button [
            _type "button"
            attr "hx-delete" (sprintf "/contacts/%d" c.Id)
            attr "hx-confirm" (sprintf "Delete %s?" c.Name)
            attr "hx-target" "closest tr"
            attr "hx-swap" "outerHTML"
        ] [ str "Delete" ]

    tr ([ _id (sprintf "contact-%d" c.Id) ] @ extra) [
        td [] [ str c.Name ]
        addressCell
        td [] [ deleteButton ]
    ]

let contactRows (page: Page) : XmlNode list =
    let contacts = page.Contacts
    let count = List.length contacts

    let rows =
        if count = 0 then
            [
                tr [] [
                    td [ attr "colspan" "3" ] [
                        str (sprintf "No contacts for \"%s\"" page.Search)
                    ]
                ]
            ]
        else
            let nextUrl =
                sprintf "/contacts?search=%s&page=%d"
                    (System.Uri.EscapeDataString page.Search)
                    (page.Number + 1)

            contacts
            |> List.mapi (fun i c ->
                let extra =
                    if page.HasMore && i = count - 1 then
                        [
                            attr "hx-get" nextUrl
                            attr "hx-trigger" "revealed"
                            attr "hx-swap" "afterend"
                        ]
                    else
                        []

                contactRow c extra)

    let totalSpan =
        span [
            _id "total"
            attr "hx-swap-oob" "outerHTML"
        ] [ str (totalText page.Total) ]

    rows @ [ totalSpan ]
