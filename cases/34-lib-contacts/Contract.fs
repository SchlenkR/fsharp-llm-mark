module Contract

open Giraffe.ViewEngine
open Given
open Solution

let html (page: Page) : string =
    let rows: XmlNode list = contactRows page
    RenderView.AsString.htmlNodes rows
