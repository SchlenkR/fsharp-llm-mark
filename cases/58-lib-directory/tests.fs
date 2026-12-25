open System.Xml.Linq
open Given

let rows page = List.ofSeq (XElement.Parse("<all>" + Contract.html page + "</all>").Elements())
let attributes (element: XElement) = element.Attributes() |> Seq.map (fun it -> it.Name.LocalName, it.Value) |> List.ofSeq |> List.sort
let inner (element: XElement) = List.ofSeq (element.Elements())

/// An element as nested data. The order of the attributes does not matter.
let rec shape (element: XElement) : string =
    let children = inner element
    let text = if children.IsEmpty then element.Value else children |> List.map shape |> String.concat ""
    let shown = attributes element |> List.map (fun (name, value) -> $" [{name}: {value}]") |> String.concat ""
    $"({element.Name.LocalName}{shown} {text})"

let row extra id name mail =
    let button = $"(button [hx-confirm: Delete {name}?] [hx-delete: /contacts/{id}] [hx-swap: outerHTML] [hx-target: closest tr] [type: button] Delete)"
    $"(tr{extra} [id: contact-{id}] (td {name})(td {mail})(td {button}))"

let link mail = $"(a [href: mailto:{mail}] {mail})"
let ada = { Id = 7; Name = "Ada"; Mail = Some "ada@example.org" }
let bo = { Id = 12; Name = "Bo <b>& \"Co\"</b>"; Mail = None }
let page = { Search = "a"; Number = 1; HasMore = false; Total = 2; Contacts = [ada; bo] }
let total text = $"(span [hx-swap-oob: true] [id: total] {text})"

/// Other ways to write the same behaviour.
let common (text: string) =
    [ "[hx-swap-oob: outerHTML]", "[hx-swap-oob: true]"
      "[hx-trigger: revealed once]", "[hx-trigger: revealed]"
      "[hx-trigger: intersect once]", "[hx-trigger: revealed]"
      " [hx-target: this]", ""
      " [hx-trigger: click]", "" ]
    |> List.fold (fun (text: string) (other, usual) -> text.Replace(other, usual)) text

let shapes page = rows page |> List.map (shape >> common)

equal [row "" 7 "Ada" (link "ada@example.org"); row "" 12 bo.Name ""; total "2 contacts"] (shapes page)

// The LLM does not see the checks from here on.

equal
    [row "" 7 "Ada" (link "ada@example.org")
     $"(tr [hx-get: /contacts?search=R%%26D%%20%%C3%%BC%%3D%%22&page=4] [hx-swap: afterend] [hx-trigger: revealed]" + (row "" 12 bo.Name "").Substring 3
     total "40 contacts"]
    (shapes { page with Search = "R&D ü=\""; Number = 3; HasMore = true; Total = 40 }
     |> List.map (fun it -> it.Replace("R%26D+", "R%26D%20")))

equal ["(tr (td [colspan: 3] No contacts for \"<i>x</i>\"))"; total "0 contacts"] (shapes { page with Search = "<i>x</i>"; Total = 0; Contacts = [] })
equal (total "1 contact") (shapes { page with Total = 1; Contacts = [ada] } |> List.last)

// Two contacts can be equal in everything but their position. Only the last row loads.
let twins = rows { page with HasMore = true; Contacts = [ada; bo; ada] }
equal [false; false; true; false] (twins |> List.map (fun it -> not (isNull (it.Attribute(XName.Get "hx-get")))))

// An address is text like a name.
let cy = { Id = 3; Name = "Cy"; Mail = Some "\"a<b>&c\"@example.org" }
equal [["Cy"; cy.Mail.Value; "Delete"]] (rows { page with Contacts = [cy]; Total = 1 } |> List.truncate 1 |> List.map (inner >> List.map _.Value))
