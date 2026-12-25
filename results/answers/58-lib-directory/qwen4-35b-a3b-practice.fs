module Solution

open System
open Giraffe.ViewEngine
open Giraffe.ViewEngine.Htmx.Attributes
open Given

/// The address of a contact: a link to mailto: with the address as its text,
/// or an empty cell when there is no address.
let private addressCell (mail: string option) =
    match mail with
    | Some mail -> td [] [ a [ _href ("mailto:" + mail) ] [ str mail ] ]
    | None -> td [] []

/// The button that asks before it deletes the contact of the given row.
/// The answer replaces the whole row, found as the nearest tr around the button.
let private deleteButton (contact: Contact) =
    button
        [ _hxConfirm $"Delete {contact.Name}?"
          _hxDelete $"/contacts/{contact.Id}"
          _hxTarget "closest tr"
          _hxSwap "outerHTML"
          _type "button" ]
        [ str "Delete" ]

/// One contact row, with the additional HTMX attributes when it loads more.
let private contactRow (extra: XmlAttribute list) (contact: Contact) =
    tr ([ _id $"contact-{contact.Id}" ] @ extra)
        [ td [] [ str contact.Name ]
          addressCell contact.Mail
          td [] [ deleteButton contact ] ]

/// The request that loads the page after the current one.
/// The search text is percent encoded, it may contain any characters.
let private nextPageUrl (page: Page) =
    "/contacts?search=" + Uri.EscapeDataString page.Search + "&page=" + string (page.Number + 1)

/// The row of a page without contacts, one cell over all three columns.
let private emptyRow (page: Page) =
    tr [] [ td [ _colspan "3" ] [ str $"No contacts for \"{page.Search}\"" ] ]

let private totalText (total: int) =
    if total = 1 then "1 contact" else $"{total} contacts"

/// The rows of the table body, followed by the out of band update of the counter.
let contactRows (page: Page) : XmlNode list =
    let rows =
        match page.Contacts with
        | [] -> [ emptyRow page ]
        | contacts ->
            let lastIndex = contacts.Length - 1

            contacts
            |> List.mapi (fun index contact ->
                let extra =
                    if page.HasMore && index = lastIndex then
                        [ _hxGet (nextPageUrl page)
                          _hxTrigger "revealed"
                          _hxSwap "afterend" ]
                    else
                        []

                contactRow extra contact)

    [ yield! rows
      span [ _hxSwapOob "true"; _id "total" ] [ str (totalText page.Total) ] ]
