module Solution

open System
open Giraffe.ViewEngine
open Oneiro.Giraffe.ViewEngine.Htmx
open Given

let private contactRow (page: Page) (contact: Contact) : XmlNode =
    let addressCell =
        match contact.Mail with
        | Some mail -> td [] [ a [ attr "href" ("mailto:" + mail) ] [ encodedText mail ] ]
        | None -> td [] []

    let deleteButton =
        button
            [ attr "type" "button"
              hxDelete $"/contacts/{contact.Id}"
              hxConfirm $"Delete {contact.Name}?"
              hxTarget "closest tr"
              hxSwap "outerHTML" ]
            [ encodedText "Delete" ]

    let baseAttrs =
        [ attr "id" $"contact-{contact.Id}" ]

    let rowAttrs =
        if page.HasMore && contact = (List.last page.Contacts) then
            attr "id" $"contact-{contact.Id}"
            :: hxGet ("/contacts?search=" + Uri.EscapeDataString page.Search + "&page=" + string (page.Number + 1))
            :: hxTrigger "revealed"
            :: hxSwap "afterend"
            :: []

        else baseAttrs

    tr rowAttrs
        [ td [] [ encodedText contact.Name ]
          addressCell
          td [] [ deleteButton ] ]

let contactRows (page: Page) : XmlNode list =
    let rows =
        if List.isEmpty page.Contacts then
            [ tr []
                  [ td [ attr "colspan" "3" ]
                        [ encodedText $"No contacts for \"{page.Search}\"" ] ] ]
        else
            page.Contacts |> List.map (contactRow page)

    let totalText =
        match page.Total with
        | 1 -> "1 contact"
        | n -> $"{n} contacts"

    let counter =
        span [ attr "id" "total"; hxSwapOob "true" ] [ encodedText totalText ]

    rows @ [ counter ]
