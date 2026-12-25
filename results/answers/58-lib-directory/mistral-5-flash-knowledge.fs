module Solution

open System
open Giraffe.ViewEngine
open Given

private let hx name value =
    KeyValue("hx-" + name, value)

private let renderContact (page: Page) (loadNextPage: bool) (contact: Contact) =
    let addressCell =
        match contact.Mail with
        | Some address ->
            td [] [
                a [ _href ("mailto:" + address) ] [ str address ]
            ]
        | None ->
            td [] []

    let nextPageAttributes =
        if loadNextPage then
            let encodedSearch = Uri.EscapeDataString page.Search
            let nextPage = page.Number + 1
            let url = sprintf "/contacts?search=%s&page=%d" encodedSearch nextPage

            [ hx "get" url
              hx "trigger" "revealed"
              hx "swap" "afterend" ]
        else
            []

    let attributes =
        (_id (sprintf "contact-%d" contact.Id)) :: nextPageAttributes

    tr attributes [
        td [] [ str contact.Name ]
        addressCell
        td [] [
            button [
                _type "button"
                hx "delete" (sprintf "/contacts/%d" contact.Id)
                hx "confirm" (sprintf "Delete %s?" contact.Name)
                hx "target" "closest tr"
                hx "swap" "outerHTML"
            ] [ str "Delete" ]
        ]
    ]

let contactRows (page: Page) : XmlNode list =
    let rows =
        match page.Contacts with
        | [] ->
            let message = sprintf "No contacts for \"%s\"" page.Search
            let cell = td [ KeyValue("colspan", "3") ] [ str message ]
            [ tr [] [ cell ] ]
        | contacts ->
            let lastIndex = List.length contacts - 1

            contacts
            |> List.mapi (fun index contact ->
                renderContact page (page.HasMore && index = lastIndex) contact)

    let totalText =
        if page.Total = 1 then
            "1 contact"
        else
            sprintf "%d contacts" page.Total

    let total =
        span [
            _id "total"
            hx "swap-oob" "true"
        ] [ str totalText ]

    rows @ [ total ]
