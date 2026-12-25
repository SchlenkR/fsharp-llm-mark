module Solution

open System.Text
open Giraffe.ViewEngine
open Given

let private safe (value: string) =
    if isNull value then "" else value

let private isUnreserved (b: byte) =
    (b >= 65uy && b <= 90uy)
    || (b >= 97uy && b <= 122uy)
    || (b >= 48uy && b <= 57uy)
    || b = 45uy
    || b = 95uy
    || b = 46uy
    || b = 126uy

let private encodeQueryValue (value: string) =
    let bytes = Encoding.UTF8.GetBytes(safe value)
    let builder = StringBuilder(bytes.Length)
    for b in bytes do
        if isUnreserved b then
            builder.Append(char (int b)) |> ignore
        else
            builder.Append('%').Append(b.ToString("X2")) |> ignore
    builder.ToString()

let private contactRow rowExtraAttributes buttonExtraAttributes (contact: Contact) =
    let name = safe contact.Name
    let addressCell =
        match contact.Mail with
        | Some mail ->
            let mailText = safe mail
            td [] [ a [ attr "href" ("mailto:" + mailText) ] [ str mailText ] ]
        | None ->
            td [] []

    tr (attr "id" ("contact-" + string contact.Id) :: rowExtraAttributes) [
        td [] [ str name ];
        addressCell;
        td [] [
            button ([
                attr "type" "button";
                attr "hx-delete" ("/contacts/" + string contact.Id);
                attr "hx-confirm" ("Delete " + name + "?");
                attr "hx-target" "closest tr";
                attr "hx-swap" "outerHTML"
            ] @ buttonExtraAttributes) [ str "Delete" ]
        ]
    ]

let contactRows (page: Page) : XmlNode list =
    let totalText =
        if page.Total = 1 then "1 contact"
        else sprintf "%d contacts" page.Total

    let rows =
        match page.Contacts with
        | [] ->
            [
                tr [] [
                    td [ attr "colspan" "3" ] [
                        str (sprintf "No contacts for \"%s\"" (safe page.Search))
                    ]
                ]
            ]
        | contacts ->
            let lastIndex = List.length contacts - 1
            let loadMore =
                if page.HasMore then
                    let nextUrl = sprintf "/contacts?search=%s&page=%d" (encodeQueryValue page.Search) (page.Number + 1)
                    [
                        attr "hx-get" nextUrl;
                        attr "hx-trigger" "revealed";
                        attr "hx-swap" "afterend"
                    ]
                else
                    []
            contacts
            |> List.mapi (fun i contact ->
                let isLast = i = lastIndex && page.HasMore
                contactRow
                    (if isLast then loadMore else [])
                    (if isLast then [ attr "hx-trigger" "click" ] else [])
                    contact)

    rows @ [
        span [
            attr "id" "total";
            attr "hx-swap-oob" "true"
        ] [ str totalText ]
    ]
