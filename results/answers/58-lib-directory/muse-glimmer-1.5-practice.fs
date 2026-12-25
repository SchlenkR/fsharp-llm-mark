module Solution

open Given
open Giraffe.ViewEngine
open Giraffe.ViewEngine.Htmx.Attributes

let contactRows (page: Page) : XmlNode list =
    let totalText =
        if page.Total = 1 then "1 contact"
        else sprintf "%d contacts" page.Total

    let totalNode =
        span [ _id "total"; _hxSwapOob "true" ] [ str totalText ]

    let rows : XmlNode list =
        if page.Contacts.IsEmpty then
            [ tr [] [
                  td [ _colspan "3" ] [ str (sprintf "No contacts for \"%s\"" page.Search) ]
              ] ]
        else
            let lastIndex = page.Contacts.Length - 1

            page.Contacts
            |> List.indexed
            |> List.map (fun (index, contact) ->
                let extraAttrs : XmlAttribute list =
                    if page.HasMore && index = lastIndex then
                        [ _hxGet (sprintf "/contacts?search=%s&page=%d" (System.Uri.EscapeDataString page.Search) (page.Number + 1))
                          _hxTrigger "revealed"
                          _hxSwap "afterend" ]
                    else
                        []

                tr ([ _id (sprintf "contact-%d" contact.Id) ] @ extraAttrs) [
                    td [] [ str contact.Name ]

                    td [] [
                        match contact.Mail with
                        | Some mail -> a [ _href (sprintf "mailto:%s" mail) ] [ str mail ]
                        | None -> emptyText
                    ]

                    td [] [
                        button [
                            _type "button"
                            _hxDelete (sprintf "/contacts/%d" contact.Id)
                            _hxConfirm (sprintf "Delete %s?" contact.Name)
                            _hxSwap "outerHTML"
                            _hxTarget "closest tr"
                        ] [ str "Delete" ]
                    ]
                ])

    rows @ [ totalNode ]
