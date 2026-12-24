module Solution

open System
open Giraffe.ViewEngine
open Giraffe.ViewEngine.Htmx
open Given

let private contactRow (extra: XmlAttribute list) (c: Contact) : XmlNode =
    let mailCell =
        match c.Mail with
        | Some mail -> a [ _href ("mailto:" + mail) ] [ str mail ]
        | None -> emptyText

    tr (_id ("contact-" + string c.Id) :: extra) [
        td [] [ str c.Name ]
        td [] [ mailCell ]
        td [] [
            button [
                _type "button"
                _hxDelete ("/contacts/" + string c.Id)
                _hxConfirm ("Delete " + c.Name + "?")
                _hxTarget "closest tr"
                _hxSwap "outerHTML"
            ] [ str "Delete" ]
        ]
    ]

let contactRows (page: Page) : XmlNode list =
    let rows =
        match page.Contacts with
        | [] ->
            [
                tr [] [
                    td [ _colspan "3" ] [ str $"No contacts for \"{page.Search}\"" ]
                ]
            ]
        | contacts ->
            let regular, last =
                match List.rev contacts with
                | [] -> [], None
                | last :: revRest -> List.rev revRest, Some last

            let normalRows = regular |> List.map (contactRow [])

            let lastRow =
                match last with
                | None -> []
                | Some c ->
                    let attrs =
                        if page.HasMore then
                            let query = Uri.EscapeDataString(page.Search)

                            [
                                _hxGet $"/contacts?search={query}&page={page.Number + 1}"
                                _hxTrigger "revealed once"
                                _hxSwap "afterend"
                                _hxTarget "this"
                            ]
                        else
                            []

                    [ contactRow attrs c ]

            normalRows @ lastRow

    let label =
        if page.Total = 1 then "1 contact" else $"{page.Total} contacts"

    rows @ [
        span [ _id "total"; _hxSwapOob "true" ] [ str label ]
    ]
