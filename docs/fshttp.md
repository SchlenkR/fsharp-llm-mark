# FsHttp 15.0.3

Source: https://github.com/fsprojects/FsHttp at 8be6fdaf05d84a67d92d07abc0f6440b0cca300e. License: Apache License 2.0, Ronald Schlenker and contributors.

## Guide

# Overview

```fsharp
open FsHttp
```

## Installing

```fsharp
// Reference the 'FsHttp' package from NuGet in your script or project
#r "nuget: FsHttp"

open FsHttp
```

## Performing a GET request:

```fsharp
http {
    GET "https://mysite"
    AcceptLanguage "en-US"
}
|> Request.send
```

The request is sent synchronously in the example above. See (TODO: `async` / `task`) section to see how requests and responses can be processed using `async` or `task` abstractions.

> **For production use, it is recommended using `async` or `task` based functions!**

## Performing a POST request with JSON object content:

```fsharp
http {
    POST "https://mysite"

    body
    jsonSerialize
        {|
            name = "morpheus"
            job = "leader"
        |}
}
|> Request.send
```

There are more ways of how requests definition can look: See (here)TODO for an explanation of how to multipart, form data, file upload, streaming, and more.

## Process response content as JSON:

```fsharp
// Assume this returns: { "name": "Paul"; "age": 54 }
let name,age =
    http {
        GET "https://mysite"
        AcceptLanguage "en-US"
    }
    |> Request.send
    |> Response.toJson
    |> fun json -> json?name.GetString(), json?age.GetInt32()
```

Use the `?` operator to access JSON properties. The `GetString()`, `GetInt32()` and similar methods are used to convert the JSON values to the desired type. They are defined as extension methods in `System.Text.Json.JsonElement`.

**FSharp.Data and Newtonsoft.Json**

Per default, `System.Text.Json` is used as backend for dealing with JSON responses. If prefer `FSharp.Data` or `Newtonsoft.Json`, you can use the extension packages (see here(TODO)).

## Configuration

```fsharp
// A configuration per request
http {
    GET "https://mysite"
    AcceptLanguage "en-US"

    // This can be placed anywhere in the request definition.
    config_timeoutInSeconds 10.0
}
|> Request.send
```

There are many ways of configuring a request - from simple config values like above, to changing or replacing the underlying `System.Net.Http.HttpClient` and `System.Net.Http.HttpRequestMessage` (have a look here()TODO).

It is also possible to set configuration values globally:

```fsharp
GlobalConfig.defaults
|> Config.timeoutInSeconds 11.1
|> GlobalConfig.set
```

# URLs and Query Params

```fsharp
open FsHttp
```

## URLs (Line Breaks and Comments):

You can split URL query parameters or comment lines out by using F# line-comment syntax. Line breaks and trailing or leading spaces will be removed:

```fsharp
http {
    GET "https://mysite
            ?page=2
            //&skip=5
            &name=Hans"
}
|> Request.send
```

## Query Parameters

It's also possible to specify query params in a list:

```fsharp
http {
    GET "https://mysite"
    query [
        "page", "2"
        "name", "Hans"
    ]
}
|> Request.send
```

**Please note:** Using F# version 5 or lower, an upcast of the parameter values is needed!

# Request Headers

```fsharp
open FsHttp
```

## Specifying Standard and Custom Headers

* The standard headers can be specified using the corresponding custom operation names.
    * Example: `AuthorizationBearer` (a shortcur for the "Authorization" header with the "Bearer" scheme)
    * Example: `Accept`
    * Example: `UserAgent`
* Custom headers can be specified using the `header` function.
    * Example: `header "X-GitHub-Api-Version" "2022-11-28"`

Here's an example that fetches the issues of the vide-collabo/vide repository on GitHub:

```fsharp
http {
    GET "https://api.github.com/repos/vide-collabo/vide/issues"

    AuthorizationBearer "**************"
    Accept "application/vnd.github.v3+json"
    UserAgent "FsHttp"
    header "X-GitHub-Api-Version" "2022-11-28"
}
|> Request.send
```

# POST Form Data

```fsharp
open FsHttp
```

## Sending URL-Encoded Form

```fsharp
http {
    POST "https://mysite"
    body
    formUrlEncoded [
        "key_1", "Data 1"
        "key_2", "Data 2"
    ]
}
|> Request.send
```

# Multipart and File Upload

```fsharp
open FsHttp
```

## Sending Multipart Form-Data

**Performing a POST multipart request / uploading a file:**

```fsharp
http {
    POST "https://mysite"

    // use "multipart" keyword (instead of 'body') to start specifying parts
    multipart
    textPart "the-actual-value_1" "the-part-name_1"
    textPart "the-actual-value_2" "the-part-name_2"
    filePart "super.txt" "F# rocks!"
}
|> Request.send
```

## Further Readings

> Have a look at the [https://github.com/fsprojects/FsHttp/blob/master/src/Tests/Multipart.fs](multipart tests) for more examples using multipart.

# Sending Requests

```fsharp
open FsHttp
open System.Threading
```

## JSON String

```fsharp
http {
    POST "https://mysite"

    body
    json """
    {
        "name" = "morpheus",
        "job" = "leader",
        "age": %d
    }
    """
}
|> Request.send
```

**Parametrized JSON:**

When the JSON content needs to be parametrized, `sprintf` function is a useful tool. Compared to interpolated strings, the curly braces - which are a key character in JSON - don't have to be escaped:

```fsharp
let sendRequestWithSprintf age =
    http {
        POST "https://mysite"

        body
        json (sprintf """
        {
            "name" = "morpheus",
            "job" = "leader",
            "age": %d
        }
        """ age)
    }
    |> Request.send
```

**Using an interpolated string:**

```fsharp
let sendRequestWithInterpolatedString age =
    http {
        POST "https://mysite"

        body
        json $"""
        {{
            "name" = "morpheus",
            "job" = "leader",
            "age": {age}
        }}
        """
    }
    |> Request.send
```

## Sending records or objects as JSON

```fsharp
http {
    POST "https://mysite"

    body
    jsonSerialize
        {|
            name = "morpheus"
            job = "leader"
        |}
}
|> Request.send
```

> It is also possible to pass serializer settings using the `jsonSerializeWith` operation.

## Plain text

```fsharp
http {
    POST "https://mysite"
    body
    // Sets Content-Type: plain/text header
    text """
The last train is nearly due
The underground is closing soon
And in the dark deserted station
Restless in anticipation
A man waits in the shadows
"""
}
|> Request.send
```

## Request Cancellation

It is possible to bind a cancellation token to a request definition,
that will be used for the underlying HTTP request:

```fsharp
use cts = new CancellationTokenSource()

// ...

http {
    GET "https://mysite"
    config_cancellationToken cts.Token
}
|> Request.send
```

See also: https://github.com/fsprojects/FsHttp/issues/105

Instead of binding a cancellation token directly to a request definition (like in the example above),
it is also possible to pass it on execution-timer, like so:

```fsharp
http {
    GET "https://mysite"
}
|> Config.cancellationToken cts.Token
|> Request.send
```

# Response Handling

```fsharp
open FsHttp
```

## Response Content Transformations

There are several ways transforming the content of the returned response to
something like text or JSON:

See also: [Response](reference/FsHttp-response.html)

```fsharp
http {
    POST "https://reqres.in/api/users"
    CacheControl "no-cache"
    body
    json """
    {
        "name": "morpheus",
        "job": "leader"
    }
    """
}
|> Request.send
|> Response.toJson
```

## JSON dynamic processing:

```fsharp
http {
    GET @"https://reqres.in/api/users?page=2&delay=3"
}
|> Request.send
|> Response.toJson
|> fun json -> json?page.GetInt32()
```

## JsonSerializerOptions / Using Tarmil-FSharp.SystemTextJson

FSharp.SystemTextJson enables JSON (de)serialization of F# types like tuples, DUs and others.
To do so, use the `JsonSerializeWith` or one of the `Response.toJsonWith` functions and pass
`JsonSerializerOptions`. Instead, it's also possible to globally configure the `JsonSerializerOptions`
that will be used as default for any request where JSON (de)serialization is involved:

```fsharp
#r "nuget: FSharp.SystemTextJson"

// ---------------------------------
// Prepare global JSON configuration
// ---------------------------------

open System.Text.Json
open System.Text.Json.Serialization

FsHttp.GlobalConfig.Json.defaultJsonSerializerOptions <-
    let options = JsonSerializerOptions()
    options.Converters.Add(JsonFSharpConverter())
    options

// -----------------
// ... make requests
// -----------------

type Person = { name: string; age: int; address: string option }
let john = { name ="John"; age = 23; address = Some "whereever" }

http {
    POST "loopback body"
    body
    jsonSerialize john
}
|> Request.send
|> Response.deserializeJson<Person>
|> fun p -> p.address = john.address // true
```

## Download a file

You can easily save the response content as file:

```fsharp
// Downloads the nupkg file as zip
get "https://www.nuget.org/api/v2/package/G-Research.FSharp.Analyzers/0.1.5"
|> Request.send
|> Response.saveFile @"C:\Downloads\analyzers.zip"
```

# HttpClient And HttpMessage

```fsharp
open FsHttp
```

## Access HttpClient and HttpMessage

Transform underlying http client and do whatever you feel you gave to do:

```fsharp
http {
    GET @"https://reqres.in/api/users?page=2&delay=3"
    config_transformHttpClient (fun httpClient ->
        // this will cause a timeout exception
        httpClient.Timeout <- System.TimeSpan.FromMilliseconds 1.0
        httpClient)
}
```

Transform underlying http request message:

```fsharp
http {
    GET @"https://reqres.in/api/users?page=2&delay=3"
    config_transformHttpRequestMessage (fun msg ->
        printfn "HTTP message: %A" msg
        msg)
}
```

# Configuration

```fsharp
open FsHttp
```

## Per request configuration

It's possible to configure requests per instance by the use of `config_`
methods in any stage of the request definition:

```fsharp
http {
    config_timeoutInSeconds 11.1
    GET "http://myService"
}

// or

get "http://myService"
|> Config.timeoutInSeconds 11.1
```

## Global configuration

You can also set config values globally (inherited when requests are created):

```fsharp
GlobalConfig.defaults
|> Config.timeoutInSeconds 11.1
|> GlobalConfig.set
```

# Logging

## Turn on/off Logging

How does logging work in FsHttp:

- In F# interactive, console logging (via logfn) are enabled per default.
- It's then possible to deactivate logging globally, using `Fsi.disableDebugLogs()`
- In a non-F# interactive environment, there should be no logging at all per default.
- It's possible to turn on logging via `Fsi.enableDebugLogs()` (which is also applied to non-interactive environments).

# Composability

```fsharp
open FsHttp
```

## Composability

There are many ways to compose HTTP requests with FsHttp, depending on your needs. A common pattern is to define a base request builder that is then used to create more specific request builders. This is useful when targeting different environments, and don't want to repeat the same configuration for each request.

An example with comments:

```fsharp
open FsHttp.Operators

let httpForMySpecialEnvironment =
    let baseUrl = "http://my-special-environment"
    http {
        // we would like to have a fixed URL prefix for all requests.
        // So we define a new builder that actually uses a base url, like so:
        config_useBaseUrl baseUrl

        // ...in case you need more control, you can also transform the URL:
        config_transformUrl (fun url -> baseUrl </> url)

        // ...or you can transform the header in a similar way.
        // Since the description of method is a special thing,
        // we have to change the URL for any method using a header transformer,
        // like so:
        config_transformHeader (fun (header: Header) ->
            let address = baseUrl </> (header.target.address |> Option.defaultValue "")
            { header with target.address = Some address })

        // other header values can be just configured as usual:
        AuthorizationBearer "**************"
    }

let response =
    httpForMySpecialEnvironment {
        GET "/api/v1/users"
    }
    |> Request.sendAsync
```

# F# Interactive Usage

```fsharp
open FsHttp
```

## FSI Setup

```fsharp
#r @"nuget: FsHttp"
open FsHttp
```

## FSI Request/Response Formatting

When you work in FSI, you can control the output formatting with special keywords.

Some predefined printers are defined in ```./src/FsHttp/DslCE.fs, module Fsi```

```fsharp
http {
    GET "https://reqres.in/api/users"
    CacheControl "no-cache"
    print_withResponseBodyExpanded
}
```

## API reference

All public types, functions and members, read from the published package.

### FsHttp.Http

```fsharp
namespace FsHttp
type Http =
  static member Connect: url: string -> Domain.HeaderContext
  static member Connect: uri: System.Uri -> Domain.HeaderContext
  static member Delete: url: string -> Domain.HeaderContext
  static member Delete: uri: System.Uri -> Domain.HeaderContext
  static member Get: url: string -> Domain.HeaderContext
  static member Get: uri: System.Uri -> Domain.HeaderContext
  static member Head: url: string -> Domain.HeaderContext
  static member Head: uri: System.Uri -> Domain.HeaderContext
  static member Method: url: string * method: string -> Domain.HeaderContext
  static member Options: url: string -> Domain.HeaderContext
  static member Options: uri: System.Uri -> Domain.HeaderContext
  static member Patch: url: string -> Domain.HeaderContext
  static member Patch: uri: System.Uri -> Domain.HeaderContext
  static member Post: url: string -> Domain.HeaderContext
  static member Post: uri: System.Uri -> Domain.HeaderContext
  static member Put: url: string -> Domain.HeaderContext
  static member Put: uri: System.Uri -> Domain.HeaderContext
  static member Trace: url: string -> Domain.HeaderContext
  static member Trace: uri: System.Uri -> Domain.HeaderContext

```

### FsHttp.HeaderExtensions

```fsharp
namespace FsHttp
type HeaderExtensions =
  /// Content-Types that are acceptable for the response
  static member Accept: context: Domain.HeaderContext * contentType: string -> Domain.HeaderContext
  /// Character sets that are acceptable
  static member AcceptCharset: context: Domain.HeaderContext * characterSets: string -> Domain.HeaderContext
  /// Acceptable version in time
  static member AcceptDatetime: context: Domain.HeaderContext * dateTime: System.DateTime -> Domain.HeaderContext
  /// List of acceptable encodings. See HTTP compression.
  static member AcceptEncoding: context: Domain.HeaderContext * encoding: string -> Domain.HeaderContext
  /// List of acceptable human languages for response
  static member AcceptLanguage: context: Domain.HeaderContext * language: string -> Domain.HeaderContext
  /// Authorization credentials for HTTP authorization
  static member Authorization: context: Domain.HeaderContext * credentials: string -> Domain.HeaderContext
  /// Authorization header using Bearer authorization token
  static member AuthorizationBearer: context: Domain.HeaderContext * token: string -> Domain.HeaderContext
  /// Authorization header using Basic (User/Password) authorization
  static member AuthorizationUserPw: context: Domain.HeaderContext * username: string * password: string -> Domain.HeaderContext
  /// Used to specify directives that MUST be obeyed by all caching mechanisms along the request/response chain
  static member CacheControl: context: Domain.HeaderContext * control: string -> Domain.HeaderContext
  /// What type of connection the user-agent would prefer
  static member Connection: context: Domain.HeaderContext * connection: string -> Domain.HeaderContext
  /// The date and time that the message was sent
  static member Date: context: Domain.HeaderContext * date: System.DateTime -> Domain.HeaderContext
  /// Indicates that particular server behaviors are required by the client
  static member Expect: context: Domain.HeaderContext * behaviors: string -> Domain.HeaderContext
  /// Gives the date/time after which the response is considered stale
  static member Expires: context: Domain.HeaderContext * dateTime: System.DateTime -> Domain.HeaderContext
  /// The email address of the user making the request
  static member From: context: Domain.HeaderContext * email: string -> Domain.HeaderContext
  /// Custom header
  static member Header: context: Domain.HeaderContext * key: string * value: string -> Domain.HeaderContext
  /// The domain name of the server (for virtual hosting), and the TCP port number on which the server is listening.
  /// The port number may be omitted if the port is the standard port for the service requested.
  static member Host: context: Domain.HeaderContext * host: string -> Domain.HeaderContext
  /// Only perform the action if the client supplied entity matches the same entity on the server.
  /// This is mainly for methods like PUT to only update a resource if it has not been modified since the user last updated it. If-Match: "737060cd8c284d8af7ad3082f209582d" Permanent
  static member IfMatch: context: Domain.HeaderContext * entity: string -> Domain.HeaderContext
  /// Allows a 304 Not Modified to be returned if content is unchanged
  static member IfModifiedSince: context: Domain.HeaderContext * dateTime: System.DateTime -> Domain.HeaderContext
  /// Allows a 304 Not Modified to be returned if content is unchanged
  static member IfNoneMatch: context: Domain.HeaderContext * etag: string -> Domain.HeaderContext
  /// If the entity is unchanged, send me the part(s) that I am missing; otherwise, send me the entire new entity
  static member IfRange: context: Domain.HeaderContext * range: string -> Domain.HeaderContext
  /// Only send the response if the entity has not been modified since a specific time
  static member IfUnmodifiedSince: context: Domain.HeaderContext * dateTime: System.DateTime -> Domain.HeaderContext
  /// Specifies a parameter used into order to maintain a persistent connection
  static member KeepAlive: context: Domain.HeaderContext * keepAlive: string -> Domain.HeaderContext
  /// Specifies the date and time at which the accompanying body data was last modified
  static member LastModified: context: Domain.HeaderContext * dateTime: System.DateTime -> Domain.HeaderContext
  /// Limit the number of times the message can be forwarded through proxies or gateways
  static member MaxForwards: context: Domain.HeaderContext * count: int -> Domain.HeaderContext
  /// Initiates a request for cross-origin resource sharing (asks server for an 'Access-Control-Allow-Origin' response header)
  static member Origin: context: Domain.HeaderContext * origin: string -> Domain.HeaderContext
  /// Implementation-specific headers that may have various effects anywhere along the request-response chain.
  static member Pragma: context: Domain.HeaderContext * pragma: string -> Domain.HeaderContext
  /// Optional instructions to the server to control request processing. See RFC https://tools.ietf.org/html/rfc7240 for more details
  static member Prefer: context: Domain.HeaderContext * prefer: string -> Domain.HeaderContext
  /// Authorization credentials for connecting to a proxy.
  static member ProxyAuthorization: context: Domain.HeaderContext * credentials: string -> Domain.HeaderContext
  /// Append query params
  static member Query: context: Domain.HeaderContext * queryParams: (string * string) seq -> Domain.HeaderContext
  /// Request only part of an entity. Bytes are numbered from 0
  static member Range: context: Domain.HeaderContext * start: int64 * finish: int64 -> Domain.HeaderContext
  /// This is the address of the previous web page from which a link to the currently requested page was followed.
  /// (The word "referrer" is misspelled in the RFC as well as in most implementations.)
  static member Referer: context: Domain.HeaderContext * referer: string -> Domain.HeaderContext
  /// An HTTP cookie previously sent by the server with 'Set-Cookie'.
  static member SetCookie: context: Domain.HeaderContext * name: string * value: string -> Domain.HeaderContext
  /// An HTTP cookie previously sent by the server with 'Set-Cookie' with
  /// the subset of URIs on the origin server to which this Cookie applies
  /// and the internet domain for which this Cookie is valid.
  static member SetCookieForDomain: context: Domain.HeaderContext * name: string * value: string * path: string * domain: string -> Domain.HeaderContext
  /// An HTTP cookie previously sent by the server with 'Set-Cookie' with
  /// the subset of URIs on the origin server to which this Cookie applies.
  static member SetCookieForPath: context: Domain.HeaderContext * name: string * value: string * path: string -> Domain.HeaderContext
  /// The transfer encodings the user agent is willing to accept: the same values as for the response header
  /// Transfer-Encoding can be used, plus the "trailers" value (related to the "chunked" transfer method) to
  /// notify the server it expects to receive additional headers (the trailers) after the last, zero-sized, chunk.
  static member TE: context: Domain.HeaderContext * te: string -> Domain.HeaderContext
  /// The Trailer general field value indicates that the given set of header fields is present in the trailer of a message encoded with chunked transfer-coding
  static member Trailer: context: Domain.HeaderContext * trailer: string -> Domain.HeaderContext
  /// The TransferEncoding header indicates the form of encoding used to safely transfer the entity to the user.
  /// The valid directives are one of: chunked, compress, deflate, gzip, orentity.
  static member TransferEncoding: context: Domain.HeaderContext * directive: string -> Domain.HeaderContext
  /// Microsoft extension to the HTTP specification used in conjunction with WebDAV functionality.
  static member Translate: context: Domain.HeaderContext * translate: string -> Domain.HeaderContext
  /// Specifies additional communications protocols that the client supports.
  static member Upgrade: context: Domain.HeaderContext * upgrade: string -> Domain.HeaderContext
  /// The user agent string of the user agent
  static member UserAgent: context: Domain.HeaderContext * userAgent: string -> Domain.HeaderContext
  /// Informs the server of proxies through which the request was sent
  static member Via: context: Domain.HeaderContext * server: string -> Domain.HeaderContext
  /// A general warning about possible problems with the entity body
  static member Warning: context: Domain.HeaderContext * message: string -> Domain.HeaderContext
  /// Override HTTP method.
  static member XHTTPMethodOverride: context: Domain.HeaderContext * httpMethod: string -> Domain.HeaderContext

```

### FsHttp.BodyExtensions

```fsharp
namespace FsHttp
type BodyExtensions =
  static member Binary: context: Domain.BodyContext * data: byte array -> Domain.BodyContext
  /// An explicit transformation from a previous context to allow for describing the request body.
  static member Body: context: #Domain.IToBodyContext -> Domain.BodyContext
  static member Content: context: Domain.BodyContext * contentType: Domain.ContentType * data: Domain.ContentData -> Domain.BodyContext
  /// The type of encoding used on the data
  static member ContentEncoding: context: Domain.BodyContext * encoding: string -> Domain.BodyContext
  /// The MIME type of the body of the request (used with POST and PUT requests)
  static member ContentType: context: Domain.BodyContext * contentType: string * ?charset: System.Text.Encoding -> Domain.BodyContext
  static member File: context: Domain.BodyContext * path: string -> Domain.BodyContext
  static member FormUrlEncoded: context: Domain.BodyContext * data: (string * string) list -> Domain.BodyContext
  static member Json: context: Domain.BodyContext * json: string -> Domain.BodyContext
  static member JsonSerialize: context: Domain.BodyContext * json: 'a -> Domain.BodyContext
  static member JsonSerialize: context: Domain.BodyContext * options: System.Text.Json.JsonSerializerOptions * json: 'a -> Domain.BodyContext
  static member Stream: context: Domain.BodyContext * stream: System.IO.Stream -> Domain.BodyContext
  static member Text: context: Domain.BodyContext * text: string -> Domain.BodyContext

```

### FsHttp.MultipartElementExtensions

```fsharp
namespace FsHttp
type MultipartElementExtensions =
  /// The MIME type of the body of the request (used with POST and PUT requests)
  static member ContentType: context: Domain.MultipartElementContext * contentType: string * ?charset: System.Text.Encoding -> Domain.MultipartElementContext

```

### FsHttp.MultipartExtensions

```fsharp
namespace FsHttp
type MultipartExtensions =
  static member BinaryPart: context: Domain.MultipartContext * value: byte array * name: string * ?fileName: string -> Domain.MultipartElementContext
  static member FilePart: context: Domain.MultipartContext * path: string * ?name: string * ?fileName: string -> Domain.MultipartElementContext
  /// An explicit transformation from a previous context to allow for describing the request multiparts.
  static member Multipart: context: #Domain.IToMultipartContext -> Domain.MultipartContext
  static member StreamPart: context: Domain.MultipartContext * value: System.IO.Stream * name: string * ?fileName: string -> Domain.MultipartElementContext
  static member TextPart: context: Domain.MultipartContext * value: string * name: string * ?fileName: string -> Domain.MultipartElementContext

```

### ConfigTransformerFunc

```fsharp
namespace FsHttp
type ConfigTransformerFunc = System.Func<Domain.Config,Domain.Config>

```

### FsHttp.FluentConfig

```fsharp
namespace FsHttp
type FluentConfig<'self> =
  new: context: Domain.IUpdateConfig<'self> -> FluentConfig<'self>
  member Context: Domain.IUpdateConfig<'self>

```

### FsHttp.ConfigExtensions

```fsharp
namespace FsHttp
type ConfigExtensions =
  static member CancellationToken: fluent: FluentConfig<'a> * cancellationToken: System.Threading.CancellationToken -> 'a
  static member Config: context: Domain.HeaderContext -> FluentConfig<Domain.HeaderContext>
  static member Config: context: Domain.BodyContext -> FluentConfig<Domain.BodyContext>
  static member Config: context: Domain.MultipartContext -> FluentConfig<Domain.MultipartContext>
  static member Config: context: Domain.MultipartElementContext -> FluentConfig<Domain.MultipartElementContext>
  static member DecompressionMethods: fluent: FluentConfig<'a> * decompressionMethods: System.Net.DecompressionMethods list -> 'a
  static member IgnoreCertIssues: fluent: FluentConfig<'a> -> 'a
  static member NoDecompression: fluent: FluentConfig<'a> -> 'a
  static member NoTimeout: fluent: FluentConfig<'a> -> 'a
  static member Proxy: fluent: FluentConfig<'a> * url: string -> 'a
  static member Proxy: fluent: FluentConfig<'a> * url: string * credentials: System.Net.ICredentials -> 'a
  static member Set: fluent: FluentConfig<'a> * config: Domain.Config -> 'a
  static member SetHttpClientFactory: fluent: FluentConfig<'a> * httpClientFactory: (Domain.Config -> System.Net.Http.HttpClient) -> 'a
  static member Timeout: fluent: FluentConfig<'a> * value: System.TimeSpan -> 'a
  static member TimeoutInSeconds: fluent: FluentConfig<'a> * value: float -> 'a
  static member TransformHeader: fluent: FluentConfig<'a> * transformer: (Domain.Header -> Domain.Header) -> 'a
  static member TransformHttpClient: fluent: FluentConfig<'a> * transformer: (System.Net.Http.HttpClient -> System.Net.Http.HttpClient) -> 'a
  static member TransformHttpClientHandler: fluent: FluentConfig<'a> * transformer: (System.Net.Http.SocketsHttpHandler -> System.Net.Http.SocketsHttpHandler) -> 'a
  static member TransformHttpRequestMessage: fluent: FluentConfig<'a> * transformer: (System.Net.Http.HttpRequestMessage -> System.Net.Http.HttpRequestMessage) -> 'a
  static member TransformUrl: fluent: FluentConfig<'a> * transformer: (string -> string) -> 'a
  static member Update: fluent: FluentConfig<'a> * transformer: (Domain.Config -> Domain.Config) -> 'a
  static member UseBaseUrl: fluent: FluentConfig<'a> * baseUrl: string -> 'a

```

### PrintHintTransformerFunc

```fsharp
namespace FsHttp
type PrintHintTransformerFunc = System.Func<Domain.PrintHint,Domain.PrintHint>

```

### FsHttp.FluentPrintHint

```fsharp
namespace FsHttp
type FluentPrintHint<'self> =
  new: context: Domain.IUpdatePrintHint<'self> -> FluentPrintHint<'self>
  member Context: Domain.IUpdatePrintHint<'self>

```

### FsHttp.PrintExtensions

```fsharp
namespace FsHttp
type PrintExtensions =
  static member HeaderOnly: fluent: FluentPrintHint<'a> -> 'a
  static member Print: context: Domain.HeaderContext -> FluentPrintHint<Domain.HeaderContext>
  static member Print: context: Domain.BodyContext -> FluentPrintHint<Domain.BodyContext>
  static member Print: context: Domain.MultipartContext -> FluentPrintHint<Domain.MultipartContext>
  static member Print: context: Domain.MultipartElementContext -> FluentPrintHint<Domain.MultipartElementContext>
  static member Set: fluent: FluentPrintHint<'a> * printHint: Domain.PrintHint -> 'a
  static member Update: fluent: FluentPrintHint<'a> * transformer: (Domain.PrintHint -> Domain.PrintHint) -> 'a
  static member UseObjectFormatting: fluent: FluentPrintHint<#Domain.IUpdatePrintHint<'b>> -> 'b
  static member WithRequestPrintMode: fluent: FluentPrintHint<'a> * updatePrintMode: (Domain.PrintMode<unit> -> Domain.PrintMode<unit>) -> 'a
  static member WithResponseBody: fluent: FluentPrintHint<'a> * updateBodyPrintMode: (Domain.BodyPrintMode -> Domain.BodyPrintMode) -> 'a
  static member WithResponseBodyExpanded: fluent: FluentPrintHint<'a> -> 'a
  static member WithResponseBodyFormat: fluent: FluentPrintHint<'a> * format: bool -> 'a
  static member WithResponseBodyLength: fluent: FluentPrintHint<'a> * maxLength: int -> 'a
  static member WithResponsePrintMode: fluent: FluentPrintHint<'a> * updatePrintMode: (Domain.PrintMode<Domain.BodyPrintMode> -> Domain.PrintMode<Domain.BodyPrintMode>) -> 'a

```

### FsHttp.RequestExtensions

```fsharp
namespace FsHttp
type RequestExtensions =
  static member Send: request: Domain.IToRequest -> Domain.Response
  static member SendAsync: request: Domain.IToRequest -> System.Threading.Tasks.Task<Domain.Response>
  static member SendAsync: request: Domain.IToRequest * cancellationToken: System.Threading.CancellationToken -> System.Threading.Tasks.Task<Domain.Response>
  static member ToHttpRequestMessage: request: Domain.IToRequest -> System.Net.Http.HttpRequestMessage

```

### FsHttp.ResponseExtensions

```fsharp
namespace FsHttp
type ResponseExtensions =
  static member AssertOk: response: Domain.Response -> Domain.Response
  static member AssertStatusCode: response: Domain.Response * statusCode: int -> Domain.Response
  static member AssertStatusCodes: response: Domain.Response * statusCodes: int seq -> Domain.Response
  static member DeserializeJson: response: Domain.Response -> 'a
  static member DeserializeJson: response: Domain.Response * options: System.Text.Json.JsonSerializerOptions -> obj
  static member DeserializeJsonAsync: response: Domain.Response -> System.Threading.Tasks.Task<'a>
  static member DeserializeJsonAsync: response: Domain.Response * options: System.Text.Json.JsonSerializerOptions -> System.Threading.Tasks.Task<obj>
  static member DeserializeJsonAsync: response: Domain.Response * cancellationToken: System.Threading.CancellationToken -> System.Threading.Tasks.Task<'a>
  static member DeserializeJsonAsync: response: Domain.Response * options: System.Text.Json.JsonSerializerOptions * cancellationToken: System.Threading.CancellationToken -> System.Threading.Tasks.Task<obj>
  static member SaveFile: response: Domain.Response * fileName: string -> unit
  static member SaveFileAsync: response: Domain.Response * fileName: string -> System.Threading.Tasks.Task<unit>
  static member SaveFileAsync: response: Domain.Response * fileName: string * cancellationToken: System.Threading.CancellationToken -> System.Threading.Tasks.Task<unit>
  static member ToBytes: response: Domain.Response -> byte array
  static member ToBytesAsync: response: Domain.Response -> System.Threading.Tasks.Task<byte array>
  static member ToBytesAsync: response: Domain.Response * cancellationToken: System.Threading.CancellationToken -> System.Threading.Tasks.Task<byte array>
  static member ToFormattedTex: response: Domain.Response -> string
  static member ToFormattedTexAsync: response: Domain.Response -> System.Threading.Tasks.Task<string>
  static member ToFormattedTexAsync: response: Domain.Response * cancellationToken: System.Threading.CancellationToken -> System.Threading.Tasks.Task<string>
  static member ToJson: response: Domain.Response -> System.Text.Json.JsonElement
  static member ToJson: response: Domain.Response * options: System.Text.Json.JsonDocumentOptions -> System.Text.Json.JsonElement
  static member ToJsonArray: response: Domain.Response -> System.Text.Json.JsonElement array
  static member ToJsonArray: response: Domain.Response * options: System.Text.Json.JsonDocumentOptions -> System.Text.Json.JsonElement array
  static member ToJsonArrayAsync: response: Domain.Response -> System.Threading.Tasks.Task<System.Text.Json.JsonElement array>
  static member ToJsonArrayAsync: response: Domain.Response * options: System.Text.Json.JsonDocumentOptions -> System.Threading.Tasks.Task<System.Text.Json.JsonElement array>
  static member ToJsonArrayAsync: response: Domain.Response * cancellationToken: System.Threading.CancellationToken -> System.Threading.Tasks.Task<System.Text.Json.JsonElement array>
  static member ToJsonArrayAsync: response: Domain.Response * options: System.Text.Json.JsonDocumentOptions * cancellationToken: System.Threading.CancellationToken -> System.Threading.Tasks.Task<System.Text.Json.JsonElement array>
  static member ToJsonAsync: response: Domain.Response -> System.Threading.Tasks.Task<System.Text.Json.JsonElement>
  static member ToJsonAsync: response: Domain.Response * options: System.Text.Json.JsonDocumentOptions -> System.Threading.Tasks.Task<System.Text.Json.JsonElement>
  static member ToJsonAsync: response: Domain.Response * cancellationToken: System.Threading.CancellationToken -> System.Threading.Tasks.Task<System.Text.Json.JsonElement>
  static member ToJsonAsync: response: Domain.Response * options: System.Text.Json.JsonDocumentOptions * cancellationToken: System.Threading.CancellationToken -> System.Threading.Tasks.Task<System.Text.Json.JsonElement>
  static member ToJsonDocumen: response: Domain.Response -> System.Text.Json.JsonDocument
  static member ToJsonDocumenAsync: response: Domain.Response -> System.Threading.Tasks.Task<System.Text.Json.JsonDocument>
  static member ToJsonDocumenAsync: response: Domain.Response * cancellationToken: System.Threading.CancellationToken -> System.Threading.Tasks.Task<System.Text.Json.JsonDocument>
  static member ToJsonDocument: response: Domain.Response * options: System.Text.Json.JsonDocumentOptions -> System.Text.Json.JsonDocument
  static member ToJsonDocumentAsync: response: Domain.Response * options: System.Text.Json.JsonDocumentOptions -> System.Threading.Tasks.Task<System.Text.Json.JsonDocument>
  static member ToJsonDocumentAsync: response: Domain.Response * options: System.Text.Json.JsonDocumentOptions * cancellationToken: System.Threading.CancellationToken -> System.Threading.Tasks.Task<System.Text.Json.JsonDocument>
  static member ToJsonList: response: Domain.Response -> System.Text.Json.JsonElement list
  static member ToJsonList: response: Domain.Response * options: System.Text.Json.JsonDocumentOptions -> System.Text.Json.JsonElement list
  static member ToJsonListAsync: response: Domain.Response -> System.Threading.Tasks.Task<System.Text.Json.JsonElement list>
  static member ToJsonListAsync: response: Domain.Response * options: System.Text.Json.JsonDocumentOptions -> System.Threading.Tasks.Task<System.Text.Json.JsonElement list>
  static member ToJsonListAsync: response: Domain.Response * cancellationToken: System.Threading.CancellationToken -> System.Threading.Tasks.Task<System.Text.Json.JsonElement list>
  static member ToJsonListAsync: response: Domain.Response * options: System.Text.Json.JsonDocumentOptions * cancellationToken: System.Threading.CancellationToken -> System.Threading.Tasks.Task<System.Text.Json.JsonElement list>
  static member ToJsonSeq: response: Domain.Response -> System.Text.Json.JsonElement.ArrayEnumerator
  static member ToJsonSeq: response: Domain.Response * options: System.Text.Json.JsonDocumentOptions -> System.Text.Json.JsonElement.ArrayEnumerator
  static member ToJsonSeqAsync: response: Domain.Response -> System.Threading.Tasks.Task<System.Text.Json.JsonElement.ArrayEnumerator>
  static member ToJsonSeqAsync: response: Domain.Response * options: System.Text.Json.JsonDocumentOptions -> System.Threading.Tasks.Task<System.Text.Json.JsonElement.ArrayEnumerator>
  static member ToJsonSeqAsync: response: Domain.Response * cancellationToken: System.Threading.CancellationToken -> System.Threading.Tasks.Task<System.Text.Json.JsonElement.ArrayEnumerator>
  static member ToJsonSeqAsync: response: Domain.Response * options: System.Text.Json.JsonDocumentOptions * cancellationToken: System.Threading.CancellationToken -> System.Threading.Tasks.Task<System.Text.Json.JsonElement.ArrayEnumerator>
  static member ToStream: response: Domain.Response -> System.IO.Stream
  static member ToStreamAsync: response: Domain.Response -> System.Threading.Tasks.Task<System.IO.Stream>
  static member ToStreamAsync: response: Domain.Response * cancellationToken: System.Threading.CancellationToken -> System.Threading.Tasks.Task<System.IO.Stream>
  static member ToString: response: Domain.Response * maxLength: int option -> string
  static member ToStringAsync: response: Domain.Response * maxLength: int option -> System.Threading.Tasks.Task<string>
  static member ToStringAsync: response: Domain.Response * maxLength: int option * cancellationToken: System.Threading.CancellationToken -> System.Threading.Tasks.Task<string>
  static member ToText: response: Domain.Response -> string
  static member ToTextAsync: response: Domain.Response -> System.Threading.Tasks.Task<string>
  static member ToTextAsync: response: Domain.Response * cancellationToken: System.Threading.CancellationToken -> System.Threading.Tasks.Task<string>
  static member ToXml: response: Domain.Response -> System.Xml.Linq.XDocument
  static member ToXmlAsync: response: Domain.Response -> System.Threading.Tasks.Task<System.Xml.Linq.XDocument>
  static member ToXmlAsync: response: Domain.Response * cancellationToken: System.Threading.CancellationToken -> System.Threading.Tasks.Task<System.Xml.Linq.XDocument>

```

### FsHttp.JsonDynamic

```fsharp
namespace FsHttp
[<AutoOpen>]
module JsonDynamic =
  val (?) : json: System.Text.Json.JsonElement -> key: string -> System.Text.Json.JsonElement

```

### FsHttp.Operators

```fsharp
namespace FsHttp
module Operators =
  val (</>) : (string -> string -> string)
  val (~%) : (Domain.IToRequest -> Domain.Response)

```

### FsHttp.DslCE

```fsharp
namespace FsHttp
[<AutoOpen>]
module DslCE =
  [<AutoOpen>]
  type HttpBuilder =
    static member http: Domain.HeaderContext
  /// Content-Types that are acceptable for the response
  [<CustomOperation ("Accept")>]
  member Accept: context: Domain.IRequestContext<Domain.HeaderContext> * contentType: string -> Domain.HeaderContext
  /// Character sets that are acceptable
  [<CustomOperation ("AcceptCharset")>]
  member AcceptCharset: context: Domain.IRequestContext<Domain.HeaderContext> * characterSets: string -> Domain.HeaderContext
  /// Acceptable version in time
  [<CustomOperation ("AcceptDatetime")>]
  member AcceptDatetime: context: Domain.IRequestContext<Domain.HeaderContext> * dateTime: System.DateTime -> Domain.HeaderContext
  /// List of acceptable encodings. See HTTP compression.
  [<CustomOperation ("AcceptEncoding")>]
  member AcceptEncoding: context: Domain.IRequestContext<Domain.HeaderContext> * encoding: string -> Domain.HeaderContext
  /// List of acceptable human languages for response
  [<CustomOperation ("AcceptLanguage")>]
  member AcceptLanguage: context: Domain.IRequestContext<Domain.HeaderContext> * language: string -> Domain.HeaderContext
  /// Authorization credentials for HTTP authorization
  [<CustomOperation ("Authorization")>]
  member Authorization: context: Domain.IRequestContext<Domain.HeaderContext> * credentials: string -> Domain.HeaderContext
  /// Authorization header using Bearer authorization token
  [<CustomOperation ("AuthorizationBearer")>]
  member AuthorizationBearer: context: Domain.IRequestContext<Domain.HeaderContext> * token: string -> Domain.HeaderContext
  /// Authorization header using Basic (User/Password) authorization
  [<CustomOperation ("AuthorizationUserPw")>]
  member AuthorizationUserPw: context: Domain.IRequestContext<Domain.HeaderContext> * username: string * password: string -> Domain.HeaderContext
  [<CustomOperation ("binary")>]
  member Binary: context: Domain.IRequestContext<Domain.BodyContext> * data: byte array -> Domain.BodyContext
  [<CustomOperation ("binaryPart")>]
  member BinaryPart: context: Domain.IRequestContext<#Domain.IToMultipartContext> * value: byte array * name: string * ?fileName: string -> Domain.MultipartElementContext
  /// An explicit transformation from a previous context to allow for describing the request body.
  [<CustomOperation ("body")>]
  member Body: context: Domain.IRequestContext<#Domain.IToBodyContext> -> Domain.BodyContext
  /// Used to specify directives that MUST be obeyed by all caching mechanisms along the request/response chain
  [<CustomOperation ("CacheControl")>]
  member CacheControl: context: Domain.IRequestContext<Domain.HeaderContext> * control: string -> Domain.HeaderContext
  [<CustomOperation ("config_cancellationToken")>]
  member CancellationToken: context: Domain.IRequestContext<#Domain.IUpdateConfig<'b>> * cancellationToken: System.Threading.CancellationToken -> 'b
  [<CustomOperation ("CONNECT")>]
  member Connect: context: Domain.IRequestContext<Domain.HeaderContext> * url: string -> Domain.HeaderContext
  /// What type of connection the user-agent would prefer
  [<CustomOperation ("Connection")>]
  member Connection: context: Domain.IRequestContext<Domain.HeaderContext> * connection: string -> Domain.HeaderContext
  [<CustomOperation ("content")>]
  member Content: context: Domain.IRequestContext<Domain.BodyContext> * contentType: Domain.ContentType * data: Domain.ContentData -> Domain.BodyContext
  /// The type of encoding used on the data
  [<CustomOperation ("ContentEncoding")>]
  member ContentEncoding: context: Domain.IRequestContext<Domain.BodyContext> * encoding: string -> Domain.BodyContext
  /// The MIME type of the body of the request (used with POST and PUT requests) with an optional encoding
  [<CustomOperation ("ContentType")>]
  member ContentType: context: Domain.IRequestContext<Domain.BodyContext> * contentType: string * ?charset: System.Text.Encoding -> Domain.BodyContext
  /// The MIME type of the body of the request (used with POST and PUT requests) with an optional encoding
  [<CustomOperation ("ContentType")>]
  member ContentType: context: Domain.IRequestContext<Domain.MultipartElementContext> * contentType: string * ?charset: System.Text.Encoding -> Domain.MultipartElementContext
  /// The date and time that the message was sent
  [<CustomOperation ("Date")>]
  member Date: context: Domain.IRequestContext<Domain.HeaderContext> * date: System.DateTime -> Domain.HeaderContext
  [<CustomOperation ("config_decompressionMethods")>]
  member DecompressionMethods: context: Domain.IRequestContext<#Domain.IUpdateConfig<'b>> * decompressionMethods: System.Net.DecompressionMethods list -> 'b
  [<CustomOperation ("DELETE")>]
  member Delete: context: Domain.IRequestContext<Domain.HeaderContext> * url: string -> Domain.HeaderContext
  [<CustomOperation ("enumerable")>]
  member Enumerable: context: Domain.IRequestContext<Domain.BodyContext> * data: byte seq -> Domain.BodyContext
  [<CustomOperation ("enumerablePart")>]
  member EnumerablePart: context: Domain.IRequestContext<#Domain.IToMultipartContext> * value: byte seq * name: string * ?fileName: string -> Domain.MultipartElementContext
  /// Indicates that particular server behaviors are required by the client
  [<CustomOperation ("Expect")>]
  member Expect: context: Domain.IRequestContext<Domain.HeaderContext> * behaviors: string -> Domain.HeaderContext
  /// Gives the date/time after which the response is considered stale
  [<CustomOperation ("Expires")>]
  member Expires: context: Domain.IRequestContext<Domain.HeaderContext> * dateTime: System.DateTime -> Domain.HeaderContext
  [<CustomOperation ("file")>]
  member File: context: Domain.IRequestContext<Domain.BodyContext> * path: string -> Domain.BodyContext
  [<CustomOperation ("filePart")>]
  member FilePart: context: Domain.IRequestContext<#Domain.IToMultipartContext> * path: string * ?name: string * ?fileName: string -> Domain.MultipartElementContext
  [<CustomOperation ("formUrlEncoded")>]
  member FormUrlEncoded: context: Domain.IRequestContext<Domain.BodyContext> * data: (string * string) list -> Domain.BodyContext
  /// The email address of the user making the request
  [<CustomOperation ("From")>]
  member From: context: Domain.IRequestContext<Domain.HeaderContext> * email: string -> Domain.HeaderContext
  [<CustomOperation ("GET")>]
  member Get: context: Domain.IRequestContext<Domain.HeaderContext> * url: string -> Domain.HeaderContext
  [<CustomOperation ("HEAD")>]
  member Head: context: Domain.IRequestContext<Domain.HeaderContext> * url: string -> Domain.HeaderContext
  /// Custom header
  [<CustomOperation ("header")>]
  member Header: context: Domain.IRequestContext<Domain.HeaderContext> * key: string * value: string -> Domain.HeaderContext
  [<CustomOperation ("print_headerOnly")>]
  member HeaderOnly: context: Domain.IRequestContext<#Domain.IUpdatePrintHint<'b>> -> 'b
  /// Custom headers
  [<CustomOperation ("headers")>]
  member Headers: context: Domain.IRequestContext<Domain.HeaderContext> * headers: (string * string) seq -> Domain.HeaderContext
  /// The domain name of the server (for virtual hosting), and the TCP port number on which the server is listening.
  /// The port number may be omitted if the port is the standard port for the service requested.
  [<CustomOperation ("Host")>]
  member Host: context: Domain.IRequestContext<Domain.HeaderContext> * host: string -> Domain.HeaderContext
  /// Only perform the action if the client supplied entity matches the same entity on the server.
  /// This is mainly for methods like PUT to only update a resource if it has not been modified since the user last updated it. If-Match: "737060cd8c284d8af7ad3082f209582d" Permanent
  [<CustomOperation ("IfMatch")>]
  member IfMatch: context: Domain.IRequestContext<Domain.HeaderContext> * entity: string -> Domain.HeaderContext
  /// Allows a 304 Not Modified to be returned if content is unchanged
  [<CustomOperation ("IfModifiedSince")>]
  member IfModifiedSince: context: Domain.IRequestContext<Domain.HeaderContext> * dateTime: System.DateTime -> Domain.HeaderContext
  /// Allows a 304 Not Modified to be returned if content is unchanged
  [<CustomOperation ("IfNoneMatch")>]
  member IfNoneMatch: context: Domain.IRequestContext<Domain.HeaderContext> * etag: string -> Domain.HeaderContext
  /// If the entity is unchanged, send me the part(s) that I am missing; otherwise, send me the entire new entity
  [<CustomOperation ("IfRange")>]
  member IfRange: context: Domain.IRequestContext<Domain.HeaderContext> * range: string -> Domain.HeaderContext
  /// Only send the response if the entity has not been modified since a specific time
  [<CustomOperation ("IfUnmodifiedSince")>]
  member IfUnmodifiedSince: context: Domain.IRequestContext<Domain.HeaderContext> * dateTime: System.DateTime -> Domain.HeaderContext
  [<CustomOperation ("config_ignoreCertIssues")>]
  member IgnoreCertIssues: context: Domain.IRequestContext<#Domain.IUpdateConfig<'b>> -> 'b
  [<CustomOperation ("json")>]
  member Json: context: Domain.IRequestContext<Domain.BodyContext> * json: string -> Domain.BodyContext
  [<CustomOperation ("jsonSerialize")>]
  member JsonSerialize: context: Domain.IRequestContext<Domain.BodyContext> * instance: 'a -> Domain.BodyContext
  [<CustomOperation ("jsonSerializeWith")>]
  member JsonSerializeWith: context: Domain.IRequestContext<Domain.BodyContext> * options: System.Text.Json.JsonSerializerOptions * instance: 'a -> Domain.BodyContext
  /// Specifies a parameter used into order to maintain a persistent connection
  [<CustomOperation ("KeepAlive")>]
  member KeepAlive: context: Domain.IRequestContext<Domain.HeaderContext> * keepAlive: string -> Domain.HeaderContext
  /// Specifies the date and time at which the accompanying body data was last modified
  [<CustomOperation ("LastModified")>]
  member LastModified: context: Domain.IRequestContext<Domain.HeaderContext> * dateTime: System.DateTime -> Domain.HeaderContext
  /// Limit the number of times the message can be forwarded through proxies or gateways
  [<CustomOperation ("MaxForwards")>]
  member MaxForwards: context: Domain.IRequestContext<Domain.HeaderContext> * count: int -> Domain.HeaderContext
  [<CustomOperation ("Method")>]
  member Method: context: Domain.IRequestContext<Domain.HeaderContext> * method: string * url: string -> Domain.HeaderContext
  /// An explicit transformation from a previous context to allow for describing the request multiparts.
  [<CustomOperation ("multipart")>]
  member Multipart: context: Domain.IRequestContext<#Domain.IToMultipartContext> -> Domain.MultipartContext
  [<CustomOperation ("config_noDecompression")>]
  member NoDecompression: context: Domain.IRequestContext<#Domain.IUpdateConfig<'b>> -> 'b
  [<CustomOperation ("config_noTimeout")>]
  member NoTimeout: context: Domain.IRequestContext<#Domain.IUpdateConfig<'b>> -> 'b
  [<CustomOperation ("OPTIONS")>]
  member Options: context: Domain.IRequestContext<Domain.HeaderContext> * url: string -> Domain.HeaderContext
  /// Initiates a request for cross-origin resource sharing (asks server for an 'Access-Control-Allow-Origin' response header)
  [<CustomOperation ("Origin")>]
  member Origin: context: Domain.IRequestContext<Domain.HeaderContext> * origin: string -> Domain.HeaderContext
  [<CustomOperation ("PATCH")>]
  member Patch: context: Domain.IRequestContext<Domain.HeaderContext> * url: string -> Domain.HeaderContext
  [<CustomOperation ("POST")>]
  member Post: context: Domain.IRequestContext<Domain.HeaderContext> * url: string -> Domain.HeaderContext
  /// Implementation-specific headers that may have various effects anywhere along the request-response chain.
  [<CustomOperation ("Pragma")>]
  member Pragma: context: Domain.IRequestContext<Domain.HeaderContext> * pragma: string -> Domain.HeaderContext
  /// Optional instructions to the server to control request processing. See RFC https://tools.ietf.org/html/rfc7240 for more details
  [<CustomOperation ("Prefer")>]
  member Prefer: context: Domain.IRequestContext<Domain.HeaderContext> * prefer: string -> Domain.HeaderContext
  [<CustomOperation ("config_proxy")>]
  member Proxy: context: Domain.IRequestContext<#Domain.IUpdateConfig<'b>> * url: string -> 'b
  /// Authorization credentials for connecting to a proxy.
  [<CustomOperation ("ProxyAuthorization")>]
  member ProxyAuthorization: context: Domain.IRequestContext<Domain.HeaderContext> * credentials: string -> Domain.HeaderContext
  [<CustomOperation ("config_proxyWithCredentials")>]
  member ProxyWithCredentials: context: Domain.IRequestContext<#Domain.IUpdateConfig<'b>> * url: string * credentials: System.Net.ICredentials -> 'b
  [<CustomOperation ("PUT")>]
  member Put: context: Domain.IRequestContext<Domain.HeaderContext> * url: string -> Domain.HeaderContext
  /// Append query params
  [<CustomOperation ("query")>]
  member Query: context: Domain.IRequestContext<Domain.HeaderContext> * queryParams: (string * string) list -> Domain.HeaderContext
  /// Request only part of an entity. Bytes are numbered from 0
  [<CustomOperation ("Range")>]
  member Range: context: Domain.IRequestContext<Domain.HeaderContext> * start: int64 * finish: int64 -> Domain.HeaderContext
  /// This is the address of the previous web page from which a link to the currently requested page was followed.
  /// (The word "referrer" is misspelled in the RFC as well as in most implementations.)
  [<CustomOperation ("Referer")>]
  member Referer: context: Domain.IRequestContext<Domain.HeaderContext> * referer: string -> Domain.HeaderContext
  [<CustomOperation ("config_set")>]
  member Set: context: Domain.IRequestContext<#Domain.IUpdateConfig<'b>> * transformer: Domain.Config -> 'b
  [<CustomOperation ("print_set")>]
  member Set: context: Domain.IRequestContext<#Domain.IUpdatePrintHint<'b>> * printHint: Domain.PrintHint -> 'b
  /// An HTTP cookie previously sent by the server with 'Set-Cookie'.
  [<CustomOperation ("Cookie")>]
  member SetCookie: context: Domain.IRequestContext<Domain.HeaderContext> * name: string * value: string -> Domain.HeaderContext
  /// An HTTP cookie previously sent by the server with 'Set-Cookie' with
  /// the subset of URIs on the origin server to which this Cookie applies
  /// and the internet domain for which this Cookie is valid.
  [<CustomOperation ("CookieForDomain")>]
  member SetCookieForDomain: context: Domain.IRequestContext<Domain.HeaderContext> * name: string * value: string * path: string * domain: string -> Domain.HeaderContext
  /// An HTTP cookie previously sent by the server with 'Set-Cookie' with
  /// the subset of URIs on the origin server to which this Cookie applies.
  [<CustomOperation ("CookieForPath")>]
  member SetCookieForPath: context: Domain.IRequestContext<Domain.HeaderContext> * name: string * value: string * path: string -> Domain.HeaderContext
  [<CustomOperation ("config_setHttpClientFactory")>]
  member SetHttpClientFactory: context: Domain.IRequestContext<#Domain.IUpdateConfig<'b>> * httpClientFactory: (Domain.Config -> System.Net.Http.HttpClient) -> 'b
  [<CustomOperation ("stream")>]
  member Stream: context: Domain.IRequestContext<Domain.BodyContext> * stream: System.IO.Stream -> Domain.BodyContext
  [<CustomOperation ("streamPart")>]
  member StreamPart: context: Domain.IRequestContext<#Domain.IToMultipartContext> * value: System.IO.Stream * name: string * ?fileName: string -> Domain.MultipartElementContext
  /// The transfer encodings the user agent is willing to accept: the same values as for the response header
  /// Transfer-Encoding can be used, plus the "trailers" value (related to the "chunked" transfer method) to
  /// notify the server it expects to receive additional headers (the trailers) after the last, zero-sized, chunk.
  [<CustomOperation ("TE")>]
  member TE: context: Domain.IRequestContext<Domain.HeaderContext> * te: string -> Domain.HeaderContext
  [<CustomOperation ("text")>]
  member Text: context: Domain.IRequestContext<Domain.BodyContext> * text: string -> Domain.BodyContext
  [<CustomOperation ("textPart")>]
  member TextPart: context: Domain.IRequestContext<#Domain.IToMultipartContext> * value: string * name: string * ?fileName: string -> Domain.MultipartElementContext
  [<CustomOperation ("config_timeout")>]
  member Timeout: context: Domain.IRequestContext<#Domain.IUpdateConfig<'b>> * value: System.TimeSpan -> 'b
  [<CustomOperation ("config_timeoutInSeconds")>]
  member TimeoutInSeconds: context: Domain.IRequestContext<#Domain.IUpdateConfig<'b>> * value: float -> 'b
  [<CustomOperation ("TRACE")>]
  member Trace: context: Domain.IRequestContext<Domain.HeaderContext> * url: string -> Domain.HeaderContext
  /// The Trailer general field value indicates that the given set of header fields is present in the trailer of a message encoded with chunked transfer-coding
  [<CustomOperation ("Trailer")>]
  member Trailer: context: Domain.IRequestContext<Domain.HeaderContext> * trailer: string -> Domain.HeaderContext
  /// The TransferEncoding header indicates the form of encoding used to safely transfer the entity to the user.
  /// The valid directives are one of: chunked, compress, deflate, gzip, orentity.
  [<CustomOperation ("TransferEncoding")>]
  member TransferEncoding: context: Domain.IRequestContext<Domain.HeaderContext> * directive: string -> Domain.HeaderContext
  [<CustomOperation ("config_transformHeader")>]
  member TransformHeader: context: Domain.IRequestContext<#Domain.IUpdateConfig<'b>> * transformer: (Domain.Header -> Domain.Header) -> 'b
  [<CustomOperation ("config_transformHttpClient")>]
  member TransformHttpClient: context: Domain.IRequestContext<#Domain.IUpdateConfig<'b>> * transformer: (System.Net.Http.HttpClient -> System.Net.Http.HttpClient) -> 'b
  [<CustomOperation ("config_transformHttpClientHandler")>]
  member TransformHttpClientHandler: context: Domain.IRequestContext<#Domain.IUpdateConfig<'b>> * transformer: (System.Net.Http.SocketsHttpHandler -> System.Net.Http.SocketsHttpHandler) -> 'b
  [<CustomOperation ("config_transformHttpRequestMessage")>]
  member TransformHttpRequestMessage: context: Domain.IRequestContext<#Domain.IUpdateConfig<'b>> * transformer: (System.Net.Http.HttpRequestMessage -> System.Net.Http.HttpRequestMessage) -> 'b
  [<CustomOperation ("config_transformUrl")>]
  member TransformUrl: context: Domain.IRequestContext<#Domain.IUpdateConfig<'b>> * transformer: (string -> string) -> 'b
  /// Microsoft extension to the HTTP specification used in conjunction with WebDAV functionality.
  [<CustomOperation ("Translate")>]
  member Translate: context: Domain.IRequestContext<Domain.HeaderContext> * translate: string -> Domain.HeaderContext
  [<CustomOperation ("config_update")>]
  member Update: context: Domain.IRequestContext<#Domain.IUpdateConfig<'b>> * transformer: (Domain.Config -> Domain.Config) -> 'b
  [<CustomOperation ("print_update")>]
  member Update: context: Domain.IRequestContext<#Domain.IUpdatePrintHint<'b>> * transformer: (Domain.PrintHint -> Domain.PrintHint) -> 'b
  /// Specifies additional communications protocols that the client supports.
  [<CustomOperation ("Upgrade")>]
  member Upgrade: context: Domain.IRequestContext<Domain.HeaderContext> * upgrade: string -> Domain.HeaderContext
  [<CustomOperation ("config_useBaseUrl")>]
  member UseBaseUrl: context: Domain.IRequestContext<#Domain.IUpdateConfig<'b>> * baseUrl: string -> 'b
  [<CustomOperation ("print_useObjectFormatting")>]
  member UseObjectFormatting: context: Domain.IRequestContext<#Domain.IUpdatePrintHint<'b>> -> 'c when 'b :> Domain.IUpdatePrintHint<'c>
  /// The user agent string of the user agent
  [<CustomOperation ("UserAgent")>]
  member UserAgent: context: Domain.IRequestContext<Domain.HeaderContext> * userAgent: string -> Domain.HeaderContext
  /// Informs the server of proxies through which the request was sent
  [<CustomOperation ("Via")>]
  member Via: context: Domain.IRequestContext<Domain.HeaderContext> * server: string -> Domain.HeaderContext
  /// A general warning about possible problems with the entity body
  [<CustomOperation ("Warning")>]
  member Warning: context: Domain.IRequestContext<Domain.HeaderContext> * message: string -> Domain.HeaderContext
  [<CustomOperation ("print_withRequestPrintMode")>]
  member WithRequestPrintMode: context: Domain.IRequestContext<#Domain.IUpdatePrintHint<'b>> * updatePrintMode: (Domain.PrintMode<unit> -> Domain.PrintMode<unit>) -> 'b
  [<CustomOperation ("print_withResponseBody")>]
  member WithResponseBody: context: Domain.IRequestContext<#Domain.IUpdatePrintHint<'b>> * updateBodyPrintMode: (Domain.BodyPrintMode -> Domain.BodyPrintMode) -> 'b
  [<CustomOperation ("print_withResponseBodyExpanded")>]
  member WithResponseBodyExpanded: context: Domain.IRequestContext<#Domain.IUpdatePrintHint<'b>> -> 'b
  [<CustomOperation ("print_withResponseBodyFormat")>]
  member WithResponseBodyFormat: context: Domain.IRequestContext<#Domain.IUpdatePrintHint<'b>> * format: bool -> 'b
  [<CustomOperation ("print_withResponseBodyLength")>]
  member WithResponseBodyLength: context: Domain.IRequestContext<#Domain.IUpdatePrintHint<'b>> * maxLength: int -> 'b
  [<CustomOperation ("print_withResponsePrintMode")>]
  member WithResponsePrintMode: context: Domain.IRequestContext<#Domain.IUpdatePrintHint<'b>> * updatePrintMode: (Domain.PrintMode<Domain.BodyPrintMode> -> Domain.PrintMode<Domain.BodyPrintMode>) -> 'b
  /// Override HTTP method.
  [<CustomOperation ("XHTTPMethodOverride")>]
  member XHTTPMethodOverride: context: Domain.IRequestContext<Domain.HeaderContext> * httpMethod: string -> Domain.HeaderContext
  member Yield: 'a -> Domain.IRequestContext<'self>
  static member http: Domain.HeaderContext

```

### FsHttp.Dsl

```fsharp
namespace FsHttp
[<AutoOpen>]
module Dsl =
  [<RequireQualifiedAccess>]
  module HttpMethods =
    val connect: string
    val delete: string
    val get: string
    val head: string
    val options: string
    val patch: string
    val post: string
    val put: string
    val trace: string
  module HeaderContext =
    val create: unit -> Domain.HeaderContext
    val setUrl: method: string -> url: string -> context: Domain.HeaderContext -> Domain.HeaderContext
  [<AutoOpen>]
  module Http =
    val connect: url: string -> Domain.HeaderContext
    val delete: url: string -> Domain.HeaderContext
    val get: url: string -> Domain.HeaderContext
    val head: url: string -> Domain.HeaderContext
    val options: url: string -> Domain.HeaderContext
    val patch: url: string -> Domain.HeaderContext
    val post: url: string -> Domain.HeaderContext
    val put: url: string -> Domain.HeaderContext
    val trace: url: string -> Domain.HeaderContext
  module Header =
    /// Content-Types that are acceptable for the response
    val accept: contentType: string -> context: Domain.HeaderContext -> Domain.HeaderContext
    /// Character sets that are acceptable
    val acceptCharset: characterSets: string -> context: Domain.HeaderContext -> Domain.HeaderContext
    /// Acceptable version in time
    val acceptDatetime: dateTime: System.DateTime -> context: Domain.HeaderContext -> Domain.HeaderContext
    /// List of acceptable encodings. See HTTP compression.
    val acceptEncoding: encoding: string -> context: Domain.HeaderContext -> Domain.HeaderContext
    /// List of acceptable human languages for response
    val acceptLanguage: language: string -> context: Domain.HeaderContext -> Domain.HeaderContext
    /// Authorization credentials for HTTP authorization
    val authorization: credentials: string -> context: Domain.HeaderContext -> Domain.HeaderContext
    /// Authorization header using Bearer authorization token
    val authorizationBearer: token: string -> context: Domain.HeaderContext -> Domain.HeaderContext
    /// Authorization header using Basic (User/Password) authorization
    val authorizationUserPw: username: string -> password: string -> context: Domain.HeaderContext -> Domain.HeaderContext
    /// Used to specify directives that MUST be obeyed by all caching mechanisms along the request/response chain
    val cacheControl: control: string -> context: Domain.HeaderContext -> Domain.HeaderContext
    /// What type of connection the user-agent would prefer
    val connection: connection: string -> context: Domain.HeaderContext -> Domain.HeaderContext
    /// An HTTP cookie previously sent by the server with 'Set-Cookie'.
    val cookie: name: string -> value: string -> context: Domain.HeaderContext -> Domain.HeaderContext
    /// An HTTP cookie previously sent by the server with 'Set-Cookie' with
    /// the subset of URIs on the origin server to which this Cookie applies
    /// and the internet domain for which this Cookie is valid.
    val cookieForDomain: name: string -> value: string -> path: string -> domain: string -> context: Domain.HeaderContext -> Domain.HeaderContext
    /// An HTTP cookie previously sent by the server with 'Set-Cookie' with
    /// the subset of URIs on the origin server to which this Cookie applies.
    val cookieForPath: name: string -> value: string -> path: string -> context: Domain.HeaderContext -> Domain.HeaderContext
    /// The date and time that the message was sent
    val date: date: System.DateTime -> context: Domain.HeaderContext -> Domain.HeaderContext
    /// Indicates that particular server behaviors are required by the client
    val expect: behaviors: string -> context: Domain.HeaderContext -> Domain.HeaderContext
    /// Gives the date/time after which the response is considered stale
    val expires: dateTime: System.DateTime -> context: Domain.HeaderContext -> Domain.HeaderContext
    /// The email address of the user making the request
    val from: email: string -> context: Domain.HeaderContext -> Domain.HeaderContext
    /// Adds a header
    val header: name: string -> value: string -> context: Domain.HeaderContext -> Domain.HeaderContext
    /// Adds headers
    val headers: headers: (string * string) seq -> context: Domain.HeaderContext -> Domain.HeaderContext
    /// The domain name of the server (for virtual hosting), and the TCP port number on which the server is listening.
    /// The port number may be omitted if the port is the standard port for the service requested.
    val host: host: string -> context: Domain.HeaderContext -> Domain.HeaderContext
    /// Only perform the action if the client supplied entity matches the same entity on the server.
    /// This is mainly for methods like PUT to only update a resource if it has not been modified since the user last updated it. If-Match: "737060cd8c284d8af7ad3082f209582d" Permanent
    val ifMatch: entity: string -> context: Domain.HeaderContext -> Domain.HeaderContext
    /// Allows a 304 Not Modified to be returned if content is unchanged
    val ifModifiedSince: dateTime: System.DateTime -> context: Domain.HeaderContext -> Domain.HeaderContext
    /// Allows a 304 Not Modified to be returned if content is unchanged
    val ifNoneMatch: etag: string -> context: Domain.HeaderContext -> Domain.HeaderContext
    /// If the entity is unchanged, send me the part(s) that I am missing; otherwise, send me the entire new entity
    val ifRange: range: string -> context: Domain.HeaderContext -> Domain.HeaderContext
    /// Only send the response if the entity has not been modified since a specific time
    val ifUnmodifiedSince: dateTime: System.DateTime -> context: Domain.HeaderContext -> Domain.HeaderContext
    /// Specifies a parameter used into order to maintain a persistent connection
    val keepAlive: keepAlive: string -> context: Domain.HeaderContext -> Domain.HeaderContext
    /// Specifies the date and time at which the accompanying body data was last modified
    val lastModified: dateTime: System.DateTime -> context: Domain.HeaderContext -> Domain.HeaderContext
    /// Limit the number of times the message can be forwarded through proxies or gateways
    val maxForwards: count: int -> context: Domain.HeaderContext -> Domain.HeaderContext
    /// Initiates a request for cross-origin resource sharing (asks server for an 'Access-Control-Allow-Origin' response header)
    val origin: origin: string -> context: Domain.HeaderContext -> Domain.HeaderContext
    /// Implementation-specific headers that may have various effects anywhere along the request-response chain.
    val pragma: pragma: string -> context: Domain.HeaderContext -> Domain.HeaderContext
    /// Optional instructions to the server to control request processing. See RFC https://tools.ietf.org/html/rfc7240 for more details
    val prefer: prefer: string -> context: Domain.HeaderContext -> Domain.HeaderContext
    /// Authorization credentials for connecting to a proxy.
    val proxyAuthorization: credentials: string -> context: Domain.HeaderContext -> Domain.HeaderContext
    /// Adds a set of query parameters to the URL
    val query: queryParams: (string * string) list -> context: Domain.HeaderContext -> Domain.HeaderContext
    /// Request only part of an entity. Bytes are numbered from 0
    val range: start: int64 -> finish: int64 -> context: Domain.HeaderContext -> Domain.HeaderContext
    /// This is the address of the previous web page from which a link to the currently requested page was followed. (The word "referrer" is misspelled in the RFC as well as in most implementations.)
    val referer: referer: string -> context: Domain.HeaderContext -> Domain.HeaderContext
    /// The transfer encodings the user agent is willing to accept: the same values as for the response header
    /// Transfer-Encoding can be used, plus the "trailers" value (related to the "chunked" transfer method) to
    /// notify the server it expects to receive additional headers (the trailers) after the last, zero-sized, chunk.
    val te: te: string -> context: Domain.HeaderContext -> Domain.HeaderContext
    /// The Trailer general field value indicates that the given set of header fields is present in the trailer of a message encoded with chunked transfer-coding
    val trailer: trailer: string -> context: Domain.HeaderContext -> Domain.HeaderContext
    /// The TransferEncoding header indicates the form of encoding used to safely transfer the entity to the user.  The valid directives are one of: chunked, compress, deflate, gzip, or identity.
    val transferEncoding: directive: string -> context: Domain.HeaderContext -> Domain.HeaderContext
    /// Microsoft extension to the HTTP specification used in conjunction with WebDAV functionality.
    val translate: translate: string -> context: Domain.HeaderContext -> Domain.HeaderContext
    /// Specifies additional communications protocols that the client supports.
    val upgrade: upgrade: string -> context: Domain.HeaderContext -> Domain.HeaderContext
    /// The user agent string of the user agent
    val userAgent: userAgent: string -> context: Domain.HeaderContext -> Domain.HeaderContext
    /// Informs the server of proxies through which the request was sent
    val via: server: string -> context: Domain.HeaderContext -> Domain.HeaderContext
    /// A general warning about possible problems with the entity body
    val warning: message: string -> context: Domain.HeaderContext -> Domain.HeaderContext
    /// Override HTTP method.
    val xhttpMethodOverride: httpMethod: string -> context: Domain.HeaderContext -> Domain.HeaderContext
  module Body =
    val base64: base64: byte array -> context: Domain.IToBodyContext -> Domain.BodyContext
    val binary: data: byte array -> context: Domain.IToBodyContext -> Domain.BodyContext
    val content: defaultContentType: Domain.ContentType -> data: Domain.ContentData -> context: Domain.IToBodyContext -> Domain.BodyContext
    /// The type of encoding used on the data
    val contentEncoding: encoding: string -> context: Domain.IToBodyContext -> Domain.BodyContext
    /// The language the content is in
    val contentLanguage: language: string -> context: Domain.IToBodyContext -> Domain.BodyContext
    /// An alternate location for the returned data
    val contentLocation: location: string -> context: Domain.IToBodyContext -> Domain.BodyContext
    /// A Base64-encoded binary MD5 sum of the content of the request body
    val contentMD5: md5sum: string -> context: Domain.IToBodyContext -> Domain.BodyContext
    /// Where in a full body message this partial message belongs
    val contentRange: range: string -> context: Domain.IToBodyContext -> Domain.BodyContext
    /// The MIME type of the body of the request (used with POST and PUT requests) with an optional encoding
    val contentType: contentType: string -> charset: System.Text.Encoding option -> context: Domain.IToBodyContext -> Domain.BodyContext
    val enumerable: sequence: byte seq -> context: Domain.IToBodyContext -> Domain.BodyContext
    val file: path: string -> context: Domain.IToBodyContext -> Domain.BodyContext
    val formUrlEncoded: data: (string * string) list -> context: Domain.IToBodyContext -> Domain.BodyContext
    /// Adds a header
    val header: name: string -> value: string -> context: Domain.IToBodyContext -> Domain.BodyContext
    val json: json: string -> context: Domain.IToBodyContext -> Domain.BodyContext
    val jsonSerialize: instance: 'a -> context: Domain.IToBodyContext -> Domain.BodyContext
    val jsonSerializeWith: options: System.Text.Json.JsonSerializerOptions -> instance: 'a -> context: Domain.IToBodyContext -> Domain.BodyContext
    val stream: stream: System.IO.Stream -> context: Domain.IToBodyContext -> Domain.BodyContext
    val text: text: string -> context: Domain.IToBodyContext -> Domain.BodyContext
  module MultipartElement =
    /// The MIME type of the body of the request (used with POST and PUT requests)
    val contentType: contentType: string -> charset: System.Text.Encoding option -> context: Domain.MultipartElementContext -> Domain.MultipartElementContext
  module Multipart =
    val binaryPart: value: byte array -> name: string -> fileName: string option -> context: Domain.IToMultipartContext -> Domain.MultipartElementContext
    val enumerablePart: value: byte seq -> name: string -> fileName: string option -> context: Domain.IToMultipartContext -> Domain.MultipartElementContext
    val filePart: path: string -> name: string option -> fileName: string option -> context: Domain.IToMultipartContext -> Domain.MultipartElementContext
    val streamPart: value: System.IO.Stream -> name: string -> fileName: string option -> context: Domain.IToMultipartContext -> Domain.MultipartElementContext
    val textPart: value: string -> name: string -> fileName: string option -> context: Domain.IToMultipartContext -> Domain.MultipartElementContext
  module Config =
    val cancellationToken: cancellationToken: System.Threading.CancellationToken -> context: Domain.IUpdateConfig<'a> -> 'a
    val decompressionMethods: decompressionMethods: System.Net.DecompressionMethods list -> context: Domain.IUpdateConfig<'a> -> 'a
    val ignoreCertIssues: context: Domain.IUpdateConfig<'a> -> 'a
    val noDecompression: context: Domain.IUpdateConfig<'a> -> 'a
    val noTimeout: context: Domain.IUpdateConfig<'a> -> 'a
    val proxy: url: string -> context: Domain.IUpdateConfig<'a> -> 'a
    val proxyWithCredentials: url: string -> credentials: System.Net.ICredentials -> context: Domain.IUpdateConfig<'a> -> 'a
    val set: config: Domain.Config -> context: Domain.IUpdateConfig<'a> -> 'a
    val setHttpClientFactory: httpClientFactory: (Domain.Config -> System.Net.Http.HttpClient) -> context: Domain.IUpdateConfig<'a> -> 'a
    val timeout: value: System.TimeSpan -> context: Domain.IUpdateConfig<'a> -> 'a
    val timeoutInSeconds: value: float -> context: Domain.IUpdateConfig<'a> -> 'a
    val transformHeader: transformer: (Domain.Header -> Domain.Header) -> context: Domain.IUpdateConfig<'a> -> 'a
    val transformHttpClient: transformer: (System.Net.Http.HttpClient -> System.Net.Http.HttpClient) -> context: Domain.IUpdateConfig<'a> -> 'a
    val transformHttpClientHandler: transformer: (System.Net.Http.SocketsHttpHandler -> System.Net.Http.SocketsHttpHandler) -> context: Domain.IUpdateConfig<'a> -> 'a
    val transformHttpRequestMessage: transformer: (System.Net.Http.HttpRequestMessage -> System.Net.Http.HttpRequestMessage) -> context: Domain.IUpdateConfig<'a> -> 'a
    val transformUrl: transformer: (string -> string) -> context: Domain.IUpdateConfig<'a> -> 'a
    val update: transformer: (Domain.Config -> Domain.Config) -> context: Domain.IUpdateConfig<'a> -> 'a
    val useBaseUrl: baseUrl: string -> context: Domain.IUpdateConfig<'a> -> 'a
  module Print =
    val headerOnly: context: Domain.IUpdatePrintHint<'a> -> 'a
    val set: printHint: Domain.PrintHint -> context: Domain.IUpdatePrintHint<'a> -> 'a
    val update: transformer: (Domain.PrintHint -> Domain.PrintHint) -> context: Domain.IUpdatePrintHint<'a> -> 'a
    val useObjectFormatting: context: Domain.IUpdatePrintHint<#Domain.IUpdatePrintHint<'b>> -> 'b
    val withRequestPrintMode: updatePrintMode: (Domain.PrintMode<unit> -> Domain.PrintMode<unit>) -> context: Domain.IUpdatePrintHint<'a> -> 'a
    val withResponseBody: updateBodyPrintMode: (Domain.BodyPrintMode -> Domain.BodyPrintMode) -> context: Domain.IUpdatePrintHint<'a> -> 'a
    val withResponseBodyExpanded: context: Domain.IUpdatePrintHint<'a> -> 'a
    val withResponseBodyFormat: format: bool -> context: Domain.IUpdatePrintHint<'a> -> 'a
    val withResponseBodyLength: maxLength: int -> context: Domain.IUpdatePrintHint<'a> -> 'a
    val withResponsePrintMode: updatePrintMode: (Domain.PrintMode<Domain.BodyPrintMode> -> Domain.PrintMode<Domain.BodyPrintMode>) -> context: Domain.IUpdatePrintHint<'a> -> 'a

```

### FsHttp.FsiInit

```fsharp
namespace FsHttp
module FsiInit =
  type InitResult =
    | Uninitialized
    | Initialized
    | NoFsiObjectFound
    | IsNotInteractive
    | InitializationError of System.Exception
  val doInit: unit -> InitResult
  val init: unit -> unit
```

### FsHttp.Print

```fsharp
namespace FsHttp
[<AutoOpen>]
module Print =
  module Request =
    val print: request: Domain.IToRequest -> string
  module Response =
    val print: response: Domain.Response -> string
```

### FsHttp.Request

```fsharp
namespace FsHttp
module Request =
  val addressToString: request: Domain.Request -> string
  val getAddressDefaults: request: Domain.Request -> string * System.Net.Http.HttpMethod
  /// Sends a request synchronously.
  val send: request: Domain.IToRequest -> Domain.Response
  /// Sends a request asynchronously.
  val sendAsync: request: Domain.IToRequest -> Async<Domain.Response>
  /// Sends a request asynchronously.
  val sendTAsync: request: Domain.IToRequest -> System.Threading.Tasks.Task<Domain.Response>
  /// Builds an asynchronous request, without sending it.
  val toAsync: cancellationTokenOverride: System.Threading.CancellationToken option -> context: Domain.IToRequest -> Async<Domain.Response>
  val toHttpRequestMessage: request: Domain.IToRequest -> System.Net.Http.HttpRequestMessage
  val toRequest: request: Domain.IToRequest -> Domain.Request
  /// Transforms a Request into a System.Net.Http.HttpRequestMessage.
  val toRequestAndMessage: request: Domain.IToRequest -> Domain.Request * System.Net.Http.HttpRequestMessage

```

### FsHttp.Response

```fsharp
namespace FsHttp
module Response =
  val asOriginalHttpRequestMessage: response: Domain.Response -> System.Net.Http.HttpRequestMessage
  val asOriginalHttpResponseMessage: response: Domain.Response -> System.Net.Http.HttpResponseMessage
  val assert1xx: response: Domain.Response -> Domain.Response
  val assert2xx: response: Domain.Response -> Domain.Response
  val assert3xx: response: Domain.Response -> Domain.Response
  val assert4xx: response: Domain.Response -> Domain.Response
  val assert5xx: response: Domain.Response -> Domain.Response
  val assert9xx: response: Domain.Response -> Domain.Response
  val assertBadRequest: response: Domain.Response -> Domain.Response
  val assertForbidden: response: Domain.Response -> Domain.Response
  val assertHttpStatusCode: code: System.Net.HttpStatusCode -> response: Domain.Response -> Domain.Response
  val assertHttpStatusCodes: codes: System.Net.HttpStatusCode list -> response: Domain.Response -> Domain.Response
  val assertNoContent: response: Domain.Response -> Domain.Response
  val assertNotFound: response: Domain.Response -> Domain.Response
  val assertOk: response: Domain.Response -> Domain.Response
  val assertStatusCode: code: int -> response: Domain.Response -> Domain.Response
  val assertStatusCodes: codes: int list -> response: Domain.Response -> Domain.Response
  val assertUnauthorized: response: Domain.Response -> Domain.Response
  val deserializeJson: response: Domain.Response -> 'a
  val deserializeJsonAsync: response: Domain.Response -> Async<'a>
  val deserializeJsonTAsync: cancellationToken: System.Threading.CancellationToken -> response: Domain.Response -> System.Threading.Tasks.Task<'a>
  val deserializeJsonWith: options: System.Text.Json.JsonSerializerOptions -> response: Domain.Response -> 'a
  val deserializeJsonWithAsync: options: System.Text.Json.JsonSerializerOptions -> response: Domain.Response -> Async<'a>
  val deserializeJsonWithTAsync: options: System.Text.Json.JsonSerializerOptions -> cancellationToken: System.Threading.CancellationToken -> response: Domain.Response -> System.Threading.Tasks.Task<'a>
  val expectHttpStatusCode: code: System.Net.HttpStatusCode -> (Domain.Response -> Result<Domain.Response,Domain.StatusCodeExpectation>)
  val expectHttpStatusCodes: codes: System.Net.HttpStatusCode list -> response: Domain.Response -> Result<Domain.Response,Domain.StatusCodeExpectation>
  val expectStatusCode: code: int -> (Domain.Response -> Result<Domain.Response,Domain.StatusCodeExpectation>)
  val expectStatusCodes: codes: int list -> (Domain.Response -> Result<Domain.Response,Domain.StatusCodeExpectation>)
  /// Starts serializing the content stream into a buffer as a background task.
  val loadContent: response: Domain.Response -> Domain.Response
  val parseAsync: parserName: string -> parse: (System.IO.Stream -> System.Threading.CancellationToken -> Async<'a>) -> response: Domain.Response -> Async<'a>
  val saveFile: fileName: string -> response: Domain.Response -> unit
  val saveFileAsync: fileName: string -> response: Domain.Response -> Async<unit>
  val saveFileTAsync: fileName: string -> cancellationToken: System.Threading.CancellationToken -> response: Domain.Response -> System.Threading.Tasks.Task<unit>
  val toBytes: response: Domain.Response -> byte array
  val toBytesAsync: response: Domain.Response -> Async<byte array>
  val toBytesTAsync: cancellationToken: System.Threading.CancellationToken -> response: Domain.Response -> System.Threading.Tasks.Task<byte array>
  val toFormattedText: response: Domain.Response -> string
  /// Tries to convert the response content according to it's type to a formatted string.
  val toFormattedTextAsync: response: Domain.Response -> Async<string>
  val toFormattedTextTAsync: cancellationToken: System.Threading.CancellationToken -> response: Domain.Response -> System.Threading.Tasks.Task<string>
  val toJson: response: Domain.Response -> System.Text.Json.JsonElement
  val toJsonArray: response: Domain.Response -> System.Text.Json.JsonElement array
  val toJsonArrayAsync: response: Domain.Response -> Async<System.Text.Json.JsonElement array>
  val toJsonArrayTAsync: cancellationToken: System.Threading.CancellationToken -> response: Domain.Response -> System.Threading.Tasks.Task<System.Text.Json.JsonElement array>
  val toJsonArrayWith: options: System.Text.Json.JsonDocumentOptions -> response: Domain.Response -> System.Text.Json.JsonElement array
  val toJsonArrayWithAsync: options: System.Text.Json.JsonDocumentOptions -> response: Domain.Response -> Async<System.Text.Json.JsonElement array>
  val toJsonArrayWithTAsync: options: System.Text.Json.JsonDocumentOptions -> cancellationToken: System.Threading.CancellationToken -> response: Domain.Response -> System.Threading.Tasks.Task<System.Text.Json.JsonElement array>
  val toJsonAsync: response: Domain.Response -> Async<System.Text.Json.JsonElement>
  val toJsonDocument: response: Domain.Response -> System.Text.Json.JsonDocument
  val toJsonDocumentAsync: response: Domain.Response -> Async<System.Text.Json.JsonDocument>
  val toJsonDocumentTAsync: cancellationToken: System.Threading.CancellationToken -> response: Domain.Response -> System.Threading.Tasks.Task<System.Text.Json.JsonDocument>
  val toJsonDocumentWith: options: System.Text.Json.JsonDocumentOptions -> response: Domain.Response -> System.Text.Json.JsonDocument
  val toJsonDocumentWithAsync: options: System.Text.Json.JsonDocumentOptions -> response: Domain.Response -> Async<System.Text.Json.JsonDocument>
  val toJsonDocumentWithTAsync: options: System.Text.Json.JsonDocumentOptions -> cancellationToken: System.Threading.CancellationToken -> response: Domain.Response -> System.Threading.Tasks.Task<System.Text.Json.JsonDocument>
  val toJsonList: response: Domain.Response -> System.Text.Json.JsonElement list
  val toJsonListAsync: response: Domain.Response -> Async<System.Text.Json.JsonElement list>
  val toJsonListTAsync: cancellationToken: System.Threading.CancellationToken -> response: Domain.Response -> System.Threading.Tasks.Task<System.Text.Json.JsonElement list>
  val toJsonListWith: options: System.Text.Json.JsonDocumentOptions -> response: Domain.Response -> System.Text.Json.JsonElement list
  val toJsonListWithAsync: options: System.Text.Json.JsonDocumentOptions -> response: Domain.Response -> Async<System.Text.Json.JsonElement list>
  val toJsonListWithTAsync: options: System.Text.Json.JsonDocumentOptions -> cancellationToken: System.Threading.CancellationToken -> response: Domain.Response -> System.Threading.Tasks.Task<System.Text.Json.JsonElement list>
  val toJsonSeq: response: Domain.Response -> System.Text.Json.JsonElement.ArrayEnumerator
  val toJsonSeqAsync: response: Domain.Response -> Async<System.Text.Json.JsonElement.ArrayEnumerator>
  val toJsonSeqTAsync: cancellationToken: System.Threading.CancellationToken -> response: Domain.Response -> System.Threading.Tasks.Task<System.Text.Json.JsonElement.ArrayEnumerator>
  val toJsonSeqWith: options: System.Text.Json.JsonDocumentOptions -> response: Domain.Response -> System.Text.Json.JsonElement.ArrayEnumerator
  val toJsonSeqWithAsync: options: System.Text.Json.JsonDocumentOptions -> response: Domain.Response -> Async<System.Text.Json.JsonElement.ArrayEnumerator>
  val toJsonSeqWithTAsync: options: System.Text.Json.JsonDocumentOptions -> cancellationToken: System.Threading.CancellationToken -> response: Domain.Response -> System.Threading.Tasks.Task<System.Text.Json.JsonElement.ArrayEnumerator>
  val toJsonTAsync: cancellationToken: System.Threading.CancellationToken -> response: Domain.Response -> System.Threading.Tasks.Task<System.Text.Json.JsonElement>
  val toJsonWith: options: System.Text.Json.JsonDocumentOptions -> response: Domain.Response -> System.Text.Json.JsonElement
  val toJsonWithAsync: options: System.Text.Json.JsonDocumentOptions -> response: Domain.Response -> Async<System.Text.Json.JsonElement>
  val toJsonWithTAsync: options: System.Text.Json.JsonDocumentOptions -> cancellationToken: System.Threading.CancellationToken -> response: Domain.Response -> System.Threading.Tasks.Task<System.Text.Json.JsonElement>
  val toResult: response: Domain.Response -> Result<Domain.Response,Domain.Response>
  val toStream: response: Domain.Response -> System.IO.Stream
  val toStreamAsync: response: Domain.Response -> Async<System.IO.Stream>
  val toStreamTAsync: cancellationToken: System.Threading.CancellationToken -> response: Domain.Response -> System.Threading.Tasks.Task<System.IO.Stream>
  val toString: maxLength: int option -> response: Domain.Response -> string
  val toStringAsync: maxLength: int option -> response: Domain.Response -> Async<string>
  val toStringTAsync: maxLength: int option -> cancellationToken: System.Threading.CancellationToken -> response: Domain.Response -> System.Threading.Tasks.Task<string>
  val toText: response: Domain.Response -> string
  val toTextAsync: response: Domain.Response -> Async<string>
  val toTextTAsync: cancellationToken: System.Threading.CancellationToken -> response: Domain.Response -> System.Threading.Tasks.Task<string>
  val toXml: response: Domain.Response -> System.Xml.Linq.XDocument
  val toXmlAsync: response: Domain.Response -> Async<System.Xml.Linq.XDocument>
  val toXmlTAsync: cancellationToken: System.Threading.CancellationToken -> response: Domain.Response -> System.Threading.Tasks.Task<System.Xml.Linq.XDocument>

```

### FsHttp.GlobalConfig

```fsharp
namespace FsHttp
module GlobalConfig =
  type GlobalConfigWrapper =
    interface Domain.IUpdatePrintHint<GlobalConfigWrapper>
    interface Domain.IUpdateConfig<GlobalConfigWrapper>
    new: config: Domain.Config option * printHint: Domain.PrintHint option -> GlobalConfigWrapper
    member Config: Domain.Config
    member PrintHint: Domain.PrintHint
  module Json =
    val mutable defaultJsonDocumentOptions: System.Text.Json.JsonDocumentOptions
    val mutable defaultJsonSerializerOptions: System.Text.Json.JsonSerializerOptions
  new: config: Domain.Config option * printHint: Domain.PrintHint option -> GlobalConfigWrapper
  member Config: Domain.Config
  member PrintHint: Domain.PrintHint
  override UpdateConfig: transformConfig: (Domain.Config -> Domain.Config) -> GlobalConfigWrapper
  override UpdatePrintHint: transformPrintHint: (Domain.PrintHint -> Domain.PrintHint) -> GlobalConfigWrapper
  val defaults: GlobalConfigWrapper
  val set: config: GlobalConfigWrapper -> unit

```

### FsHttp.MimeTypes

```fsharp
namespace FsHttp
module MimeTypes =
  val applicationJson: string
  val defaultMimeType: string
  val extToMimeType: (string * string) list
  val guessMimeTypeFromPath: path: string -> defaultValue: string -> string
  val octetStream: string
  val textPlain: string

```

### FsHttp.SystemTextJsonExtensions

```fsharp
namespace FsHttp
[<AutoOpen>]
module SystemTextJsonExtensions =
  type JsonElementExtensions =
    static member GetList: this: System.Text.Json.JsonElement -> System.Text.Json.JsonElement list
    static member GetListOf: this: System.Text.Json.JsonElement -> 'a list
    static member ObjValue: this: System.Text.Json.JsonElement -> obj
  type JsonPropertyExtensions =
    static member ObjValue: this: System.Text.Json.JsonProperty -> obj
  static member GetList: this: System.Text.Json.JsonElement -> System.Text.Json.JsonElement list
  static member GetListOf: this: System.Text.Json.JsonElement -> 'a list
  static member ObjValue: this: System.Text.Json.JsonElement -> obj
  static member ObjValue: this: System.Text.Json.JsonProperty -> obj

```

### FsHttp.Helper

```fsharp
namespace FsHttp
module Helper =
  [<RequireQualifiedAccess>]
  module Encoding =
    val base64: System.Text.Encoding
  [<RequireQualifiedAccess>]
  module Async =
    val map: f: ('a -> 'b) -> x: Async<'a> -> Async<'b>
  [<RequireQualifiedAccess>]
  module Map =
    val union: m1: Map<'k,'v> -> s: ('k * 'v) seq -> Map<'k,'v> when 'k: comparison
  [<RequireQualifiedAccess>]
  module Result =
    val getValueOrThrow: ex: ('b -> #System.Exception) -> r: Result<'a0,'b> -> 'a0
  [<RequireQualifiedAccess>]
  module String =
    val fromBase64: s: string -> string
    val substring: maxLength: int -> s: string -> string
    val toBase64: s: string -> string
    val urlEncode: s: string -> string
  [<RequireQualifiedAccess>]
  module Url =
    val combine: url1: string -> url2: string -> string
  [<RequireQualifiedAccess>]
  module Stream =
    val copyToAsync: target: System.IO.Stream -> source: System.IO.Stream -> Async<unit>
    val copyToCallbackAsync: target: System.IO.Stream -> callback: (int -> unit) -> source: System.IO.Stream -> Async<unit>
    val copyToCallbackTAsync: target: System.IO.Stream -> callback: (int -> unit) -> source: System.IO.Stream -> System.Threading.Tasks.Task<unit>
    val copyToTAsync: target: System.IO.Stream -> source: System.IO.Stream -> System.Threading.Tasks.Task<unit>
    val readUtf8StringAsync: maxLen: int -> stream: System.IO.Stream -> Async<string>
    val readUtf8StringTAsync: maxLength: int -> stream: System.IO.Stream -> System.Threading.Tasks.Task<string>
    val saveFileAsync: fileName: string -> source: System.IO.Stream -> Async<unit>
    val saveFileTAsync: fileName: string -> source: System.IO.Stream -> System.Threading.Tasks.Task<unit>
    val toBytesAsync: source: System.IO.Stream -> Async<byte array>
    val toBytesTAsync: source: System.IO.Stream -> System.Threading.Tasks.Task<byte array>
    val toStringUtf8Async: source: System.IO.Stream -> Async<string>
    val toStringUtf8TAsync: source: System.IO.Stream -> System.Threading.Tasks.Task<string>
  type EnumerableStream =
    inherit System.IO.Stream
    new: source: byte seq -> EnumerableStream
    override Dispose: disposing: bool -> unit
    override Flush: unit -> unit
    override Read: buffer: byte array * offset: int * count: int -> int
    override Seek: int64 * System.IO.SeekOrigin -> int64
    override SetLength: int64 -> unit
    override Write: byte array * int * int -> unit
    override CanRead: bool
    override CanSeek: bool
    override CanWrite: bool
    override Length: int64
    override Position: int64 with get, set
  new: source: byte seq -> EnumerableStream
  override CanRead: bool
  override CanSeek: bool
  override CanWrite: bool
  override Dispose: disposing: bool -> unit
  override Flush: unit -> unit
  override Length: int64
  override Position: int64
  override Position: int64 with set
  override Read: buffer: byte array * offset: int * count: int -> int
  override Seek: int64 * System.IO.SeekOrigin -> int64
  override SetLength: int64 -> unit
  override Write: byte array * int * int -> unit
  member append: s: string -> unit
  member appendLine: s: string -> unit
  member appendSection: s: string -> unit
  member newLine: unit -> unit

```

### FsHttp.DomainExtensions

```fsharp
namespace FsHttp
[<AutoOpen>]
module DomainExtensions =
  member ToMediaHeaderValue: unit -> System.Net.Http.Headers.MediaTypeHeaderValue
  member ToUriStringWithDefault: defaultValue: string -> string

```

### FsHttp.Fsi

```fsharp
namespace FsHttp
module Fsi =
  val disableDebugLogs: unit -> unit
  val enableDebugLogs: unit -> unit
  val logfn: message: Printf.StringFormat<'a,unit> -> 'a

```

### FsHttp.Domain

```fsharp
namespace FsHttp
[<AutoOpen>]
module Domain =
  type StatusCodeExpectation =
    {
      expected: System.Net.HttpStatusCode list
      actual: System.Net.HttpStatusCode
    }
  exception StatusCodeExpectedxception of StatusCodeExpectation
  type BodyPrintMode =
    {
      format: bool
      maxLength: int option
    }
  type PrintMode<'bodyPrintMode> =
    | AsObject
    | HeadersOnly
    | HeadersAndBody of BodyPrintMode
  type PrintHint =
    {
      requestPrintMode: PrintMode<unit>
      responsePrintMode: PrintMode<BodyPrintMode>
    }
  type CertErrorStrategy =
    | Default
    | AlwaysAccept
  type Proxy =
    {
      url: string
      credentials: System.Net.ICredentials option
    }
  type Config =
    {
      timeout: System.TimeSpan option
      defaultDecompressionMethods: System.Net.DecompressionMethods list
      headerTransformers: (Header -> Header) list
      httpMessageTransformers: (System.Net.Http.HttpRequestMessage -> System.Net.Http.HttpRequestMessage) list
      httpClientHandlerTransformers: (System.Net.Http.SocketsHttpHandler -> System.Net.Http.SocketsHttpHandler) list
      httpClientTransformers: (System.Net.Http.HttpClient -> System.Net.Http.HttpClient) list
      httpCompletionOption: System.Net.Http.HttpCompletionOption
      proxy: Proxy option
      certErrorStrategy: CertErrorStrategy
      httpClientFactory: (Config -> System.Net.Http.HttpClient)
      bufferResponseContent: bool
      cancellationToken: System.Threading.CancellationToken
    }
  type ConfigTransformer = Config -> Config
  type PrintHintTransformer = PrintHint -> PrintHint
  type FsHttpTarget =
    {
      method: System.Net.Http.HttpMethod option
      address: string option
      additionalQueryParams: (string * string) list
    }
  type Header =
    {
      target: FsHttpTarget
      headers: Map<string,string>
      cookies: System.Net.Cookie list
    }
  type BodyContent =
    | Empty
    | Single of SinglepartContent
    | Multi of MultipartContent
  type SinglepartContent =
    {
      contentElement: ContentElement
      headers: Map<string,string>
    }
  type MultipartContent =
    {
      partElements: MultipartElement list
      headers: Map<string,string>
    }
  type MultipartElement =
    {
      name: string
      content: ContentElement
      fileName: string option
    }
  type ContentData =
    | TextContent of string
    | BinaryContent of byte array
    | StreamContent of System.IO.Stream
    | FormUrlEncodedContent of Map<string,string>
    | FileContent of string
  type ContentType =
    {
      value: string
      charset: System.Text.Encoding option
    }
  type ContentElement =
    {
      contentData: ContentData
      explicitContentType: ContentType option
    }
  type Request =
    {
      header: Header
      content: BodyContent
      config: Config
      printHint: PrintHint
    }
  type IToRequest =
    abstract ToRequest: unit -> Request
  type IUpdateConfig<'self> =
    abstract UpdateConfig: (Config -> Config) -> 'self
  type IUpdatePrintHint<'self> =
    abstract UpdatePrintHint: (PrintHint -> PrintHint) -> 'self
  type IRequestContext<'self> =
    abstract Self: 'self
  type IToBodyContext =
    inherit IToRequest
    abstract ToBodyContext: unit -> BodyContext
  type IToMultipartContext =
    inherit IToRequest
    abstract ToMultipartContext: unit -> MultipartContext
  type HeaderContext =
    {
      header: Header
      config: Config
      printHint: PrintHint
    }
    interface IToMultipartContext
    interface IToBodyContext
    interface IToRequest
    interface IUpdatePrintHint<HeaderContext>
    interface IUpdateConfig<HeaderContext>
    interface IRequestContext<HeaderContext>
  type BodyContext =
    {
      header: Header
      bodyContent: SinglepartContent
      config: Config
      printHint: PrintHint
    }
    interface IToBodyContext
    interface IToRequest
    interface IUpdatePrintHint<BodyContext>
    interface IUpdateConfig<BodyContext>
    interface IRequestContext<BodyContext>
  type MultipartContext =
    {
      header: Header
      multipartContent: MultipartContent
      config: Config
      printHint: PrintHint
    }
    interface IToMultipartContext
    interface IToRequest
    interface IUpdatePrintHint<MultipartContext>
    interface IUpdateConfig<MultipartContext>
    interface IRequestContext<MultipartContext>
  type MultipartElementContext =
    {
      parent: MultipartContext
      part: MultipartElement
    }
    interface IToMultipartContext
    interface IToRequest
    interface IUpdatePrintHint<MultipartElementContext>
    interface IUpdateConfig<MultipartElementContext>
    interface IRequestContext<MultipartElementContext>
  type Response =
    {
      request: Request
      requestMessage: System.Net.Http.HttpRequestMessage
      content: System.Net.Http.HttpContent
      headers: System.Net.Http.Headers.HttpResponseHeaders
      reasonPhrase: string
      statusCode: System.Net.HttpStatusCode
      version: System.Version
      printHint: PrintHint
      originalHttpRequestMessage: System.Net.Http.HttpRequestMessage
      originalHttpResponseMessage: System.Net.Http.HttpResponseMessage
      dispose: (unit -> unit)
    }
    interface System.IDisposable
    interface IUpdatePrintHint<Response>
  override Dispose: unit -> unit
  abstract Self: 'self
  override Self: HeaderContext
  override Self: BodyContext
  override Self: MultipartContext
  override Self: MultipartElementContext
  abstract ToBodyContext: unit -> BodyContext
  override ToBodyContext: unit -> BodyContext
  override ToBodyContext: unit -> BodyContext
  abstract ToMultipartContext: unit -> MultipartContext
  override ToMultipartContext: unit -> MultipartContext
  override ToMultipartContext: unit -> MultipartContext
  override ToMultipartContext: unit -> MultipartContext
  abstract ToRequest: unit -> Request
  override ToRequest: unit -> Request
  override ToRequest: unit -> Request
  override ToRequest: unit -> Request
  override ToRequest: unit -> Request
  abstract UpdateConfig: (Config -> Config) -> 'self
  override UpdateConfig: transformConfig: (Config -> Config) -> HeaderContext
  override UpdateConfig: transformConfig: (Config -> Config) -> BodyContext
  override UpdateConfig: transformConfig: (Config -> Config) -> MultipartContext
  override UpdateConfig: transformConfig: (Config -> Config) -> MultipartElementContext
  abstract UpdatePrintHint: (PrintHint -> PrintHint) -> 'self
  override UpdatePrintHint: transformPrintHint: (PrintHint -> PrintHint) -> HeaderContext
  override UpdatePrintHint: transformPrintHint: (PrintHint -> PrintHint) -> BodyContext
  override UpdatePrintHint: transformPrintHint: (PrintHint -> PrintHint) -> MultipartContext
  override UpdatePrintHint: transformPrintHint: (PrintHint -> PrintHint) -> MultipartElementContext
  override UpdatePrintHint: transformPrintHint: (PrintHint -> PrintHint) -> Response

```
