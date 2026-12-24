# Giraffe.ViewEngine 1.4.0 and Oneiro.Giraffe.ViewEngine.Htmx 1.0.0

Source: https://github.com/giraffe-fsharp/Giraffe.ViewEngine at v1.4.0. License: Apache License 2.0 (Giraffe.ViewEngine), MIT License (giraffe-htmx).

## Guide

# Giraffe.ViewEngine

An F# view engine for [Giraffe](https://github.com/giraffe-fsharp/Giraffe) and other ASP.NET Core web applications.



### Linux, macOS and Windows Build Status





## Table of contents

- [About](#about)
- [Documentation](#documentation)
    - [Overview](#overview)
    - [HTML Elements and Attributes](#html-elements-and-attributes)
    - [Text Content](#text-content)
    - [Naming Convention](#naming-convention)
    - [Javascript event handlers](#javascript-event-handlers)
    - [Custom Elements and Attributes](#custom-elements-and-attributes)
    - [Rendering Views](#rendering-views)
        - [Rendering HTML](#rendering-html)
        - [Rendering XML](#rendering-xml)
        - [StringBuilder Pools](#stringbuilder-pools)
    - [Common Patterns](#common-patterns)
        - [Master Pages](#master-pages)
        - [Partial Views](#partial-views)
        - [Model Binding](#model-binding)
        - [Logical Constructs](#logical-constructs)
    - [Best Practices](#best-practices)
- [Samples](#samples)
- [Attribution to original authors](#attribution-to-original-authors)
- [Nightly builds and NuGet feed](#nightly-builds-and-nuget-feed)
- [License](#license)

## About

The `Giraffe.ViewEngine` is a UI framework which uses traditional F# functions and types to build rich HTML or XML based web views. This means that views built with the `Giraffe.ViewEngine` are automatically compiled into an assembly, don't require any disk I/O to load or render views and users of the `Giraffe.ViewEngine` can utilise the full power of F# to create custom views in every way possible.

Originally the `Giraffe.ViewEngine` was part of the [Giraffe web framework](https://github.com/giraffe-fsharp/giraffe) but has been completely separated since then and can be used on its own with any other .NET Core web application today.

## Documentation

### Overview

The `Giraffe.ViewEngine` is an extremely light weight F# DSL (Domain Specific Language) for building HTML.

It is centered around the following types:

```fsharp
type XmlAttribute =
    | KeyValue of string * string
    | Boolean  of string

type XmlElement   = string * XmlAttribute[]    // Name * XML attributes

type XmlNode =
    | ParentNode  of XmlElement * XmlNode list // An XML element which contains nested XML elements
    | VoidElement of XmlElement                // An XML element which cannot contain nested XML (e.g. <hr /> or <br />)
    | Text        of string                    // Text content
```

The DSL mainly consists of F# functions which will create objects of one of the above defined types. Currently the `Giraffe.ViewEngine` has functions for all of the standard html tags, such as `head`, `body`, `h1`, etc.

Please see [HTML Elements and Attributes](#html-elements-and-attributes) for further details and to get a better understanding.

### HTML Elements and Attributes

HTML elements and attributes are defined as F# objects:

```fsharp
let indexView =
    html [] [
        head [] [
            title [] [ str "Giraffe Sample" ]
        ]
        body [] [
            h1 [] [ str "I |> F#" ]
            p [ _class "some-css-class"; _id "someId" ] [
                str "Hello World"
            ]
        ]
    ]
```

A HTML element can either be a `ParentNode`, a `VoidElement` or a `Text` element.

For example the `<html>` or `<div>` tags are typical `ParentNode` elements. They can hold an `XmlAttribute list` and a second `XmlElement list` for their child elements:

```fsharp
let someHtml = div [] []
```

All `ParentNode` elements accept these two parameters:

```fsharp
let someHtml =
    div [ _id "someId"; _class "css-class" ] [
        a [ _href "https://example.org" ] [ str "Some text..." ]
    ]
```

Most HTML tags are `ParentNode` elements, however there is a few HTML tags which cannot hold any child elements, such as `<br>`, `<hr>` or `<meta>` tags. These are represented as `VoidElement` objects and only accept the `XmlAttribute list` as single parameter:

```fsharp
let someHtml =
    div [] [
        br []
        hr [ _class "css-class-for-hr" ]
        p [] [ str "bla blah" ]
    ]
```

Attributes are further classified into two different cases. First and most commonly there are `KeyValue` attributes:

```fsharp
a [
    _href "http://url.com"
    _target "_blank"
    _class "class1" ] [ str "Click here" ]
```

As the name suggests, they have a key, such as `class` and a value such as the name of a CSS class.

The second category of attributes are `Boolean` flags. There are not many but some HTML attributes which do not require any value (e.g. `async` or `defer` in script tags). The presence of such an attribute means that the feature is turned on, otherwise it is turned off:

```fsharp
script [ _src "some.js"; _async ] []
```

There's also a wealth of [accessibility attributes](https://www.w3.org/TR/html-aria/) available under the `Giraffe.ViewEngine.Accessibility` module (needs to be explicitly opened).

### Text Content

Naturally the most frequent content in any HTML document is pure text:

```html
<div>
    <h1>This is text content</h1>
    <p>This is even more text content!</p>
</div>
```

The `Giraffe.ViewEngine` lets one create pure text content as a `Text` element. A `Text` element can either be generated via the `rawText` or `encodedText` (or the short alias `str`) functions:

```fsharp
let someHtml =
    div [] [
        p [] [ rawText "<div>Hello World</div>" ]
        p [] [ encodedText "<div>Hello World</div>" ]
    ]
```

The `rawText` function will create an object of type `XmlNode` where the content will be rendered in its original form and the `encodedText`/`str` function will output a string where the content has been HTML encoded.

In this example the first `p` element will literally output the string as it is (`<div>Hello World</div>`) while the second `p` element will output the value as HTML encoded string `&lt;div&gt;Hello World&lt;/div&gt;`.

Please be aware that the the usage of `rawText` is mainly designed for edge cases where someone would purposefully want to inject HTML (or JavaScript) code into a rendered view. If not used carefully this could potentially lead to serious security vulnerabilities and therefore should be used only when explicitly required.

Most cases and particularly any user provided content should always be output via the `encodedText`/`str` function.

### Naming Convention

The `Giraffe.ViewEngine` has a naming convention which lets you easily determine the correct function name without having to know anything about the view engine's implementation.

All HTML tags are defined as `XmlNode` elements under the exact same name as they are named in HTML. For example the `<html>` tag would be `html [] []`, an `<a>` tag would be `a [] []` and a `<span>` or `<canvas>` would be the `span [] []` or `canvas [] []` function.

HTML attributes follow the same naming convention except that attributes have an underscore prepended. For example the `class` attribute would be `_class` and the `src` attribute would be `_src` in the `Giraffe.ViewEngine`.

The underscore does not only help to distinguish an attribute from an element, but also avoid a naming conflict between tags and attributes of the same name (e.g. `<form>` vs. `<input form="form1">`).

If a HTML attribute has a hyphen in the name (e.g. `accept-charset`) then the equivalent Giraffe attribute would be written in camel case notion after the initial underscore (e.g. `_acceptCharset`).

*Should you find a HTML tag or attribute missing in the `Giraffe.ViewEngine` then you can either [create it yourself](#custom-elements-and-attributes) or send a [pull request on GitHub](https://github.com/giraffe-fsharp/Giraffe.ViewEngine/pulls).*

### Javascript event handlers

It is possible to add JavaScript event handlers to HTML elements using the `Giraffe.ViewEngine`.  These event handlers (all prefixed with names starting with `_on`, for example `_onclick`, `_onmouseover`) can either execute inline JavaScript code or can invoke functions that are part of the `window` scope.

This example illustrates how inline JavaScript could be used to log to the console when a button is clicked:

```fsharp
let inlineJSButton =
    button [_id "inline-js"
            _onclick "console.log(\"Hello from the 'inline-js' button!\");"] [str "Say Hello" ]
```

There are some caveats with this approach, namely that
* ...it is not very scalable to write JavaScript inline in this manner, and more pressing...
* ...the `Giraffe.ViewEngine` HTML-encodes the text provided to the `_onX` attributes.

To get around this, you can write dedicated scripts in your HTML and reference the functions from your event handlers:

```fsharp
let page =
    div [] [
        script [_type "application/javascript"] [
            rawText """
            window.greet = function () {
                console.log("ping from the greet method");
            }
            """
        ]
        button [_id "script-tag-js"
                _onclick "greet();"] [str "Say Hello"]
    ]
```

Here it's important to note that we've included the text of our script using the `rawText` tag.  This ensures that our text is not encoded by the `Giraffe.ViewEngine` so that it remains as it was written.

However, writing large quantities of JavaScript in this manner can be difficult, because you don't have access to the large ecosystem of javascript editor tooling.  In this case you should write your functions in another script and use a `script` tag element to reference your script, then add the desired function to your HTML element's event handler.

Say you had a JavaScript file named `greet.js` and had configured Giraffe to serve that script from the WebRoot. Let us also say that the content of that script was:

```javascript
function greet() {
    console.log("Hello from the greet function of greet.js!");
}
```

Then, you could reference that javascript via a script element, and use `greet` in your event handler like so:

```fsharp
let page =
    html [] [
        head [] [
            script [_type "application/javascript"
                    _src "/greet.js"] [] // include our `greet.js` function dynamically
        ]
        body [] [
            button [_id "greet-btn"
                    _onclick "greet()"] [] // use the `greet()` function from `greet.js` to say hello
        ]
    ]
```

In this way, you can write `greet.js` with all of your expected tooling, and still hook up the event handlers all in one place in the `Giraffe.ViewEngine`.

### Custom Elements and Attributes

Adding new elements or attributes is normally as simple as a single line of code:

```fsharp
open Giraffe.ViewEngine

// If there was a new <foo></foo> HTML element:
let foo = tag "foo"

// If <foo> is an element which cannot hold any content then create it as voidTag:
let foo = voidTag "foo"

// If <foo> has a new attribute called bar then create a new bar attribute:
let _bar = attr "bar"

// if the bar attribute is a boolean flag:
let _bar = flag "bar"
```

Alternatively you can also create new elements and attributes from inside another element:

```fsharp
let someHtml =
    div [] [
        tag "foo" [ attr "bar" "blah" ] [
            voidTag "otherFoo" [ flag "flag1" ]
        ]
    ]
```

### Rendering Views

Rendering views with the `Giraffe.ViewEngine` can be done in several ways. The `RenderView` module exposes three sub modules which can be used to specify the desired output format:

- `RenderView.IntoStringBuilder` implements functions to render a view into a `StringBuilder` object which can be used for further processing.
- `RenderView.AsString` implements functions to output a view directly as a `string`.
- `RenderView.AsBytes` implements functions to output a view directly as a `byte array`.

All three sub modules implement the following public functions:

- `htmlDocument`
- `htmlNodes`
- `htmlNode`
- `xmlNodes`
- `xmlNode`

#### Rendering HTML

The `htmlDocument` function takes a single `XmlNode` as input parameter and renders a HTML page with a `DOCTYPE` declaration. This function should be used for rendering a complete HTML document.

The `htmlNodes` function takes an `XmlNode list` as input parameter and will output a single HTML string containing all the rendered HTML code. The `htmlNode` function renders a single `XmlNode` element into a valid HTML string. Both, the `htmlNodes` and `htmlNode` function are useful for use cases where a HTML snippet needs to be created without a `DOCTYPE` declaration (e.g. email templates, etc.).

#### Rendering XML

Views cannot only be rendered into HTML pages but also into other XML based content such as SVG images or other data objects.

The `xmlNodes` and `xmlNode` function are identical to `htmlNodes` and `htmlNode`, except that they will render void elements differently:

```fsharp
let someTag = voidTag "foo"
let someContent = someTag []

// Void tag will be rendered to valid HTML: <foo>
let output1 = RenderView.AsString.htmlNode someContent

// Void tag will be rendered to valid XML: <foo />
let output2 = RenderView.AsString.xmlNode someContent
```

#### StringBuilder Pools

All functions from the `RenderView.AsString` and `RenderView.AsBytes` modules are using a thread static `StringBuilderPool` to avoid the creation of large `StringBuilder` objects for each render call and dynamically grow/shrink that pool based on the application's needs. However if the application is running into any memory issues then this performance feature can be disabled by setting `StringBuilderPool.IsEnabled` to false:

```fsharp
StringBuilderPool.IsEnabled <- false
```

Additionally the `RenderView.IntoStringBuilder` module can be used if full control of the `StringBuilder` object is required:

```fsharp
open System.Text
open Giraffe.ViewEngine

let someHtml =
    div [] [
        tag "foo" [ attr "bar" "blah" ] [
            voidTag "otherFoo" [ flag "flag1" ]
        ]
    ]

// Create your own StringBuilder, which gives the caller
// full control of the lifecycle of the object:
let sb = new StringBuilder()

// Perform actions on the `sb` object...
sb.AppendLine "This is a HTML snippet inside a markdown string:"
  .AppendLine ""
  .AppendLine "```html" |> ignore

// Using RederView.IntoStringBuilder some HTML content can be written
// directly into the given StringBuilder object:
let sb' = RederView.IntoStringBuilder.htmlNode sb someHtml

// Perform more actions on the `sb` object...
sb'.AppendLine "```" |> ignore

let markdownOutput = sb'.ToString()
```

### Common Patterns

The `Giraffe.ViewEngine` is nothing more but simple F# code dressed up as a DSL which can be used to compose rich HTML content in a structured way. As such it doesn't require any built-in functions to enable common view engine features such as master pages, partial views or model binding. These things can all be accomplished through normal F# coding patterns:

#### Master Pages

Creating a master page is as simple as piping two functions together:

```fsharp
module Views =
    open Giraffe.ViewEngine

    let master (pageTitle : string) (content: XmlNode list) =
        html [] [
            head [] [
                title [] [ str pageTitle ]
            ]
            body [] content
        ]

    let index =
        let pageTitle = "Giraffe Sample"
        [
            h1 [] [ str pageTitle ]
            p [] [ str "Hello world!" ]
        ] |> master pageTitle
```

... or even have multiple nested master pages:

```fsharp
module Views =
    open Giraffe.ViewEngine

    let master1 (pageTitle : string) (content: XmlNode list) =
        html [] [
            head [] [
                title [] [ str pageTitle ]
            ]
            body [] content
        ]

    let master2 (content: XmlNode list) =
        [
            main [] content
            footer [] [
                p [] [
                    str "Copyright ..."
                ]
            ]
        ]

    let index =
        let pageTitle = "Giraffe Sample"
        [
            h1 [] [ str pageTitle ]
            p [] [ str "Hello world!" ]
        ] |> master2 |> master1 pageTitle
```

#### Partial Views

Partial views can be codified by calling one function from within another:

```fsharp
module Views =
    open Giraffe.ViewEngine

    let partial =
        footer [] [
            p [] [
                str "Copyright..."
            ]
        ]

    let master (pageTitle : string) (content: XmlNode list) =
        html [] [
            head [] [
                title [] [ str pageTitle ]
            ]
            body [] content
            partial
        ]

    let index =
        let pageTitle = "Giraffe Sample"
        [
            h1 [] [ str pageTitle ]
            p [] [ str "Hello world!" ]
        ] |> master pageTitle
```

#### Model Binding

A view which accepts a model is basically a function with an additional parameter:

```fsharp
module Views =
    open Giraffe.ViewEngine

    let partial =
        footer [] [
            p [] [
                str "Copyright..."
            ]
        ]

    let master (pageTitle : string) (content: XmlNode list) =
        html [] [
            head [] [
                title [] [ str pageTitle ]
            ]
            body [] content
            partial
        ]

    let index (model : IndexViewModel) =
        [
            h1 [] [ str model.PageTitle ]
            p [] [ str model.WelcomeText ]
        ] |> master model.PageTitle
```

#### Logical Constructs

Things like if statements, loops and other F# language constructs just work as expected:

```fsharp
let partial (books : Book list) =
    ul [] [
        yield!
            books
            |> List.map (fun b -> li [] [ str book.Title ])
    ]
```

Overall the `Giraffe.ViewEngine` is extremely flexible and more feature rich than any other view engine given that it is just normal compiled F# code.

### Best Practices

Due to the huge amount of available HTML tags and their fairly generic (and short) names (e.g. `<form>`, `<option>`, `<select>`, etc.) there is a significant danger of accidentally overriding a function of the same name in an application's codebase. For that reason the `Giraffe.ViewEngine` becomes only available after opening the `Giraffe.ViewEngine` module.

As a measure of good practice it is recommended to create all views in a separate module:

```fsharp
module MyWebApplication

module Views =
    open Giraffe.ViewEngine

    let index =
        html [] [
            head [] [
                title [] [ str "Giraffe Sample" ]
            ]
            body [] [
                h1 [] [ str "I |> F#" ]
                p [ _class "some-css-class"; _id "someId" ] [
                    str "Hello World"
                ]
            ]
        ]

    let other = //...
```

This ensures that the opening of the `Giraffe.ViewEngine` is only contained in a small context of an application's codebase and therefore less of a threat to accidental overrides. In the above example views can always be accessed through the `Views` sub module (e.g. `Views.index`).

## Samples

The following sample code creates and renders a HTML page with the help of the `Giraffe.ViewEngine` and subsequently saves it into a temporary `.html` file before opening it with the default browser:

``` FSharp
module Sample =
    open Giraffe.ViewEngine

    let bodyTemplate (nameList: string list): XmlNode =
        body []
            [ h1 [] [ Text "Welcome:" ]
              ol [] (nameList |> List.map (fun x -> li [] [ Text x ])) ]

    let navTemplate =
        nav [] [ a [ _href "./About" ] [ Text "About" ] ]

    let documentTemplate (nav: XmlNode) (body: XmlNode) =
        html [] [ nav; body ]

    let render welcomeUsers =
        bodyTemplate welcomeUsers
        |> (documentTemplate navTemplate)
        |> RenderView.AsString.htmlDocument

[<EntryPoint>]
let main args =
    let tfn =
        (System.IO.Path.GetTempFileName()) |> sprintf "%s.html"

    args
    |> Seq.toList
    |> Sample.render
    |> fun x -> System.IO.File.WriteAllText(tfn, x)
    |> ignore

    let p = new System.Diagnostics.Process()
    p.StartInfo.FileName <- tfn
    p.StartInfo.UseShellExecute <- true
    p.Start() |> ignore

    0
```

The above code will return the following result:



[sample-screenshot]: ./samples/Giraffe.ViewEngine.Sample/sample-screenshot.jpg "Example for Github"

This sample application can also be viewed inside the [Giraffe.ViewEngine.Sample](./samples/Giraffe.ViewEngine.Sample) application.

## Attribution to original authors

This code has been originally ported from [Suave](https://github.com/SuaveIO/suave) and subsequently improved and extended over the years.

The original code has been authored by

- [Henrik Feldt](https://github.com/haf)
- [Ademar Gonzalez](https://github.com/ademar)

You can find the original implementation here:

[https://github.com/SuaveIO/suave/blob/master/src/Suave.Experimental/Html.fs](https://github.com/SuaveIO/suave/blob/master/src/Suave.Experimental/Html.fs)

Huge thanks to [Suave](https://github.com/SuaveIO/suave) for letting us borrow their code and thanks to [Florian Verdonck](https://github.com/nojaf) for originally porting it to Giraffe.

## Nightly builds and NuGet feed

All official release packages are published to the official and public NuGet feed.

Nightly builds (builds from the `develop` branch) produce unofficial pre-release packages which can be pulled from the [project's NuGet feed on GitHub](https://github.com/orgs/giraffe-fsharp/packages).

These packages are being tagged with the Workflow's run number as the package version.

All other builds, such as builds triggered by pull requests produce a NuGet package which can be downloaded as an artifact from the individual GitHub action.

## License

[Apache 2.0](https://raw.githubusercontent.com/giraffe-fsharp/Giraffe.ViewEngine/master/LICENSE)

# Oneiro.Giraffe.ViewEngine.Htmx

A comprehensive F# library that extends Giraffe.ViewEngine with type-safe HTMX attributes and handlers, enabling you to build modern, interactive web applications with minimal JavaScript.

## Features

- 🔒 **Type-safe HTMX attributes** - Strongly-typed alternatives to string-based HTMX attributes
- 🚀 **Smart HTTP handlers** - Automatically adapt responses for HTMX vs full page requests
- 🎨 **Layout builders** - Fluent API for creating HTMX-enabled HTML layouts
- 📡 **Request introspection** - Easy access to HTMX request headers and context
- 🔧 **Response control** - Set HTMX response headers for client-side behavior
- 📖 **Comprehensive documentation** - Detailed XML docs for all public functions

## Installation

```bash
dotnet add package Oneiro.Giraffe.ViewEngine.Htmx
```

## Quick Start

### 1. Basic Setup

```fsharp
open Giraffe
open Giraffe.ViewEngine
open Giraffe.ViewEngine.Htmx.Attributes
open Giraffe.ViewEngine.Htmx.Layouts
open Giraffe.ViewEngine.Htmx.Handlers

// Create an HTMX-enabled layout
let appLayout = htmxLayout {
    title "My HTMX App"
    version V2_0_6
    styles [
        "https://cdn.jsdelivr.net/npm/bootstrap@5.3.0/dist/css/bootstrap.min.css"
        "https://cdn.jsdelivr.net/npm/bootstrap-icons@1.10.0/font/bootstrap-icons.css"
    ]
}

// Create a partial handler that adapts to HTMX context
let homeHandler = htmx appLayout (fun () ->
    div [ _class "container mt-4" ] [
        h1 [] [ str "Welcome to HTMX with F#!" ]
        p [] [ str "This content automatically adapts for HTMX requests." ]
    ])
```

### 2. Configure Your Giraffe App

```fsharp
let webApp =
    choose [
        GET >=> route "/" >=> homeHandler
        // Add more routes here
    ]

[<EntryPoint>]
let main _ =
    Host.CreateDefaultBuilder()
        .ConfigureWebHostDefaults(fun webHostBuilder ->
            webHostBuilder
                .UseGiraffe(webApp)
                |> ignore)
        .Build()
        .Run()
    0
```

## Core Concepts

### HTMX Handlers

The `htmx` handler automatically detects whether a request comes from HTMX or a full page load:

```fsharp
// For HTMX requests: returns only the content fragment
// For full page requests: wraps content in the provided layout
let myHandler = htmx layout (fun () ->
    div [] [ str "Dynamic content" ]
)

// Using currying for reusable layouts
let withMainLayout = htmx appLayout
let homeHandler = withMainLayout (fun () -> homeView())
let aboutHandler = withMainLayout (fun () -> aboutView())
```

### Type-Safe HTMX Attributes

Replace string-based HTMX attributes with strongly-typed alternatives:

```fsharp
// String-based (traditional)
button [ _hxPost "/api/users"; _hxTarget "#result" ] [ str "Create User" ]

// Type-safe alternative
button [
    _hxPost "/api/users"
    _hxTarget "#result"
    _hxTriggerTyped (HtmxTrigger.click |> HtmxTrigger.once)
    _hxSwapTyped (HtmxSwap.innerHTML |> HtmxSwap.withTransition)
] [ str "Create User" ]
```

## Examples

### Interactive Todo List

```fsharp
type Todo = { Id: int; Text: string; Completed: bool }

let mutable todos = [
    { Id = 1; Text = "Learn F#"; Completed = true }
    { Id = 2; Text = "Build HTMX app"; Completed = false }
    { Id = 3; Text = "Deploy to production"; Completed = false }
]

// Layout with custom styling
let todoLayout = htmxLayout {
    title "F# HTMX Todo App"
    styles [
        "https://cdn.jsdelivr.net/npm/bootstrap@5.3.0/dist/css/bootstrap.min.css"
    ]
    head [
        style [] [
            rawText """
            .todo-item { transition: all 0.3s ease; }
            .todo-item.completed { opacity: 0.6; text-decoration: line-through; }
            .htmx-indicator { opacity: 0; transition: opacity 0.3s; }
            .htmx-request .htmx-indicator { opacity: 1; }
            """
        ]
    ]
}

// Todo item component
let todoItem todo =
    div [
        _class "todo-item d-flex align-items-center p-2 border-bottom"
        _id $"todo-{todo.Id}"
    ] [
        input [
            _type "checkbox"
            _class "form-check-input me-2"
            _checked todo.Completed
            _hxPut $"/todos/{todo.Id}/toggle"
            _hxTarget $"#todo-{todo.Id}"
            _hxSwap "outerHTML"
        ]
        span [
            _class (if todo.Completed then "completed" else "")
        ] [ str todo.Text ]

        button [
            _class "btn btn-sm btn-outline-danger ms-auto"
            _hxDelete $"/todos/{todo.Id}"
            _hxTarget $"#todo-{todo.Id}"
            _hxSwap "outerHTML"
            _hxConfirm "Are you sure you want to delete this todo?"
        ] [
            i [ _class "bi bi-trash" ] []
        ]
    ]

// Todo list view
let todoListView () =
    div [ _id "todo-list" ] [
        yield! todos |> List.map todoItem
    ]

// Add todo form
let addTodoForm () =
    form [
        _hxPost "/todos"
        _hxTarget "#todo-list"
        _hxSwap "beforeend"
        _class "mb-4"
    ] [
        div [ _class "input-group" ] [
            input [
                _type "text"
                _name "text"
                _class "form-control"
                _placeholder "Add a new todo..."
                _required
            ]
            button [
                _type "submit"
                _class "btn btn-primary"
            ] [
                span [ _class "htmx-indicator spinner-border spinner-border-sm me-2" ] []
                str "Add Todo"
            ]
        ]
    ]

// Main todo page
let todoPage () =
    div [ _class "container mt-4" ] [
        h1 [ _class "mb-4" ] [ str "📝 F# HTMX Todo App" ]
        addTodoForm()
        todoListView()
    ]

// Handlers using curried layout
let withTodoLayout = htmx todoLayout

let todoHandlers = [
    GET >=> route "/" >=> withTodoLayout todoPage

    POST >=> route "/todos" >=> fun next ctx -> task {
        let! form = ctx.BindFormAsync<{| text: string |}>()
        let newTodo = {
            Id = (todos |> List.maxBy (_.Id)).Id + 1
            Text = form.text
            Completed = false
        }
        todos <- todos @ [newTodo]
        return! htmlView (todoItem newTodo) next ctx
    }

    PUT >=> routef "/todos/%d/toggle" (fun id -> fun next ctx -> task {
        todos <- todos |> List.map (fun t ->
            if t.Id = id then { t with Completed = not t.Completed } else t)
        let todo = todos |> List.find (fun t -> t.Id = id)
        return! htmlView (todoItem todo) next ctx
    })

    DELETE >=> routef "/todos/%d" (fun id -> fun next ctx -> task {
        todos <- todos |> List.filter (fun t -> t.Id <> id)
        return! text "" next ctx
    })
]
```

### Advanced Form with Validation

```fsharp
type UserForm = {
    Name: string
    Email: string
    Age: int option
}

let userFormView (form: UserForm option) (errors: string list) =
    let form = defaultArg form { Name = ""; Email = ""; Age = None }

    div [ _class "row justify-content-center" ] [
        div [ _class "col-md-6" ] [
            h2 [] [ str "User Registration" ]

            // Error display
            if not (List.isEmpty errors) then
                div [ _class "alert alert-danger" ] [
                    ul [ _class "mb-0" ] [
                        yield! errors |> List.map (fun error ->
                            li [] [ str error ]
                        )
                    ]
                ]

            form [
                _hxPost "/users/validate"
                _hxTarget "#form-container"
                _hxSwap "outerHTML"
                _class "needs-validation"
                _novalidate
            ] [
                div [ _class "mb-3" ] [
                    label [ _for "name"; _class "form-label" ] [ str "Name" ]
                    input [
                        _type "text"
                        _id "name"
                        _name "name"
                        _class "form-control"
                        _value form.Name
                        _required
                        _hxPost "/users/validate-field"
                        _hxTrigger "blur"
                        _hxTarget "#name-feedback"
                    ]
                    div [ _id "name-feedback"; _class "invalid-feedback" ] []
                ]

                div [ _class "mb-3" ] [
                    label [ _for "email"; _class "form-label" ] [ str "Email" ]
                    input [
                        _type "email"
                        _id "email"
                        _name "email"
                        _class "form-control"
                        _value form.Email
                        _required
                    ]
                ]

                div [ _class "mb-3" ] [
                    label [ _for "age"; _class "form-label" ] [ str "Age (optional)" ]
                    input [
                        _type "number"
                        _id "age"
                        _name "age"
                        _class "form-control"
                        _min "1"
                        _max "120"
                        match form.Age with
                        | Some age -> _value (string age)
                        | None -> ()
                    ]
                ]

                button [
                    _type "submit"
                    _class "btn btn-primary"
                ] [
                    span [ _class "htmx-indicator spinner-border spinner-border-sm me-2" ] []
                    str "Register"
                ]
            ]
        ]
    ]
```

### Real-time Updates with Server-Sent Events

```fsharp
let dashboardView () =
    div [ _class "container mt-4" ] [
        h1 [] [ str "📊 Real-time Dashboard" ]

        // Auto-updating metrics
        div [
            _id "metrics"
            _hxGet "/api/metrics"
            _hxTrigger "every 2s"
            _hxSwap "innerHTML"
        ] [
            str "Loading metrics..."
        ]

        // Live notifications
        div [
            _id "notifications"
            _hxExt "sse"
            _hxSse "connect:/events"
        ] [
            div [
                _hxSse "swap:notification"
                _hxSwap "afterbegin"
            ] []
        ]

        // Interactive chart that updates on click
        div [ _class "mt-4" ] [
            canvas [
                _id "chart"
                _hxGet "/api/chart-data"
                _hxTrigger "click from:body"
                _hxTarget "this"
                _hxSwap "outerHTML"
            ] []
        ]
    ]
```

### Type-Safe Trigger Compositions

```fsharp
open Giraffe.ViewEngine.Htmx.Attributes.HtmxTrigger
open Giraffe.ViewEngine.Htmx.Attributes.HtmxSwap

// Complex trigger with multiple modifiers
let searchInput =
    input [
        _type "text"
        _name "query"
        _class "form-control"
        _placeholder "Search..."
        _hxGet "/search"
        _hxTarget "#results"
        _hxTriggerTyped (
            keyup
            |> withKey "Enter"
            |> delay 300
            |> throttle 500
        )
        _hxSwapTyped (
            innerHTML
            |> withTransition
            |> withSwapDelay 100
            |> withScroll "top"
        )
    ]

// Multiple triggers
let advancedButton =
    button [
        _class "btn btn-primary"
        _hxPost "/api/action"
        _hxTriggerTyped (
            // Trigger on click OR Enter key
            click |> once  // Only fire once
        )
        _hxConfirm "Are you sure?"
    ] [ str "Advanced Action" ]
```

## Advanced Features

### Request Context Access

Access HTMX-specific request information:

```fsharp
let smartHandler: HttpHandler = fun next ctx ->
    if ctx.IsHtmxRequest() then
        // HTMX request - return fragment
        let target = ctx.HtmxTarget() |> Option.defaultValue "unknown"
        let trigger = ctx.HtmxTrigger() |> Option.defaultValue "unknown"

        htmlView (
            div [] [
                str $"HTMX Request - Target: {target}, Trigger: {trigger}"
            ]
        ) next ctx
    else
        // Full page request
        htmlView (appLayout [
            h1 [] [ str "Full Page" ]
        ]) next ctx
```

### Response Headers

Control client-side behavior with response headers:

```fsharp
let actionHandler: HttpHandler = fun next ctx -> task {
    // Perform some action

    // Set HTMX response headers
    ctx.SetHtmxTrigger("refreshData") |> ignore
    ctx.SetHtmxPushUrl("/new-url") |> ignore

    return! htmlView (
        div [ _class "alert alert-success" ] [
            str "Action completed successfully!"
        ]
    ) next ctx
}
```

### Custom Layout Configurations

```fsharp
// Development layout with debugging tools
let devLayout = htmxLayout {
    title "Dev Mode - My App"
    version V2_0_6
    styles [
        "https://cdn.jsdelivr.net/npm/bootstrap@5.3.0/dist/css/bootstrap.min.css"
        "/css/dev-tools.css"
    ]
    scripts [
        script [ _src "/js/dev-tools.js" ] []
    ]
    head [
        meta [ _name "environment"; _content "development" ]
    ]
    bodyAttr [ _class "dev-mode"; attr "data-debug" "true" ]
}

// Production layout optimized for performance
let prodLayout = htmxLayout {
    title "My Production App"
    version V2_0_6
    styles [
        "https://cdn.jsdelivr.net/npm/bootstrap@5.3.0/dist/css/bootstrap.min.css"
        "/css/app.min.css"
    ]
    head [
        meta [ _name "description"; _content "Fast, modern web app built with F# and HTMX" ]
        link [ _rel "icon"; _href "/favicon.ico" ]
    ]
}
```

## API Reference

### Core Attributes

| Function | Description | Example |
|----------|-------------|---------|
| `_hxGet` | HTTP GET request | `_hxGet "/api/data"` |
| `_hxPost` | HTTP POST request | `_hxPost "/api/create"` |
| `_hxPut` | HTTP PUT request | `_hxPut "/api/update"` |
| `_hxDelete` | HTTP DELETE request | `_hxDelete "/api/delete"` |
| `_hxTarget` | Target element | `_hxTarget "#results"` |
| `_hxSwap` | Swap strategy | `_hxSwap "innerHTML"` |
| `_hxTrigger` | Trigger event | `_hxTrigger "click"` |

### Type-Safe Alternatives

| Function | Description | Type |
|----------|-------------|------|
| `_hxTriggerTyped` | Type-safe triggers | `HtmxTrigger` |
| `_hxSwapTyped` | Type-safe swaps | `HtmxSwap` |

### Context Extensions

| Method | Description | Return Type |
|--------|-------------|-------------|
| `IsHtmxRequest()` | Check if HTMX request | `bool` |
| `HtmxTarget()` | Get target element | `string option` |
| `HtmxTrigger()` | Get trigger element | `string option` |
| `SetHtmxRedirect()` | Set redirect header | `HttpContext` |
| `SetHtmxPushUrl()` | Update browser URL | `HttpContext` |

## Best Practices

### 1. Use Curried Layouts
```fsharp
let withMainLayout = htmx mainLayout
let withApiLayout = htmx apiLayout

// Clean, reusable handlers
let homeHandler = withMainLayout (fun () -> homeView())
let profileHandler = withMainLayout (fun () -> profileView())
```

### 2. Organize by Feature
```fsharp
module Users =
    let private withLayout = htmx userLayout

    let listHandler = withLayout (fun () -> userListView())
    let detailHandler id = withLayout (fun () -> userDetailView id)
    let createHandler = withLayout (fun () -> userCreateView())
```

### 3. Type-Safe Compositions
```fsharp
// Prefer type-safe builders for complex scenarios
let complexTrigger =
    HtmxTrigger.keyup
    |> HtmxTrigger.withKey "Enter"
    |> HtmxTrigger.delay 300
    |> HtmxTrigger.once

button [ _hxTriggerTyped complexTrigger ] [ str "Submit" ]
```

### 4. Progressive Enhancement
```fsharp
// Always provide fallbacks
form [
    _action "/users"  // Works without JavaScript
    _method "POST"
    _hxPost "/users"  // Enhanced with HTMX
    _hxTarget "#result"
] [
    (* form content *)
]
```

## Contributing

Contributions are welcome! Please see our [Contributing Guide](CONTRIBUTING.md) for details.

## License

This project is licensed under the MIT License - see the [LICENSE](LICENSE) file for details.

## Related Projects

- [Giraffe](https://github.com/giraffe-fsharp/Giraffe) - F# web framework
- [HTMX](https://htmx.org/) - High power tools for HTML
- [Giraffe.ViewEngine](https://github.com/giraffe-fsharp/Giraffe.ViewEngine) - F# HTML DSL

---

Built with ❤️ by the F# community

## API reference

All public types, functions and members, read from the published package.

### Giraffe.ViewEngine.HtmlElements

```fsharp
namespace Giraffe.ViewEngine
[<AutoOpen>]
module HtmlElements =
  type XmlAttribute =
    | KeyValue of string * string
    | Boolean of string
  type XmlElement = string * XmlAttribute array
  type XmlNode =
    | ParentNode of XmlElement * XmlNode list
    | VoidElement of XmlElement
    | Text of string
  val a: (XmlAttribute list -> XmlNode list -> XmlNode)
  val abbr: (XmlAttribute list -> XmlNode list -> XmlNode)
  val address: (XmlAttribute list -> XmlNode list -> XmlNode)
  val area: (XmlAttribute list -> XmlNode)
  val article: (XmlAttribute list -> XmlNode list -> XmlNode)
  val aside: (XmlAttribute list -> XmlNode list -> XmlNode)
  val attr: key: string -> value: string -> XmlAttribute
  val audio: (XmlAttribute list -> XmlNode list -> XmlNode)
  val b: (XmlAttribute list -> XmlNode list -> XmlNode)
  val ``base`` : (XmlAttribute list -> XmlNode)
  val bdi: (XmlAttribute list -> XmlNode list -> XmlNode)
  val bdo: (XmlAttribute list -> XmlNode list -> XmlNode)
  val blockquote: (XmlAttribute list -> XmlNode list -> XmlNode)
  val body: (XmlAttribute list -> XmlNode list -> XmlNode)
  val br: (XmlAttribute list -> XmlNode)
  val button: (XmlAttribute list -> XmlNode list -> XmlNode)
  val canvas: (XmlAttribute list -> XmlNode list -> XmlNode)
  val caption: (XmlAttribute list -> XmlNode list -> XmlNode)
  val cite: (XmlAttribute list -> XmlNode list -> XmlNode)
  val code: (XmlAttribute list -> XmlNode list -> XmlNode)
  val col: (XmlAttribute list -> XmlNode)
  val colgroup: (XmlAttribute list -> XmlNode list -> XmlNode)
  val comment: content: string -> XmlNode
  val data: (XmlAttribute list -> XmlNode list -> XmlNode)
  val datalist: (XmlAttribute list -> XmlNode list -> XmlNode)
  val dd: (XmlAttribute list -> XmlNode list -> XmlNode)
  val del: (XmlAttribute list -> XmlNode list -> XmlNode)
  val details: (XmlAttribute list -> XmlNode list -> XmlNode)
  val dfn: (XmlAttribute list -> XmlNode list -> XmlNode)
  val dialog: (XmlAttribute list -> XmlNode list -> XmlNode)
  val div: (XmlAttribute list -> XmlNode list -> XmlNode)
  val dl: (XmlAttribute list -> XmlNode list -> XmlNode)
  val dt: (XmlAttribute list -> XmlNode list -> XmlNode)
  val em: (XmlAttribute list -> XmlNode list -> XmlNode)
  val embed: (XmlAttribute list -> XmlNode)
  val emptyText: XmlNode
  /// The `encodedText` function will output a string where the content has been HTML encoded.
  val encodedText: content: string -> XmlNode
  val fieldset: (XmlAttribute list -> XmlNode list -> XmlNode)
  val figcaption: (XmlAttribute list -> XmlNode list -> XmlNode)
  val figure: (XmlAttribute list -> XmlNode list -> XmlNode)
  val flag: key: string -> XmlAttribute
  val footer: (XmlAttribute list -> XmlNode list -> XmlNode)
  val form: (XmlAttribute list -> XmlNode list -> XmlNode)
  val h1: (XmlAttribute list -> XmlNode list -> XmlNode)
  val h2: (XmlAttribute list -> XmlNode list -> XmlNode)
  val h3: (XmlAttribute list -> XmlNode list -> XmlNode)
  val h4: (XmlAttribute list -> XmlNode list -> XmlNode)
  val h5: (XmlAttribute list -> XmlNode list -> XmlNode)
  val h6: (XmlAttribute list -> XmlNode list -> XmlNode)
  val head: (XmlAttribute list -> XmlNode list -> XmlNode)
  val header: (XmlAttribute list -> XmlNode list -> XmlNode)
  val hgroup: (XmlAttribute list -> XmlNode list -> XmlNode)
  val hr: (XmlAttribute list -> XmlNode)
  val html: (XmlAttribute list -> XmlNode list -> XmlNode)
  val i: (XmlAttribute list -> XmlNode list -> XmlNode)
  val iframe: (XmlAttribute list -> XmlNode list -> XmlNode)
  val img: (XmlAttribute list -> XmlNode)
  val input: (XmlAttribute list -> XmlNode)
  val ins: (XmlAttribute list -> XmlNode list -> XmlNode)
  val kbd: (XmlAttribute list -> XmlNode list -> XmlNode)
  val label: (XmlAttribute list -> XmlNode list -> XmlNode)
  val legend: (XmlAttribute list -> XmlNode list -> XmlNode)
  val li: (XmlAttribute list -> XmlNode list -> XmlNode)
  val link: attr: XmlAttribute list -> XmlNode
  val main: (XmlAttribute list -> XmlNode list -> XmlNode)
  val map: (XmlAttribute list -> XmlNode list -> XmlNode)
  val mark: (XmlAttribute list -> XmlNode list -> XmlNode)
  val menu: (XmlAttribute list -> XmlNode list -> XmlNode)
  val menuitem: (XmlAttribute list -> XmlNode)
  val meta: attr: XmlAttribute list -> XmlNode
  val meter: (XmlAttribute list -> XmlNode list -> XmlNode)
  val nav: (XmlAttribute list -> XmlNode list -> XmlNode)
  val noscript: (XmlAttribute list -> XmlNode list -> XmlNode)
  val object: (XmlAttribute list -> XmlNode list -> XmlNode)
  val ol: (XmlAttribute list -> XmlNode list -> XmlNode)
  val optgroup: (XmlAttribute list -> XmlNode list -> XmlNode)
  val option: (XmlAttribute list -> XmlNode list -> XmlNode)
  val output: (XmlAttribute list -> XmlNode list -> XmlNode)
  val p: (XmlAttribute list -> XmlNode list -> XmlNode)
  val param: (XmlAttribute list -> XmlNode)
  val picture: (XmlAttribute list -> XmlNode list -> XmlNode)
  val pre: (XmlAttribute list -> XmlNode list -> XmlNode)
  val progress: (XmlAttribute list -> XmlNode list -> XmlNode)
  val q: (XmlAttribute list -> XmlNode list -> XmlNode)
  /// The `rawText` function will create an object of type `XmlNode` where the content will be rendered in its original form (without encoding).
  /// **Special Notice**
  /// Please be aware that the the usage of `rawText` is mainly designed for edge cases where someone would purposefully want to inject HTML (or JavaScript) code into a rendered view. If not used carefully this could potentially lead to serious security vulnerabilities and therefore should be used only when explicitly required.
  /// Most cases and particularly any user provided content should always be output via the `encodedText` function.
  val rawText: content: string -> XmlNode
  val rp: (XmlAttribute list -> XmlNode list -> XmlNode)
  val rt: (XmlAttribute list -> XmlNode list -> XmlNode)
  val rtc: (XmlAttribute list -> XmlNode list -> XmlNode)
  val ruby: (XmlAttribute list -> XmlNode list -> XmlNode)
  val s: (XmlAttribute list -> XmlNode list -> XmlNode)
  val samp: (XmlAttribute list -> XmlNode list -> XmlNode)
  val script: (XmlAttribute list -> XmlNode list -> XmlNode)
  val section: (XmlAttribute list -> XmlNode list -> XmlNode)
  val select: (XmlAttribute list -> XmlNode list -> XmlNode)
  val slot: (XmlAttribute list -> XmlNode list -> XmlNode)
  val small: (XmlAttribute list -> XmlNode list -> XmlNode)
  val source: (XmlAttribute list -> XmlNode)
  val span: (XmlAttribute list -> XmlNode list -> XmlNode)
  /// An alias for the `encodedText` function.
  val str: (string -> XmlNode)
  /// The `strf` function will output the result from `sprintf fmt` as `encodedText`.
  val strf: fmt: Printf.StringFormat<'a,XmlNode> -> 'a
  val strong: (XmlAttribute list -> XmlNode list -> XmlNode)
  val style: (XmlAttribute list -> XmlNode list -> XmlNode)
  val sub: (XmlAttribute list -> XmlNode list -> XmlNode)
  val summary: (XmlAttribute list -> XmlNode list -> XmlNode)
  val sup: (XmlAttribute list -> XmlNode list -> XmlNode)
  val table: (XmlAttribute list -> XmlNode list -> XmlNode)
  val tag: tagName: string -> attributes: XmlAttribute list -> contents: XmlNode list -> XmlNode
  val tbody: (XmlAttribute list -> XmlNode list -> XmlNode)
  val td: (XmlAttribute list -> XmlNode list -> XmlNode)
  val template: (XmlAttribute list -> XmlNode list -> XmlNode)
  val textarea: (XmlAttribute list -> XmlNode list -> XmlNode)
  val tfoot: (XmlAttribute list -> XmlNode list -> XmlNode)
  val th: (XmlAttribute list -> XmlNode list -> XmlNode)
  val thead: (XmlAttribute list -> XmlNode list -> XmlNode)
  val time: (XmlAttribute list -> XmlNode list -> XmlNode)
  val title: (XmlAttribute list -> XmlNode list -> XmlNode)
  val tr: (XmlAttribute list -> XmlNode list -> XmlNode)
  val track: (XmlAttribute list -> XmlNode)
  val u: (XmlAttribute list -> XmlNode list -> XmlNode)
  val ul: (XmlAttribute list -> XmlNode list -> XmlNode)
  val var: (XmlAttribute list -> XmlNode list -> XmlNode)
  val video: (XmlAttribute list -> XmlNode list -> XmlNode)
  val voidTag: tagName: string -> attributes: XmlAttribute list -> XmlNode
  val wbr: (XmlAttribute list -> XmlNode)

```

### Giraffe.ViewEngine.Attributes

```fsharp
namespace Giraffe.ViewEngine
[<AutoOpen>]
module Attributes =
  val _abbr: (string -> HtmlElements.XmlAttribute)
  val _accept: (string -> HtmlElements.XmlAttribute)
  val _acceptCharset: (string -> HtmlElements.XmlAttribute)
  val _accesskey: (string -> HtmlElements.XmlAttribute)
  val _action: (string -> HtmlElements.XmlAttribute)
  val _alt: (string -> HtmlElements.XmlAttribute)
  val _async: HtmlElements.XmlAttribute
  val _autocomplete: (string -> HtmlElements.XmlAttribute)
  val _autofocus: HtmlElements.XmlAttribute
  val _autoplay: HtmlElements.XmlAttribute
  val _border: (string -> HtmlElements.XmlAttribute)
  val _challenge: (string -> HtmlElements.XmlAttribute)
  val _charset: (string -> HtmlElements.XmlAttribute)
  val _checked: HtmlElements.XmlAttribute
  val _cite: (string -> HtmlElements.XmlAttribute)
  val _class: (string -> HtmlElements.XmlAttribute)
  val _color: (string -> HtmlElements.XmlAttribute)
  val _cols: (string -> HtmlElements.XmlAttribute)
  val _colspan: (string -> HtmlElements.XmlAttribute)
  val _content: (string -> HtmlElements.XmlAttribute)
  val _contenteditable: (string -> HtmlElements.XmlAttribute)
  val _controls: HtmlElements.XmlAttribute
  val _coords: (string -> HtmlElements.XmlAttribute)
  val _crossorigin: (string -> HtmlElements.XmlAttribute)
  val _data: key: string -> (string -> HtmlElements.XmlAttribute)
  val _datetime: (string -> HtmlElements.XmlAttribute)
  val _default: HtmlElements.XmlAttribute
  val _defer: HtmlElements.XmlAttribute
  val _dir: (string -> HtmlElements.XmlAttribute)
  val _dirname: (string -> HtmlElements.XmlAttribute)
  val _disabled: HtmlElements.XmlAttribute
  val _download: (string -> HtmlElements.XmlAttribute)
  val _enctype: (string -> HtmlElements.XmlAttribute)
  val _for: (string -> HtmlElements.XmlAttribute)
  val _form: (string -> HtmlElements.XmlAttribute)
  val _formaction: (string -> HtmlElements.XmlAttribute)
  val _formenctype: (string -> HtmlElements.XmlAttribute)
  val _formmethod: (string -> HtmlElements.XmlAttribute)
  val _formnovalidate: HtmlElements.XmlAttribute
  val _formtarget: (string -> HtmlElements.XmlAttribute)
  val _headers: (string -> HtmlElements.XmlAttribute)
  val _height: (string -> HtmlElements.XmlAttribute)
  val _hidden: HtmlElements.XmlAttribute
  val _high: (string -> HtmlElements.XmlAttribute)
  val _href: (string -> HtmlElements.XmlAttribute)
  val _hreflang: (string -> HtmlElements.XmlAttribute)
  val _httpEquiv: (string -> HtmlElements.XmlAttribute)
  val _id: (string -> HtmlElements.XmlAttribute)
  val _integrity: (string -> HtmlElements.XmlAttribute)
  val _ismap: HtmlElements.XmlAttribute
  val _keytype: (string -> HtmlElements.XmlAttribute)
  val _kind: (string -> HtmlElements.XmlAttribute)
  val _label: (string -> HtmlElements.XmlAttribute)
  val _lang: (string -> HtmlElements.XmlAttribute)
  val _list: (string -> HtmlElements.XmlAttribute)
  val _loop: HtmlElements.XmlAttribute
  val _low: (string -> HtmlElements.XmlAttribute)
  val _manifest: (string -> HtmlElements.XmlAttribute)
  val _max: (string -> HtmlElements.XmlAttribute)
  val _maxlength: (string -> HtmlElements.XmlAttribute)
  val _media: (string -> HtmlElements.XmlAttribute)
  val _mediagroup: (string -> HtmlElements.XmlAttribute)
  val _method: (string -> HtmlElements.XmlAttribute)
  val _min: (string -> HtmlElements.XmlAttribute)
  val _minlength: (string -> HtmlElements.XmlAttribute)
  val _multiple: HtmlElements.XmlAttribute
  val _muted: HtmlElements.XmlAttribute
  val _name: (string -> HtmlElements.XmlAttribute)
  val _novalidate: HtmlElements.XmlAttribute
  val _onblur: (string -> HtmlElements.XmlAttribute)
  val _onclick: (string -> HtmlElements.XmlAttribute)
  val _oncontextmenu: (string -> HtmlElements.XmlAttribute)
  val _ondblclick: (string -> HtmlElements.XmlAttribute)
  val _ondrag: (string -> HtmlElements.XmlAttribute)
  val _ondragend: (string -> HtmlElements.XmlAttribute)
  val _ondragenter: (string -> HtmlElements.XmlAttribute)
  val _ondragleave: (string -> HtmlElements.XmlAttribute)
  val _ondragover: (string -> HtmlElements.XmlAttribute)
  val _ondragstart: (string -> HtmlElements.XmlAttribute)
  val _ondrop: (string -> HtmlElements.XmlAttribute)
  val _onfocus: (string -> HtmlElements.XmlAttribute)
  val _onfocusin: (string -> HtmlElements.XmlAttribute)
  val _onfocusout: (string -> HtmlElements.XmlAttribute)
  val _oninput: (string -> HtmlElements.XmlAttribute)
  val _onkeydown: (string -> HtmlElements.XmlAttribute)
  val _onkeypress: (string -> HtmlElements.XmlAttribute)
  val _onkeyup: (string -> HtmlElements.XmlAttribute)
  val _onmousedown: (string -> HtmlElements.XmlAttribute)
  val _onmouseenter: (string -> HtmlElements.XmlAttribute)
  val _onmouseleave: (string -> HtmlElements.XmlAttribute)
  val _onmousemove: (string -> HtmlElements.XmlAttribute)
  val _onmouseout: (string -> HtmlElements.XmlAttribute)
  val _onmouseover: (string -> HtmlElements.XmlAttribute)
  val _onmouseup: (string -> HtmlElements.XmlAttribute)
  val _ontouchcancel: (string -> HtmlElements.XmlAttribute)
  val _ontouchend: (string -> HtmlElements.XmlAttribute)
  val _ontouchmove: (string -> HtmlElements.XmlAttribute)
  val _ontouchstart: (string -> HtmlElements.XmlAttribute)
  val _onwheel: (string -> HtmlElements.XmlAttribute)
  val _optimum: (string -> HtmlElements.XmlAttribute)
  val _pattern: (string -> HtmlElements.XmlAttribute)
  val _placeholder: (string -> HtmlElements.XmlAttribute)
  val _poster: (string -> HtmlElements.XmlAttribute)
  val _preload: (string -> HtmlElements.XmlAttribute)
  val _property: (string -> HtmlElements.XmlAttribute)
  val _readonly: HtmlElements.XmlAttribute
  val _rel: (string -> HtmlElements.XmlAttribute)
  val _required: HtmlElements.XmlAttribute
  val _reversed: HtmlElements.XmlAttribute
  val _rows: (string -> HtmlElements.XmlAttribute)
  val _rowspan: (string -> HtmlElements.XmlAttribute)
  val _sandbox: (string -> HtmlElements.XmlAttribute)
  val _scope: (string -> HtmlElements.XmlAttribute)
  val _scoped: HtmlElements.XmlAttribute
  val _selected: HtmlElements.XmlAttribute
  val _shape: (string -> HtmlElements.XmlAttribute)
  val _size: (string -> HtmlElements.XmlAttribute)
  val _sizes: (string -> HtmlElements.XmlAttribute)
  val _span: (string -> HtmlElements.XmlAttribute)
  val _spellcheck: (string -> HtmlElements.XmlAttribute)
  val _src: (string -> HtmlElements.XmlAttribute)
  val _srcdoc: (string -> HtmlElements.XmlAttribute)
  val _srclang: (string -> HtmlElements.XmlAttribute)
  val _srcset: (string -> HtmlElements.XmlAttribute)
  val _start: (string -> HtmlElements.XmlAttribute)
  val _step: (string -> HtmlElements.XmlAttribute)
  val _style: (string -> HtmlElements.XmlAttribute)
  val _tabindex: (string -> HtmlElements.XmlAttribute)
  val _target: (string -> HtmlElements.XmlAttribute)
  val _title: (string -> HtmlElements.XmlAttribute)
  val _translate: (string -> HtmlElements.XmlAttribute)
  val _type: (string -> HtmlElements.XmlAttribute)
  val _typemustmatch: HtmlElements.XmlAttribute
  val _usemap: (string -> HtmlElements.XmlAttribute)
  val _value: (string -> HtmlElements.XmlAttribute)
  val _width: (string -> HtmlElements.XmlAttribute)
  val _wrap: (string -> HtmlElements.XmlAttribute)

```

### Giraffe.ViewEngine.Accessibility

```fsharp
namespace Giraffe.ViewEngine
/// Attributes to support WAI-ARIA accessibility guidelines
module Accessibility =
  val _ariaActiveDescendant: (string -> HtmlElements.XmlAttribute)
  val _ariaAtomic: (string -> HtmlElements.XmlAttribute)
  val _ariaAutocomplete: (string -> HtmlElements.XmlAttribute)
  val _ariaBusy: (string -> HtmlElements.XmlAttribute)
  val _ariaChecked: (string -> HtmlElements.XmlAttribute)
  val _ariaColCount: (string -> HtmlElements.XmlAttribute)
  val _ariaColIndex: (string -> HtmlElements.XmlAttribute)
  val _ariaColSpan: (string -> HtmlElements.XmlAttribute)
  val _ariaControls: (string -> HtmlElements.XmlAttribute)
  val _ariaCurrent: (string -> HtmlElements.XmlAttribute)
  val _ariaDescribedBy: (string -> HtmlElements.XmlAttribute)
  val _ariaDetails: (string -> HtmlElements.XmlAttribute)
  val _ariaDisabled: (string -> HtmlElements.XmlAttribute)
  val _ariaDropEffect: (string -> HtmlElements.XmlAttribute)
  val _ariaErrorMessage: (string -> HtmlElements.XmlAttribute)
  val _ariaExpanded: (string -> HtmlElements.XmlAttribute)
  val _ariaFlowTo: (string -> HtmlElements.XmlAttribute)
  val _ariaGrabbed: (string -> HtmlElements.XmlAttribute)
  val _ariaHasPopup: (string -> HtmlElements.XmlAttribute)
  val _ariaHidden: (string -> HtmlElements.XmlAttribute)
  val _ariaInvalid: (string -> HtmlElements.XmlAttribute)
  val _ariaKeyShortcuts: (string -> HtmlElements.XmlAttribute)
  val _ariaLabel: (string -> HtmlElements.XmlAttribute)
  val _ariaLabelledBy: (string -> HtmlElements.XmlAttribute)
  val _ariaLevel: (string -> HtmlElements.XmlAttribute)
  val _ariaLive: (string -> HtmlElements.XmlAttribute)
  val _ariaModal: (string -> HtmlElements.XmlAttribute)
  val _ariaMultiSelectable: (string -> HtmlElements.XmlAttribute)
  val _ariaMultiline: (string -> HtmlElements.XmlAttribute)
  val _ariaOrientation: (string -> HtmlElements.XmlAttribute)
  val _ariaOwns: (string -> HtmlElements.XmlAttribute)
  val _ariaPlaceholder: (string -> HtmlElements.XmlAttribute)
  val _ariaPosInset: (string -> HtmlElements.XmlAttribute)
  val _ariaPressed: (string -> HtmlElements.XmlAttribute)
  val _ariaReadOnly: (string -> HtmlElements.XmlAttribute)
  val _ariaRelevant: (string -> HtmlElements.XmlAttribute)
  val _ariaRequired: (string -> HtmlElements.XmlAttribute)
  val _ariaRoleDescription: (string -> HtmlElements.XmlAttribute)
  val _ariaRowCount: (string -> HtmlElements.XmlAttribute)
  val _ariaRowIndex: (string -> HtmlElements.XmlAttribute)
  val _ariaRowSpan: (string -> HtmlElements.XmlAttribute)
  val _ariaSelected: (string -> HtmlElements.XmlAttribute)
  val _ariaSetSize: (string -> HtmlElements.XmlAttribute)
  val _ariaSort: (string -> HtmlElements.XmlAttribute)
  val _ariaValueMax: (string -> HtmlElements.XmlAttribute)
  val _ariaValueMin: (string -> HtmlElements.XmlAttribute)
  val _ariaValueNow: (string -> HtmlElements.XmlAttribute)
  val _ariaValueText: (string -> HtmlElements.XmlAttribute)
  val _roleAlert: HtmlElements.XmlAttribute
  val _roleAlertDialog: HtmlElements.XmlAttribute
  val _roleApplication: HtmlElements.XmlAttribute
  val _roleArticle: HtmlElements.XmlAttribute
  val _roleBanner: HtmlElements.XmlAttribute
  val _roleButton: HtmlElements.XmlAttribute
  val _roleCell: HtmlElements.XmlAttribute
  val _roleCheckBox: HtmlElements.XmlAttribute
  val _roleColumnHeader: HtmlElements.XmlAttribute
  val _roleComboBox: HtmlElements.XmlAttribute
  val _roleComplementary: HtmlElements.XmlAttribute
  val _roleContentInfo: HtmlElements.XmlAttribute
  val _roleDefinition: HtmlElements.XmlAttribute
  val _roleDialog: HtmlElements.XmlAttribute
  val _roleDirectory: HtmlElements.XmlAttribute
  val _roleDocument: HtmlElements.XmlAttribute
  val _roleFeed: HtmlElements.XmlAttribute
  val _roleFigure: HtmlElements.XmlAttribute
  val _roleForm: HtmlElements.XmlAttribute
  val _roleGrid: HtmlElements.XmlAttribute
  val _roleGridCell: HtmlElements.XmlAttribute
  val _roleGroup: HtmlElements.XmlAttribute
  val _roleHeading: HtmlElements.XmlAttribute
  val _roleImg: HtmlElements.XmlAttribute
  val _roleLink: HtmlElements.XmlAttribute
  val _roleList: HtmlElements.XmlAttribute
  val _roleListBox: HtmlElements.XmlAttribute
  val _roleListItem: HtmlElements.XmlAttribute
  val _roleLog: HtmlElements.XmlAttribute
  val _roleMain: HtmlElements.XmlAttribute
  val _roleMarquee: HtmlElements.XmlAttribute
  val _roleMath: HtmlElements.XmlAttribute
  val _roleMenuBar: HtmlElements.XmlAttribute
  val _roleMenuItem: HtmlElements.XmlAttribute
  val _roleMenuItemCheckBox: HtmlElements.XmlAttribute
  val _roleMenuItemRadio: HtmlElements.XmlAttribute
  val _roleNavigation: HtmlElements.XmlAttribute
  val _roleNone: HtmlElements.XmlAttribute
  val _roleNote: HtmlElements.XmlAttribute
  val _roleOption: HtmlElements.XmlAttribute
  val _rolePresentation: HtmlElements.XmlAttribute
  val _roleProgressBar: HtmlElements.XmlAttribute
  val _roleRadio: HtmlElements.XmlAttribute
  val _roleRadioGroup: HtmlElements.XmlAttribute
  val _roleRegion: HtmlElements.XmlAttribute
  val _roleRow: HtmlElements.XmlAttribute
  val _roleRowGroup: HtmlElements.XmlAttribute
  val _roleRowHeader: HtmlElements.XmlAttribute
  val _roleScrollBar: HtmlElements.XmlAttribute
  val _roleSearch: HtmlElements.XmlAttribute
  val _roleSearchBox: HtmlElements.XmlAttribute
  val _roleSeparator: HtmlElements.XmlAttribute
  val _roleSlider: HtmlElements.XmlAttribute
  val _roleSpinButton: HtmlElements.XmlAttribute
  val _roleStatus: HtmlElements.XmlAttribute
  val _roleSwitch: HtmlElements.XmlAttribute
  val _roleTab: HtmlElements.XmlAttribute
  val _roleTabList: HtmlElements.XmlAttribute
  val _roleTabPanel: HtmlElements.XmlAttribute
  val _roleTable: HtmlElements.XmlAttribute
  val _roleTerm: HtmlElements.XmlAttribute
  val _roleTextBox: HtmlElements.XmlAttribute
  val _roleTimer: HtmlElements.XmlAttribute
  val _roleToolBar: HtmlElements.XmlAttribute
  val _roleToolTip: HtmlElements.XmlAttribute
  val _roleTree: HtmlElements.XmlAttribute
  val _roleTreeGrid: HtmlElements.XmlAttribute
  val _roleTreeItem: HtmlElements.XmlAttribute

```

### Giraffe.ViewEngine.RenderView

```fsharp
namespace Giraffe.ViewEngine
[<RequireQualifiedAccess>]
module RenderView =
  [<RequireQualifiedAccess>]
  module IntoStringBuilder =
    val htmlDocument: sb: System.Text.StringBuilder -> document: HtmlElements.XmlNode -> unit
    val htmlNode: (System.Text.StringBuilder -> HtmlElements.XmlNode -> unit)
    val htmlNodes: sb: System.Text.StringBuilder -> nodes: HtmlElements.XmlNode list -> unit
    val xmlNode: (System.Text.StringBuilder -> HtmlElements.XmlNode -> unit)
    val xmlNodes: sb: System.Text.StringBuilder -> nodes: HtmlElements.XmlNode list -> unit
  [<RequireQualifiedAccess>]
  module AsString =
    val htmlDocument: document: HtmlElements.XmlNode -> string
    val htmlNode: node: HtmlElements.XmlNode -> string
    val htmlNodes: nodes: HtmlElements.XmlNode list -> string
    val xmlNode: node: HtmlElements.XmlNode -> string
    val xmlNodes: nodes: HtmlElements.XmlNode list -> string
  [<RequireQualifiedAccess>]
  module AsBytes =
    val htmlDocument: document: HtmlElements.XmlNode -> byte array
    val htmlNode: node: HtmlElements.XmlNode -> byte array
    val htmlNodes: nodes: HtmlElements.XmlNode list -> byte array
    val xmlNode: node: HtmlElements.XmlNode -> byte array
    val xmlNodes: nodes: HtmlElements.XmlNode list -> byte array

```

### Giraffe.ViewEngine.StringBuilderPool

```fsharp
namespace Giraffe.ViewEngine
type StringBuilderPool =
  static member IsEnabled: bool with get, set
```

### Giraffe.ViewEngine.Htmx.Layouts

```fsharp
namespace Giraffe.ViewEngine.Htmx
/// Module for creating HTML layouts optimized for HTMX applications.
/// Provides type-safe layout builders with HTMX script integration and configuration options.
module Layouts =
  type HtmxVersion =
    | V2_0_0
    | V2_0_1
    | V2_0_2
    | V2_0_3
    | V2_0_4
    | V2_0_5
    | V2_0_6
    | Custom of string
    override ToString: unit -> string
  type HtmxLayoutOptions =
    {
      Title: string option
      Scripts: Giraffe.ViewEngine.HtmlElements.XmlNode list
      Styles: string list
      BodyAttributes: Giraffe.ViewEngine.HtmlElements.XmlAttribute list
      HeadExtras: Giraffe.ViewEngine.HtmlElements.XmlNode list
      Version: HtmxVersion
    }
    /// Default layout options with HTMX 2.0.6 and minimal configuration
    static member Default: HtmxLayoutOptions
  type HtmxLayoutBuilder =
    new: unit -> HtmxLayoutBuilder
    /// Builds the final layout function from the configured options.
    /// Creates a complete HTML document with HTMX integration and all specified options.
    /// state: Configured layout options
    /// Returns: Function that takes content and returns complete HTML document
    member Run: state: HtmxLayoutOptions -> (Giraffe.ViewEngine.HtmlElements.XmlNode list -> Giraffe.ViewEngine.HtmlElements.XmlNode)
    /// Sets HTML attributes for the body element
    /// state: Current layout options
    /// attrs: List of HTML attributes to apply to body
    /// Returns: Updated layout options with body attributes set
    [<CustomOperation ("bodyAttr")>]
    member WithBodyAttributes: state: HtmxLayoutOptions * attrs: Giraffe.ViewEngine.HtmlElements.XmlAttribute list -> HtmxLayoutOptions
    /// Adds additional elements to the HTML head section
    /// state: Current layout options
    /// head: List of elements to add to head
    /// Returns: Updated layout options with head extras added
    [<CustomOperation ("head")>]
    member WithHeadExtras: state: HtmxLayoutOptions * head: Giraffe.ViewEngine.HtmlElements.XmlNode list -> HtmxLayoutOptions
    /// Adds JavaScript scripts to the layout
    /// state: Current layout options
    /// scripts: List of script elements to add
    /// Returns: Updated layout options with scripts added
    [<CustomOperation ("scripts")>]
    member WithScripts: state: HtmxLayoutOptions * scripts: Giraffe.ViewEngine.HtmlElements.XmlNode list -> HtmxLayoutOptions
    /// Adds CSS stylesheets to the layout
    /// state: Current layout options
    /// styleUrls: List of CSS URLs or inline styles to add
    /// Returns: Updated layout options with styles added
    [<CustomOperation ("styles")>]
    member WithStyles: state: HtmxLayoutOptions * styleUrls: string list -> HtmxLayoutOptions
    /// Sets the page title for the HTML document
    /// state: Current layout options
    /// title: Page title to set
    /// Returns: Updated layout options with title set
    [<CustomOperation ("title")>]
    member WithTitle: state: HtmxLayoutOptions * title: string -> HtmxLayoutOptions
    /// Sets the HTMX library version to include
    /// state: Current layout options
    /// version: HTMX version to use
    /// Returns: Updated layout options with version set
    [<CustomOperation ("version")>]
    member WithVersion: state: HtmxLayoutOptions * version: HtmxVersion -> HtmxLayoutOptions
    member Yield: 'a -> HtmxLayoutOptions
    member Zero: unit -> HtmxLayoutOptions
  new: unit -> HtmxLayoutBuilder
  /// Default layout options with HTMX 2.0.6 and minimal configuration
  static member Default: HtmxLayoutOptions
  /// Builds the final layout function from the configured options.
  /// Creates a complete HTML document with HTMX integration and all specified options.
  /// state: Configured layout options
  /// Returns: Function that takes content and returns complete HTML document
  member Run: state: HtmxLayoutOptions -> (Giraffe.ViewEngine.HtmlElements.XmlNode list -> Giraffe.ViewEngine.HtmlElements.XmlNode)
  override ToString: unit -> string
  /// Sets HTML attributes for the body element
  /// state: Current layout options
  /// attrs: List of HTML attributes to apply to body
  /// Returns: Updated layout options with body attributes set
  [<CustomOperation ("bodyAttr")>]
  member WithBodyAttributes: state: HtmxLayoutOptions * attrs: Giraffe.ViewEngine.HtmlElements.XmlAttribute list -> HtmxLayoutOptions
  /// Adds additional elements to the HTML head section
  /// state: Current layout options
  /// head: List of elements to add to head
  /// Returns: Updated layout options with head extras added
  [<CustomOperation ("head")>]
  member WithHeadExtras: state: HtmxLayoutOptions * head: Giraffe.ViewEngine.HtmlElements.XmlNode list -> HtmxLayoutOptions
  /// Adds JavaScript scripts to the layout
  /// state: Current layout options
  /// scripts: List of script elements to add
  /// Returns: Updated layout options with scripts added
  [<CustomOperation ("scripts")>]
  member WithScripts: state: HtmxLayoutOptions * scripts: Giraffe.ViewEngine.HtmlElements.XmlNode list -> HtmxLayoutOptions
  /// Adds CSS stylesheets to the layout
  /// state: Current layout options
  /// styleUrls: List of CSS URLs or inline styles to add
  /// Returns: Updated layout options with styles added
  [<CustomOperation ("styles")>]
  member WithStyles: state: HtmxLayoutOptions * styleUrls: string list -> HtmxLayoutOptions
  /// Sets the page title for the HTML document
  /// state: Current layout options
  /// title: Page title to set
  /// Returns: Updated layout options with title set
  [<CustomOperation ("title")>]
  member WithTitle: state: HtmxLayoutOptions * title: string -> HtmxLayoutOptions
  /// Sets the HTMX library version to include
  /// state: Current layout options
  /// version: HTMX version to use
  /// Returns: Updated layout options with version set
  [<CustomOperation ("version")>]
  member WithVersion: state: HtmxLayoutOptions * version: HtmxVersion -> HtmxLayoutOptions
  member Yield: 'a -> HtmxLayoutOptions
  member Zero: unit -> HtmxLayoutOptions
  /// Global instance of HtmxLayoutBuilder for creating HTMX-enabled HTML layouts.
  /// Use this builder with computation expression syntax to configure layout options.
  /// Example:
  /// let myLayout = htmxLayout {
  ///     title "My HTMX App"
  ///     version V2_0_6
  ///     styles ["https://cdn.jsdelivr.net/npm/bootstrap@5.1.3/dist/css/bootstrap.min.css"]
  /// }
  val hxLayout: HtmxLayoutBuilder

```

### Giraffe.ViewEngine.Htmx.Handlers

```fsharp
namespace Giraffe.ViewEngine.Htmx
/// Auto-opened module providing HTTP handlers optimized for HTMX applications.
/// Includes handlers that automatically adapt response based on whether request is from HTMX or full page load.
[<AutoOpen>]
module Handlers =
  /// Creates an HTTP handler that adapts its response based on HTMX request context.
  /// For HTMX requests, returns only the content fragment.
  /// For full page requests, wraps content in the provided layout.
  /// layout: Layout function that wraps content in full HTML document
  /// content: Function that generates the content to display
  /// Returns: HTTP handler that adapts response based on request type
  /// Example:
  /// let handler = htmx myLayout (fun () ->
  ///     div [] [str "This content adapts to HTMX vs full page requests"]
  /// )
  val htmx: layout: (Giraffe.ViewEngine.HtmlElements.XmlNode list -> Giraffe.ViewEngine.HtmlElements.XmlNode) -> content: (unit -> Giraffe.ViewEngine.HtmlElements.XmlNode) -> next: Giraffe.Core.HttpFunc -> ctx: Microsoft.AspNetCore.Http.HttpContext -> Giraffe.Core.HttpFuncResult

```

### Giraffe.ViewEngine.Htmx.Attributes

```fsharp
namespace Giraffe.ViewEngine.Htmx
[<AutoOpen>]
module Attributes =
  type HtmxTrigger =
    | Click
    | Submit
    | Change
    | KeyUp
    | KeyDown
    | MouseOver
    | MouseOut
    | Load
    | Custom of string
    | KeyboardFilter of HtmxTrigger * string
    | Once of HtmxTrigger
    | Delay of HtmxTrigger * int
    | Throttle of HtmxTrigger * int
    | From of HtmxTrigger * string
  type HtmxSwap =
    | InnerHTML
    | OuterHTML
    | BeforeBegin
    | AfterBegin
    | BeforeEnd
    | AfterEnd
    | Delete
    | NoSwap
    | Custom of string
    | WithModifiers of HtmxSwap * HtmxSwapModifier list
  type HtmxSwapModifier =
    | Transition of bool
    | Swap of int
    | Settle of int
    | IgnoreTitle of bool
    | Scroll of string
    | Show of string
  module HtmxTrigger =
    /// Basic change event trigger
    val change: HtmxTrigger
    /// Basic click trigger
    val click: HtmxTrigger
    /// Custom trigger with arbitrary event name
    val custom: s: string -> HtmxTrigger
    /// Adds delay to trigger
    /// ms: Delay in milliseconds
    /// trigger: Base trigger to add delay to
    /// Returns: Trigger with delay applied
    val delay: ms: int -> trigger: HtmxTrigger -> HtmxTrigger
    /// Makes trigger listen from different element
    /// selector: CSS selector for element to listen on
    /// trigger: Base trigger to modify
    /// Returns: Trigger that listens from specified element
    val from: selector: string -> trigger: HtmxTrigger -> HtmxTrigger
    /// Basic key down trigger
    val keyDown: HtmxTrigger
    /// Basic key up trigger
    val keyUp: HtmxTrigger
    /// Basic load event trigger
    val load: HtmxTrigger
    /// Basic mouse out trigger
    val mouseOut: HtmxTrigger
    /// Basic mouse over trigger
    val mouseOver: HtmxTrigger
    /// Makes trigger fire only once
    /// trigger: Base trigger to modify
    /// Returns: Trigger that fires only once
    val once: trigger: HtmxTrigger -> HtmxTrigger
    /// Basic form submission trigger
    val submit: HtmxTrigger
    /// Adds throttling to trigger
    /// ms: Throttle interval in milliseconds
    /// trigger: Base trigger to throttle
    /// Returns: Trigger with throttling applied
    val throttle: ms: int -> trigger: HtmxTrigger -> HtmxTrigger
    /// Adds keyboard filter to trigger (e.g., specific key)
    /// key: Key to filter on (e.g., "Enter", "Escape")
    /// trigger: Base trigger to add filter to
    /// Returns: Trigger with keyboard filter applied
    val withKey: key: string -> trigger: HtmxTrigger -> HtmxTrigger
    /// Adds keyboard filter to trigger using key code
    /// code: Key code to filter on
    /// trigger: Base trigger to add filter to
    /// Returns: Trigger with key code filter applied
    val withKeyCode: code: int -> trigger: HtmxTrigger -> HtmxTrigger
  module HtmxSwap =
    /// Insert as first child of target
    val afterBegin: HtmxSwap
    /// Insert after target element
    val afterEnd: HtmxSwap
    /// Insert before target element
    val beforeBegin: HtmxSwap
    /// Insert as last child of target
    val beforeEnd: HtmxSwap
    /// Custom swap strategy with arbitrary specification
    val custom: s: string -> HtmxSwap
    /// Delete the target element
    val delete: HtmxSwap
    /// Replace inner HTML of target
    val innerHTML: HtmxSwap
    /// Do not swap any content
    val none: HtmxSwap
    /// Replace entire target element
    val outerHTML: HtmxSwap
    /// Applies multiple modifiers to swap strategy
    /// modifiers: List of swap modifiers to apply
    /// swap: Base swap strategy to modify
    /// Returns: Swap strategy with all modifiers applied
    val withModifiers: modifiers: HtmxSwapModifier list -> swap: HtmxSwap -> HtmxSwap
    /// Configures scrolling behavior after swap
    /// selector: CSS selector, "top", "bottom", or scroll target
    /// swap: Base swap strategy to add scrolling to
    /// Returns: Swap strategy with scroll behavior configured
    val withScroll: selector: string -> swap: HtmxSwap -> HtmxSwap
    /// Adds delay before settling content after swap
    /// ms: Settle delay in milliseconds
    /// swap: Base swap strategy to add settle delay to
    /// Returns: Swap strategy with settle delay applied
    val withSettleDelay: ms: int -> swap: HtmxSwap -> HtmxSwap
    /// Configures showing behavior after swap
    /// selector: CSS selector, "top", "bottom", or show target
    /// swap: Base swap strategy to add show behavior to
    /// Returns: Swap strategy with show behavior configured
    val withShow: selector: string -> swap: HtmxSwap -> HtmxSwap
    /// Adds delay before performing swap
    /// ms: Delay in milliseconds
    /// swap: Base swap strategy to add delay to
    /// Returns: Swap strategy with swap delay applied
    val withSwapDelay: ms: int -> swap: HtmxSwap -> HtmxSwap
    /// Enables CSS transitions during swap
    /// swap: Base swap strategy to add transition to
    /// Returns: Swap strategy with transitions enabled
    val withTransition: swap: HtmxSwap -> HtmxSwap
  /// Creates an hx-boost attribute to enable progressive enhancement
  /// boost: Whether to enable boosting for this element
  /// Returns: An HTML attribute for hx-boost
  val _hxBoost: boost: bool -> Giraffe.ViewEngine.HtmlElements.XmlAttribute
  /// Creates an hx-boost attribute set to true for progressive enhancement
  /// Returns: An HTML attribute for hx-boost="true"
  val _hxBoostTrue: Giraffe.ViewEngine.HtmlElements.XmlAttribute
  /// Creates an hx-confirm attribute to show confirmation dialog
  /// confirm: Confirmation message to display
  /// Returns: An HTML attribute for hx-confirm
  val _hxConfirm: confirm: string -> Giraffe.ViewEngine.HtmlElements.XmlAttribute
  /// Creates an hx-delete attribute for HTTP DELETE requests
  /// url: The URL to send the DELETE request to
  /// Returns: An HTML attribute for hx-delete
  val _hxDelete: url: string -> Giraffe.ViewEngine.HtmlElements.XmlAttribute
  /// Creates an hx-disable attribute to disable HTMX processing
  /// Returns: An HTML attribute for hx-disable
  val _hxDisable: Giraffe.ViewEngine.HtmlElements.XmlAttribute
  /// Creates an hx-disinherit attribute to prevent inheritance of certain attributes
  /// disinherit: Space-separated list of attributes to not inherit
  /// Returns: An HTML attribute for hx-disinherit
  val _hxDisinherit: disinherit: string -> Giraffe.ViewEngine.HtmlElements.XmlAttribute
  /// Creates an hx-encoding attribute to specify request encoding
  /// encoding: Encoding type (e.g., "multipart/form-data")
  /// Returns: An HTML attribute for hx-encoding
  val _hxEncoding: encoding: string -> Giraffe.ViewEngine.HtmlElements.XmlAttribute
  /// Creates an hx-ext attribute to enable HTMX extensions
  /// ext: Extension name or comma-separated list of extensions
  /// Returns: An HTML attribute for hx-ext
  val _hxExt: ext: string -> Giraffe.ViewEngine.HtmlElements.XmlAttribute
  /// Creates an hx-get attribute for HTTP GET requests
  /// url: The URL to send the GET request to
  /// Returns: An HTML attribute for hx-get
  val _hxGet: url: string -> Giraffe.ViewEngine.HtmlElements.XmlAttribute
  /// Creates an hx-headers attribute for custom request headers
  /// headers: JSON object string defining headers to add
  /// Returns: An HTML attribute for hx-headers
  val _hxHeaders: headers: string -> Giraffe.ViewEngine.HtmlElements.XmlAttribute
  /// Creates an hx-history attribute to control history behavior
  /// history: Whether to enable history support
  /// Returns: An HTML attribute for hx-history
  val _hxHistory: history: bool -> Giraffe.ViewEngine.HtmlElements.XmlAttribute
  /// Creates an hx-history attribute set to true to enable history support
  /// Returns: An HTML attribute for hx-history="true"
  val _hxHistoryTrue: Giraffe.ViewEngine.HtmlElements.XmlAttribute
  /// Creates an hx-include attribute to include additional elements in request
  /// include_: CSS selector for elements to include in request
  /// Returns: An HTML attribute for hx-include
  val _hxInclude: include_: string -> Giraffe.ViewEngine.HtmlElements.XmlAttribute
  /// Creates an hx-indicator attribute to specify loading indicator
  /// indicator: CSS selector for the loading indicator element
  /// Returns: An HTML attribute for hx-indicator
  val _hxIndicator: indicator: string -> Giraffe.ViewEngine.HtmlElements.XmlAttribute
  /// Creates an hx-on attribute for inline event handling
  /// event: The event name (e.g., "click", "htmx:afterRequest")
  /// code: JavaScript code to execute
  /// Returns: An HTML attribute for hx-on:{event}
  val _hxOn: event: string * code: string -> Giraffe.ViewEngine.HtmlElements.XmlAttribute
  /// Creates an hx-oob attribute for out-of-band swaps
  /// Returns: An HTML attribute for hx-oob
  val _hxOob: Giraffe.ViewEngine.HtmlElements.XmlAttribute
  /// Creates an hx-oob attribute set to true for out-of-band swapping
  /// Returns: An HTML attribute for hx-oob="true"
  val _hxOobTrue: Giraffe.ViewEngine.HtmlElements.XmlAttribute
  /// Creates an hx-params attribute to filter parameters sent in request
  /// params_: Parameter filter specification ("*", "none", or comma-separated list)
  /// Returns: An HTML attribute for hx-params
  val _hxParams: params_: string -> Giraffe.ViewEngine.HtmlElements.XmlAttribute
  /// Creates an hx-patch attribute for HTTP PATCH requests
  /// url: The URL to send the PATCH request to
  /// Returns: An HTML attribute for hx-patch
  val _hxPatch: url: string -> Giraffe.ViewEngine.HtmlElements.XmlAttribute
  /// Creates an hx-post attribute for HTTP POST requests
  /// url: The URL to send the POST request to
  /// Returns: An HTML attribute for hx-post
  val _hxPost: url: string -> Giraffe.ViewEngine.HtmlElements.XmlAttribute
  /// Creates an hx-preserve attribute to preserve elements during swaps
  /// Returns: An HTML attribute for hx-preserve
  val _hxPreserve: Giraffe.ViewEngine.HtmlElements.XmlAttribute
  /// Creates an hx-preserve attribute set to true to preserve element during swaps
  /// Returns: An HTML attribute for hx-preserve="true"
  val _hxPreserveTrue: Giraffe.ViewEngine.HtmlElements.XmlAttribute
  /// Creates an hx-push-url attribute to update browser URL
  /// pushUrl: URL to push to browser history, or "true"/"false"
  /// Returns: An HTML attribute for hx-push-url
  val _hxPushUrl: pushUrl: string -> Giraffe.ViewEngine.HtmlElements.XmlAttribute
  /// Creates an hx-put attribute for HTTP PUT requests
  /// url: The URL to send the PUT request to
  /// Returns: An HTML attribute for hx-put
  val _hxPut: url: string -> Giraffe.ViewEngine.HtmlElements.XmlAttribute
  /// Creates an hx-replace-url attribute to replace browser URL without history entry
  /// url: URL to replace in browser location, or "true"/"false"
  /// Returns: An HTML attribute for hx-replace-url
  val _hxReplaceUrl: url: string -> Giraffe.ViewEngine.HtmlElements.XmlAttribute
  /// Creates an hx-request attribute for request configuration
  /// request: JSON object string configuring the request
  /// Returns: An HTML attribute for hx-request
  val _hxRequest: request: string -> Giraffe.ViewEngine.HtmlElements.XmlAttribute
  /// Creates an hx-select attribute to select specific content from response
  /// select: CSS selector for content to extract from response
  /// Returns: An HTML attribute for hx-select
  val _hxSelect: select: string -> Giraffe.ViewEngine.HtmlElements.XmlAttribute
  /// Creates an hx-select-oob attribute for out-of-band content selection
  /// selectOob: CSS selector for out-of-band content
  /// Returns: An HTML attribute for hx-select-oob
  val _hxSelectOob: selectOob: string -> Giraffe.ViewEngine.HtmlElements.XmlAttribute
  /// Creates an hx-sse attribute for Server-Sent Events
  /// sse: SSE configuration specification
  /// Returns: An HTML attribute for hx-sse
  val _hxSse: sse: string -> Giraffe.ViewEngine.HtmlElements.XmlAttribute
  /// Creates an hx-swap attribute specifying how to swap response content
  /// swap: The swap strategy specification string
  /// Returns: An HTML attribute for hx-swap
  val _hxSwap: swap: string -> Giraffe.ViewEngine.HtmlElements.XmlAttribute
  /// Creates an hx-swap-oob attribute for out-of-band content swapping
  /// value: OOB swap specification (e.g., "true", CSS selector)
  /// Returns: An HTML attribute for hx-swap-oob
  val _hxSwapOob: value: string -> Giraffe.ViewEngine.HtmlElements.XmlAttribute
  /// Creates an hx-swap attribute using type-safe HtmxSwap union
  /// swap: Strongly-typed swap specification
  /// Returns: An HTML attribute for hx-swap with type-safe value
  val _hxSwapTyped: swap: HtmxSwap -> Giraffe.ViewEngine.HtmlElements.XmlAttribute
  /// Creates an hx-sync attribute to synchronize requests
  /// sync: Synchronization strategy specification
  /// Returns: An HTML attribute for hx-sync
  val _hxSync: sync: string -> Giraffe.ViewEngine.HtmlElements.XmlAttribute
  /// Creates an hx-target attribute specifying where to place response content
  /// target: CSS selector for the target element
  /// Returns: An HTML attribute for hx-target
  val _hxTarget: target: string -> Giraffe.ViewEngine.HtmlElements.XmlAttribute
  /// Creates an hx-trigger attribute with custom trigger specification
  /// trigger: The trigger event specification string
  /// Returns: An HTML attribute for hx-trigger
  val _hxTrigger: trigger: string -> Giraffe.ViewEngine.HtmlElements.XmlAttribute
  /// Creates an hx-trigger attribute using type-safe HtmxTrigger union
  /// trigger: Strongly-typed trigger specification
  /// Returns: An HTML attribute for hx-trigger with type-safe value
  val _hxTriggerTyped: trigger: HtmxTrigger -> Giraffe.ViewEngine.HtmlElements.XmlAttribute
  /// Creates an hx-vals attribute for additional values to submit
  /// vals: JSON string or JavaScript object for additional values
  /// Returns: An HTML attribute for hx-vals
  val _hxVals: vals: string -> Giraffe.ViewEngine.HtmlElements.XmlAttribute
  /// Creates an hx-ws attribute for WebSocket connections
  /// ws: WebSocket configuration specification
  /// Returns: An HTML attribute for hx-ws
  val _hxWs: ws: string -> Giraffe.ViewEngine.HtmlElements.XmlAttribute
  /// Converts an HtmxSwap union case to its string representation for use in HTML attributes.
  /// Handles swap strategies and their modifiers for precise DOM manipulation control.
  /// swap: The HtmxSwap to convert
  /// Returns: String representation suitable for hx-swap attribute
  val swapToString: _arg1: HtmxSwap -> string
  /// Converts an HtmxTrigger union case to its string representation for use in HTML attributes.
  /// Handles complex trigger compositions including filters, delays, and modifiers.
  /// trigger: The HtmxTrigger to convert
  /// Returns: String representation suitable for hx-trigger attribute
  val triggerToString: _arg1: HtmxTrigger -> string

```

### Giraffe.ViewEngine.Htmx.HttpContextExtensions

```fsharp
namespace Giraffe.ViewEngine.Htmx
/// Auto-opened module providing HttpContext extension methods for HTMX request introspection.
/// These extensions allow server-side code to access HTMX-specific request headers and context.
[<AutoOpen>]
module HttpContextExtensions =
  type HttpContextHtmxExtensions =
    /// Gets the current URL from the client-side perspective.
    /// This is the URL that was in the browser address bar when the HTMX request was made.
    /// ctx: HttpContext to examine
    /// Returns: Some current URL if header present, None otherwise
    static member HtmxCurrentUrl: ctx: Microsoft.AspNetCore.Http.HttpContext -> string option
    /// Gets the user's response to an HTMX prompt dialog.
    /// This is only present when hx-prompt is used and the user enters a value.
    /// ctx: HttpContext to examine
    /// Returns: Some prompt response if header present, None otherwise
    static member HtmxPrompt: ctx: Microsoft.AspNetCore.Http.HttpContext -> string option
    /// Gets the HTMX target element ID that will receive the response content.
    /// This corresponds to the hx-target attribute or the triggering element itself.
    /// ctx: HttpContext to examine
    /// Returns: Some target ID if header present, None otherwise
    static member HtmxTarget: ctx: Microsoft.AspNetCore.Http.HttpContext -> string option
    /// Gets the HTMX trigger element ID that initiated the request.
    /// This is the ID of the element that triggered the HTMX request.
    /// ctx: HttpContext to examine
    /// Returns: Some trigger element ID if header present, None otherwise
    static member HtmxTrigger: ctx: Microsoft.AspNetCore.Http.HttpContext -> string option
    /// Gets the HTMX trigger name (name attribute) of the element that initiated the request.
    /// Useful for form elements where you need to know which specific input triggered the request.
    /// ctx: HttpContext to examine
    /// Returns: Some trigger name if header present, None otherwise
    static member HtmxTriggerName: ctx: Microsoft.AspNetCore.Http.HttpContext -> string option
    /// Checks if the current request is an HTMX request by looking for the HX-Request header.
    /// This is the primary method to determine if a request came from HTMX vs a full page load.
    /// ctx: HttpContext to examine
    /// Returns: True if request came from HTMX, false otherwise
    static member IsHtmxRequest: ctx: Microsoft.AspNetCore.Http.HttpContext -> bool
    /// Sets an HTMX-specific response header to control client-side behavior.
    /// This is a low-level method for setting any HTMX response header.
    /// ctx: HttpContext to modify
    /// headerName: Name of the HTMX header (e.g., "HX-Redirect")
    /// value: Value for the header
    /// Returns: The modified HttpContext for chaining
    static member SetHtmxHeader: ctx: Microsoft.AspNetCore.Http.HttpContext * headerName: string * value: string -> Microsoft.AspNetCore.Http.HttpContext
    /// Sets the HX-Push-Url header to update the browser URL without a full page load.
    /// This updates the address bar and browser history.
    /// ctx: HttpContext to modify
    /// url: URL to push to browser history
    /// Returns: The modified HttpContext for chaining
    static member SetHtmxPushUrl: ctx: Microsoft.AspNetCore.Http.HttpContext * url: string -> Microsoft.AspNetCore.Http.HttpContext
    /// Sets the HX-Redirect header to trigger a client-side redirect.
    /// The browser will navigate to the specified URL, abandoning the current page.
    /// ctx: HttpContext to modify
    /// url: URL to redirect to
    /// Returns: The modified HttpContext for chaining
    static member SetHtmxRedirect: ctx: Microsoft.AspNetCore.Http.HttpContext * url: string -> Microsoft.AspNetCore.Http.HttpContext
    /// Sets the HX-Refresh header to trigger a full page refresh.
    /// The browser will reload the current page completely.
    /// ctx: HttpContext to modify
    /// Returns: The modified HttpContext for chaining
    static member SetHtmxRefresh: ctx: Microsoft.AspNetCore.Http.HttpContext -> Microsoft.AspNetCore.Http.HttpContext
    /// Sets the HX-Replace-Url header to replace the current URL in browser history.
    /// This updates the address bar without adding a new history entry.
    /// ctx: HttpContext to modify
    /// url: URL to replace in browser history
    /// Returns: The modified HttpContext for chaining
    static member SetHtmxReplaceUrl: ctx: Microsoft.AspNetCore.Http.HttpContext * url: string -> Microsoft.AspNetCore.Http.HttpContext
    /// Sets the HX-Trigger header to fire custom client-side events.
    /// This allows server responses to trigger JavaScript events on the client.
    /// ctx: HttpContext to modify
    /// eventName: Name of the event to trigger
    /// Returns: The modified HttpContext for chaining
    static member SetHtmxTrigger: ctx: Microsoft.AspNetCore.Http.HttpContext * eventName: string -> Microsoft.AspNetCore.Http.HttpContext
    /// Sets the HX-Trigger header with event data in JSON format.
    /// This allows triggering client-side events with additional payload data.
    /// ctx: HttpContext to modify
    /// eventData: JSON string containing event name and data
    /// Returns: The modified HttpContext for chaining
    static member SetHtmxTriggerWithData: ctx: Microsoft.AspNetCore.Http.HttpContext * eventData: string -> Microsoft.AspNetCore.Http.HttpContext
  /// Gets the current URL from the client-side perspective.
  /// This is the URL that was in the browser address bar when the HTMX request was made.
  /// ctx: HttpContext to examine
  /// Returns: Some current URL if header present, None otherwise
  static member HtmxCurrentUrl: ctx: Microsoft.AspNetCore.Http.HttpContext -> string option
  /// Gets the user's response to an HTMX prompt dialog.
  /// This is only present when hx-prompt is used and the user enters a value.
  /// ctx: HttpContext to examine
  /// Returns: Some prompt response if header present, None otherwise
  static member HtmxPrompt: ctx: Microsoft.AspNetCore.Http.HttpContext -> string option
  /// Gets the HTMX target element ID that will receive the response content.
  /// This corresponds to the hx-target attribute or the triggering element itself.
  /// ctx: HttpContext to examine
  /// Returns: Some target ID if header present, None otherwise
  static member HtmxTarget: ctx: Microsoft.AspNetCore.Http.HttpContext -> string option
  /// Gets the HTMX trigger element ID that initiated the request.
  /// This is the ID of the element that triggered the HTMX request.
  /// ctx: HttpContext to examine
  /// Returns: Some trigger element ID if header present, None otherwise
  static member HtmxTrigger: ctx: Microsoft.AspNetCore.Http.HttpContext -> string option
  /// Gets the HTMX trigger name (name attribute) of the element that initiated the request.
  /// Useful for form elements where you need to know which specific input triggered the request.
  /// ctx: HttpContext to examine
  /// Returns: Some trigger name if header present, None otherwise
  static member HtmxTriggerName: ctx: Microsoft.AspNetCore.Http.HttpContext -> string option
  /// Checks if the current request is an HTMX request by looking for the HX-Request header.
  /// This is the primary method to determine if a request came from HTMX vs a full page load.
  /// ctx: HttpContext to examine
  /// Returns: True if request came from HTMX, false otherwise
  static member IsHtmxRequest: ctx: Microsoft.AspNetCore.Http.HttpContext -> bool
  /// Sets an HTMX-specific response header to control client-side behavior.
  /// This is a low-level method for setting any HTMX response header.
  /// ctx: HttpContext to modify
  /// headerName: Name of the HTMX header (e.g., "HX-Redirect")
  /// value: Value for the header
  /// Returns: The modified HttpContext for chaining
  static member SetHtmxHeader: ctx: Microsoft.AspNetCore.Http.HttpContext * headerName: string * value: string -> Microsoft.AspNetCore.Http.HttpContext
  /// Sets the HX-Push-Url header to update the browser URL without a full page load.
  /// This updates the address bar and browser history.
  /// ctx: HttpContext to modify
  /// url: URL to push to browser history
  /// Returns: The modified HttpContext for chaining
  static member SetHtmxPushUrl: ctx: Microsoft.AspNetCore.Http.HttpContext * url: string -> Microsoft.AspNetCore.Http.HttpContext
  /// Sets the HX-Redirect header to trigger a client-side redirect.
  /// The browser will navigate to the specified URL, abandoning the current page.
  /// ctx: HttpContext to modify
  /// url: URL to redirect to
  /// Returns: The modified HttpContext for chaining
  static member SetHtmxRedirect: ctx: Microsoft.AspNetCore.Http.HttpContext * url: string -> Microsoft.AspNetCore.Http.HttpContext
  /// Sets the HX-Refresh header to trigger a full page refresh.
  /// The browser will reload the current page completely.
  /// ctx: HttpContext to modify
  /// Returns: The modified HttpContext for chaining
  static member SetHtmxRefresh: ctx: Microsoft.AspNetCore.Http.HttpContext -> Microsoft.AspNetCore.Http.HttpContext
  /// Sets the HX-Replace-Url header to replace the current URL in browser history.
  /// This updates the address bar without adding a new history entry.
  /// ctx: HttpContext to modify
  /// url: URL to replace in browser history
  /// Returns: The modified HttpContext for chaining
  static member SetHtmxReplaceUrl: ctx: Microsoft.AspNetCore.Http.HttpContext * url: string -> Microsoft.AspNetCore.Http.HttpContext
  /// Sets the HX-Trigger header to fire custom client-side events.
  /// This allows server responses to trigger JavaScript events on the client.
  /// ctx: HttpContext to modify
  /// eventName: Name of the event to trigger
  /// Returns: The modified HttpContext for chaining
  static member SetHtmxTrigger: ctx: Microsoft.AspNetCore.Http.HttpContext * eventName: string -> Microsoft.AspNetCore.Http.HttpContext
  /// Sets the HX-Trigger header with event data in JSON format.
  /// This allows triggering client-side events with additional payload data.
  /// ctx: HttpContext to modify
  /// eventData: JSON string containing event name and data
  /// Returns: The modified HttpContext for chaining
  static member SetHtmxTriggerWithData: ctx: Microsoft.AspNetCore.Http.HttpContext * eventData: string -> Microsoft.AspNetCore.Http.HttpContext

```
