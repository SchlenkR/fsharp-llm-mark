# FSharp.Data 8.2.0

Source: https://github.com/fsprojects/FSharp.Data at 29b79a7ce3c8cff9862a599bca2e5fd9a5e67588. License: Apache License 2.0, FSharp.Data contributors.

## Guide

```fsharp
#if FSX
#r "nuget: FSharp.Data,{{fsdocs-package-version}}"
#endif

#if IPYNB
#r "nuget: FSharp.Data,{{fsdocs-package-version}}"

Formatter.SetPreferredMimeTypesFor(typeof<obj>, "text/plain")
Formatter.Register(fun (x: obj) (writer: TextWriter) -> fprintfn writer "%120A" x)
#endif
```

# JSON Type Provider

This article demonstrates how to use the JSON Type Provider to access JSON files
in a statically typed way. We first look at how the structure is inferred and then
demonstrate the provider by parsing data from WorldBank and Twitter.

The JSON Type Provider provides statically typed access to JSON documents.
It takes a sample document as an input (or a document containing a JSON array of samples).
The generated type can then be used to read files with the same structure.

If the loaded file does not match the structure of the sample, a runtime error may occur
(but only when explicitly accessing an element incompatible with the original sample — e.g. if it is no longer present).

## Introducing the provider


<div class="container-fluid" style="margin:15px 0px 15px 0px;">
    <div class="row-fluid">
        <div class="span1"></div>
        <div class="span10" id="anim-holder">
            <a id="lnk" href="../images/json.gif"><img id="anim" src="../images/json.gif" /></a>
        </div>
        <div class="span1"></div>
    </div>
</div>

To use this type provider, reference the `FSharp.Data` NuGet package. Open the namespace:

```fsharp
open FSharp.Data
```

### Inferring types from the sample

The `JsonProvider<...>` takes one static parameter of type `string`. The parameter can
be _either_ a sample string _or_ a sample file (relative to the current folder or online
accessible via `http` or `https`). It is not likely that this could lead to ambiguities.

The following sample passes a small JSON string to the provider:

```fsharp
type Simple = JsonProvider<""" { "name":"John", "age":94 } """>
let simple = Simple.Parse(""" { "name":"Tomas", "age":4 } """)
simple.Age
simple.Name
```

You can see that the generated type has two properties - `Age` of type `int` and `Name` of
type `string`. The provider successfully infers the types from the sample and exposes the
fields as properties (with PascalCase name to follow standard naming conventions).


### Inferring numeric types

In the previous case, the sample document simply contained an integer and so the provider
inferred the type `int`. Sometimes, the types in the sample document (or a list of samples)
may not match exactly. For example, a list may mix integers and floats:

```fsharp
type Numbers = JsonProvider<""" [1, 2, 3, 3.14] """>
let nums = Numbers.Parse(""" [1.2, 45.1, 98.2, 5] """)
let total = nums |> Seq.sum
```

When the sample is a collection, the type provider generates a type that can be used to store
all values in the sample. In this case, the resulting type is `decimal`, because one
of the values is not an integer. In general, the provider supports (and prefers them
in this order): `int`, `int64`, `decimal` and `float`.

Other primitive types cannot be combined into a single type. For example, if the list contains
numbers _and_ strings. In this case, the provider generates two methods that can be used
to get values that match one of the types:

```fsharp
type Mixed = JsonProvider<""" [1, 2, "hello", "world"] """>
let mixed = Mixed.Parse(""" [4, 5, "hello", "world" ] """)

mixed.Numbers |> Seq.sum
mixed.Strings |> String.concat ", "
```

As you can see, the `Mixed` type has properties `Numbers` and `Strings` that
return only `int` and `string` values from the collection. This means that we get
type-safe access to the values, but not in the original order (if order matters, then
you can use the `mixed.JsonValue` property to get the underlying `JsonValue` and
process it dynamically as described in [the documentation for `JsonValue`](JsonValue.html).

### Inferring date types

String values in JSON that look like dates are inferred as `DateTime` or `DateTimeOffset`.
On .NET 6 and later, when you set `PreferDateOnly = true`, strings that represent a date without a time component (e.g. `"2023-01-15"`)
are inferred as `DateOnly`, and time-only strings are inferred as `TimeOnly`. By default (`PreferDateOnly = false`),
all dates are inferred as `DateTime` for backward compatibility.

Set `PreferDateTimeOffset = true` to infer all date-time values (that would otherwise be `DateTime`) as `DateTimeOffset`.
Values that already contain an explicit timezone offset (e.g. `"2023-06-15T10:30:00+05:30"`) are always inferred as
`DateTimeOffset` regardless of this flag.

### Inferring record types

Now let's look at a sample JSON document that contains a list of records. The
following example uses two records - one with `name` and `age` and the second with just
`name`. If a property is missing, then the provider infers it as optional.

If we want to just use the same text used for the schema at runtime, we can use the `GetSamples` method:

```fsharp
type People =
    JsonProvider<"""
  [ { "name":"John", "age":94 },
    { "name":"Tomas" } ] """>

for item in People.GetSamples() do
    printf "%s " item.Name
    item.Age |> Option.iter (printf "(%d)")
    printfn ""
```

The inferred type for `items` is a collection of (anonymous) JSON entities - each entity
has properties `Name` and `Age`. As `Age` is unavailable for all records in the sample
data set, it is inferred as `option<int>`. The above sample uses `Option.iter` to print
the value only when it is available.

In the previous case, the values of individual properties had common types - `string`
for the `Name` property and numeric type for `Age`. However, what if the property of
a record can have multiple different types? In that case, the type provider behaves
as follows:

```fsharp
type Values = JsonProvider<""" [{"value":94 }, {"value":"Tomas" }] """>

for item in Values.GetSamples() do
    match item.Value.Number, item.Value.String with
    | Some num, _ -> printfn "Numeric: %d" num
    | _, Some str -> printfn "Text: %s" str
    | _ -> printfn "Some other value!"
```

Here, the `Value` property is either a number or a string, The type provider generates
a type that has an optional property for each possible option, so we can use
simple pattern matching on `option<int>` and `option<string>` values to distinguish
between the two options. This is similar to the handling of heterogeneous arrays.

Note that we have a `GetSamples` method because the sample is a JSON list. If it was a JSON
object, we would have a `GetSample` method instead.

#### More complex object type on the root level

If you want the root type to be an object type, not an array, but
you need more samples at the root level, you can use the `SampleIsList` parameter.
Applied to the previous example, this would be:

```fsharp
type People2 =
    JsonProvider<
        """
  [ { "name":"John", "age":94 },
    { "name":"Tomas" } ] """,
        SampleIsList=true
     >

let person = People2.Parse("""{ "name":"Gustavo" }""")
```

Note that starting with version 4.2.9 of this package, JSON comments are supported
(Comments are either single-line and start with `//` or multi-line when wrapped in `/*` and `*/`).
This is not a standard feature of JSON, but it can be really convenient,
e.g. to annotate each sample when using multiple ones.

## Type inference hints / inline schemas

Starting with version 4.2.10 of this package, it's possible to enable basic type annotations
directly in the sample used by the provider, to complete or to override type inference.
(Only basic types are supported. See the reference documentation of the provider for the full list)

This feature is disabled by default and has to be explicitly enabled with the `InferenceMode`
static parameter.

Let's consider an example where this can be useful:

```fsharp
type AmbiguousEntity =
    JsonProvider<
        Sample="""
        { "code":"000", "length":"0" }
        { "code":"123", "length":"42" }
        { "code":"4E5", "length":"1.83" }
        """,
        SampleIsList=true
     >

let code = (AmbiguousEntity.GetSamples()[1]).Code
let length = (AmbiguousEntity.GetSamples()[1]).Length
```

In the previous example, `Code` is inferred as a `float`,
even though it looks more like it should be a `string`.
(`4E5` is interpreted as an exponential float notation instead of a string)

Now, let's enable inline schemas:

```fsharp
open FSharp.Data.Runtime.StructuralInference

type AmbiguousEntity2 =
    JsonProvider<
        Sample="""
        { "code":"typeof<string>", "length":"typeof< float<metre> >" }
        { "code":"123", "length":"42" }
        { "code":"4E5", "length":"1.83" }
        """,
        SampleIsList=true,
        InferenceMode=InferenceMode.ValuesAndInlineSchemasOverrides
     >

let code2 = (AmbiguousEntity2.GetSamples().[1]).Code
let length2 = (AmbiguousEntity2.GetSamples().[1]).Length
```

With the `ValuesAndInlineSchemasOverrides` inference mode, the `typeof<string>` inline schema
takes priority over the type inferred from other values.
`Code` is now a `string`, as we wanted it to be!

Note that an alternative to obtain the same result would have been to replace all the `Code` values
in the samples with unambiguous string values. (But this can be very cumbersome, especially with big samples)

If we had used the `ValuesAndInlineSchemasHints` inference mode instead, our inline schema
would have had the same precedence as the types inferred from other values, and `Code`
would have been inferred as a choice between either a number or a string,
exactly as if we had added another sample with an unambiguous string value for `Code`.

You can use either angle brackets `<>` or curly brackets `{}` when defining inline schemas.

### Units of measure

Inline schemas also enable support for units of measure.

In the previous example, the `Length` property is now inferred as a `float`
with the `metre` unit of measure (from the default SI units).

Warning: units of measures are discarded when merged with types without a unit or with a different unit.
As mentioned previously, with the `ValuesAndInlineSchemasHints` inference mode,
inline schemas types are merged with other inferred types with the same precedence.
Since values-inferred types never have units, inline-schemas-inferred types will lose their
unit if the sample contains other values...


## Loading WorldBank data

Now, let's use the type provider to process some real data. We use a data set returned by
[the WorldBank](https://data.worldbank.org), which has (roughly) the following structure:

    [lang=js]
    [ { "page": 1, "pages": 1, "total": 53 },
      [ { "indicator": {"value": "Central government debt, total (% of GDP)"},
          "country": {"id":"CZ","value":"Czech Republic"},
          "value":null,"decimal":"1","date":"2000"},
        { "indicator": {"value": "Central government debt, total (% of GDP)"},
          "country": {"id":"CZ","value":"Czech Republic"},
          "value":"16.6567773464055","decimal":"1","date":"2010"} ] ]

The response to a request contains an array of two items. The first item is a record
with general information about the response (page, total pages, etc.) and the second item
is another array which contains the actual data points. For every data point, we get
some information and the actual `value`. Note that the `value` is passed as a string
(for some unknown reason). It is wrapped in quotes, so the provider infers its type as
`string` (and we need to convert it manually).

The following sample generates type based on the [`data/WorldBank.json`](../data/WorldBank.json)
file and loads it:

```fsharp
[<Literal>]
let ResolutionFolder = __SOURCE_DIRECTORY__

type WorldBank = JsonProvider<"../data/WorldBank.json", ResolutionFolder=ResolutionFolder>
let doc = WorldBank.GetSample()
```

Note that we can also load the data directly from the web both in the `Load` method and in
the type provider sample parameter, and there's an asynchronous `AsyncLoad` method available too:

```fsharp
let wbReq =
    "https://api.worldbank.org/country/cz/indicator/"
    + "GC.DOD.TOTL.GD.ZS?format=json"

let docAsync = WorldBank.AsyncLoad(wbReq)
```

The `doc` is an array of heterogeneous types, so the provider generates a type
that can be used to get the record and the array, respectively. Note that the
provider infers that there is only one record and one array. We can print the data set as follows:

```fsharp
// Print general information
let info = doc.Record
printfn "Showing page %d of %d. Total records %d" info.Page info.Pages info.Total

// Print all data points
for record in doc.Array do
    record.Value |> Option.iter (fun value -> printfn "%d: %f" record.Date value)
```

When printing the data points, some of the values might be missing (in the input, the value
is `null` instead of a valid number). This is another example of a heterogeneous type -
the type is either `Number` or some other type (representing `null` value). This means
that `record.Value` has a `Number` property (when the value is a number) and we can use
it to print the result only when the data point is available.

## Parsing Twitter stream

We now look at how to parse tweets returned by the [Twitter API](http://dev.twitter.com/).
Tweets are quite heterogeneous, so we infer the structure from a _list_ of inputs rather than from
just a single input. To do that, we use the file [`data/TwitterStream.json`](../data/TwitterStream.json)
(containing a list of tweets) and pass an optional parameter `SampleIsList=true` which tells the
provider that the sample is actually a _list of samples_:

```fsharp
type Tweet = JsonProvider<"../data/TwitterStream.json", SampleIsList=true, ResolutionFolder=ResolutionFolder>

let text = (*[omit:(omitted)]*)
    """ {"in_reply_to_status_id_str":null,"text":"\u5927\u91d1\u6255\u3063\u3066\u904a\u3070\u3057\u3066\u3082\u3089\u3046\u3002\u3082\u3046\u3053\u306e\u4e0a\u306a\u3044\u8d05\u6ca2\u3002\u3067\u3082\uff0c\u5b9f\u969b\u306b\u306f\u305d\u306e\u8d05\u6ca2\u306e\u672c\u8cea\u3092\u6e80\u55ab\u3067\u304d\u308b\u4eba\u306f\u9650\u3089\u308c\u3066\u308b\u3002\u305d\u3053\u306b\u76ee\u306b\u898b\u3048\u306a\u3044\u968e\u5c64\u304c\u3042\u308b\u3068\u304a\u3082\u3046\u3002","in_reply_to_user_id_str":null,"retweet_count":0,"geo":null,"source":"web","retweeted":false,"truncated":false,"id_str":"263290764686155776","entities":{"user_mentions":[],"hashtags":[],"urls":[]},"in_reply_to_user_id":null,"in_reply_to_status_id":null,"place":null,"coordinates":null,"in_reply_to_screen_name":null,"created_at":"Tue Oct 30 14:46:24 +0000 2012","user":{"notifications":null,"contributors_enabled":false,"time_zone":"Tokyo","profile_background_color":"FFFFFF","location":"Kodaira Tokyo Japan","profile_background_tile":false,"profile_image_url_https":"https:\/\/si0.twimg.com\/profile_images\/1172376796\/70768_100000537851636_3599485_q_normal.jpg","default_profile_image":false,"follow_request_sent":null,"profile_sidebar_fill_color":"17451B","description":"KS(Green62)\/WasedaUniv.(Schl Adv Sci\/Eng)\/SynBio\/ChronoBio\/iGEM2010-2012\/Travel\/Airplane\/ \u5bfa\u30fb\u5ead\u3081\u3050\u308a","favourites_count":17,"screen_name":"Merlin_wand","profile_sidebar_border_color":"000000","id_str":"94788486","verified":false,"lang":"ja","statuses_count":8641,"profile_use_background_image":true,"protected":false,"profile_image_url":"http:\/\/a0.twimg.com\/profile_images\/1172376796\/70768_100000537851636_3599485_q_normal.jpg","listed_count":31,"geo_enabled":true,"created_at":"Sat Dec 05 13:07:32 +0000 2009","profile_text_color":"000000","name":"Marin","profile_background_image_url":"http:\/\/a0.twimg.com\/profile_background_images\/612807391\/twitter_free1.br.jpg","friends_count":629,"url":null,"id":94788486,"is_translator":false,"default_profile":false,"following":null,"profile_background_image_url_https":"https:\/\/si0.twimg.com\/profile_background_images\/612807391\/twitter_free1.br.jpg","utc_offset":32400,"profile_link_color":"ADADAD","followers_count":426},"id":263290764686155776,"contributors":null,"favorited":false} """ (*[/omit]*)

let tweet = Tweet.Parse(text)

printfn "%s (retweeted %d times)\n:%s" tweet.User.Value.Name tweet.RetweetCount.Value tweet.Text.Value
```

After creating the `Tweet` type, we parse a single sample tweet and print some details about the
tweet. As you can see, the `tweet.User` property has been inferred as optional, and so are
`RetweetCount` and `Text`. The reason is that `TwitterStream.json` contains not only tweet objects
but also other event types (such as `delete` events) with a completely different schema. When the
type provider merges multiple heterogeneous sample objects, any field that does not appear in all
samples is inferred as optional. We unsafely get the values using the `Value` property since we
know our input is a tweet.

## Getting and creating GitHub issues

In this example we will now also create JSON in addition to consuming it.
Let's start by listing the 5 most recently updated open issues in the FSharp.Data repository.

```fsharp
// GitHub.json downloaded from
// https://api.github.com/repos/fsharp/FSharp.Data/issues
// to prevent rate limit when generating these docs
type GitHub = JsonProvider<"../data/GitHub.json", ResolutionFolder=ResolutionFolder>

let topRecentlyUpdatedIssues =
    GitHub.GetSamples()
    |> Seq.filter (fun issue -> issue.State = "open")
    |> Seq.sortBy (fun issue -> System.DateTimeOffset.Now - issue.UpdatedAt)
    |> Seq.truncate 5

for issue in topRecentlyUpdatedIssues do
    printfn "#%d %s" issue.Number issue.Title
```

And now let's create a new issue. We look into the documentation at http://developer.github.com/v3/issues/#create-an-issue and we see that
we need to post a JSON value similar to this:

```fsharp
[<Literal>]
let issueSample =
    """
{
  "title": "Found a bug",
  "body": "I'm having a problem with this.",
  "assignee": "octocat",
  "milestone": 1,
  "labels": [
    "Label1",
    "Label2"
  ]
}
"""
```

This JSON is different from what we got for each issue in the previous API call, so we'll define a new type based on this sample,
create an instance, and send a POST request:

```fsharp
type GitHubIssue = JsonProvider<issueSample, RootName="issue">

let newIssue =
    GitHubIssue.Issue(
        "Test issue",
        "This is a test issue created in FSharp.Data documentation",
        assignee = "",
        labels = [||],
        milestone = 0
    )

newIssue.JsonValue.Request "https://api.github.com/repos/fsharp/FSharp.Data/issues"
```

<a name="jsonlib"></a>
## Using JSON provider in a library

You can use the types created by JSON type provider in a public API of a library that you are building,
but there is one important thing to keep in mind - when the user references your library, the type
provider will be loaded, and the types will be generated at that time (the JSON provider is not
currently a _generative_ type provider). This means that the type provider will need to be able to
access the sample JSON. This works fine when the sample is specified inline, but it won't work when
the sample is specified as a local file (unless you distribute the samples with your library).

For this reason, the JSON provider lets you specify samples as embedded resources using the
static parameter `EmbeddedResource`. When this parameter is set, the type provider at design time
reads the sample from the local path, but at runtime (when the library is loaded by a consumer)
it reads the sample from the embedded resource in the compiled assembly.

### Step-by-step guide

**Step 1**: Mark your sample file as an embedded resource in the `.fsproj` file:

```xml
<ItemGroup>
  <EmbeddedResource Include="data/worldbank.json" />
</ItemGroup>
```

**Step 2**: Use the `EmbeddedResource` static parameter. The value must be
`"AssemblyName, AssemblyName.dotted.path.to.file.json"` where:
- `AssemblyName` is the name of your library assembly (without `.dll`)
- The file path uses **dots** (not slashes) as separators, prefixed with `AssemblyName`

So for a file `data/worldbank.json` in a library `MyLib`, the value is:

```fsharp
type WB =
    JsonProvider<
        "../data/WorldBank.json",
        EmbeddedResource="MyLib, MyLib.data.worldbank.json",
        ResolutionFolder=ResolutionFolder
     >
```

You still need to specify the local path, but this is only used when compiling `MyLib.dll`.
When a user of your library references `MyLib.dll` later, the JSON Type Provider will be able
to load `MyLib.dll` and locate the sample `worldbank.json` as a resource of the library. When
this succeeds, it does not attempt to find the local file and so your library can be used
without providing a local copy of the sample JSON files.

> **Common pitfall**: If you get a cryptic error where the type provider interprets the file path
> as the CSV/JSON content itself (resulting in a single-column type named after the path), you
> have likely forgotten to add the `EmbeddedResource` parameter, or the assembly name or resource
> path in the parameter value is incorrect.
>
> To verify the embedded resource name, you can inspect the compiled `.dll` using a tool such as
> `ildasm`, `dotnet-ildasm`, or ILSpy and look at the `.mresource` entries.

## Related articles

 * [JSON Parser](JsonValue.html) - provides more information about
   working with JSON values dynamically.
 * API Reference: `cref:T:FSharp.Data.JsonProvider`
 * API Reference: `cref:T:FSharp.Data.JsonValue`

```fsharp
#if FSX
#r "nuget: FSharp.Data,{{fsdocs-package-version}}"
#endif

#if IPYNB
#r "nuget: FSharp.Data,{{fsdocs-package-version}}"

Formatter.SetPreferredMimeTypesFor(typeof<obj>, "text/plain")
Formatter.Register(fun (x: obj) (writer: TextWriter) -> fprintfn writer "%120A" x)
#endif
```

# JSON Parser

The F# [JSON Type Provider](JsonProvider.html) is built on top of an efficient JSON parser written
in F#.

When working with well-defined JSON documents, it is easier to use the
[type provider](JsonProvider.html), but in a more dynamic scenario or when writing
quick and simple scripts, the parser might be a simpler option.

## Loading JSON documents

To load a sample JSON document, we first need to reference the `FSharp.Data` package.

```fsharp
open FSharp.Data
```

The `FSharp.Data` namespace contains the `cref:T:FSharp.Data.JsonValue` type that can be used
to parse strings formatted using JSON as follows:

```fsharp
let info =
    JsonValue.Parse(
        """
    { "name": "Tomas", "born": 1985,
      "siblings": [ "Jan", "Alexander" ] } """
    )
```

The parsed value can be processed using pattern matching - the `cref:T:FSharp.Data.JsonValue` type
is a discriminated union with cases such as `Record`, `Collection` and others that
can be used to examine the structure.

## Using JSON extensions

We do not cover this technique in this introduction. Instead, we look at a number
of extensions that become available after opening the `cref:T:FSharp.Data.JsonExtensionsModule`
module. Once opened, we can write:

 * `value.AsBoolean()` returns the value as boolean if it is either `true` or `false`.
 * `value.AsInteger()` returns the value as an integer if it is numeric and can be
   converted to an integer; `value.AsInteger64()`, `value.AsDecimal()` and
   `value.AsFloat()` behave similarly.
 * `value.AsString()` returns the value as a string.
 * `value.AsDateTime()` parses the string as a `DateTime` value using either the
    [ISO 8601](http://en.wikipedia.org/wiki/ISO_8601) format, or using the
    `\/Date(...)\/` JSON format containing number of milliseconds since 1/1/1970.
 * `value.AsDateTimeOffset()` parses the string as a `DateTimeOffset` value using either the
    [ISO 8601](http://en.wikipedia.org/wiki/ISO_8601) format, or using the
    `\/Date(...[+/-]offset)\/` JSON format containing number of milliseconds since 1/1/1970,
    [+/-] the 4 digit offset. Example- `\/Date(1231456+1000)\/`.
 * `value.AsTimeSpan()` parses the string as a `TimeSpan` value.
 * `value.AsGuid()` parses the string as a `Guid` value.
 * `value?child` uses the dynamic operator to obtain a record member named `child`;
    alternatively, you can also use `value.GetProperty(child)` or an indexer
    `value.[child]`.
 * `value.TryGetProperty(child)` can be used to safely obtain a record member
    (if the member is missing or the value is not a record then, `TryGetProperty`
    returns `None`).
 * `[ for v in value -> v ]` treats `value` as a collection and iterates over it;
   alternatively, it is possible to obtain all elements as an array using
   `value.AsArray()`.
 * `value.Properties()` returns a list of all properties of a record node.
 * `value.InnerText()` concatenates all text or text in an array
   (representing e.g. multi-line string).

Methods that may need to parse a numeric value or date (such as `AsFloat` and
`AsDateTime`) receive an optional culture parameter.

The following example shows how to process the sample JSON value:

```fsharp
open FSharp.Data.JsonExtensions

// Print name and birth year
let n = info?name
printfn "%s (%d)" (info?name.AsString()) (info?born.AsInteger())

// Print names of all siblings
for sib in info?siblings do
    printfn "%s" (sib.AsString())
```

Note that the `cref:T:FSharp.Data.JsonValue` type does not actually implement the `IEnumerable<'T>`
interface (meaning that it cannot be passed to `Seq.xyz` functions). It only has
the `GetEnumerator` method, which makes it possible to use it in sequence expressions
and with the `for` loop.

## Parsing WorldBank response

To look at a more complex example, consider a sample document
[`data/WorldBank.json`](../data/WorldBank.json) which was obtained as a response to
a WorldBank request (you can access the WorldBank data more conveniently using
[a type provider](WorldBank.html)). The document looks as follows:

    [lang=js]
    [ { "page": 1, "pages": 1, "total": 53 },
      [ { "indicator": {"value": "Central government debt, total (% of GDP)"},
          "country": {"id":"CZ","value":"Czech Republic"},
          "value":null,"decimal":"1","date":"2000"},
        { "indicator": {"value": "Central government debt, total (% of GDP)"},
          "country": {"id":"CZ","value":"Czech Republic"},
          "value":"16.6567773464055","decimal":"1","date":"2010"} ] ]

The document is formed by an array that contains a record as the first element
and a collection of data points as the second element. The following code
reads the document and parses it:

```fsharp
let value = JsonValue.Load(__SOURCE_DIRECTORY__ + "../../data/WorldBank.json")
```

Note that we can also load the data directly from the web, and there's an
asynchronous version available too:

```fsharp
let wbReq =
    "https://api.worldbank.org/country/cz/indicator/"
    + "GC.DOD.TOTL.GD.ZS?format=json"

let valueAsync = JsonValue.AsyncLoad(wbReq)
```

To split the top-level array into the first record (with overall information)
and the collection of data points, we use pattern matching and match the `value`
against the `JsonValue.Array` constructor:

```fsharp
match value with
| JsonValue.Array [| info; data |] ->
    // Print overall information
    let page, pages, total = info?page, info?pages, info?total
    printfn "Showing page %d of %d. Total records %d" (page.AsInteger()) (pages.AsInteger()) (total.AsInteger())

    // Print every non-null data point
    for record in data do
        if record?value <> JsonValue.Null then
            printfn "%d: %f" (record?date.AsInteger()) (record?value.AsFloat())
| _ -> printfn "failed"
```

The `value` property of a data point is not always available - as demonstrated
above, the value may be `null`. In that case, we want to skip the data point.
To check whether the property is `null` we simply compare it with `JsonValue.Null`.

The `date` values will be parsed as `DateTimeOffset` if there is an offset present.
However, for a mixed collection of `DateTime` (that is, without the offset) and
`DateTimeOffset` values, the type of the collection will be collection of `DateTime`
after parsing. Also note that the `date` and `value` properties are formatted as strings
in the source file (e.g. `"1990"`) instead of numbers (e.g. `1990`). When you try
accessing the value as an integer or float, the `cref:T:FSharp.Data.JsonValue` automatically parses
the string into the desired format. In general, the API attempts to be as tolerant
as possible when parsing the file.

## Related articles

 * `cref:T:FSharp.Data.JsonValue`
 * [JSON Type Provider](JsonProvider.html) - discusses a F# type provider
   that provides type-safe access to JSON data
 * [WorldBank Provider](WorldBank.html) - the WorldBank type provider
   can be used to easily access data from the WorldBank
 * API Reference: `cref:T:FSharp.Data.JsonValue`
 * API Reference: `cref:T:FSharp.Data.JsonExtensions` type
 * API Reference: `cref:T:FSharp.Data.JsonExtensionsModule` module

```fsharp
open System
open System.IO
open FSharp.Data
```

# Using JSON Schema with the JSON Type Provider

The JSON Type Provider allows you to use [JSON Schema](https://json-schema.org/) to provide statically typed
access to JSON documents, similar to how the XML Type Provider supports XML Schema.

## Basic Usage with JSON Schema

Let's start with a basic JSON Schema example:

```fsharp
let personSchema =
    """
{
  "$schema": "http://json-schema.org/draft-07/schema#",
  "type": "object",
  "properties": {
    "firstName": {
      "type": "string",
      "description": "The person's first name."
    },
    "lastName": {
      "type": "string",
      "description": "The person's last name."
    },
    "age": {
      "description": "Age in years",
      "type": "integer",
      "minimum": 0
    },
    "email": {
      "type": "string",
      "format": "email"
    },
    "phoneNumbers": {
      "type": "array",
      "items": {
        "type": "object",
        "properties": {
          "type": {
            "type": "string",
            "enum": ["home", "work", "mobile"]
          },
          "number": {
            "type": "string"
          }
        },
        "required": ["type", "number"]
      }
    }
  },
  "required": ["firstName", "lastName"]
}
"""

// Create a type based on the schema
[<Literal>]
let PersonSchemaLiteral =
    """
{
  "$schema": "http://json-schema.org/draft-07/schema#",
  "type": "object",
  "properties": {
    "firstName": {
      "type": "string",
      "description": "The person's first name."
    },
    "lastName": {
      "type": "string",
      "description": "The person's last name."
    },
    "age": {
      "description": "Age in years",
      "type": "integer",
      "minimum": 0
    },
    "email": {
      "type": "string",
      "format": "email"
    },
    "phoneNumbers": {
      "type": "array",
      "items": {
        "type": "object",
        "properties": {
          "type": {
            "type": "string",
            "enum": ["home", "work", "mobile"]
          },
          "number": {
            "type": "string"
          }
        },
        "required": ["type", "number"]
      }
    }
  },
  "required": ["firstName", "lastName"]
}
"""

type Person = JsonProvider<Schema=PersonSchemaLiteral>

// Parse a JSON document that conforms to the schema
let person =
    Person.Parse(
        """
{
  "firstName": "John",
  "lastName": "Smith",
  "age": 42,
  "email": "john.smith@example.com",
  "phoneNumbers": [
    {
      "type": "home",
      "number": "555-1234"
    },
    {
      "type": "mobile",
      "number": "555-6789"
    }
  ]
}
"""
    )

// Access the strongly typed properties
printfn "Name: %s %s" person.FirstName person.LastName
printfn "Age: %A" person.Age
printfn "Email: %A" person.Email
printfn "Phone: %s" person.PhoneNumbers.[0].Number
```

## Using Schema Files

You can also load a JSON Schema from a file:

```fsharp
// Assuming you have a schema file:
// type Product = JsonProvider<Schema="schemas/product.json">
```

## Validating JSON Against Schema

When using the JSON Provider with the Schema parameter, data validation occurs automatically at parse time
based on the schema rules:

- Properties are required according to the schema (firstName and lastName)
- Property types match those defined in the schema (age is a non-negative integer)
- Format constraints are checked (email is a valid email format)
- Pattern constraints are validated (orderId matches the pattern "^ORD-[0-9]{6}$")
- Numeric constraints are enforced (minimum/maximum values)

Here's how validation works:

```fsharp
// Valid JSON that conforms to the schema
let validPerson =
    Person.Parse(
        """
{
  "firstName": "Jane",
  "lastName": "Doe",
  "age": 35,
  "email": "jane.doe@example.com"
}
"""
    )

printfn "Valid JSON: %s %s" validPerson.FirstName validPerson.LastName

// Invalid JSON that violates schema rules will cause an exception
// Let's use try-catch to demonstrate validation errors:
let invalidJson =
    """
{
  "firstName": "John",
  "age": -5
}
"""

// In a real project when using the Schema parameter, the JsonProvider would validate
// against the schema rules. For the purposes of this demonstration, let's manually
// validate the JSON against the schema:

// Create a JSON value from the invalid JSON
let jsonValue = JsonValue.Parse(invalidJson)

// Check required fields from the schema
if jsonValue.TryGetProperty("lastName").IsNone then
    printfn "Schema validation failed: missing required property 'lastName'"

// Check numeric constraints from the schema
if jsonValue.TryGetProperty("age").IsSome && jsonValue.["age"].AsInteger() < 0 then
    printfn "Schema validation failed: 'age' must be non-negative"
```

## Schema Constraints and Validation

JSON Schema supports various constraints that are validated:

### String Constraints
```json
{
  "type": "string",
  "minLength": 3,
  "maxLength": 50,
  "pattern": "^[A-Z][a-z]+$"
}
```

### Numeric Constraints
```json
{
  "type": "number",
  "minimum": 0,
  "maximum": 100
}
```

### Array Constraints
```json
{
  "type": "array",
  "items": {
    "type": "string"
  },
  "minItems": 1,
  "maxItems": 10
}
```

### Object Constraints
```json
{
  "type": "object",
  "required": ["id", "name"],
  "properties": {
    "id": { "type": "integer" },
    "name": { "type": "string" }
  }
}
```

## Working with Schema References

JSON Schema allows references to reuse schema definitions:

```json
{
  "$schema": "http://json-schema.org/draft-07/schema#",
  "definitions": {
    "address": {
      "type": "object",
      "properties": {
        "street": { "type": "string" },
        "city": { "type": "string" },
        "zipCode": { "type": "string" }
      },
      "required": ["street", "city", "zipCode"]
    }
  },
  "type": "object",
  "properties": {
    "billingAddress": { "$ref": "#/definitions/address" },
    "shippingAddress": { "$ref": "#/definitions/address" }
  }
}
```

## Advantages of Using JSON Schema

1. **Documentation**: Schema provides documentation on what properties are available.
2. **Validation**: Schema enforces constraints on data types, required properties, etc.
3. **Type Safety**: Strong typing to prevent errors when working with JSON data.
4. **Discoverability**: Better IntelliSense in your IDE.
5. **Consistency**: Ensure all documents follow the same structure.
6. **Contract First Development**: Define your data contract before implementation.

## JSON Schema Features Supported

The JSON Schema support in FSharp.Data includes:

- Basic types (string, number, integer, boolean, object, array)
- Required properties
- Property format definitions (date-time, email, etc.)
- Enumerations
- Nested objects and arrays
- Minimum/maximum constraints
- String patterns and length constraints
- References ($ref) for reusing schema definitions
- Validation of documents against schema

## Requirements and Limitations

- When using the `Schema` parameter, you cannot use the `Sample` parameter
- Schema and SampleIsList parameters are mutually exclusive
- Currently supports JSON Schema Draft-07
- JSON Schema references ($ref) support is limited to local references within the schema
- Some advanced schema features like dependencies, conditionals, and unevaluatedProperties are not fully supported

## Using JSON Schema in Your Project

To use JSON Schema with the JSON Type Provider:

1. Define your schema (in a file or as a string)
2. Create a type using `JsonProvider<Schema="path-to-schema.json">` or `JsonProvider<Schema=schemaString>`
3. Use the generated type to parse and work with your JSON data
4. Optionally use the validation functions for runtime validation

### Complete Example with Nested Objects

Here's a more complex example with nested objects:

```fsharp
let orderSchema =
    """
{
  "$schema": "http://json-schema.org/draft-07/schema#",
  "type": "object",
  "properties": {
    "orderId": {
      "type": "string",
      "pattern": "^ORD-[0-9]{6}$"
    },
    "customer": {
      "type": "object",
      "properties": {
        "id": { "type": "integer" },
        "name": { "type": "string" },
        "email": { "type": "string", "format": "email" }
      },
      "required": ["id", "name"]
    },
    "items": {
      "type": "array",
      "items": {
        "type": "object",
        "properties": {
          "productId": { "type": "string" },
          "name": { "type": "string" },
          "quantity": { "type": "integer", "minimum": 1 },
          "price": { "type": "number", "minimum": 0 }
        },
        "required": ["productId", "quantity", "price"]
      },
      "minItems": 1
    },
    "totalAmount": { "type": "number", "minimum": 0 },
    "orderDate": { "type": "string", "format": "date-time" }
  },
  "required": ["orderId", "customer", "items", "totalAmount", "orderDate"]
}
"""

// Create a type based on the order schema
[<Literal>]
let OrderSchemaLiteral =
    """
{
  "$schema": "http://json-schema.org/draft-07/schema#",
  "type": "object",
  "properties": {
    "orderId": {
      "type": "string",
      "pattern": "^ORD-[0-9]{6}$"
    },
    "customer": {
      "type": "object",
      "properties": {
        "id": { "type": "integer" },
        "name": { "type": "string" },
        "email": { "type": "string", "format": "email" }
      },
      "required": ["id", "name"]
    },
    "items": {
      "type": "array",
      "items": {
        "type": "object",
        "properties": {
          "productId": { "type": "string" },
          "name": { "type": "string" },
          "quantity": { "type": "integer", "minimum": 1 },
          "price": { "type": "number", "minimum": 0 }
        },
        "required": ["productId", "quantity", "price"]
      },
      "minItems": 1
    },
    "totalAmount": { "type": "number", "minimum": 0 },
    "orderDate": { "type": "string", "format": "date-time" }
  },
  "required": ["orderId", "customer", "items", "totalAmount", "orderDate"]
}
"""

type Order = JsonProvider<Schema=OrderSchemaLiteral>

let order =
    Order.Parse(
        """
{
  "orderId": "ORD-123456",
  "customer": {
    "id": 1001,
    "name": "Alice Smith",
    "email": "alice@example.com"
  },
  "items": [
    {
      "productId": "PROD-001",
      "name": "Laptop",
      "quantity": 1,
      "price": 1299.99
    },
    {
      "productId": "PROD-002",
      "name": "Mouse",
      "quantity": 2,
      "price": 25.99
    }
  ],
  "totalAmount": 1351.97,
  "orderDate": "2023-10-01T12:00:00Z"
}
"""
    )

printfn "Order: %s" order.OrderId
printfn "Customer: %s" order.Customer.Name
printfn "Items: %d" order.Items.Length
printfn "Total: %.2f" order.TotalAmount
printfn "Date: %A" order.OrderDate
```

## Summary

The JSON Schema support in FSharp.Data provides a powerful way to work with strongly-typed JSON data based on schema definitions. It combines the benefits of static typing with the flexibility of JSON, making it an excellent choice for working with well-defined JSON APIs and data structures.

```fsharp
#if FSX
#r "nuget: FSharp.Data,{{fsdocs-package-version}}"
#endif

#if IPYNB
#r "nuget: FSharp.Data,{{fsdocs-package-version}}"

Formatter.SetPreferredMimeTypesFor(typeof<obj>, "text/plain")
Formatter.Register(fun (x: obj) (writer: TextWriter) -> fprintfn writer "%120A" x)
#endif
```

# CSV Type Provider

This article demonstrates how to use the CSV type provider to read CSV files
in a statically typed way.

The CSV type provider takes a sample CSV as input and generates a type based on the data
present on the columns of that sample. The column names are obtained from the first
(header) row, and the types are inferred from the values present on the subsequent rows.

## Introducing the provider

<div class="container-fluid" style="margin:15px 0px 15px 0px;">
    <div class="row-fluid">
        <div class="span1"></div>
        <div class="span10" id="anim-holder">
            <a id="lnk" href="../images/csv.gif"><img id="anim" src="../images/csv.gif" /></a>
        </div>
        <div class="span1"></div>
    </div>
</div>

To use this type provider, reference the `FSharp.Data` NuGet package. Open the namespace:

```fsharp
open FSharp.Data
```

### Parsing stock prices

The Yahoo Finance web site provides daily stock prices in a CSV format that has the
following structure (you can find a larger example in the [`data/MSFT.csv`](../data/MSFT.csv) file):

    [lang=text]
    Date,Open,High,Low,Close,Volume,Adj Close
    2012-01-27,29.45,29.53,29.17,29.23,44187700,29.23
    2012-01-26,29.61,29.70,29.40,29.50,49102800,29.50
    2012-01-25,29.07,29.65,29.07,29.56,59231700,29.56
    2012-01-24,29.47,29.57,29.18,29.34,51703300,29.34

As usual with CSV files, the first row contains the headers (names of individual columns)
and the next rows define the data. We can pass reference to the file to `cref:T:FSharp.Data.CsvProvider` to
get a strongly typed view of the file:

```fsharp
[<Literal>]
let ResolutionFolder = __SOURCE_DIRECTORY__

type Stocks = CsvProvider<"../data/MSFT.csv", ResolutionFolder=ResolutionFolder>
```

The generated type provides two static methods for loading data. The `Parse` method can be
used if we have the data in a `string` value. The `Load` method allows reading the data from
a file or from a web resource (and there's also an asynchronous `AsyncLoad` version). We could also
have used a web URL instead of a local file in the sample parameter of the type provider.
The following sample calls the `Load` method with an URL that points to a live CSV file on the Yahoo finance web site:

```fsharp
// Download the stock prices
let msft = Stocks.Load(__SOURCE_DIRECTORY__ + "/../data/MSFT.csv").Cache()

// Look at the most recent row. Note the 'Date' property
// is of type 'DateTime' by default. Set PreferDateOnly = true
// to use 'DateOnly' on .NET 6+, or PreferDateTimeOffset = true
// to use 'DateTimeOffset'. 'Open' has a type 'decimal'.
let firstRow = msft.Rows |> Seq.head
let lastDate = firstRow.Date
let lastOpen = firstRow.Open

// Print the first 10 prices in the HLOC format
for row in msft.Rows |> Seq.truncate 10 do
    printfn "HLOC: (%A, %A, %A, %A)" row.High row.Low row.Open row.Close
```

The generated type has a property `Rows` that returns the data from the CSV file as a
collection of rows. We iterate over the rows using a `for` loop. As you can see the
(generated) type for rows has properties such as `High`, `Low` and `Close` that correspond
to the columns in the CSV file.

As you can see, the type provider also infers types of individual rows. The `Date`
property is inferred as `DateTime` by default. When you set `PreferDateOnly = true`
on .NET 6 and later, date-only strings (without a time component) are inferred as `DateOnly`.
Set `PreferDateTimeOffset = true` to infer date-time values as `DateTimeOffset`.
HLOC prices are inferred as `decimal`.

## Using units of measure

The CSV type provider supports F# units of measure: if the header includes the name or symbol of one of the standard SI units, then the generated type
returns values annotated with the appropriate unit.

In this section, we use a simple file [`data/SmallTest.csv`](../data/SmallTest.csv) which
looks as follows:

    [lang=text]
    Name,  Distance (metre), Time (s)
    First, 50.0,             3.7

As you can see, the second and third columns are annotated with `metre` and `s`,
respectively. To use units of measure in our code, we need to open the namespace with
standard unit names. Then, we pass the `SmallTest.csv` file to the type provider as
a static argument. Also, note that in this case, we're using the same data at runtime,
so we use the `GetSample` method instead of calling `Load` and passing the same parameter again.

```fsharp
let small =
    CsvProvider<"../data/SmallTest.csv", ResolutionFolder=ResolutionFolder>.GetSample()
```

We can also use the default constructor instead of the `GetSample` static method:

```fsharp
let small2 =
    new CsvProvider<"../data/SmallTest.csv", ResolutionFolder=ResolutionFolder>()
```

but the VisualStudio IntelliSense for the type provider parameters doesn't work when we use a default
constructor for a type provider, so we'll keep using `GetSample` instead.

As in the previous example, the `small` value exposes the rows using the `Rows` property.
The generated properties `Distance` and `Time` are now annotated with units. Look at the
following simple calculation:

```fsharp
open FSharp.Data.UnitSystems.SI.UnitNames

for row in small.Rows do
    let speed = row.Distance / row.Time

    if speed > 15.0M<metre / second> then
        printfn "%s (%A m/s)" row.Name speed
```

The numerical values of `Distance` and `Time` are both inferred as `decimal` (because they
are small enough). Thus the type of `speed` becomes `decimal<metre/second>`. The compiler
can then statically check that we're not comparing incompatible values - e.g. number in
meters per second against a value in kilometres per hour.

## Custom separators and tab-separated files

By default, the CSV type provider uses a comma (`,`) as a separator. However, CSV
files sometimes use a different separator character than `,`. In some European
countries, `,` is already used as the numeric decimal separator, so a semicolon (`;`) is used
instead to separate CSV columns. The `CsvProvider` has an optional `Separators` static parameter
where you can specify what to use as a separator. This means that you can consume
any textual tabular format. Here is an example using `;` as a separator:

```fsharp
type AirQuality = CsvProvider<"../data/AirQuality.csv", ";", ResolutionFolder=ResolutionFolder>

let airQuality = new AirQuality()

for row in airQuality.Rows |> Seq.truncate 10 do
    if row.Month > 6 then
        printfn "Temp: %i Ozone: %f " row.Temp row.Ozone
```

The air quality dataset ([`data/AirQuality.csv`](../data/AirQuality.csv)) is used in many
samples for the Statistical Computing language R. A short description of the dataset can be found
[in the R language manual](http://stat.ethz.ch/R-manual/R-devel/library/datasets/html/airquality.html).

If you are parsing a tab-separated file that uses `\t` as the separator, you can also
specify the separator explicitly. However, if you're using an url or file that has
the `.tsv` extension, the type provider will use `\t` by default. In the following example,
we also set `IgnoreErrors` static parameter to `true` so that lines with an incorrect number of elements
are automatically skipped (the sample file ([`data/MortalityNY.csv`](../data/MortalityNY.tsv)) contains additional unstructured data at the end):

```fsharp
let mortalityNy =
    CsvProvider<"../data/MortalityNY.tsv", IgnoreErrors=true, ResolutionFolder=ResolutionFolder>.GetSample()

// Find the name of a cause based on code
// (Pedal cyclist injured in an accident)
let cause =
    mortalityNy.Rows |> Seq.find (fun r -> r.``Cause of death Code`` = "V13.4")

// Print the number of injured cyclists
printfn "CAUSE: %s" cause.``Cause of death``

for r in mortalityNy.Rows do
    if r.``Cause of death Code`` = "V13.4" then
        printfn "%s (%d cases)" r.County r.Count
```

Finally, note that it is also possible to specify multiple different separators
for the `CsvProvider`. This might be useful if a file is irregular and contains
rows separated by either a semicolon or a colon. You can use:
`CsvProvider<"../data/AirQuality.csv", Separators=";,", ResolutionFolder=ResolutionFolder>`.

## Missing values

It is quite common in statistical datasets for some values to be missing. If
you open the [`data/AirQuality.csv`](../data/AirQuality.csv) file, you will see
that some values for the ozone observations are marked `#N/A`. Such values are
parsed as float and will be marked with `Double.NaN` in F#. The values
`NaN`, `NA`, `N/A`, `#N/A`, `:`, `-`, `TBA`, and `TBD`
are recognized as missing values by default, but you can customize it by specifying
the `MissingValues` static parameter of `CsvProvider` as a comma-separated string.
For example, to ignore `this` and `that` we could do:

```fsharp
CsvProvider<"X,Y,Z\nthis,that,1.0", MissingValues="this,that">.GetSample().Rows
```

The following snippet calculates the mean of the ozone observations
excluding the `Double.NaN` values. We first obtain the `Ozone` property for
each row, then remove missing values and then use the standard `Seq.average` function:

```fsharp
open System

let mean =
    airQuality.Rows
    |> Seq.toArray
    |> Array.map (fun row -> row.Ozone)
    |> Array.filter (fun elem -> not (Double.IsNaN elem))
    |> Array.average
```

If the sample doesn't have missing values on all columns, but at runtime missing values could
appear anywhere, you can set the static parameter `AssumeMissingValues` to `true` in order to force `CsvProvider`
to assume missing values can occur in any column.

## Controlling the column types

By default, the CSV type provider checks the first 1000 rows to infer the types, but you can customize
it by specifying the `InferRows` static parameter of `CsvProvider`. If you specify 0 the entire file will be used.

Columns with only `0`, `1`, `Yes`, `No`, `True`, or `False` will be set to `bool`. Columns with numerical values
will be set to either `int`, `int64`, `decimal`, or `float`, in that order of preference.

On .NET 6 and later, when you set `PreferDateOnly = true`, columns whose values are all date-only strings (without a time component, e.g. `2023-01-15`)
are inferred as `DateOnly`. Time-only strings are inferred as `TimeOnly`. If a column mixes `DateOnly` and `DateTime` values, it is unified to `DateTime`.
By default (`PreferDateOnly = false`), all date values are inferred as `DateTime` for backward compatibility.

Set `PreferDateTimeOffset = true` to infer all date-time columns (that would otherwise be `DateTime`) as `DateTimeOffset` instead.
Values that already carry an explicit timezone offset (e.g. `2023-06-15T10:30:00+05:30`) are always inferred as `DateTimeOffset` regardless of this flag.
`PreferDateTimeOffset` and `PreferDateOnly` are independent: `DateOnly` columns stay as `DateOnly` even when `PreferDateTimeOffset=true`.

If a value is missing in any row, by default the CSV type provider will infer a nullable (for `int`, `int64`, and `DateOnly`) or an optional
(for `bool`, `DateTime`, `DateTimeOffset`, and `Guid`). When a `decimal` would be inferred but there are missing values, we will infer a
`float` instead, and use `Double.NaN` to represent those missing values. The `string` type is already inherently nullable,
so by default, we won't generate a `string option`. If you prefer to use optionals in all cases, you can set the static parameter
`PreferOptionals` to `true`. In that case, you'll never get an empty string or a `Double.NaN` and will always get a `None` instead.

If you have other preferences, e.g. if you want a column to be a `float` instead of a `decimal`,
you can override the default behaviour by specifying the types in the header column between braces, similar to what can be done to
specify the units of measure. This will override both `AssumeMissingValues` and `PreferOptionals`. The valid types are:

* `int`
* `int?`
* `int option`
* `int64`
* `int64?`
* `int64 option`
* `bool`
* `bool?`
* `bool option`
* `float`
* `float?`
* `float option`
* `decimal`
* `decimal?`
* `decimal option`
* `date`
* `date?`
* `date option`
* `datetimeoffset`
* `datetimeoffset?`
* `datetimeoffset option`
* `guid`
* `guid?`
* `guid option`
* `dateonly` (.NET 6+ only)
* `dateonly?` (.NET 6+ only)
* `dateonly option` (.NET 6+ only)
* `timeonly` (.NET 6+ only)
* `timeonly?` (.NET 6+ only)
* `timeonly option` (.NET 6+ only)
* `string`
* `string option`.

You can also specify both the type and a unit (e.g `float<metre>`). Example:

    [lang=text]
    Name,  Distance (decimal?<metre>), Time (float)
    First, 50,                        3

Additionally, you can also specify some or all the types in the `Schema` static parameter of `CsvProvider`. Valid formats are:

* `Type`
* `Type<Measure>`
* `Name (Type)`
* `Name (Type<Measure>)`

What's specified in the `Schema` static parameter will always take precedence to what's specified in the column headers.

If the first row of the file is not a header row, you can specify the `HasHeaders` static parameter to `false` in order to
consider that row as a data row. In that case, the columns will be named `Column1`, `Column2`, etc..., unless the
names are overridden using the `Schema` parameter. Note that you can override only the name in the `Schema` parameter
and still have the provider infer the type for you. Example:

```fsharp
type OneTwoThree = CsvProvider<"1,2,3", HasHeaders=false, Schema="Duration (float<second>),foo,float option">

let csv = OneTwoThree.GetSample()

for row in csv.Rows do
    printfn "%f %d %f" (row.Duration / 1.0<second>) row.Foo (defaultArg row.Column3 1.0)
```

You don't need to override all the columns, you can skip the ones to leave as default.
For example, in the titanic training dataset from Kaggle ([`data/Titanic.csv`](../data/Titanic.csv)),
if you want to rename the 3rd column (the `PClass` column) to `Passenger Class` and override the
6th column (the `Fare` column) to be a `float` instead of a `decimal`, you can define only that, and leave
the other columns as blank in the schema (you also don't need to add all the trailing commas).

```fsharp
type Titanic1 =
    CsvProvider<"../data/Titanic.csv", Schema=",,Passenger Class,,,float", ResolutionFolder=ResolutionFolder>

let titanic1 = Titanic1.GetSample()

for row in titanic1.Rows |> Seq.truncate 10 do
    printfn "%s Class = %d Fare = %g" row.Name row.``Passenger Class`` row.Fare
```

Alternatively, you can rename and override the type of any column by name instead of by position:

```fsharp
type Titanic2 =
    CsvProvider<"../data/Titanic.csv", Schema="Fare=float,PClass->Passenger Class", ResolutionFolder=ResolutionFolder>

let titanic2 = Titanic2.GetSample()

for row in titanic2.Rows |> Seq.truncate 10 do
    printfn "%s Class = %d Fare = %g" row.Name row.``Passenger Class`` row.Fare
```

You can even mix and match the two syntaxes like this `Schema="int64,DidSurvive,PClass->Passenger Class=string"`

### DateOnly and TimeOnly (on .NET 6+)

On .NET 6 and later, when you set `PreferDateOnly = true`, date-only strings are inferred as `DateOnly`
and time-only strings as `TimeOnly`. For example, a column like `EventDate` containing values such as
`2023-06-01` will be given the type `DateOnly`. By default (`PreferDateOnly = false`), dates are
inferred as `DateTime` for backward compatibility.

You can also explicitly request a `DateOnly` or `TimeOnly` column using schema annotations:

    [lang=text]
    EventDate (dateonly),Duration (timeonly?)
    2023-06-01,08:30:00
    2023-06-02,

In the example above, `EventDate` is explicitly annotated as `dateonly` and `Duration` is explicitly
annotated as `timeonly?` (a nullable `TimeOnly`).

### DateTimeOffset

Set `PreferDateTimeOffset = true` to infer all date-time columns (that would otherwise be `DateTime`) as
`DateTimeOffset` instead. This is useful when you need to preserve or work with timezone-aware values.
Values that already carry an explicit timezone offset in the sample data (e.g. `2023-06-15T10:30:00+05:30`)
are always inferred as `DateTimeOffset` regardless of this flag.

## Transforming CSV files

In addition to reading, `CsvProvider` also has support for transforming the row collection of CSV files. The operations
available are `Filter`, `Take`, `TakeWhile`, `Skip`, `SkipWhile`, and `Truncate`. All these operations
preserve the schema, so after transforming, you can save the results by using one of the overloads of
the `Save` method. You can also use the `SaveToString()` to get the output directly as a string.

```fsharp
// Saving the first 10 rows that don't have missing values to a new csv file
airQuality
    .Filter(fun row -> not (Double.IsNaN row.Ozone) && not (Double.IsNaN row.``Solar.R``))
    .Truncate(10)
    .SaveToString()
```

It's also possible to transform the columns themselves by using `Map` and the constructor for the `Row` type.

```fsharp
let doubleOzone =
    airQuality.Map(fun row -> AirQuality.Row(row.Ozone * 2.0, row.``Solar.R``, row.Wind, row.Temp, row.Month, row.Day))
```

You can also append new rows, either by creating them directly as in the previous example, or by parsing them from a string.

```fsharp
let newRows =
    AirQuality.ParseRows(
        """41;190;7.4;67;5;1
        36;118;8;72;5;2"""
    )

let airQualityWithExtraRows = airQuality.Append newRows
```

It's even possible to create csv files without parsing at all:

```fsharp
type MyCsvType = CsvProvider<Schema="A (int), B (string), C (date option)", HasHeaders=false>

let myRows =
    [ MyCsvType.Row(1, "a", None); MyCsvType.Row(2, "B", Some System.DateTime.Now) ]

let myCsv = new MyCsvType(myRows)
myCsv.SaveToString()
```

## Handling big datasets

By default, the rows are cached so you can iterate over the `Rows` property multiple times without worrying.
But if you will only iterate once, you can disable caching by setting the `CacheRows` static parameter of `CsvProvider`
to `false`. If the number of rows is very big, you have to do this otherwise you may exhaust the memory.
You can still cache the data at some point by using the `Cache` method, but only do that if you have already
transformed the dataset to be smaller.

## Using CSV provider in a library

When using `CsvProvider` in a library that others will reference, the sample file must be
embedded in the compiled assembly. See the step-by-step guide in
[Using JSON provider in a library](JsonProvider.html#jsonlib) — the same `EmbeddedResource`
parameter and naming convention applies to `CsvProvider`.

In brief, for a file `data/sample.csv` in a library `MyLib`:
1. Mark the file as `<EmbeddedResource>` in the `.fsproj`
2. Use `EmbeddedResource="MyLib, MyLib.data.sample.csv"` in the type provider declaration

## Related articles

 * [Using JSON provider in a library](JsonProvider.html#jsonlib) — includes step-by-step
   `EmbeddedResource` guide that applies to all type providers
 * [CSV Parser](CsvFile.html) - provides more information about
   working with CSV documents dynamically.
 * [API Reference: CsvProvider type provider](../reference/fsharp-data-csvprovider.html)

```fsharp
#if FSX
#r "nuget: FSharp.Data,{{fsdocs-package-version}}"
#endif

#if IPYNB
#r "nuget: FSharp.Data,{{fsdocs-package-version}}"

Formatter.SetPreferredMimeTypesFor(typeof<obj>, "text/plain")
Formatter.Register(fun (x: obj) (writer: TextWriter) -> fprintfn writer "%120A" x)
#endif
```

# CSV Parser

The F# [CSV Type Provider](CsvProvider.html) is built on top of an efficient CSV parser written
in F#. There's also a simple API that can be used to access values dynamically.

When working with well-defined CSV documents, it is easier to use the
[type provider](CsvProvider.html), but in a more dynamic scenario or when writing
quick and simple scripts, the parser might be a simpler option.

## Loading CSV documents

To load a sample CSV document, we first need to reference the `FSharp.Data` package.

```fsharp
open FSharp.Data
```

The `FSharp.Data` namespace contains the `cref:T:FSharp.Data.CsvFile` type that provides two static methods
for loading data. The `cref:M:FSharp.Data.CsvFile.Parse` method can be used if we have the data in a `string` value.
The `cref:M:FSharp.Data.CsvFile.Load` method allows reading the data from a file or from a web resource (and there's
also an asynchronous `cref:M:FSharp.Data.CsvFile.AsyncLoad` version). The following sample calls `cref:M:FSharp.Data.CsvFile.Load` with a URL that
points to a live CSV file on the Yahoo finance web site:

```fsharp
// Download the stock prices
let msft = CsvFile.Load(__SOURCE_DIRECTORY__ + "/../data/MSFT.csv").Cache()

// Print the prices in the HLOC format
for row in msft.Rows |> Seq.truncate 10 do
    printfn "HLOC: (%s, %s, %s)" (row.GetColumn "High") (row.GetColumn "Low") (row.GetColumn "Date")
```

Note that unlike `CsvProvider`, `cref:T:FSharp.Data.CsvFile` works in streaming mode for performance reasons, which means
that ``cref:P:FSharp.Data.Runtime.CsvFile`1.Rows`` can only be iterated once. If you need to iterate multiple times, use the ``cref:M:FSharp.Data.Runtime.CsvFile`1.Cache`` method,
but please note that this will increase memory usage and should not be used in large datasets.

## Using CSV extensions

Now, we look at a number of extensions that become available after
opening the `cref:T:FSharp.Data.CsvExtensionsModule` namespace. Once opened, we can write:

 * `row?column` uses the dynamic operator to obtain the column value named `column`;
    alternatively, you can also use an indexer `row.[column]`.
 * `value.AsBoolean()` returns the value as boolean if it is either `true` or `false` (see `cref:M:FSharp.Data.StringExtensions.AsBoolean`)
 * `value.AsInteger()` returns the value as integer if it is numeric and can be
   converted to an integer; `value.AsInteger64()`, `value.AsDecimal()` and
   `value.AsFloat()` behave similarly.
 * `value.AsDateTime()` returns the value as a `DateTime` value using either the
    [ISO 8601](http://en.wikipedia.org/wiki/ISO_8601) format, or using the
    `\/Date(...)\/` JSON format containing number of milliseconds since 1/1/1970.
 * `value.AsDateTimeOffset()` parses the string as a `DateTimeOffset` value using either the
    [ISO 8601](http://en.wikipedia.org/wiki/ISO_8601) format, or using the
    `\/Date(...[+/-]offset)\/` JSON format containing number of milliseconds since 1/1/1970,
    [+/-] the 4 digit offset. Example- `\/Date(1231456+1000)\/`.
 * `value.AsTimeSpan()` parses the string as a `TimeSpan` value.
 * `value.AsGuid()` returns the value as a `Guid` value.

Methods that may need to parse a numeric value or date (such as `AsFloat` and
`AsDateTime`) receive an optional culture parameter.

The following example shows how to process the sample previous CSV sample using these extensions:

```fsharp
open FSharp.Data.CsvExtensions

for row in msft.Rows |> Seq.truncate 10 do
    printfn "HLOC: (%f, %M, %O)" (row.["High"].AsFloat()) (row?Low.AsDecimal()) (row?Date.AsDateTime())
```

## Transforming CSV files

In addition to reading, ``cref:T:FSharp.Data.CsvFile`` also has support for transforming CSV files. The operations
available are ``cref:M:FSharp.Data.CsvFile.Filter``, `cref:M:FSharp.Data.CsvFile.Take`, `cref:M:FSharp.Data.CsvFile.TakeWhile`, `cref:M:FSharp.Data.CsvFile.Skip`, `cref:M:FSharp.Data.CsvFile.SkipWhile`, and `cref:M:FSharp.Data.CsvFile.Truncate`. After transforming
you can save the results by using one of the overloads of the `Save` method. You can choose different
separator and quote characters when saving.

```fsharp
// Saving the first 10 stock prices where the closing price is higher than the opening price in TSV format:
msft.Filter(fun row -> row?Close.AsFloat() > row?Open.AsFloat()).Truncate(10).SaveToString('\t')
```

## Related articles

 * [CSV Type Provider](CsvProvider.html) - discusses F# type provider
   that provides type-safe access to CSV data
 * API Reference: `cref:T:FSharp.Data.CsvFile`
 * API Reference: `cref:T:FSharp.Data.CsvRow`
 * API Reference: `cref:T:FSharp.Data.CsvExtensionsModule`

```fsharp
#if FSX
#r "nuget: FSharp.Data,{{fsdocs-package-version}}"
#endif

#if IPYNB
#r "nuget: FSharp.Data,{{fsdocs-package-version}}"

Formatter.SetPreferredMimeTypesFor(typeof<obj>, "text/plain")
Formatter.Register(fun (x: obj) (writer: TextWriter) -> fprintfn writer "%120A" x)
#endif
```

# XML Type Provider

This article demonstrates how to use the XML Type Provider to access XML documents
in a statically typed way. We first look at how the structure is inferred and then
demonstrate the provider by parsing an RSS feed.

The XML Type Provider provides statically typed access to XML documents.
It takes a sample document as an input (or a document containing a root XML node with
multiple child nodes that are used as samples). The generated type can then be used
to read files with the same structure

If the loaded file does not match the structure of the sample, a runtime error may occur
(but only when explicitly accessing an element incompatible with the original sample — e.g. if it is no longer present)

Starting from version 3.0.0 there is also the option of using a schema (XSD) instead of
relying on samples.

## Introducing the provider

To use this type provider, reference the `FSharp.Data` NuGet package. Open the namespace:

```fsharp
open FSharp.Data
```

### Inferring type from sample

The `XmlProvider<...>` takes one static parameter of type `string`. The parameter can
be _either_ a sample XML string _or_ a sample file (relative to the current folder or online
accessible via `http` or `https`). It is not likely that this could lead to ambiguities.

The following sample generates a type that can read simple XML documents with a root node
containing two attributes:

```fsharp
type Author = XmlProvider<"""<author name="Paul Feyerabend" born="1924" />""">
let sample = Author.Parse("""<author name="Karl Popper" born="1902" />""")

printfn "%s (%d)" sample.Name sample.Born
```

The type provider generates a type `Author` that has properties corresponding to the
attributes of the root element of the XML document. The types of the properties are
inferred based on the values in the sample document. In this case, the `Name` property
has a type `string` and `Born` is `int`.

XML is a quite flexible format, so we could represent the same document differently.
Instead of using attributes, we could use nested nodes (`<name>` and `<born>` nested
under `<author>`) that directly contain the values:

```fsharp
type AuthorAlt = XmlProvider<"<author><name>Karl Popper</name><born>1902</born></author>">
let doc = "<author><name>Paul Feyerabend</name><born>1924</born></author>"
let sampleAlt = AuthorAlt.Parse(doc)

printfn "%s (%d)" sampleAlt.Name sampleAlt.Born
```

The generated type provides exactly the same API for reading documents following this
convention (Note that you cannot use `AuthorAlt` to parse samples that use the
first style - the implementation of the types differs, they just provide the same public API.)

The provider turns a node into a simply typed property only when the node contains just
a primitive value and has no children or attributes.

### Types for more complex structure

Now let's look at a number of examples that have more interesting structure. First of
all, what if a node contains some value, but also has some attributes?

```fsharp
type Detailed = XmlProvider<"""<author><name full="true">Karl Popper</name></author>""">

let info =
    Detailed.Parse("""<author><name full="false">Thomas Kuhn</name></author>""")

printfn "%s (full=%b)" info.Name.Value info.Name.Full
```

If the node cannot be represented as a simple type (like `string`) then the provider
builds a new type with multiple properties. Here, it generates a property `Full`
(based on the name of the attribute) and infers its type to be boolean. Then it
adds a property with a (special) name `Value` that returns the content of the element.

### Types for multiple simple elements

Another interesting case is when there are multiple nodes that contain just a
primitive value. The following example shows what happens when the root node
contains multiple `<value>` nodes (note that if we leave out the parameter to the
`Parse` method, the same text used for the schema will be used as the runtime value).

```fsharp
type Test = XmlProvider<"<root><value>1</value><value>3</value></root>">

for v in Test.GetSample().Values do
    printfn "%d" v
```

The type provider generates a property `Values` that returns an array with the
values - as the `<value>` nodes do not contain any attributes or children, they
are turned into `int` values and so the `Values` property returns just `int[]`!

## Type inference hints / inline schemas

Starting with version 4.2.10 of this package, it's possible to enable basic type annotations
directly in the sample used by the provider, to complete or to override type inference.
(Only basic types are supported. See the reference documentation of the provider for the full list)

This feature is disabled by default and has to be explicitly enabled with the `InferenceMode`
static parameter.

Let's consider an example where this can be useful:

```fsharp
type AmbiguousEntity =
    XmlProvider<
        Sample="""
        <Entity Code="000" Length="0"/>
        <Entity Code="123" Length="42"/>
        <Entity Code="4E5" Length="1.83"/>
        """,
        SampleIsList=true
     >

let code = (AmbiguousEntity.GetSamples()[1]).Code
let length = (AmbiguousEntity.GetSamples()[1]).Length
```

In the previous example, `Code` is inferred as a `float`,
even though it looks more like it should be a `string`.
(`4E5` is interpreted as an exponential float notation instead of a string)

Now let's enable inline schemas:

```fsharp
open FSharp.Data.Runtime.StructuralInference

type AmbiguousEntity2 =
    XmlProvider<
        Sample="""
        <Entity Code="typeof{string}" Length="typeof{float{metre}}"/>
        <Entity Code="123" Length="42"/>
        <Entity Code="4E5" Length="1.83"/>
        """,
        SampleIsList=true,
        InferenceMode=InferenceMode.ValuesAndInlineSchemasOverrides
     >

let code2 = (AmbiguousEntity2.GetSamples()[1]).Code
let length2 = (AmbiguousEntity2.GetSamples()[1]).Length
```

With the `ValuesAndInlineSchemasOverrides` inference mode, the `typeof{string}` inline schema
takes priority over the type inferred from other values.
`Code` is now a `string`, as we wanted it to be!

Note that an alternative to obtain the same result would have been to replace all the `Code` values
in the samples with unambiguous string values. (But this can be very cumbersome, especially with big samples)

If we had used the `ValuesAndInlineSchemasHints` inference mode instead, our inline schema
would have had the same precedence as the types inferred from other values, and `Code`
would have been inferred as a choice between either a number or a string,
exactly as if we had added another sample with an unambiguous string value for `Code`.

### Units of measure

Inline schemas also enable support for units of measure.

In the previous example, the `Length` property is now inferred as a `float`
with the `metre` unit of measure (from the default SI units).

Warning: units of measures are discarded when merged with types without a unit or with a different unit.
As mentioned previously, with the `ValuesAndInlineSchemasHints` inference mode,
inline schemas types are merged with other inferred types with the same precedence.
Since values-inferred types never have units, inline-schemas-inferred types will lose their
unit if the sample contains other values...

## Processing philosophers

In this section, we look at an example that demonstrates how the type provider works
on a simple document that lists authors who write about a specific topic. The
sample document [`data/Writers.xml`](../data/Writers.xml) looks as follows:

    [lang=xml]
    <authors topic="Philosophy of Science">
      <author name="Paul Feyerabend" born="1924" />
      <author name="Thomas Kuhn" />
    </authors>

At runtime, we use the generated type provider to parse the following string
(which has the same structure as the sample document with the exception that
one of the `author` nodes also contains a `died` attribute):

```fsharp
let authors =
    """
  <authors topic="Philosophy of Mathematics">
    <author name="Bertrand Russell" />
    <author name="Ludwig Wittgenstein" born="1889" />
    <author name="Alfred North Whitehead" died="1947" />
  </authors> """
```

When initializing the `XmlProvider`, we can pass it a file name or a web URL.
The `Load` and `AsyncLoad` methods allow reading the data from a file or from a web resource. The
`Parse` method takes the data as a string, so we can now print the information as follows:

```fsharp
[<Literal>]
let ResolutionFolder = __SOURCE_DIRECTORY__

type Authors = XmlProvider<"../data/Writers.xml", ResolutionFolder=ResolutionFolder>
let topic = Authors.Parse(authors)

printfn "%s" topic.Topic

for author in topic.Authors do
    printf " - %s" author.Name
    author.Born |> Option.iter (printf " (%d)")
    printfn ""
```

The value `topic` has a property `Topic` (of type `string`), which returns the value
of the attribute with the same name. It also has a property `Authors` that returns
an array with all the authors. The `Born` property is missing for some authors,
so it becomes `option<int>` and we need to print it using `Option.iter`.

The `died` attribute was not present in the sample used for the inference, so we
cannot obtain it in a statically typed way (although it can still be obtained
dynamically using `author.XElement.Attribute(XName.Get("died"))`).

## Global inference mode

In the examples shown earlier, an element was never (recursively) contained in an
element of the same name (for example `<author>` never contained another `<author>`).
However, when we work with documents such as XHTML files, this can often be the case.
Consider for example, the following sample (a simplified version of
[`data/HtmlBody.xml`](../data/HtmlBody.xml)):

    [lang=xml]
    <div id="root">
      <span>Main text</span>
      <div id="first">
        <div>Second text</div>
      </div>
    </div>

Here, a `<div>` element can contain other `<div>` elements, and it is quite clear that
they should all have the same type - we want to be able to write a recursive function
that processes `<div>` elements. To make this possible, you need to set an optional
parameter `Global` to `true`:

```fsharp
type Html = XmlProvider<"../data/HtmlBody.xml", Global=true, ResolutionFolder=ResolutionFolder>
let html = Html.GetSample()
```

When the `Global` parameter is `true`, the type provider _unifies_ all elements of the
same name. This means that all `<div>` elements have the same type (with a union
of all attributes and all possible child nodes that appear in the sample document).

The type is located under a type `Html`, so we can write a `printDiv` function
that takes `Html.Div` and acts as follows:

```fsharp
/// Prints the content of a <div> element
let rec printDiv (div: Html.Div) =
    div.Spans |> Seq.iter (printfn "%s")
    div.Divs |> Seq.iter printDiv

    if div.Spans.Length = 0 && div.Divs.Length = 0 then
        div.Value |> Option.iter (printfn "%s")

// Print the root <div> element with all children
printDiv html
```

The function first prints all text included as `<span>` (the element never has any
attributes in our sample, so it is inferred as `string`), and then it recursively prints
the content of all `<div>` elements. If the element does not contain nested elements,
then we print the `Value` (inner text).

## Inferring date types

Element and attribute values that look like dates are inferred as `DateTime` or `DateTimeOffset`.
Values that already carry an explicit timezone offset (e.g. `"2023-06-15T12:00:00+02:00"`) are always
inferred as `DateTimeOffset`.

On .NET 6 and later, when you set `PreferDateOnly = true`, values that represent a date without a time
component (e.g. `"2023-01-15"`) are inferred as `DateOnly`, and time-only values as `TimeOnly`.
By default (`PreferDateOnly = false`), all date values are inferred as `DateTime` for backward compatibility.

Set `PreferDateTimeOffset = true` to infer all date-time values (that would otherwise be `DateTime`) as
`DateTimeOffset`. This is useful when you need timezone-aware values. `PreferDateTimeOffset` and
`PreferDateOnly` are independent: `DateOnly` values stay as `DateOnly` even when `PreferDateTimeOffset=true`.

## Loading Directly from a File or URL

In many cases, we might want to define schema using a local sample file, but then directly
load the data from disk or from a URL either synchronously (with `Load`) or asynchronously
(with `AsyncLoad`).

For this example, I am using the US Census data set from `https://api.census.gov/data.xml`, a sample of
which I have used here for `../data/Census.xml`. This sample is greatly reduced from the live data, so
that it contains only the elements and attributes relevant to us:

    [lang=xml]
    <census-api
        xmlns="http://thedataweb.rm.census.gov/api/discovery/"
        xmlns:dcat="http://www.w3.org/ns/dcat#"
        xmlns:dct="http://purl.org/dc/terms/">
        <dct:dataset>
            <dct:title>2006-2010 American Community Survey 5-Year Estimates</dct:title>
            <dcat:distribution
                dcat:accessURL="https://api.census.gov/data/2010/acs5">
            </dcat:distribution>
        </dct:dataset>
        <dct:dataset>
            <dct:title>2006-2010 American Community Survey 5-Year Estimates</dct:title>
            <dcat:distribution
                dcat:accessURL="https://api.census.gov/data/2010/acs5">
            </dcat:distribution>
        </dct:dataset>
    </census-api>

When doing this for your scenario, be careful to ensure that enough data is given for the provider
to infer the schema correctly. For example, the first level `<dct:dataset>` element must be included at
least twice for the provider to infer the `Datasets` array rather than a single `Dataset` object.

```fsharp
type Census = XmlProvider<"../data/Census.xml", ResolutionFolder=ResolutionFolder>

let data = Census.Load("https://api.census.gov/data.xml")

let apiLinks =
    data.Datasets
    |> Array.map (fun ds -> ds.Title, ds.Distribution.AccessUrl)
    |> Array.truncate 10
```

This US Census data is an interesting dataset with this top level API returning hundreds of other
datasets each with their own API. Here, we use the Census data to get a list of titles and URLs for
the lower level APIs.

## Bringing in Some Async Action

Let's go one step further and assume here a slightly contrived but certainly plausible example where
we cache the Census URLs and refresh once in a while. Perhaps we want to load this in the background
and then post each link over (for example) a message queue.

This is where `AsyncLoad` comes into play:

```fsharp
let enqueue (title, apiUrl) =
    // do the real message enqueueing here instead of
    printfn "%s -> %s" title apiUrl

// helper task which gets scheduled on some background thread somewhere...
let cacheJanitor () =
    async {
        let! reloadData = Census.AsyncLoad("https://api.census.gov/data.xml")

        reloadData.Datasets
        |> Array.map (fun ds -> ds.Title, ds.Distribution.AccessUrl)
        |> Array.iter enqueue
    }
```

## Reading RSS feeds

To conclude this introduction with a more interesting example, let's look at how to parse an
RSS feed. As discussed earlier, we can use relative paths or web addresses when calling
the type provider:

```fsharp
type Rss = XmlProvider<"https://tomasp.net/rss.xml">
```

This code builds a type `Rss` that represents RSS feeds (with the features that are used
on `https://tomasp.net`). The type `Rss` provides static methods `Parse`, `Load` and `AsyncLoad`
to construct it - here, we just want to reuse the same URI of the schema, so we
use the `GetSample` static method:

```fsharp
let blog = Rss.GetSample()
```

Printing the title of the RSS feed together with a list of recent posts is now quite
easy - you can simply type `blog` followed by `.` and see what the autocompletion
offers. The code looks like this:

```fsharp
// Title is a property returning string
printfn "%s" blog.Channel.Title

// Get all item nodes and print title with link
for item in blog.Channel.Items do
    printfn " - %s (%s)" item.Title item.Link
```

## Transforming XML

In this example we will now also create XML in addition to consuming it.
Consider the problem of flattening a data set. Let's say you have xml data that looks like this:

```fsharp
[<Literal>]
let customersXmlSample =
    """
  <Customers>
    <Customer name="ACME">
      <Order Number="A012345">
        <OrderLine Item="widget" Quantity="1"/>
      </Order>
      <Order Number="A012346">
        <OrderLine Item="trinket" Quantity="2"/>
      </Order>
    </Customer>
    <Customer name="Southwind">
      <Order Number="A012347">
        <OrderLine Item="skyhook" Quantity="3"/>
        <OrderLine Item="gizmo" Quantity="4"/>
      </Order>
    </Customer>
  </Customers>"""
```

and you want to transform it into something like this:

```fsharp
[<Literal>]
let orderLinesXmlSample =
    """
  <OrderLines>
    <OrderLine Customer="ACME" Order="A012345" Item="widget" Quantity="1"/>
    <OrderLine Customer="ACME" Order="A012346" Item="trinket" Quantity="2"/>
    <OrderLine Customer="Southwind" Order="A012347" Item="skyhook" Quantity="3"/>
    <OrderLine Customer="Southwind" Order="A012347" Item="gizmo" Quantity="4"/>
  </OrderLines>"""
```

We'll create types from both the input and output samples and use the constructors on the types generated by the XmlProvider:

```fsharp
type InputXml = XmlProvider<customersXmlSample>
type OutputXml = XmlProvider<orderLinesXmlSample>

let orderLines =
    OutputXml.OrderLines
        [| for customer in InputXml.GetSample().Customers do
               for order in customer.Orders do
                   for line in order.OrderLines do
                       yield OutputXml.OrderLine(customer.Name, order.Number, line.Item, line.Quantity) |]
```

## Using a schema (XSD)

The `Schema` parameter can be used (instead of `Sample`) to specify an XML schema.
The value of the parameter can be either the name of a schema file or plain text
like in the following example:

```fsharp
type Person =
    XmlProvider<
        Schema="""
  <xs:schema xmlns:xs="http://www.w3.org/2001/XMLSchema"
    elementFormDefault="qualified" attributeFormDefault="unqualified">
    <xs:element name="person">
      <xs:complexType>
        <xs:sequence>
          <xs:element name="surname" type="xs:string"/>
          <xs:element name="birthDate" type="xs:date"/>
        </xs:sequence>
      </xs:complexType>
    </xs:element>
  </xs:schema>"""
     >

let turing =
    Person.Parse
        """
  <person>
    <surname>Turing</surname>
    <birthDate>1912-06-23</birthDate>
  </person>
  """

printfn "%s was born in %d" turing.Surname turing.BirthDate.Year
```

The properties of the provided type are derived from the schema instead of being inferred from samples.

Usually, a schema is not specified as plain text but stored in a file like
[`data/po.xsd`](../data/po.xsd) and the uri is set in the `Schema` parameter:

```fsharp
type PurchaseOrder = XmlProvider<Schema="../data/po.xsd">
```

When the file includes other schema files, the `ResolutionFolder` parameter can help locating them.
The uri may also refer to online resources:

```fsharp
type RssXsd = XmlProvider<Schema="https://www.w3schools.com/xml/note.xsd">
```

The schema is expected to define a root element (a global element with a complex type).
In case of multiple root elements:

```fsharp
type TwoRoots =
    XmlProvider<
        Schema="""
  <xs:schema xmlns:xs="http://www.w3.org/2001/XMLSchema"
    elementFormDefault="qualified" attributeFormDefault="unqualified">
    <xs:element name="root1">
      <xs:complexType>
        <xs:attribute name="foo" type="xs:string" use="required" />
        <xs:attribute name="fow" type="xs:int" />
      </xs:complexType>
    </xs:element>
    <xs:element name="root2">
      <xs:complexType>
        <xs:attribute name="bar" type="xs:string" use="required" />
        <xs:attribute name="baz" type="xs:date" use="required" />
      </xs:complexType>
    </xs:element>
  </xs:schema>
"""
     >
```

the provided type has an optional property for each alternative:

```fsharp
let e1 = TwoRoots.Parse "<root1 foo='aa' fow='2' />"

match e1.Root1, e1.Root2 with
| Some x, None -> printfn "Foo = %s and Fow = %A" x.Foo x.Fow
| _ -> failwith "Unexpected"

let e2 = TwoRoots.Parse "<root2 bar='aa' baz='2017-12-22' />"

match e2.Root1, e2.Root2 with
| None, Some x -> printfn "Bar = %s and Baz = %O" x.Bar x.Baz
| _ -> failwith "Unexpected"
```

### Common XSD constructs: sequence and choice

A `sequence` is the most common way of structuring elements in a schema.
The following xsd defines `foo` as a sequence made of an arbitrary number
of `bar` elements followed by a single `baz` element.

```fsharp
type FooSequence =
    XmlProvider<
        Schema="""
    <xs:schema xmlns:xs="http://www.w3.org/2001/XMLSchema"
      elementFormDefault="qualified" attributeFormDefault="unqualified">
        <xs:element name="foo">
          <xs:complexType>
            <xs:sequence>
              <xs:element name="bar" type="xs:int" maxOccurs="unbounded" />
              <xs:element name="baz" type="xs:date" minOccurs="1" />
            </xs:sequence>
          </xs:complexType>
        </xs:element>
    </xs:schema>"""
     >
```

here a valid xml element is parsed as an instance of the provided type, with two properties corresponding to `bar` and `baz` elements, where the former is an array in order to hold multiple elements:

```fsharp
let fooSequence =
    FooSequence.Parse
        """
<foo>
    <bar>42</bar>
    <bar>43</bar>
    <baz>1957-08-13</baz>
</foo>"""

printfn "%d" fooSequence.Bars.[0] // 42
printfn "%d" fooSequence.Bars.[1] // 43
printfn "%d" fooSequence.Baz.Year // 1957
```

Instead of a sequence we may have a `choice`:

```fsharp
type FooChoice =
    XmlProvider<
        Schema="""
    <xs:schema xmlns:xs="http://www.w3.org/2001/XMLSchema"
      elementFormDefault="qualified" attributeFormDefault="unqualified">
        <xs:element name="foo">
          <xs:complexType>
            <xs:choice>
              <xs:element name="bar" type="xs:int" maxOccurs="unbounded" />
              <xs:element name="baz" type="xs:date" minOccurs="1" />
            </xs:choice>
          </xs:complexType>
        </xs:element>
    </xs:schema>"""
     >
```

although a choice is akin to a union type in F#, the provided type still has
properties for `bar` and `baz` directly available on the `foo` object; in fact
the properties representing alternatives in a choice are simply made optional
(notice that for arrays this is not even necessary because an array can be empty).
This decision is due to technical limitations (discriminated unions are not supported
in type providers) but also preferred because it improves discoverability:
intellisense can show both alternatives. There is a lack of precision but this is not the main goal.

```fsharp
let fooChoice =
    FooChoice.Parse
        """
<foo>
  <baz>1957-08-13</baz>
</foo>"""

printfn "%d items" fooChoice.Bars.Length // 0 items

match fooChoice.Baz with
| Some date -> printfn "%d" date.Year // 1957
| None -> ()
```

Another xsd construct to model the content of an element is `all`, which is used less often and
it's like a sequence where the order of elements does not matter. The corresponding provided type
in fact is essentially the same as for a sequence.

### Advanced schema constructs

XML Schema provides various extensibility mechanisms. The following example
is a terse summary mixing substitution groups with abstract recursive definitions.

```fsharp
type Prop =
    XmlProvider<
        Schema="""
    <xs:schema xmlns:xs="http://www.w3.org/2001/XMLSchema"
      elementFormDefault="qualified" attributeFormDefault="unqualified">
        <xs:element name="Formula" abstract="true"/>
        <xs:element name="Prop" type="xs:string" substitutionGroup="Formula"/>
        <xs:element name="And" substitutionGroup="Formula">
          <xs:complexType>
            <xs:sequence>
              <xs:element ref="Formula" minOccurs="2" maxOccurs="2"/>
              </xs:sequence>
          </xs:complexType>
        </xs:element>
    </xs:schema>"""
     >

let formula =
    Prop.Parse
        """
    <And>
        <Prop>p1</Prop>
        <And>
            <Prop>p2</Prop>
            <Prop>p3</Prop>
        </And>
    </And>
    """

printfn "%s" formula.Props.[0] // p1
printfn "%s" formula.Ands.[0].Props.[0] // p2
printfn "%s" formula.Ands.[0].Props.[1] // p3
```

Substitution groups are like choices, and the type provider produces an optional
property for each alternative.

### Validation
The `GetSchema` method on the generated type returns an instance
of `System.Xml.Schema.XmlSchemaSet` that can be used to validate documents:

```fsharp
open System.Xml.Schema
let schema = Person.GetSchema()
turing.XElement.Document.Validate(schema, validationEventHandler = null)
```

The `Validate` method accepts a callback to handle validation issues;
passing `null` will turn validation errors into exceptions.
There are overloads to allow other effects (for example setting default values
by enabling the population of the XML tree with the post-schema-validation infoset;
for details see the [documentation](https://docs.microsoft.com/en-us/dotnet/api/system.xml.schema.extensions.validate?view=netframework-4.7.2)).

### Remarks on using a schema
The XML Type Provider supports most XSD features.
Anyway the [XML Schema](https://www.w3.org/XML/Schema) specification is rich and complex and also provides a
fair degree of [openness](http://docstore.mik.ua/orelly/xml/schema/ch13_02.htm)
which may be [difficult to handle](https://link.springer.com/chapter/10.1007/978-3-540-76786-2_6) in
data binding tools; but in FSharp.Data, when providing typed views on elements becomes too challenging
(take for example [wildcards](https://www.w3.org/TR/xmlschema11-1/#Wildcards)) the underlying `XElement`
is still available.

An important design decision is to focus on elements and not on complex types; while the latter
may be valuable in schema design, our goal is simply to obtain an easy and safe way to access xml data.
In other words, the provided types are not intended for domain modeling (it's one of the very few cases
where optional properties are preferred to sum types).
Hence, we do not provide types corresponding to complex types in a schema but only corresponding
to elements (of course, the underlying complex types still affect the shape of the provided types
but this happens only implicitly).
Focusing on element shapes lets us generate a type that should be essentially the same as one
inferred from a significant set of valid samples. This allows a smooth transition (replacing `Sample` with `Schema`)
when a schema becomes available.

Note that inline schemas (values of the form `typeof{...}`) are not supported inside XSD documents.

## Related articles

 * [Using JSON provider in a library](JsonProvider.html#jsonlib) also applies to XML type provider
 * API Reference: `cref:T:FSharp.Data.XmlProvider` type provider
 * API Reference: `cref:T:FSharp.Data.XElementExtensions`

```fsharp
#if FSX
#r "nuget: FSharp.Data,{{fsdocs-package-version}}"
#endif

#if IPYNB
#r "nuget: FSharp.Data,{{fsdocs-package-version}}"

Formatter.SetPreferredMimeTypesFor(typeof<obj>, "text/plain")
Formatter.Register(fun (x: obj) (writer: TextWriter) -> fprintfn writer "%120A" x)
#endif
```

# HTML Type Provider

This article demonstrates how to use the HTML type provider to read HTML pages in a
statically typed way. The provider is useful for extracting data from pages that expose
information as HTML tables or via [schema.org microdata](https://schema.org/) markup.

The HTML Type Provider takes a sample HTML document as input — either a URL, a local file
path, or an inline HTML string — and generates F# types for the tables and microdata found
in that document. You can then load live data using the same or a different URL at runtime.

## Parsing HTML Tables

HTML tables (`<table>` elements) are the primary target of the HTML Type Provider.
Each discovered table becomes a typed property on the generated `.Tables` container.

**Table naming**: Table properties are named after the nearest preceding heading element
(`<h2>`, `<h3>`, etc.), the `<caption>` element, or the table's `id`, `name`, `title`,
`summary`, or `aria-label` attribute — whichever is found first. If none are found the
table is named `Table1`, `Table2`, etc. by position.

**Column types**: The provider infers column types (`int`, `float`, `DateTime`, `string`,
etc.) from the values in the sample document. Columns that cannot be fully inferred
default to `string`.

```fsharp
open FSharp.Data
```

### Formula 1 Race Calendar (Wikipedia)

This example extracts the 2017 Formula 1 race calendar from Wikipedia. The page has
multiple tables; we access the one whose nearest preceding heading is "Calendar".

The provider infers that `Round` is an integer and `Date` is a `DateTime` based on the
sample data.

```fsharp
[<Literal>]
let F1_2017_URL =
    "https://en.wikipedia.org/wiki/2017_FIA_Formula_One_World_Championship"

type F1_2017 = HtmlProvider<F1_2017_URL>

// Download the table for the 2017 F1 calendar from Wikipedia
let f1Calendar = F1_2017.Load(F1_2017_URL).Tables.Calendar

// Look at the top row, being the first race of the calendar
let firstRow = f1Calendar.Rows |> Seq.head
let round = firstRow.Round
let grandPrix = firstRow.``Grand Prix``
let date = firstRow.Date

// Print the round, location and date for each race
for row in f1Calendar.Rows do
    printfn "Race, round %A is hosted at %A on %A" row.Round row.``Grand Prix`` row.Date
```

The generated type has a property `Rows` that returns the data from the HTML page as a
collection of rows. We iterate over the rows using a `for` loop. The row type has
properties such as `Grand Prix`, `Circuit`, `Round` and `Date` that correspond to the
columns in the HTML table.

The `Load` method accepts any URL, file path, or HTML string — we could load a different
season's page at runtime while still using the 2017 page for type inference at compile time.

### Wikipedia S&P 500 Components

This example queries the Wikipedia list of S&P 500 companies, which exposes symbol,
sector, and founding year for each constituent. Note that the table has no heading or
caption, so the provider names it `Table1` by position.

```fsharp
[<Literal>]
let SP500_URL =
    "https://en.wikipedia.org/wiki/List_of_S%26P_500_companies"

type SP500 = HtmlProvider<SP500_URL>

let sp500 = SP500.Load(SP500_URL)

// Table1 is the main constituents table (no caption on the Wikipedia page)
let companies = sp500.Tables.Table1

// Show the first five companies with their sector
for row in companies.Rows |> Seq.truncate 5 do
    printfn "%s (%s) — %s, founded %d" row.Symbol row.Security row.``GICS Sector`` row.Founded
```

We can also use standard F# collection functions to analyse the data — for example,
grouping companies by sector to see how many are in each:

```fsharp
let bySector =
    companies.Rows
    |> Seq.groupBy (fun r -> r.``GICS Sector``)
    |> Seq.map (fun (sector, rows) -> sector, Seq.length rows)
    |> Seq.sortByDescending snd
    |> Seq.toArray
```

### NuGet Package Statistics

This example uses the HTML Type Provider to scrape download statistics for the
`FSharp.Data` package from NuGet. Because we pass the live URL as the type parameter,
the default constructor loads the same live page at runtime.

```fsharp
type NugetStats = HtmlProvider<"https://www.nuget.org/packages/FSharp.Data">

// Load the live package stats for FSharp.Data
let rawStats = NugetStats().Tables.``Version History of FSharp.Data``

// Helper to extract the minor version string (e.g. "6.4" from "6.4.0")
let getMinorVersion (v: string) =
    System.Text.RegularExpressions.Regex(@"\d+\.\d+").Match(v).Value

// Group downloads by minor version
let downloadsByMinorVersion =
    rawStats.Rows
    |> Seq.groupBy (fun r -> getMinorVersion r.Version)
    |> Seq.map (fun (k, xs) -> k, xs |> Seq.sumBy (fun x -> x.Downloads))
    |> Seq.toArray
```

### Getting Statistics on Doctor Who (Multiple Tables)

Wikipedia pages often contain many tables. This example loads the Doctor Who episode
guide and aggregates viewing figures by director across the first series.

```fsharp
[<Literal>]
let DrWho =
    "https://en.wikipedia.org/wiki/List_of_Doctor_Who_episodes_(1963%E2%80%931989)"

let doctorWho = new HtmlProvider<DrWho>()

// Get the average number of viewers for each director in Series 1
let viewersByDirector =
    doctorWho.Tables.``Season 1 (1963-1964)``.Rows
    |> Seq.groupBy (fun episode -> episode.``Directed by``)
    |> Seq.map (fun (director, episodes) ->
        let avgViewers =
            episodes |> Seq.averageBy (fun e -> e.``UK viewers (millions)``)

        director, avgViewers)
    |> Seq.toArray
```

## Schema.org Microdata

In addition to HTML tables, the provider also understands
[HTML microdata](https://html.spec.whatwg.org/multipage/microdata.html) — the
`itemscope` / `itemtype` / `itemprop` attributes defined by the
[schema.org](https://schema.org/) vocabulary.  When the sample document contains
`itemscope` elements, the provider generates a `.Schemas` container with one typed
property per schema type found.

The example below uses an inline HTML string as the type parameter sample.  At runtime
you can call `.Load(url)` to parse any live page that uses the same schema types.

```fsharp
[<Literal>]
let ProductCatalogSample =
    """<html><body>
  <div itemscope itemtype="http://schema.org/Product">
    <span itemprop="name">FSharp.Data</span>
    <span itemprop="description">F# data-access library</span>
    <span itemprop="brand">F# Foundation</span>
    <span itemprop="sku">FSHARP-DATA</span>
  </div>
  <div itemscope itemtype="http://schema.org/Product">
    <span itemprop="name">Newtonsoft.Json</span>
    <span itemprop="description">Popular high-performance JSON framework for .NET</span>
    <span itemprop="brand">James Newton-King</span>
    <span itemprop="sku">NEWTONSOFT-JSON</span>
  </div>
</body></html>"""

type ProductCatalog = HtmlProvider<ProductCatalogSample>

let catalog = ProductCatalog.Parse(ProductCatalogSample)

// Schemas.Product returns an array of typed Product items
for product in catalog.Schemas.Product do
    printfn "%s — %s (SKU: %s)" product.Name product.Brand product.Sku
```

Each item in `Schemas.Product` has one string property per `itemprop` name discovered in
the sample, with names Pascal-cased for F# convention.  The `.Html` property gives
access to the underlying `HtmlNode` for cases where you need to traverse sub-elements.

You can mix microdata and table extraction in the same type:

```fsharp
[<Literal>]
let MixedPageSample =
    """<html><body>
  <div itemscope itemtype="http://schema.org/Person">
    <span itemprop="name">Grace Hopper</span>
    <span itemprop="jobTitle">Rear Admiral</span>
    <span itemprop="alumniOf">Yale University</span>
  </div>
  <table>
    <tr><th>Year</th><th>Achievement</th></tr>
    <tr><td>1944</td><td>Debugged the Harvard Mark II</td></tr>
    <tr><td>1952</td><td>First compiler (A-0 System)</td></tr>
    <tr><td>1959</td><td>Co-designed COBOL</td></tr>
  </table>
</body></html>"""

type PersonPage = HtmlProvider<MixedPageSample>

let page = PersonPage.Parse(MixedPageSample)

// Access the microdata
let person = page.Schemas.Person |> Array.head
printfn "Name: %s, Title: %s" person.Name person.JobTitle

// Access the table
for row in page.Tables.Table1.Rows do
    printfn "%d: %s" row.Year row.Achievement
```

## JSON-LD Structured Data

Many modern websites — including **Wikipedia** — embed structured metadata as
[JSON-LD](https://json-ld.org/) inside `<script type="application/ld+json">` elements in
the page `<head>`.  `HtmlProvider` now parses these blocks automatically and exposes them
via a typed `.JsonLd` container, exactly like the `.Schemas` container for microdata.

### What Wikipedia exposes via JSON-LD

Wikipedia embeds a JSON-LD block on every article page that describes the article using
the [schema.org `Article` type](https://schema.org/Article).  The block includes:

| Property | Description |
|---|---|
| `name` | Article title |
| `headline` | Short headline |
| `description` | Brief description |
| `url` | Canonical URL |
| `datePublished` | First published date |
| `dateModified` | Last modified date |

Wikipedia also has pages about specific entities (people, places, organisations, events)
that carry a `mainEntity` link back to the corresponding [Wikidata](https://www.wikidata.org/)
item, and article categories encoded as `about` objects.

The sample HTML below mirrors the structure Wikipedia actually serves:

```fsharp
[<Literal>]
let WikipediaArticleSample =
    """<html>
<head>
  <script type="application/ld+json">
  {
    "@context": "https://schema.org",
    "@type": "Article",
    "name": "F Sharp (programming language)",
    "headline": "Functional-first programming language for .NET",
    "description": "F# is a strongly typed, multi-paradigm programming language.",
    "url": "https://en.wikipedia.org/wiki/F_Sharp_(programming_language)",
    "datePublished": "2003-01-01",
    "dateModified": "2024-06-15",
    "license": "https://creativecommons.org/licenses/by-sa/4.0/",
    "inLanguage": "en"
  }
  </script>
</head>
<body>
  <table>
    <tr><th>Year</th><th>Event</th></tr>
    <tr><td>2002</td><td>F# created by Don Syme at Microsoft Research Cambridge</td></tr>
    <tr><td>2005</td><td>First public release of F#</td></tr>
    <tr><td>2010</td><td>F# ships with Visual Studio 2010</td></tr>
    <tr><td>2020</td><td>F# 5.0 released</td></tr>
  </table>
</body>
</html>"""

type WikipediaArticle = HtmlProvider<WikipediaArticleSample>

let wiki = WikipediaArticle.Parse(WikipediaArticleSample)

// Access the JSON-LD Article metadata
let article = wiki.JsonLd.Article |> Array.head
printfn "Title: %s" article.Name
printfn "Description: %s" article.Description
printfn "Published: %s  |  Modified: %s" article.DatePublished article.DateModified
printfn "URL: %s" article.Url
```

The `.JsonLd` container has one property per `@type` found in the JSON-LD blocks.  Each
property returns an array of items — so `wiki.JsonLd.Article` is an
`WikipediaArticle+Article[]`.  Each item has one `string` property per top-level scalar
field (strings, numbers, booleans), with names Pascal-cased for F# convention.  A `.Raw`
property gives the original JSON text if you need to access complex nested values.

### Wikipedia timeline article: tables + JSON-LD metadata

The next example shows combining the Wikipedia HTML table (a timeline of events) with the
JSON-LD article metadata, all via a single provider type:

```fsharp
// Access the events table in the same page
for row in wiki.Tables.Table1.Rows do
    printfn "%d: %s" row.Year row.Event
```

### Multiple JSON-LD types on one page

Some pages include multiple JSON-LD blocks, e.g. a `WebPage` descriptor alongside the
`Article`.  The provider generates separate typed properties for each `@type`:

```fsharp
[<Literal>]
let WikipediaWithWebPageSample =
    """<html>
<head>
  <script type="application/ld+json">
  {
    "@context": "https://schema.org",
    "@type": "WebPage",
    "name": "F Sharp — Wikipedia",
    "url": "https://en.wikipedia.org/wiki/F_Sharp_(programming_language)",
    "inLanguage": "en",
    "isPartOf": "https://en.wikipedia.org/"
  }
  </script>
  <script type="application/ld+json">
  {
    "@context": "https://schema.org",
    "@type": "Article",
    "name": "F Sharp (programming language)",
    "headline": "Functional-first programming language for .NET",
    "description": "F# is a strongly typed, multi-paradigm programming language.",
    "url": "https://en.wikipedia.org/wiki/F_Sharp_(programming_language)",
    "datePublished": "2003-01-01",
    "dateModified": "2024-06-15"
  }
  </script>
</head>
<body></body>
</html>"""

type WikipediaWithWebPage = HtmlProvider<WikipediaWithWebPageSample>

let wikiMulti = WikipediaWithWebPage.Parse(WikipediaWithWebPageSample)

// Both JsonLd types are available as separate typed properties
printfn "WebPage name: %s" wikiMulti.JsonLd.WebPage.[0].Name
printfn "Article name: %s" wikiMulti.JsonLd.Article.[0].Name
printfn "Article published: %s" wikiMulti.JsonLd.Article.[0].DatePublished
```

### Accessing raw JSON for complex properties

For properties with nested object values (such as `image`, `author`, or `publisher`
in a Wikipedia article), only scalar top-level fields are reflected as typed properties.
Use the `.Raw` property to access the full original JSON and parse it further with
`JsonProvider` or `JsonValue.Parse` if needed:

```fsharp
[<Literal>]
let WikipediaPersonSample =
    """<html>
<head>
  <script type="application/ld+json">
  {
    "@context": "https://schema.org",
    "@type": "Article",
    "name": "Alan Turing",
    "headline": "British mathematician and computer scientist",
    "description": "Alan Mathison Turing was an English mathematician, computer scientist, logician, cryptanalyst, philosopher, and theoretical biologist.",
    "url": "https://en.wikipedia.org/wiki/Alan_Turing",
    "datePublished": "2001-10-13",
    "dateModified": "2024-09-10",
    "license": "https://creativecommons.org/licenses/by-sa/4.0/",
    "inLanguage": "en"
  }
  </script>
</head>
<body>
  <table>
    <tr><th>Year</th><th>Achievement</th></tr>
    <tr><td>1936</td><td>Turing machine concept published</td></tr>
    <tr><td>1939</td><td>Bombe code-breaking machine</td></tr>
    <tr><td>1950</td><td>Turing Test proposed</td></tr>
  </table>
</body>
</html>"""

type WikipediaPerson = HtmlProvider<WikipediaPersonSample>

let turingPage = WikipediaPerson.Parse(WikipediaPersonSample)

// JSON-LD article metadata
let turingArticle = turingPage.JsonLd.Article.[0]
printfn "Subject: %s" turingArticle.Name
printfn "Published: %s" turingArticle.DatePublished
printfn "License: %s" turingArticle.License

// Timeline table from the article body
for row in turingPage.Tables.Table1.Rows do
    printfn "%d — %s" row.Year row.Achievement
```

## Summary of structured data formats

| Format | HTML mechanism | Provider access | Typical use |
|---|---|---|---|
| Tables | `<table>` elements | `.Tables.TableName` | Tabular data, statistics |
| Microdata | `itemscope`/`itemprop` attributes | `.Schemas.TypeName` | Inline product/event/person markup |
| JSON-LD | `<script type="application/ld+json">` | `.JsonLd.TypeName` | Article/page metadata, SEO |

All three formats can coexist in the same `HtmlProvider` type.

## Related articles

 * [HTML Parser](HtmlParser.html) - provides more information about
   working with HTML documents dynamically.

```fsharp
#if FSX
#r "nuget: FSharp.Data,{{fsdocs-package-version}}"
#endif

#if IPYNB
#r "nuget: FSharp.Data,{{fsdocs-package-version}}"

Formatter.SetPreferredMimeTypesFor(typeof<obj>, "text/plain")
Formatter.Register(fun (x: obj) (writer: TextWriter) -> fprintfn writer "%120A" x)
#endif
```

# HTML Parser

This article demonstrates how to use the HTML Parser to parse HTML files.

The HTML parser takes any fragment of HTML, uri or a stream and trys to parse it into a DOM.
The parser is based on the [HTML Living Standard](http://www.whatwg.org/specs/web-apps/current-work/multipage/index.html#contents)
Once a document/fragment has been parsed, a set of extension methods over the HTML DOM elements allow you to extract information from a web page
independently of the actual HTML Type provider.

```fsharp
open FSharp.Data
```

The following example uses Google to search for `FSharp.Data` and then parses the first set of
search results from the page, extracting the URL and Title of the link.
We use the `cref:T:FSharp.Data.HtmlDocument` type.

To achieve this we must first parse the webpage into our DOM. We can do this using
the `cref:M:FSharp.Data.HtmlDocument.Load` method. This method will take a URL and make a synchronous web call
to extract the data from the page. Note: an asynchronous variant `cref:M:FSharp.Data.HtmlDocument.AsyncLoad` is also available

```fsharp
let results = HtmlDocument.Load("http://www.google.co.uk/search?q=FSharp.Data")
```

Now that we have a loaded HTML document we can begin to extract data from it.
Firstly, we want to extract all of the anchor tags `a` out of the document, then
inspect the links to see if it has a `href` attribute, using `cref:M:FSharp.Data.HtmlDocumentExtensions.Descendants`. If it does, extract the value,
which in this case is the url that the search result is pointing to, and additionally the
`InnerText` of the anchor tag to provide the name of the web page for the search result
we are looking at.

```fsharp
let links =
    results.Descendants [ "a" ]
    |> Seq.choose (fun x -> x.TryGetAttribute("href") |> Option.map (fun a -> x.InnerText(), a.Value()))
    |> Seq.truncate 10
    |> Seq.toList
```

Now that we have extracted our search results you will notice that there are lots of
other links to various Google services and cached/similar results. Ideally, we would
like to filter these results as we are probably not interested in them.
At this point we simply have a sequence of Tuples, so F# makes this trivial using `Seq.filter`
and `Seq.map`.

```fsharp
let searchResults =
    links
    |> List.filter (fun (name, url) -> name <> "Cached" && name <> "Similar" && url.StartsWith("/url?"))
    |> List.map (fun (name, url) -> name, url.Substring(0, url.IndexOf("&sa=")).Replace("/url?q=", ""))
```

```fsharp
#if FSX
#r "nuget: FSharp.Data,{{fsdocs-package-version}}"
#endif

#if IPYNB
#r "nuget: FSharp.Data,{{fsdocs-package-version}}"

Formatter.SetPreferredMimeTypesFor(typeof<obj>, "text/plain")
Formatter.Register(fun (x: obj) (writer: TextWriter) -> fprintfn writer "%120A" x)
#endif
```

# HTML CSS selectors

This article demonstrates how to use HTML CSS selectors to browse the DOM of parsed HTML files.
We use the `cref:T:FSharp.Data.HtmlDocument` type and associated `cref:T:FSharp.Data.HtmlDocumentModule` module
and `cref:T:FSharp.Data.HtmlDocumentExtensions` extensions.

The usage of CSS selectors is a very natural way to parse HTML when we come from Web developments.
The HTML CSS selectors are based on the [JQuery selectors](https://api.jquery.com/category/selectors/).
To use CSS selectors, reference the FSharp.Data package. You then need to open `FSharp.Data` namespace, which
automatically exposes extension methods that implement the CSS selectors.

```fsharp
open FSharp.Data
```

## Practice 1: Search for FSharp.Data on Google

We will parse links of a Google to search for `FSharp.Data` like in the [HTML Parser](HtmlParser.html) article.

```fsharp
let googleUrl = "http://www.google.co.uk/search?q=FSharp.Data"
let doc = HtmlDocument.Load(googleUrl)
```

To make sure we extract search results only, we will parse links in the `<div>` with id `search`.
Then we can, for example, use the direct descendants selector to select another `<div>` with the
id `ires`. The CSS selector to do so is `div#search > div#ires`:

```fsharp
let links =
    doc.CssSelect("div#search > div#ires div.g > div.s div.kv cite")
    |> List.map (fun n ->
        match n.InnerText() with
        | t when (t.StartsWith("https://") || t.StartsWith("http://")) -> t
        | t -> "http://" + t)
```

The rest of the selector (written as `li.g > div.s`) skips the first 4 sub-results targeting GitHub pages,
so we only extract proper links.

Now, we might want the page titles associated with their URLs. To do this, we can use the `List.zip` function:

```fsharp
let searchResults =
    doc.CssSelect("div#search > div#ires div.g > h3")
    |> List.map (fun n -> n.InnerText())
    |> List.zip (links)
```

## Practice 2: Search F# books on Google Books

We will parse links of the Google Books web site, searching for `F#`. After downloading the document,
we simply ensure to match good links with their CSS's styles and DOM's hierarchy. In case of Google Books,
we need to look for `<div>` with `class` set to `g`, then for `<h3>` with CSS class `r` and then for all `<a>` elements:

```fsharp
let fsys = "https://www.google.com/search?tbm=bks&q=F%23"
let doc2 = HtmlDocument.Load(fsys)

let books =
    doc2.CssSelect("div.g h3.r a")
    |> List.map (fun a -> a.InnerText().Trim(), a.AttributeValue("href"))
    |> List.filter (fun (title, href) -> title.Contains("F#"))
```

## JQuery selectors

This section provides a quick overview of the supported CSS selectors. If you are familiar
with CSS selectors in JQuery, then you will see that most of the features are the same.
You can also refer to the table below for a complete list of supported selectors.

### Attribute Contains Prefix Selector

Finds all links with an English hreflang attribute.

```fsharp
let englishDoc =
    HtmlDocument.Parse(
        """
  <!doctype html>
  <html lang="en">
  <body>
    <a href="example.html" hreflang="en">Some text</a>
    <a href="example.html" hreflang="en-UK">Some other text</a>
    <a href="example.html" hreflang="english">will not be outlined</a>
  </body>
  </html>"""
    )

let englishLinks = englishDoc.CssSelect("a[hreflang|=en]")
```

### Attribute Contains Selector

Finds all inputs with a name containing "man". This includes results where "man" is a substring:

```fsharp
let manDoc =
    HtmlDocument.Parse(
        """
  <!doctype html>
  <html lang="en">
  <body>
    <input name="man-news">
    <input name="milkman">
    <input name="milk man">
    <input name="letterman2">
    <input name="newmilk">
    <input name="man">
    <input name="newsletter">
  </body>
  </html>"""
    )

let manElems = manDoc.CssSelect("input[name*='man']")
```

### Attribute Contains Word Selector

Finds all inputs with a name containing the word "man". This requires a whitespace around the word:

```fsharp
let manWordElems = manDoc.CssSelect("input[name~='man']")
```

### Attribute Ends With Selector

Finds all inputs with a name ending with "man".

```fsharp
let manEndElemes = manDoc.CssSelect("input[name$='man']")
```

### Attribute Equals Selector

Finds all inputs with a name equal to "man".

```fsharp
let manEqElemes = manDoc.CssSelect("input[name='man']")
```

### Attribute Not Equal Selector

Finds all inputs with a name different to "man".

```fsharp
let notManElems = manDoc.CssSelect("input[name!='man']")
```

### Attribute Starts With Selector

Finds all inputs with a name starting with "man".

```fsharp
let manStartElems = manDoc.CssSelect("input[name^='man']")
```

### Forms helpers

There are some syntax shortcuts to find forms controls.

```fsharp
let htmlForm =
    HtmlDocument.Parse(
        """
  <!doctype html>
  <html>
  <body>
  <form>
    <fieldset>
      <input type="button" value="Input Button">
      <input type="checkbox" id="check1">
      <input type="hidden" id="hidden1">
      <input type="password" id="pass1">
      <input name="email" disabled="disabled">
      <input type="radio" id="radio1">
      <input type="checkbox" id="check2" checked="checked">
      <input type="file" id="uploader1">
      <input type="reset">
      <input type="submit">
      <input type="text">
      <select><option>Option</option></select>
      <textarea class="comment box1">Type a comment here</textarea>
      <button>Go !</button>
    </fieldset>
  </form>
  </body>
  </html>"""
    )
```

You can use `:prop` to find CSS elements with the specified value of the `type` attribute
or a specified form control property. This lets you easily select all buttons, checkboxes,
radio buttons, but also hidden or disabled form elements:

```fsharp
// Find all buttons.
let buttons = htmlForm.CssSelect(":button")

// Find all checkboxes.
let checkboxes = htmlForm.CssSelect(":checkbox")

// Find all checked checkboxs or radio.
let checkd = htmlForm.CssSelect(":checked")

// Find all disabled controls.
let disabled = htmlForm.CssSelect(":disabled")

// Find all inputs with type hidden.
let hidden = htmlForm.CssSelect(":hidden")

// Find all inputs with type radio.
let radio = htmlForm.CssSelect(":radio")

// Find all inputs with type password.
let password = htmlForm.CssSelect(":password")

// Find all files uploaders.
let file = htmlForm.CssSelect(":file")
```

## Implemented and missing features

Basic CSS selectors are implemented, but some JQuery selectors are missing

This table lists all JQuery selectors and their status

Selector name|Status|specification
|-|:-:|-:
*All Selector *|` TODO `|[specification](http://api.jquery.com/all-selector/)|
*:animated Selector*|` not possible `|[specification](http://api.jquery.com/animated-selector/)|
*Attribute Contains Prefix Selector*|` implemented `|[specification](http://api.jquery.com/attribute-contains-prefix-selector/)|
*Attribute Contains Selector *|` implemented `|[specification](http://api.jquery.com/attribute-contains-selector/)|
*Attribute Contains Word Selector*|` implemented `|[specification](http://api.jquery.com/attribute-contains-word-selector/)|
*Attribute Ends With Selector *|` implemented `|[specification](http://api.jquery.com/attribute-ends-with-selector/)|
*Attribute Equals Selector *| ` implemented `|[specification](http://api.jquery.com/attribute-equals-selector/)|
*Attribute Not Equal Selector*|` implemented `|[specification](http://api.jquery.com/attribute-not-equal-selector/)|
*Attribute Starts With Selector *|` implemented `|[specification](http://api.jquery.com/attribute-starts-with-selector/)|
*:button Selector *|` implemented `|[specification](http://api.jquery.com/button-selector/)|
*:checkbox Selector*|` implemented `|[specification](http://api.jquery.com/checkbox-selector/)|
*:checked Selector*|` implemented `|[specification](http://api.jquery.com/checked-selector/)|
*Child Selector (“parent > child”)*|` implemented `|[specification](http://api.jquery.com/child-selector/)|
*Class Selector (“.class”)*|` implemented `|[specification](http://api.jquery.com/class-selector/)|
*:contains() Selector*|` TODO `|[specification](http://api.jquery.com/contains-selector/)|
*Descendant Selector (“ancestor descendant”)*|` implemented `|[specification](http://api.jquery.com/descendant-selector/)|
*:disabled Selector*|` implemented `|[specification](http://api.jquery.com/disabled-selector/)|
*Element Selector (“element”)*|` implemented `|[specification](http://api.jquery.com/element-selector/)|
*:empty Selector*|` implemented `|[specification](http://api.jquery.com/empty-selector/)|
*:enabled Selector*|` implemented `|[specification](http://api.jquery.com/enabled-selector/)|
*:eq() Selector*|` TODO `|[specification](http://api.jquery.com/eq-selector/)|
*:even Selector*|` implemented `|[specification](http://api.jquery.com/even-selector/)|
*:file Selector*|` implemented `|[specification](http://api.jquery.com/file-selector/)|
*:first-child Selector*|` TODO `|[specification](http://api.jquery.com/first-child-selector/)|
*:first-of-type Selector*|` TODO  `|[specification](http://api.jquery.com/first-of-type-selector/)|
*:first Selector*|` TODO `|[specification](http://api.jquery.com/first-selector/)|
*:focus Selector*|` not possible `|[specification](http://api.jquery.com/focus-selector/)|
*:gt() Selector*|` TODO `|[specification](http://api.jquery.com/gt-selector/)|
*Has Attribute Selector [name]*|` implemented `|[specification](http://api.jquery.com/has-attribute-selector/)|
*:has() Selector*|` TODO `|[specification](http://api.jquery.com/has-selector/)|
*:header Selector*|` TODO `|[specification](http://api.jquery.com/header-selector/)|
*:hidden Selector*|` implemented `|[specification](http://api.jquery.com/hidden-selector/)|
*ID Selector (“#id”)*|` implemented `|[specification](http://api.jquery.com/id-selector/)|
*:image Selector*|` implemented `|[specification](http://api.jquery.com/image-selector/)|
*:input Selector*|` implemented `|[specification](http://api.jquery.com/input-selector/)|
*:lang() Selector*|` TODO `|[specification](http://api.jquery.com/lang-selector/)|
*:last-child Selector*|` TODO `|[specification](http://api.jquery.com/last-child-selector/)|
*:last-of-type Selector*|` TODO `|[specification](http://api.jquery.com/last-of-type-selector/)|
*:last Selector*|` TODO `|[specification](http://api.jquery.com/last-selector/)|
*:lt() Selector*|` TODO `|[specification](http://api.jquery.com/lt-selector/)|
*Multiple Attribute Selector [name=”value”][name2=”value2″]*|` implemented `|[specification](http://api.jquery.com/multiple-attribute-selector/)|
*Multiple Selector (“selector1, selector2, selectorN”)*|` TODO `|[specification](http://api.jquery.com/multiple-selector/)|
*Next Adjacent Selector (“prev + next”)*|` TODO `|[specification](http://api.jquery.com/next-adjacent-selector/)|
*Next Siblings Selector (“prev ~ siblings”)*|` TODO `|[specification](http://api.jquery.com/next-siblings-selector/)|
*:not() Selector*|` TODO `|[specification](http://api.jquery.com/not-selector/)|
*:nth-child() Selector*|` TODO `|[specification](http://api.jquery.com/nth-child-selector/)|
*:nth-last-child() Selector*|` TODO `|[specification](http://api.jquery.com/nth-last-child-selector/)|
*:nth-last-of-type() Selector*|` TODO `|[specification](http://api.jquery.com/nth-last-of-type-selector/)|
*:nth-of-type() Selector*|` TODO `|[specification](http://api.jquery.com/nth-of-type-selector/)|
*:odd Selector*|` implemented `|[specification](http://api.jquery.com/odd-selector/)|
*:only-child Selector*|` TODO `|[specification](http://api.jquery.com/only-child-selector/)|
*:only-of-type Selector*|` TODO `|[specification](http://api.jquery.com/only-of-type-selector/)|
*:parent Selector*|` TODO `|[specification](http://api.jquery.com/parent-selector/)|
*:password Selector*|` implemented `|[specification](http://api.jquery.com/password-selector/)|
*:radio Selector*|` implemented `|[specification](http://api.jquery.com/radio-selector/)|
*:reset Selector*|` not possible `|[specification](http://api.jquery.com/reset-selector/)|
*:root Selector*|` useless[1] `|[specification](http://api.jquery.com/root-selector/)|
*:selected Selector*|` implemented `|[specification](http://api.jquery.com/selected-selector/)|
*:submit Selector*|` implemented `|[specification](http://api.jquery.com/submit-selector/)|
*:target Selector*|` not possible `|[specification](http://api.jquery.com/target-selector/)|
*:text Selector*|` implemented `|[specification](http://api.jquery.com/text-selector/)|
*:visible Selector*|` not possible `|[specification](http://api.jquery.com/visible-selector/)|

[1] :root Selector seems to be useless in our case because with the HTML parser the root is always the html node.

```fsharp
#if FSX
#r "nuget: FSharp.Data,{{fsdocs-package-version}}"
#endif

#if IPYNB
#r "nuget: FSharp.Data,{{fsdocs-package-version}}"

Formatter.SetPreferredMimeTypesFor(typeof<obj>, "text/plain")
Formatter.Register(fun (x: obj) (writer: TextWriter) -> fprintfn writer "%120A" x)
#endif
```

# HTTP Utilities

The .NET library provides a powerful API for creating and sending HTTP web requests.
There is a simple `WebClient` type (see [MSDN][1]) and a more flexible `HttpWebRequest`
type (see [MSDN][2]). However, these two types are quite difficult to use if you
want to quickly run a simple HTTP request and specify parameters such as method,
HTTP POST data, or additional headers.

The FSharp.Data package provides a simple `cref:T:FSharp.Data.Http` type with four methods:
`cref:M:FSharp.Data.Http.RequestString` and `cref:M:FSharp.Data.Http.AsyncRequestString`, that can be used to create a simple request and
perform it synchronously or asynchronously, and `cref:M:FSharp.Data.Http.Request` and it's async companion `cref:M:FSharp.Data.Http.AsyncRequest` if
you want to request binary files or you want to know more about the response like the status code,
the response URL, or the returned headers and cookies.

 [1]: http://msdn.microsoft.com/en-us/library/system.net.webclient.aspx
 [2]: http://msdn.microsoft.com/en-us/library/system.net.httpwebrequest.aspx

The type is located in `FSharp.Data` namespace:

```fsharp
open FSharp.Data
```

## Sending simple requests

To send a simple HTTP (GET) request that downloads a specified web page, you
can use `cref:M:FSharp.Data.Http.RequestString` and `cref:M:FSharp.Data.Http.AsyncRequestString` with just a single parameter:

```fsharp
// Download the content of a web site
Http.RequestString("http://tomasp.net")

// Download web site asynchronously
async {
    let! html = Http.AsyncRequestString("http://tomasp.net")
    printfn "%d" html.Length
}
|> Async.Start
```

In the rest of the documentation, we focus on the `RequestString` method, because
the use of `AsyncRequestString` is exactly the same.

## Query parameters and headers

You can specify query parameters either by constructing
an URL that includes the parameters (e.g. `http://...?test=foo&more=bar`) or you
can pass them using the optional parameter `query`. The following example also explicitly
specifies the GET method, but it will be set automatically for you if you omit it:

```fsharp
Http.RequestString("http://httpbin.org/get", query = [ "test", "foo" ], httpMethod = "GET")
```

Additional headers are specified similarly - using an optional parameter `headers`.
The collection can contain custom headers, but also standard headers such as the
Accept header (which has to be set using a specific property when using `HttpWebRequest`).

The following example uses [The Movie Database](http://www.themoviedb.org) API
to search for the word "batman". To run the sample, you'll need to register and
provide your API key:

```fsharp
// API key for http://www.themoviedb.org
let apiKey = "<please register to get a key>"

// Run the HTTP web request
Http.RequestString(
    "http://api.themoviedb.org/3/search/movie",
    httpMethod = "GET",
    query = [ "api_key", apiKey; "query", "batman" ],
    headers = [ "Accept", "application/json" ]
)
```

The library supports a simple and unchecked string based API (used in the previous example),
but you can also use pre-defined header names to avoid spelling mistakes. The named headers
are available in `cref:T:FSharp.Data.HttpRequestHeaders` (and `cref:T:FSharp.Data.HttpResponseHeaders`) modules, so you can either
use the full name `HttpRequestHeaders.Accept`, or open the module and use just the short name
`Accept` as in the following example. Similarly, the `HttpContentTypes` enumeration provides
well known content types:

```fsharp
open FSharp.Data.HttpRequestHeaders



// Run the HTTP web request
Http.RequestString(
    "http://api.themoviedb.org/3/search/movie",
    query = [ "api_key", apiKey; "query", "batman" ],
    headers = [ Accept HttpContentTypes.Json ]
)
```

## Getting extra information

Note that in the previous snippet, if you don't specify a valid API key, you'll get a (401) Unauthorized error,
and that will throw an exception. Unlike when using `WebRequest` directly, the exception message will still include
the response content, so it's easier to debug in F# interactive when the server returns extra info.

You can also opt out of the exception by specifying the `silentHttpErrors` parameter:

```fsharp
Http.RequestString("http://api.themoviedb.org/3/search/movie", silentHttpErrors = true)
```

In this case, you might want to look at the HTTP status code so you don't confuse an error message for an actual response.
If you want to see more information about the response, including the status code, the response
headers, the returned cookies, and the response url (which might be different to
the url you passed when there are redirects), you can use the `cref:M:FSharp.Data.Http.Request` method
instead of the `cref:M:FSharp.Data.Http.RequestString` method:

```fsharp
let response =
    Http.Request("http://api.themoviedb.org/3/search/movie", silentHttpErrors = true)

// Examine information about the response
response.Headers
response.Cookies
response.ResponseUrl
response.StatusCode
```

## Sending request data

If you want to create a POST request with HTTP POST data, you can specify the
additional data in the `body` optional parameter. This parameter is of type `cref:T:FSharp.Data.HttpRequestBody`, which
is a discriminated union with three cases:

* `TextRequest` for sending a string in the request body.
* `BinaryUpload` for sending binary content in the request.
* `FormValues` for sending a set of name-value pairs correspondent to form values.

If you specify a body, you do not need to set the `httpMethod` parameter, it will be set to `Post` automatically.

The following example uses the [httpbin.org](http://httpbin.org) service which
returns the request details:

```fsharp
Http.RequestString("http://httpbin.org/post", body = FormValues [ "test", "foo" ])
```

By default, the `Content-Type` header is set to `text/plain`, `application/x-www-form-urlencoded`,
or `application/octet-stream`, depending on which kind of `HttpRequestBody` you specify, but you can change
this behaviour by adding `content-type` to the list of headers using the optional argument `headers`:

```fsharp
Http.RequestString(
    "http://httpbin.org/post",
    headers = [ ContentType HttpContentTypes.Json ],
    body = TextRequest """ {"test": 42} """
)
```

## Maintaining cookies across requests

If you want to maintain cookies between requests, you can specify the `cookieContainer`
parameter.

The following is an old sample showing how this is set.

```fsharp
// Build URL with documentation for a given class
let msdnUrl className =
    let root = "http://msdn.microsoft.com"
    sprintf "%s/en-gb/library/%s.aspx" root className

// Get the page and search for F# code
let docInCSharp = Http.RequestString(msdnUrl "system.web.httprequest")
docInCSharp.Contains "<a>F#</a>"

open System.Net
let cc = CookieContainer()

// Send a request to switch the language
Http.RequestString(
    msdnUrl "system.datetime",
    query = [ "cs-save-lang", "1"; "cs-lang", "fsharp" ],
    cookieContainer = cc
)
|> ignore

// Request the documentation again & search for F#
let docInFSharp =
    Http.RequestString(msdnUrl "system.web.httprequest", cookieContainer = cc)

docInFSharp.Contains "<a>F#</a>"
```

## Requesting binary data

The `cref:M:FSharp.Data.Http.RequestString` method will always return the response as a `string`, but if you use the
`cref:M:FSharp.Data.Http.Request` method, it will return a `HttpResponseBody.Text` or a
`HttpResponseBody.Binary` depending on the response `content-type` header:

```fsharp
let logoUrl = "https://raw.github.com/fsharp/FSharp.Data/master/misc/logo.png"

match Http.Request(logoUrl).Body with
| Text text -> printfn "Got text content: %s" text
| Binary bytes -> printfn "Got %d bytes of binary content" bytes.Length
```

## HTTP Authentication

FSharp.Data provides built-in helpers in `cref:T:FSharp.Data.HttpRequestHeaders` for the most common authentication schemes.

### Basic authentication

Use `cref:M:FSharp.Data.HttpRequestHeaders.BasicAuth` to add an `Authorization: Basic …` header.
The helper encodes the credentials as UTF-8 before base64-encoding them:

```fsharp
Http.RequestString(
    "https://api.example.com/data",
    headers = [ HttpRequestHeaders.BasicAuth "myUsername" "myPassword" ]
)
```

### Bearer / token authentication

Use `cref:M:FSharp.Data.HttpRequestHeaders.Authorization` to send any other `Authorization` header value,
such as a Bearer token used by OAuth 2.0 or personal-access-token APIs:

```fsharp
let token = "<your-access-token>"

Http.RequestString(
    "https://api.github.com/user",
    headers =
        [ HttpRequestHeaders.Authorization(sprintf "Bearer %s" token)
          HttpRequestHeaders.UserAgent "MyApp" ]
)
```

### Windows / NTLM integrated authentication

For services that require Windows Integrated Authentication (NTLM or Negotiate), use the
`customizeHttpRequest` parameter to set the credentials on the underlying `HttpWebRequest`:

```fsharp
open System.Net

// Use the current Windows user's credentials
Http.RequestString(
    "https://intranet.example.com/api/data",
    customizeHttpRequest =
        fun req ->
            req.UseDefaultCredentials <- true
            req
)

// Or supply explicit credentials
Http.RequestString(
    "https://intranet.example.com/api/data",
    customizeHttpRequest =
        fun req ->
            req.Credentials <- NetworkCredential("username", "password", "DOMAIN")
            req
)
```

## Customizing the HTTP request

For the cases where you need something not natively provided by the library, you can use the
`customizeHttpRequest` parameter, which expects a function that transforms an `HttpWebRequest`.

As an example, let's say you want to add a client certificate to your request. To do that,
you need to open the `X509Certificates` namespace from  `System.Security.Cryptography`,
create a `X509ClientCertificate2` value, and add it to the `ClientCertificates` list of the request.

Assuming the certificate is stored in `myCertificate.pfx`:

```fsharp
open System.Security.Cryptography.X509Certificates

// Load the certificate from local file
let clientCert = new X509Certificate2(".\myCertificate.pfx", "password")

// Send the request with certificate
Http.Request(
    "http://yourprotectedresouce.com/data",
    customizeHttpRequest =
        fun req ->
            req.ClientCertificates.Add(clientCert) |> ignore
            req
)
```

## Handling multipart form data

You can also send http multipart form data via the `Multipart` `cref:T:FSharp.Data.HttpRequestBody` case.
Data sent in this way is streamed instead of being read into memory in its entirety, allowing for
uploads of arbitrary size.

```fsharp
let largeFilePath = "//path/to/large/file.mp4"
let data = System.IO.File.OpenRead(largeFilePath) :> System.IO.Stream

Http.Request(
    "http://endpoint/for/multipart/data",
    body =
        Multipart(
            boundary = "define a custom boundary here", // this is used to separate the items you're streaming
            parts = [ MultipartItem("formFieldName", System.IO.Path.GetFileName(largeFilePath), data) ]
        )
)
```

## Paginated APIs (RFC 5988 Link headers)

Many REST APIs — including GitHub, GitLab, and others — use the `Link` response header
(defined by [RFC 5988](https://tools.ietf.org/html/rfc5988)) to indicate pagination URLs.
A typical `Link` header looks like this:

```
<https://api.github.com/repos/octocat/hello-world/releases?page=2>; rel="next",
<https://api.github.com/repos/octocat/hello-world/releases?page=5>; rel="last"
```

The `cref:M:FSharp.Data.Http.ParseLinkHeader` utility parses such a header into a
`Map<string, string>` from relation type to URL. You can then use the result to walk through pages:

```fsharp
type Release = JsonProvider<"https://api.github.com/repos/fsprojects/FSharp.Data/releases">

let fetchAllReleases () =
    let rec loop url acc =
        let response =
            Http.Request(url, headers = [ HttpRequestHeaders.UserAgent "myapp" ])

        let items =
            match response.Body with
            | Text text -> Release.ParseList text
            | Binary _ -> [||]

        let acc' = Array.append acc items

        match response.Headers |> Map.tryFind HttpResponseHeaders.Link with
        | Some linkHeader ->
            match Http.ParseLinkHeader(linkHeader) |> Map.tryFind "next" with
            | Some nextUrl -> loop nextUrl acc'
            | None -> acc'
        | None -> acc'

    loop "https://api.github.com/repos/fsprojects/FSharp.Data/releases" [||]
```

## Related articles

 * API Reference: `cref:T:FSharp.Data.Http`
 * API Reference: `cref:T:FSharp.Data.HttpContentTypes`
 * API Reference: `cref:T:FSharp.Data.HttpEncodings`
 * API Reference: `cref:T:FSharp.Data.HttpMethod`
 * API Reference: `cref:T:FSharp.Data.HttpRequestBody`
 * API Reference: `cref:T:FSharp.Data.HttpRequestHeaders`
 * API Reference: `cref:T:FSharp.Data.HttpResponse`
 * API Reference: `cref:T:FSharp.Data.HttpResponseBody`
 * API Reference: `cref:T:FSharp.Data.HttpResponseHeaders`
 * API Reference: `cref:T:FSharp.Data.HttpResponseWithStream`
 * API Reference: `cref:T:FSharp.Data.HttpStatusCodes`

```fsharp
#if FSX
#r "nuget: FSharp.Data,{{fsdocs-package-version}}"
#endif

#if IPYNB
#r "nuget: FSharp.Data,{{fsdocs-package-version}}"

Formatter.SetPreferredMimeTypesFor(typeof<obj>, "text/plain")
Formatter.Register(fun (x: obj) (writer: TextWriter) -> fprintfn writer "%120A" x)
#endif
```

# WorldBank Provider

The [World Bank](https://www.worldbank.org) is an international organization that provides
financial and technical assistance to developing countries around the world. As one of the
activities, the World Bank also collects development indicators and other data about
countries in the world. The [data catalog](https://data.worldbank.org/) contains over
8,000 indicators that can be programmatically accessed.

The WorldBank Type Provider makes the WorldBank data easily accessible to F# programs and
scripts in a type-safe manner. This article provides an introduction.

## Introducing the provider

<div class="container-fluid" style="margin:15px 0px 15px 0px;">
    <div class="row-fluid">
        <div class="span1"></div>
        <div class="span10" id="anim-holder">
            <a id="lnk" href="../images/wb.gif"><img id="anim" src="../images/wb.gif" /></a>
        </div>
        <div class="span1"></div>
    </div>
</div>

The following example initializes a connection to the WorldBank using the `GetDataContext` method and then
retrieves the percentage of population who attend universities in the UK:

```fsharp
open FSharp.Data

let data = WorldBankData.GetDataContext()

data.Countries.``United Kingdom``.Indicators.``Gross capital formation (% of GDP)``
|> Seq.maxBy fst
```

When generating the data context, the WorldBank Type Provider retrieves the list of all
countries known to the WorldBank and the list of all supported indicators. Both of these
dimensions are provided as properties, so you can use autocomplete to easily discover
various data sources. Most of the indicators use longer names, so we need to wrap the name
in `\`\``.

The result of the `Gross capital formation (% of GDP)` property is a sequence with
values for different years. Using `Seq.maxBy fst` we get the most recent available value.

## Using World Bank data asynchronously

If you need to download large amounts of data or run the operation without
blocking the caller, then you probably want to use F# asynchronous workflows to perform
the operation. The FSharp.Data package also provides the `WorldBankDataProvider` type which takes
a number of static parameters. If the `Asynchronous` parameter is set to `true` then the
type provider generates all operations as asynchronous:

```fsharp
type WorldBank = WorldBankDataProvider<"World Development Indicators", Asynchronous=true>
WorldBank.GetDataContext()
```

The above snippet specified "World Development Indicators" as the name of the data
source (a collection of commonly available indicators) and it sets the optional argument
`Asynchronous` to `true`. As a result, properties such as
`Gross capital formation (% of GDP)` will now have a type `Async<(int * int)[]>` meaning
that they represent an asynchronous computation that can be started and will eventually
produce the data.

### Downloading data in parallel

To demonstrate the asynchronous version of the type provider, let's write code that
downloads the university enrollment data about a number of countries in parallel.
We first create a data context and then define an array with some countries we want to
process:

```fsharp
let wb = WorldBank.GetDataContext()

// Create a list of countries to process
let countries =
    [| wb.Countries.``Arab World``
       wb.Countries.``European Union``
       wb.Countries.Australia
       wb.Countries.Brazil
       wb.Countries.Canada
       wb.Countries.Chile
       wb.Countries.Czechia
       wb.Countries.Denmark
       wb.Countries.France
       wb.Countries.Greece
       wb.Countries.``Low income``
       wb.Countries.``High income``
       wb.Countries.``United Kingdom``
       wb.Countries.``United States`` |]
```

To download the information in parallel, we can create a list of asynchronous
computations, compose them using `Async.Parallel` and then run the (single) obtained
computation to perform all the downloads:

```fsharp
[ for c in countries -> c.Indicators.``Gross capital formation (% of GDP)`` ]
|> Async.Parallel
|> Async.RunSynchronously
```

## Related articles

 * API Reference: `cref:T:FSharp.Data.WorldBankDataProvider` type provider

```fsharp
#if FSX
#r "nuget: FSharp.Data,{{fsdocs-package-version}}"
#endif

#if IPYNB
#r "nuget: FSharp.Data,{{fsdocs-package-version}}"

Formatter.SetPreferredMimeTypesFor(typeof<obj>, "text/plain")
Formatter.Register(fun (x: obj) (writer: TextWriter) -> fprintfn writer "%120A" x)
#endif
```

# Type Inference and Missing Values

This page describes the **type inference rules** used by the FSharp.Data type providers
([CSV](CsvProvider.html), [JSON](JsonProvider.html), [XML](XmlProvider.html) and [HTML](HtmlProvider.html)).
Understanding these rules helps you know what F# types to expect for each property,
and how to handle missing, null, or optional values at runtime.

## Overview

All FSharp.Data type providers infer types from a **sample document** (or a list of samples)
at compile time (design time). The generated F# types reflect the structure of the sample.
At runtime, any document with a compatible structure can be read — but the generated types
are fixed by the sample.

A key principle: **the sample should be representative.** If a property is present in the
sample but absent from runtime data, it can raise a `KeyNotFoundException`. Conversely,
if runtime data contains new properties not in the sample, they are not accessible via the
generated type (though they may still be reachable through the underlying `JsonValue`,
`XElement`, etc.).

## Numeric Type Inference

When inferring numeric types, the providers prefer the most precise type that can represent
all values. The preference order (most preferred first) is:

1. `int` – 32-bit signed integer
2. `int64` – 64-bit signed integer
3. `decimal` – exact decimal arithmetic (preferred for financial/monetary values)
4. `float` – 64-bit floating point (used when `decimal` cannot represent the value,
   or when missing values appear in a CSV column that would otherwise be `decimal`)

If values in a column or array mix two types, the provider automatically promotes to the
wider type. For example, a JSON array `[1, 2, 3.14]` will produce `decimal` values.

```fsharp
open FSharp.Data

// int is inferred when all values are integers
type IntsOnly = JsonProvider<""" [1, 2, 3] """>

// decimal is inferred when any value has a fractional part
type WithDecimal = JsonProvider<""" [1, 2, 3.14] """>
```

## Boolean Inference (CSV)

In CSV files, columns whose values are exclusively drawn from the set
`0`, `1`, `Yes`, `No`, `True`, `False` (case-insensitive) are inferred as `bool`.
Any other values in the column cause it to be treated as a string.

## Date and Time Inference

The providers recognise date and time strings in standard ISO 8601 formats:

| Inferred Type | When Used | Example Value |
|---|---|---|
| `DateTime` | Date + time strings (default) | `"2023-06-15T12:00:00"` |
| `DateTimeOffset` | Date + time + timezone offset (always) | `"2023-06-15T12:00:00+02:00"` |
| `DateTimeOffset` | Any date + time string when `PreferDateTimeOffset=true` | `"2023-06-15T12:00:00"` |
| `DateOnly` (.NET 6+) | Date-only strings when `PreferDateOnly=true` | `"2023-06-15"` |
| `TimeOnly` (.NET 6+) | Time-only strings when `PreferDateOnly=true` | `"12:00:00"` |

By default (`PreferDateOnly = false`), date-only strings such as `"2023-06-15"` are
inferred as `DateTime` for backward compatibility. Set `PreferDateOnly = true` on
.NET 6 and later to infer them as `DateOnly` instead.

Set `PreferDateTimeOffset = true` to infer all date-time values (that would otherwise be
`DateTime`) as `DateTimeOffset` instead. Values that already carry an explicit timezone
offset (e.g. `"2023-06-15T12:00:00+02:00"`) are always inferred as `DateTimeOffset`
regardless of this flag. `PreferDateTimeOffset` and `PreferDateOnly` are independent:
`DateOnly` values stay as `DateOnly` even when `PreferDateTimeOffset=true`.

If a column mixes `DateOnly` and `DateTime` values, they are unified to `DateTime`.

## Missing Values and Optionals

This is the most important topic for understanding how the providers behave at runtime.
The rules differ slightly across providers.

### JSON Provider

In JSON, a property can be **absent** from an object, or its value can be **null** (`null` literal).
Both cases are handled the same way by the JSON type provider:

- If a property is **missing in some samples**, it is inferred as `option<T>`.
- If a property has a **null value** in some samples, it is inferred as `option<T>`.

This means `None` represents either a missing key or a `null` value at runtime.

```fsharp
// 'age' is missing from the second record → inferred as option<int>
type People =
    JsonProvider<"""
  [ { "name":"Alice", "age":30 },
    { "name":"Bob" } ] """>

for person in People.GetSamples() do
    printf "%s" person.Name

    match person.Age with
    | Some age -> printfn " (age %d)" age
    | None -> printfn " (age unknown)"
```

> **Important runtime note:** If a property is present and non-null in *all* samples, it will be
> inferred as a non-optional type. If such a property is then absent or null in runtime data,
> accessing it will throw a runtime exception. Use multiple samples (or `SampleIsList=true`)
> to ensure optional properties are correctly modelled.

#### Null values in JSON

A JSON `null` value that appears as the value of a typed property is treated as `None`.
A `null` value in a heterogeneous context (e.g. an array of numbers and nulls) is
represented via the `option` mechanism on the generated accessor.

### CSV Provider

CSV files do not have a native null/missing concept. Instead, certain string values are
treated as missing. By default, the following strings (case-insensitive) are recognised
as missing: `NaN`, `NA`, `N/A`, `#N/A`, `:`, `-`, `TBA`, `TBD` (and empty string `""`).

You can override this list with the `MissingValues` static parameter.

When a column has at least one missing value, the inferred type changes as follows:

| Base type | With missing values (default) | With `PreferOptionals=true` |
|---|---|---|
| `int` | `Nullable<int>` (`int?`) | `int option` |
| `int64` | `Nullable<int64>` (`int64?`) | `int64 option` |
| `decimal` | `float` (using `Double.NaN`) | `float option` |
| `float` | `float` (using `Double.NaN`) | `float option` |
| `bool` | `bool option` | `bool option` |
| `DateTime` | `DateTime option` | `DateTime option` |
| `DateTimeOffset` | `DateTimeOffset option` | `DateTimeOffset option` |
| `DateOnly` | `Nullable<DateOnly>` | `DateOnly option` |
| `Guid` | `Guid option` | `Guid option` |
| `string` | `string` (empty string `""` for missing) | `string option` |

The key differences between the default and `PreferOptionals=true`:
- In the default mode, integers use `Nullable<T>` and decimals are widened to `float` with `Double.NaN`.
- With `PreferOptionals=true`, **all** types use `T option` and you never get `Double.NaN` or `Nullable<T>`.
- Strings are never made into `string option` by default (empty string represents missing); use
  `PreferOptionals=true` to get `string option`.

**Design-time safety:** If your sample file contains no missing values in a column, but you know
that production data may have missing values, set `AssumeMissingValues=true` to force the provider
to treat all columns as nullable/optional.

```fsharp
// With AssumeMissingValues=true, all columns become nullable/optional
// even if the sample has no missing values
type SafeCsv = CsvProvider<"A,B\n1,2\n3,4", AssumeMissingValues=true>

// With PreferOptionals=true, all columns use 'option' instead of Nullable or NaN
type OptionalsCsv = CsvProvider<"A,B\n1,2\n3,4", PreferOptionals=true>
```

### XML Provider

In XML, values can be missing at the attribute or element level:

- If an **attribute** is present in some sample elements but absent in others, it is
  inferred as `option<T>`.
- If a **child element** is present in some samples but not all, it is inferred as optional.
- If an attribute or element is **never present** in the sample, it cannot be accessed via the
  generated type at all (use `XElement.Attribute(...)` dynamically in that case).

```fsharp
// 'born' attribute missing from one author → option<int>
type Authors =
    XmlProvider<"""
  <authors>
    <author name="Karl Popper" born="1902" />
    <author name="Thomas Kuhn" />
  </authors>
  """>

let sample = Authors.GetSample()

for author in sample.Authors do
    printf "%s" author.Name

    match author.Born with
    | Some year -> printfn " (born %d)" year
    | None -> printfn ""
```

> **Note:** If an attribute or element is absent from *all* sample data but present at
> runtime, it cannot be accessed through the generated type. You must include at least
> one occurrence (possibly with a dummy value) in the sample to have the provider
> generate an optional property.

## Heterogeneous Types

Sometimes a property can hold values of different types. The JSON type provider handles
this by generating a type with multiple optional accessors — one per observed type.

```fsharp
// Value can be int or string → generates .Number and .String accessors
type HetValues = JsonProvider<""" [{"value":94}, {"value":"hello"}] """>

for item in HetValues.GetSamples() do
    match item.Value.Number, item.Value.String with
    | Some n, _ -> printfn "Number: %d" n
    | _, Some s -> printfn "String: %s" s
    | _ -> ()
```

## Design-Time vs Runtime Behaviour

The type providers perform inference **at compile time** using the sample document.
At runtime, the actual data is parsed against the inferred schema. This has a few
important implications:

1. **Properties that are required at design-time may be missing at runtime.** If a
   property is always present and non-null in your sample, the provider generates a
   non-optional accessor. If runtime data omits that property, a `KeyNotFoundException`
   is thrown when you access it.

2. **New properties in runtime data are ignored.** If runtime JSON has extra keys that
   are not in the sample, those keys are simply not accessible via the generated type.

3. **The sample should cover the full range of variability.** Include examples of all
   optional properties and heterogeneous value types in your sample. Use `SampleIsList=true`
   for JSON/XML when the root is an array of samples.

4. **Runtime errors are lazy.** The providers do not validate the entire document on load.
   A missing or mistyped field only causes an error when that specific property is accessed.

## Summary of Inference-Control Parameters

The following static parameters let you override the default inference behaviour:

| Parameter | Providers | Effect |
|---|---|---|
| `PreferOptionals` | CSV, JSON, XML | Use `T option` for all missing/null values instead of `Nullable<T>` or `Double.NaN` |
| `AssumeMissingValues` | CSV | Treat every column as nullable/optional even if the sample has no missing values |
| `MissingValues` | CSV | Comma-separated list of strings to recognise as missing (replaces defaults) |
| `InferRows` | CSV | Number of rows to use for type inference (default 1000; 0 = all rows) |
| `SampleIsList` | JSON, XML | Treat the top-level array as a list of sample objects, not a single sample |
| `PreferDateOnly` | CSV, JSON, XML | Infer date-only strings as `DateOnly` on .NET 6+ (default `false`) |
| `PreferDateTimeOffset` | CSV, JSON, XML | Infer all date-time values as `DateTimeOffset` instead of `DateTime` (default `false`) |
| `InferenceMode` | JSON, XML | Enable inline schema annotations (`ValuesAndInlineSchemasHints` or `ValuesAndInlineSchemasOverrides`) |
| `Schema` | CSV | Override column names and/or types directly |

For full details on each parameter, see the individual provider documentation:
[CSV](CsvProvider.html) · [JSON](JsonProvider.html) · [XML](XmlProvider.html) · [HTML](HtmlProvider.html)

```fsharp
#if FSX
#r "nuget: FSharp.Data,{{fsdocs-package-version}}"
#endif

#if IPYNB
#r "nuget: FSharp.Data,{{fsdocs-package-version}}"

Formatter.SetPreferredMimeTypesFor(typeof<obj>, "text/plain")
Formatter.Register(fun (x: obj) (writer: TextWriter) -> fprintfn writer "%120A" x)
#endif
```

# Anonymizing JSON





This tutorial shows how to implement an anonymizer for a JSON document (represented using
the `cref:T:FSharp.Data.JsonValue` type discussed in [JSON parser article](JsonValue.html))
This functionality is not directly available in the FSharp.Data package, but it can
be very easily implemented by recursively walking over the JSON document.

If you want to use the JSON anonymizer in your code, you can copy the
[source from GitHub][jsonanonymizer] and just include it in your project. If you use these
functions often and would like to see them in the FSharp.Data package, please submit
a [feature request][issues].

  [jsonanonymizer]: https://github.com/fsharp/FSharp.Data/blob/master/docs/content/tutorials/JsonAnonymizer.fsx
  [issues]: https://github.com/fsharp/FSharp.Data/issues

*DISCLAIMER*: Don't use this for sensitive data as it's just a sample

```fsharp
open System
open System.Globalization
open FSharp.Data

type JsonAnonymizer(?propertiesToSkip, ?valuesToSkip) =

    let propertiesToSkip = Set.ofList (defaultArg propertiesToSkip [])
    let valuesToSkip = Set.ofList (defaultArg valuesToSkip [])

    let rng = Random()

    let digits = [| '0' .. '9' |]
    let lowerLetters = [| 'a' .. 'z' |]
    let upperLetters = [| 'A' .. 'Z' |]

    let getRandomChar (c: char) =
        if Char.IsDigit c then
            digits.[rng.Next(10)]
        elif Char.IsLetter c then
            if Char.IsLower c then
                lowerLetters.[rng.Next(26)]
            else
                upperLetters.[rng.Next(26)]
        else
            c

    let randomize (str: string) =
        String(str.ToCharArray() |> Array.map getRandomChar)

    let isType testType typ =
        match typ with
        | Runtime.StructuralTypes.InferedType.Primitive(typ, _, _, _) -> typ = testType
        | _ -> false

    let rec anonymize json =
        match json with
        | JsonValue.String s when valuesToSkip.Contains s -> json
        | JsonValue.String s ->
            let typ =
                Runtime.StructuralInference.inferPrimitiveType
                    Runtime.StructuralInference.defaultUnitsOfMeasureProvider
                    Runtime.StructuralInference.InferenceMode'.ValuesOnly
                    CultureInfo.InvariantCulture
                    s
                    None

            (if typ |> isType typeof<Guid> then
                 Guid.NewGuid().ToString()
             elif
                 typ |> isType typeof<Runtime.StructuralTypes.Bit0>
                 || typ |> isType typeof<Runtime.StructuralTypes.Bit1>
             then
                 s
             elif typ |> isType typeof<DateTime> then
                 s
             else
                 let prefix, s =
                     if s.StartsWith "http://" then
                         "http://", s.Substring("http://".Length)
                     elif s.StartsWith "https://" then
                         "https://", s.Substring("https://".Length)
                     else
                         "", s

                 prefix + randomize s)
            |> JsonValue.String
        | JsonValue.Number d ->
            let typ =
                Runtime.StructuralInference.inferPrimitiveType
                    Runtime.StructuralInference.defaultUnitsOfMeasureProvider
                    Runtime.StructuralInference.InferenceMode'.ValuesOnly
                    CultureInfo.InvariantCulture
                    (d.ToString())
                    None

            if
                typ |> isType typeof<Runtime.StructuralTypes.Bit0>
                || typ |> isType typeof<Runtime.StructuralTypes.Bit1>
            then
                json
            else
                d.ToString() |> randomize |> Decimal.Parse |> JsonValue.Number
        | JsonValue.Float f -> f.ToString() |> randomize |> Double.Parse |> JsonValue.Float
        | JsonValue.Boolean _
        | JsonValue.Null -> json
        | JsonValue.Record props ->
            props
            |> Array.map (fun (key, value) ->
                let newValue =
                    if propertiesToSkip.Contains key then
                        value
                    else
                        anonymize value

                key, newValue)
            |> JsonValue.Record
        | JsonValue.Array array -> array |> Array.map anonymize |> JsonValue.Array

    member _.Anonymize json = anonymize json

let json = JsonValue.Load(__SOURCE_DIRECTORY__ + "../../data/TwitterStream.json")

printfn "%O" json

let anonymizedJson = (JsonAnonymizer [ "lang" ]).Anonymize json
printfn "%O" anonymizedJson
```

## Related articles

 * API Reference: `cref:T:FSharp.Data.JsonValue`
 * [JSON Parser](../library/JsonValue.html) - a tutorial that introduces
   `cref:T:FSharp.Data.JsonValue` for working with JSON values dynamically.
 * [JSON Type Provider](../library/JsonProvider.html) - discusses F# type provider
   that provides type-safe access to JSON data.

```fsharp
#if FSX
#r "nuget: FSharp.Data,{{fsdocs-package-version}}"
#endif

#if IPYNB
#r "nuget: FSharp.Data,{{fsdocs-package-version}}"

Formatter.SetPreferredMimeTypesFor(typeof<obj>, "text/plain")
Formatter.Register(fun (x: obj) (writer: TextWriter) -> fprintfn writer "%120A" x)
#endif
```

# Converting between JSON and XML





This tutorial shows how to implement convert JSON document (represented using
the `cref:T:FSharp.Data.JsonValue` type discussed in [JSON parser article](JsonValue.html)) to an
XML document (represented as `XElement`) and the other way round.
This functionality is not directly available in the FSharp.Data package, but it can
be very easily implemented by recursively walking over the JSON (or XML) document.

If you want to use the JSON to/from XML conversion in your code, you can copy the
[source from GitHub][jsontoxml] and just include it in your project. If you use these
functions often and would like to see them in the FSharp.Data package, please submit
a [feature request][issues].

  [jsontoxml]: https://github.com/fsharp/FSharp.Data/blob/master/docs/content/tutorials/JsonToXml.fsx
  [issues]: https://github.com/fsharp/FSharp.Data/issues

Initialization
--------------

We will be using the LINQ to XML API (available in `System.Xml.Linq.dll`) and the
`cref:T:FSharp.Data.JsonValue` which is available in the `FSharp.Data` namespace:

```fsharp
#r "System.Xml.Linq.dll"

open System.Xml.Linq
open FSharp.Data
```

In this script, we create a conversion that returns an easy to process value, but the
conversion is not reversible (e.g. converting JSON to XML and then back to JSON will
produce a different value).

Converting XML to JSON
----------------------

Although XML and JSON are quite similar formats, there are a number of subtle differences.
In particular, XML distinguishes between _attributes_ and _child elements_. Moreover,
all XML elements have a name, while JSON arrays or records are anonymous (but records
have named fields). Consider, for example, the following XML:

    [lang=xml]
    <channel version="1.0">
      <title text="Sample input" />
      <item value="First" />
      <item value="Second" />
    </channel>

The JSON that we produce will ignore the top-level element name (`channel`). It produces
a record that contains a unique field for every attribute and the name of a child element.
If an element appears multiple times, it is turned into an array:

    [lang=js]
    { "version": "1.0",
      "title": { "text": "Sample input" },
      "items": [ { "value": "First" },
                 { "value": "Second" } ]  }

As you can see, the `item` element has been automatically pluralized to `items` and the
array contains two record values that consist of the `value` attribute.

The conversion function is a recursive function that takes an `XElement` and produces
`cref:T:FSharp.Data.JsonValue`. It builds JSON records (using `JsonValue.Record`) and arrays (using
`JsonValue.Array`). All attribute values are turned into `JsonValue.String` - the
sample does not implement a more sophisticated conversion that would turn numeric
attributes to a corresponding JSON type:

```fsharp
/// Creates a JSON representation of a XML element
let rec fromXml (xml: XElement) =

    // Create a collection of key/value pairs for all attributes
    let attrs =
        [ for attr in xml.Attributes() -> (attr.Name.LocalName, JsonValue.String attr.Value) ]

    // Function that turns a collection of XElement values
    // into an array of JsonValue (using fromXml recursively)
    let createArray xelems =
        [| for xelem in xelems -> fromXml xelem |] |> JsonValue.Array

    // Group child elements by their name and then turn all single-
    // element groups into a record (recursively) and all multi-
    // element groups into a JSON array using createArray
    let children =
        xml.Elements()
        |> Seq.groupBy (fun x -> x.Name.LocalName)
        |> Seq.map (fun (key, childs) ->
            match Seq.toList childs with
            | [ child ] -> key, fromXml child
            | children -> key + "s", createArray children)

    // Concatenate elements produced for child elements & attributes
    Array.append (Array.ofList attrs) (Array.ofSeq children) |> JsonValue.Record
```

Converting JSON to XML
----------------------

When converting JSON value to XML, we fact the same mismatch. Consider the following JSON value:

    [lang=js]
    { "title" : "Sample input",
      "paging" : { "current": 1 },
      "items" : [ "First", "Second" ] }

The top-level record does not have a name, so our conversion produces a list of `XObject`
values that can be wrapped into an `XElement` by the user (who has to specify the root
name). Record fields that are a primitive value are turned into attributes, while
complex values (array or record) become objects:

    [lang=xml]
    <root title="Sample input">
      <items>
        <item>First</item>
        <item>Second</item>
      </items>
      <paging current="1" />
    </root>

The conversion function is, again, implemented as a recursive function. This time, we use
pattern matching to distinguish between the different possible cases of `cref:T:FSharp.Data.JsonValue`.
The cases representing a primitive value simply return the value as `obj`, while array
and record construct nested element(s) or attribute:

```fsharp
/// Creates an XML representation of a JSON value (works
/// only when the top-level value is an object or an array)
let toXml (x: JsonValue) =
    // Helper functions for constructing XML
    // attributes and XML elements
    let attr name value =
        XAttribute(XName.Get name, value) :> XObject

    let elem name (value: obj) =
        XElement(XName.Get name, value) :> XObject

    // Inner recursive function that implements the conversion
    let rec toXml =
        function
        // Primitive values are returned as objects
        | JsonValue.Null -> null
        | JsonValue.Boolean b -> b :> obj
        | JsonValue.Number number -> number :> obj
        | JsonValue.Float number -> number :> obj
        | JsonValue.String s -> s :> obj

        // JSON object becomes a collection of XML
        // attributes (for primitives) or child elements
        | JsonValue.Record properties ->
            properties
            |> Array.map (fun (key, value) ->
                match value with
                | JsonValue.String s -> attr key s
                | JsonValue.Boolean b -> attr key b
                | JsonValue.Number n -> attr key n
                | JsonValue.Float n -> attr key n
                | _ -> elem key (toXml value))
            :> obj

        // JSON array is turned into a
        // sequence of <item> elements
        | JsonValue.Array elements -> elements |> Array.map (fun item -> elem "item" (toXml item)) :> obj

    // Perform the conversion and cast the result to sequence
    // of objects (may fail for unexpected inputs!)
    (toXml x) :?> XObject seq
```

## Related articles

 * API Reference: `cref:T:FSharp.Data.JsonValue`
 * [JSON Parser](../library/JsonValue.html) - a tutorial that introduces
   `JsonValue` for working with JSON values dynamically.
 * [JSON Type Provider](../library/JsonProvider.html) - discusses F# type provider
   that provides type-safe access to JSON data.
 * [XML Type Provider](../library/XmlProvider.html) - discusses the F# type provider
   that provides type-safe access to XML data.

## API reference

All public types, functions and members, read from the published package.

### FSharp.Data.JsonExtensions

```fsharp
namespace FSharp.Data
///<summary>
/// Extension methods that can be used to work with JsonValue in a less safe, but more convenient way.
/// This module also provides the dynamic operator.
type JsonExtensions =
  ///<summary>
  /// Get all the elements of a JSON value.
  /// Returns an empty array if the value is not a JSON array.
  static member AsArray: x: JsonValue -> JsonValue array
  ///<summary>
  /// Get the boolean value of an element (assuming that the value is a boolean)
  static member AsBoolean: x: JsonValue -> bool
  ///<summary>
  /// Get the datetime value of an element (assuming that the value is a string
  /// containing well-formed ISO date or MSFT JSON date)
  static member AsDateTime: x: JsonValue * [<System.Runtime.InteropServices.Optional>] ?cultureInfo: System.Globalization.CultureInfo -> System.DateTime
  ///<summary>
  /// Get the datetime offset value of an element (assuming that the value is a string
  /// containing well-formed ISO date time with offset or MSFT JSON datetime with offset)
  static member AsDateTimeOffset: x: JsonValue * [<System.Runtime.InteropServices.Optional>] ?cultureInfo: System.Globalization.CultureInfo -> System.DateTimeOffset
  ///<summary>
  /// Get a number as a decimal (assuming that the value fits in decimal)
  static member AsDecimal: x: JsonValue * [<System.Runtime.InteropServices.Optional>] ?cultureInfo: System.Globalization.CultureInfo -> decimal
  ///<summary>
  /// Get a number as a float (assuming that the value is convertible to a float)
  static member AsFloat: x: JsonValue * [<System.Runtime.InteropServices.Optional>] ?cultureInfo: System.Globalization.CultureInfo * [<System.Runtime.InteropServices.Optional>] ?missingValues: string array -> float
  ///<summary>
  /// Get the guid value of an element (assuming that the value is a guid)
  static member AsGuid: x: JsonValue -> System.Guid
  ///<summary>
  /// Get a number as an integer (assuming that the value fits in integer)
  static member AsInteger: x: JsonValue * [<System.Runtime.InteropServices.Optional>] ?cultureInfo: System.Globalization.CultureInfo -> int
  ///<summary>
  /// Get a number as a 64-bit integer (assuming that the value fits in 64-bit integer)
  static member AsInteger64: x: JsonValue * [<System.Runtime.InteropServices.Optional>] ?cultureInfo: System.Globalization.CultureInfo -> int64
  ///<summary>
  /// Get the string value of an element (assuming that the value is a scalar)
  /// Returns the empty string for JsonValue.Null
  static member AsString: x: JsonValue * [<System.Runtime.InteropServices.Optional>] ?cultureInfo: System.Globalization.CultureInfo -> string
  ///<summary>
  /// Get the timespan value of an element (assuming that the value is a string
  /// containing well-formed time span)
  static member AsTimeSpan: x: JsonValue * [<System.Runtime.InteropServices.Optional>] ?cultureInfo: System.Globalization.CultureInfo -> System.TimeSpan
  ///<summary>
  /// Get all the elements of a JSON value (assuming that the value is an array)
  static member inline GetEnumerator: x: JsonValue -> System.Collections.IEnumerator
  ///<summary>
  /// Get property of a JSON object. Fails if the value is not an object
  /// or if the property is not present
  static member GetProperty: x: JsonValue * propertyName: string -> JsonValue
  ///<summary>
  /// Get inner text of an element
  static member InnerText: x: JsonValue -> string
  ///<summary>
  /// Assuming the value is an object, get value with the specified name
  static member inline Item: x: JsonValue * propertyName: string -> JsonValue
  ///<summary>
  /// Try to get the value at the specified index, if the value is a JSON array.
  static member inline Item: x: JsonValue * index: int -> JsonValue
  ///<summary>
  /// Get a sequence of key-value pairs representing the properties of an object
  static member Properties: x: JsonValue -> (string * JsonValue) array
  ///<summary>
  /// Try to get a property of a JSON value.
  /// Returns None if the value is not an object or if the property is not present.
  static member TryGetProperty: x: JsonValue * propertyName: string -> JsonValue option

```

### FSharp.Data.JsonExtensionsModule

```fsharp
namespace FSharp.Data
///<summary>
/// Provides the dynamic operator for getting a property of a JSON object
[<CompilationRepresentation (enum<CompilationRepresentationFlags> (4))>]
module JsonExtensions =
  ///<summary>
  /// Get a property of a JSON object
  val (?) : jsonObject: JsonValue -> propertyName: string -> JsonValue
  member Properties: (string * JsonValue) array

```

### FSharp.Data.JsonSaveOptions

```fsharp
namespace FSharp.Data
///<summary>
/// Specifies the formatting behaviour of JSON values
[<Struct>]
type JsonSaveOptions =
  | None = 0
  | DisableFormatting = 1
  | CompactSpaceAfterComma = 2

```

### FSharp.Data.JsonValue

```fsharp
namespace FSharp.Data
///<summary>
/// Represents a JSON value. Large numbers that do not fit in the
/// Decimal type are represented using the Float case, while
/// smaller numbers are represented as decimals to avoid precision loss.
[<RequireQualifiedAccess; StructuredFormatDisplay ("{_Print}")>]
type JsonValue =
  ///<summary>
  /// A JSON string value
  | String of string
  ///<summary>
  /// A JSON number stored as a decimal (used for numbers that fit in the decimal range)
  | Number of decimal
  ///<summary>
  /// A JSON number stored as a float (used for large numbers that do not fit in decimal)
  | Float of float
  ///<summary>
  /// A JSON object, represented as an array of name-value pairs
  | Record of properties: (string * JsonValue) array
  ///<summary>
  /// A JSON array of values
  | Array of elements: JsonValue array
  ///<summary>
  /// A JSON boolean value
  | Boolean of bool
  ///<summary>
  /// A JSON null value
  | Null
  /// Loads JSON from the specified URI asynchronously.
  /// uri: The URI to load JSON from (file path or URL).
  /// encoding: The text encoding to use (default: UTF-8).
  /// Returns: An async computation yielding a `JsonValue` representing the parsed JSON.
  static member AsyncLoad: uri: string * [<System.Runtime.InteropServices.Optional>] ?encoding: System.Text.Encoding -> Async<JsonValue>
  /// Loads JSON from the specified stream.
  /// stream: The stream to read JSON from.
  /// Returns: A `JsonValue` representing the parsed JSON.
  static member Load: stream: System.IO.Stream -> JsonValue
  /// Loads JSON from the specified reader.
  /// reader: The text reader to read JSON from.
  /// Returns: A `JsonValue` representing the parsed JSON.
  static member Load: reader: System.IO.TextReader -> JsonValue
  /// Loads JSON from the specified URI.
  /// uri: The URI to load JSON from (file path or URL).
  /// encoding: The text encoding to use (default: UTF-8).
  /// Returns: A `JsonValue` representing the parsed JSON.
  static member Load: uri: string * [<System.Runtime.InteropServices.Optional>] ?encoding: System.Text.Encoding -> JsonValue
  /// Parses the specified JSON string.
  /// text: The JSON string to parse.
  /// Returns: A `JsonValue` representing the parsed JSON.
  static member Parse: text: string -> JsonValue
  /// Parses the specified string into multiple JSON values (e.g. newline-delimited JSON).
  /// text: The string containing multiple JSON values.
  /// Returns: A sequence of `JsonValue` instances.
  static member ParseMultiple: text: string -> JsonValue seq
  /// Attempts to parse the specified JSON string.
  /// text: The JSON string to parse.
  /// Returns: Some `JsonValue` if parsing succeeds, or None if parsing fails.
  static member TryParse: text: string -> JsonValue option
  [<System.Obsolete ("Please use JsonValue.Request instead")>]
  member Post: uri: string * [<System.Runtime.InteropServices.Optional>] ?headers: (string * string) seq -> HttpResponse
  /// Sends the JSON to the specified URL synchronously. Defaults to a POST request.
  /// url: The URL to send the JSON to.
  /// httpMethod: The HTTP method to use (default: POST).
  /// headers: Additional HTTP headers to include.
  /// Returns: An `HttpResponse` containing the server's response.
  member Request: url: string * [<System.Runtime.InteropServices.Optional>] ?httpMethod: string * [<System.Runtime.InteropServices.Optional>] ?headers: (string * string) seq -> HttpResponse
  /// Sends the JSON to the specified URL asynchronously. Defaults to a POST request.
  /// url: The URL to send the JSON to.
  /// httpMethod: The HTTP method to use (default: POST).
  /// headers: Additional HTTP headers to include.
  /// Returns: An async computation yielding an `HttpResponse` containing the server's response.
  member RequestAsync: url: string * [<System.Runtime.InteropServices.Optional>] ?httpMethod: string * [<System.Runtime.InteropServices.Optional>] ?headers: (string * string) seq -> Async<HttpResponse>
  override ToString: unit -> string
  /// Serializes this JsonValue to a formatted (indented) string.
  /// indentationSpaces: Number of spaces per indentation level (default 2).
  /// Returns: The formatted JSON string representation.
  member ToString: ?indentationSpaces: int -> string
  /// Serializes this JsonValue to a string with the specified formatting options.
  /// saveOptions: Controls formatting: indented, compact, or compact with spaces.
  /// indentationSpaces: Number of spaces per indentation level (default 2). Only used when saveOptions is `JsonSaveOptions.None`.
  /// Returns: The JSON string representation.
  member ToString: saveOptions: JsonSaveOptions * ?indentationSpaces: int -> string
  /// Serializes the JsonValue to the specified System.IO.TextWriter.
  /// w: The writer to serialize to.
  /// saveOptions: Controls formatting: indented, compact, or compact with spaces.
  /// indentationSpaces: Number of spaces per indentation level (default 2). Only used when saveOptions is `JsonSaveOptions.None`.
  member WriteTo: w: System.IO.TextWriter * saveOptions: JsonSaveOptions * ?indentationSpaces: int -> unit
  [<System.ComponentModel.EditorBrowsable (enum<System.ComponentModel.EditorBrowsableState> (1)); CompilerMessage ("This method is intended for use in generated code only.", 10001, IsHidden = true, IsError = false)>]
  member _Print: string

```

### FSharp.Data.JsonValueModule

```fsharp
namespace FSharp.Data
[<CompilationRepresentation (enum<CompilationRepresentationFlags> (4))>]
module JsonValue =
  ///<summary>
  /// Constructor to create a `JsonValue.Record of (string * JsonValue)[]` as a `JsonValue.Object of Map&lt;string, JsonValue&gt;` for
  /// backwards compatibility reaons
  [<System.Obsolete ("Please use JsonValue.Record instead")>]
  val Object: (Map<string,JsonValue> -> JsonValue)
  ///<summary>
  /// Active Pattern to view a `JsonValue.Record of (string * JsonValue)[]` as a `JsonValue.Object of Map&lt;string, JsonValue&gt;` for
  /// backwards compatibility reaons
  [<System.Obsolete ("Please use JsonValue.Record instead")>]
  val (|Object|_|) : x: JsonValue -> Map<string,JsonValue> option

```

### FSharp.Data.StringExtensions

```fsharp
namespace FSharp.Data
///<summary>
/// Extension methods with conversions from strings to other types
type StringExtensions =
  /// Converts the string to a boolean. Fails if the value is not a valid boolean.
  /// x: The string to convert. Accepts "true", "false", "yes", "no", "1", "0" (case-insensitive).
  static member AsBoolean: x: System.String -> bool
  /// Converts the string to a DateTime. Fails if the value is not a valid date/time string.
  /// x: The string to convert. Accepts ISO 8601 format or MSFT JSON date format.
  /// cultureInfo: Optional culture info for parsing. Defaults to InvariantCulture.
  static member AsDateTime: x: System.String * [<System.Runtime.InteropServices.Optional>] ?cultureInfo: System.Globalization.CultureInfo -> System.DateTime
  /// Converts the string to a DateTimeOffset. Fails if the value is not a valid date/time with offset string.
  /// x: The string to convert. Accepts ISO 8601 format with timezone offset or MSFT JSON date with offset.
  /// cultureInfo: Optional culture info for parsing. Defaults to InvariantCulture.
  static member AsDateTimeOffset: x: string * [<System.Runtime.InteropServices.Optional>] ?cultureInfo: System.Globalization.CultureInfo -> System.DateTimeOffset
  /// Converts the string to a decimal. Fails if the value is not a valid decimal.
  /// x: The string to convert.
  /// cultureInfo: Optional culture info for parsing. Defaults to InvariantCulture.
  static member AsDecimal: x: System.String * [<System.Runtime.InteropServices.Optional>] ?cultureInfo: System.Globalization.CultureInfo -> decimal
  /// Converts the string to a float. Fails if the value is not a valid float.
  /// x: The string to convert.
  /// cultureInfo: Optional culture info for parsing. Defaults to InvariantCulture.
  /// missingValues: Values to treat as missing (NaN). Defaults to standard missing value strings.
  static member AsFloat: x: System.String * [<System.Runtime.InteropServices.Optional>] ?cultureInfo: System.Globalization.CultureInfo * [<System.Runtime.InteropServices.Optional>] ?missingValues: string array -> float
  /// Converts the string to a Guid. Fails if the value is not a valid GUID string.
  /// x: The string to convert.
  static member AsGuid: x: System.String -> System.Guid
  /// Converts the string to an integer. Fails if the value is not a valid integer.
  /// x: The string to convert.
  /// cultureInfo: Optional culture info for parsing. Defaults to InvariantCulture.
  static member AsInteger: x: System.String * [<System.Runtime.InteropServices.Optional>] ?cultureInfo: System.Globalization.CultureInfo -> int
  /// Converts the string to a 64-bit integer. Fails if the value is not a valid 64-bit integer.
  /// x: The string to convert.
  /// cultureInfo: Optional culture info for parsing. Defaults to InvariantCulture.
  static member AsInteger64: x: System.String * [<System.Runtime.InteropServices.Optional>] ?cultureInfo: System.Globalization.CultureInfo -> int64
  /// Converts the string to a TimeSpan. Fails if the value is not a valid time span string.
  /// x: The string to convert.
  /// cultureInfo: Optional culture info for parsing. Defaults to InvariantCulture.
  static member AsTimeSpan: x: System.String * [<System.Runtime.InteropServices.Optional>] ?cultureInfo: System.Globalization.CultureInfo -> System.TimeSpan

```

### FSharp.Data.CsvExtensionsModule

```fsharp
namespace FSharp.Data
///<summary>
/// Provides the dynamic operator for getting column values by name from CSV rows
[<CompilationRepresentation (enum<CompilationRepresentationFlags> (4))>]
module CsvExtensions =
  ///<summary>
  /// Get the value of a column by name from a CSV row
  val (?) : csvRow: CsvRow -> columnName: string -> string

```

### FSharp.Data.CsvRow

```fsharp
namespace FSharp.Data
[<StructuredFormatDisplay ("{Columns}")>]
type CsvRow =
  new: parent: CsvFile * columns: string array -> CsvRow
  ///<summary>
  /// Gets a column by index
  member GetColumn: index: int -> string
  ///<summary>
  /// Gets a column by name
  member GetColumn: columnName: string -> string
  ///<summary>
  /// The columns of the row
  member Columns: string array
  ///<summary>
  /// Gets a column by name
  member Item: columnName: string -> string with get
  ///<summary>
  /// Gets a column by index
  member Item: index: int -> string with get

```

### FSharp.Data.CsvFile

```fsharp
namespace FSharp.Data
///<summary>
/// Represents a CSV file. The lines are read on demand from <c>reader</c>.
/// Columns are delimited by one of the chars passed by <c>separators</c> (defaults to just <c>,</c>), and
/// to escape the separator chars, the <c>quote</c> character will be used (defaults to <c>"</c>).
/// If <c>hasHeaders</c> is true (the default), the first line read by <c>reader</c> will not be considered part of data.
/// If <c>ignoreErrors</c> is true (the default is false), rows with a different number of columns from the header row
/// (or the first row if headers are not present) will be ignored.
/// The first <c>skipRows</c> lines will be skipped.
type CsvFile =
  inherit Runtime.CsvFile<CsvRow>
  ///<summary>
  /// Loads CSV from the specified uri asynchronously
  static member AsyncLoad: uri: string * [<System.Runtime.InteropServices.Optional>] ?separators: string * [<System.Runtime.InteropServices.Optional>] ?quote: char * [<System.Runtime.InteropServices.Optional>] ?hasHeaders: bool * [<System.Runtime.InteropServices.Optional>] ?ignoreErrors: bool * [<System.Runtime.InteropServices.Optional>] ?skipRows: int * [<System.Runtime.InteropServices.Optional>] ?encoding: System.Text.Encoding -> Async<CsvFile>
  ///<summary>
  /// Loads CSV from the specified stream
  static member Load: stream: System.IO.Stream * [<System.Runtime.InteropServices.Optional>] ?separators: string * [<System.Runtime.InteropServices.Optional>] ?quote: char * [<System.Runtime.InteropServices.Optional>] ?hasHeaders: bool * [<System.Runtime.InteropServices.Optional>] ?ignoreErrors: bool * [<System.Runtime.InteropServices.Optional>] ?skipRows: int -> CsvFile
  ///<summary>
  /// Loads CSV from the specified reader
  static member Load: reader: System.IO.TextReader * [<System.Runtime.InteropServices.Optional>] ?separators: string * [<System.Runtime.InteropServices.Optional>] ?quote: char * [<System.Runtime.InteropServices.Optional>] ?hasHeaders: bool * [<System.Runtime.InteropServices.Optional>] ?ignoreErrors: bool * [<System.Runtime.InteropServices.Optional>] ?skipRows: int -> CsvFile
  ///<summary>
  /// Loads CSV from the specified uri
  static member Load: uri: string * [<System.Runtime.InteropServices.Optional>] ?separators: string * [<System.Runtime.InteropServices.Optional>] ?quote: char * [<System.Runtime.InteropServices.Optional>] ?hasHeaders: bool * [<System.Runtime.InteropServices.Optional>] ?ignoreErrors: bool * [<System.Runtime.InteropServices.Optional>] ?skipRows: int * [<System.Runtime.InteropServices.Optional>] ?encoding: System.Text.Encoding -> CsvFile
  ///<summary>
  /// Parses the specified CSV content
  static member Parse: text: string * [<System.Runtime.InteropServices.Optional>] ?separators: string * [<System.Runtime.InteropServices.Optional>] ?quote: char * [<System.Runtime.InteropServices.Optional>] ?hasHeaders: bool * [<System.Runtime.InteropServices.Optional>] ?ignoreErrors: bool * [<System.Runtime.InteropServices.Optional>] ?skipRows: int -> CsvFile
  ///<summary>
  /// Returns the index of the column with the given name
  member GetColumnIndex: columnName: string -> int
  ///<summary>
  /// Returns the index of the column with the given name, or returns None if no column is found
  member TryGetColumnIndex: columnName: string -> int option

```

### FSharp.Data.XElementExtensions

```fsharp
namespace FSharp.Data
[<AutoOpen>]
module XElementExtensions =
  member Request: uri: string * [<System.Runtime.InteropServices.Optional>] ?httpMethod: string * [<System.Runtime.InteropServices.Optional>] ?headers: (string * string) seq -> HttpResponse
  member RequestAsync: uri: string * [<System.Runtime.InteropServices.Optional>] ?httpMethod: string * [<System.Runtime.InteropServices.Optional>] ?headers: (string * string) seq -> Async<HttpResponse>

```

### FSharp.Data.HtmlActivePatterns

```fsharp
namespace FSharp.Data
[<AutoOpen>]
module HtmlActivePatterns =
  ///<summary>
  /// Active pattern that decomposes an <see cref="HtmlAttribute" /> into its name and value.
  val (|HtmlAttribute|) : attribute: HtmlAttribute -> string * string
  ///<summary>
  /// Active pattern that decomposes an <see cref="HtmlNode" /> into one of four cases:
  /// HtmlElement (name, attributes, child elements), HtmlText (text content),
  /// HtmlComment (comment content), or HtmlCData (CDATA content).
  val (|HtmlElement|HtmlText|HtmlComment|HtmlCData|) : node: HtmlNode -> Choice<(string * HtmlAttribute list * HtmlNode list),string,string,string>

```

### FSharp.Data.CssSelectorExtensions

```fsharp
namespace FSharp.Data
[<AutoOpen>]
module CssSelectorExtensions =
  type CssSelectorExtensions =
    ///<summary>
    /// Gets descendants matched by Css selector
    static member CssSelect: doc: HtmlDocument * selector: string -> HtmlNode list
    ///<summary>
    /// Gets descendants matched by Css selector
    static member CssSelect: nodes: HtmlNode seq * selector: string -> HtmlNode list
    ///<summary>
    /// Gets descendants matched by Css selector
    static member CssSelect: node: HtmlNode * selector: string -> HtmlNode list
  ///<summary>
  /// Gets descendants matched by Css selector
  static member CssSelect: doc: HtmlDocument * selector: string -> HtmlNode list
  ///<summary>
  /// Gets descendants matched by Css selector
  static member CssSelect: nodes: HtmlNode seq * selector: string -> HtmlNode list
  ///<summary>
  /// Gets descendants matched by Css selector
  static member CssSelect: node: HtmlNode * selector: string -> HtmlNode list

```

### FSharp.Data.HtmlDocumentModule

```fsharp
namespace FSharp.Data
[<CompilationRepresentation (enum<CompilationRepresentationFlags> (4))>]
module HtmlDocument =
  ///<summary>
  /// Finds the body element of the given document,
  /// this throws an exception if no body element exists.
  /// x: The given document
  val inline body: x: HtmlDocument -> HtmlNode
  ///<summary>
  /// Gets all of the descendants of this document that statisfy the given predicate
  /// recurseOnMatch: If a match is found continues down the tree matching child elements
  /// predicate: The predicate by which to match the nodes to return
  /// doc: The given document
  val inline descendants: recurseOnMatch: bool -> predicate: (HtmlNode -> bool) -> doc: HtmlDocument -> HtmlNode seq
  ///<summary>
  /// Finds all of the descendant nodes of this document that match the given set of names
  /// recurseOnMatch: If a match is found continues down the tree matching child elements
  /// names: The set of names to match
  /// doc: The given document
  val inline descendantsNamed: recurseOnMatch: bool -> names: string seq -> doc: HtmlDocument -> HtmlNode seq
  ///<summary>
  /// Finds all of the descendant nodes of this document that match the given set of names
  /// recurseOnMatch: If a match is found continues down the tree matching child elements
  /// names: The set of names to match
  /// doc: The given document
  val inline descendantsNamedWithPath: recurseOnMatch: bool -> names: string seq -> doc: HtmlDocument -> (HtmlNode * HtmlNode list) seq
  ///<summary>
  /// Gets all of the descendants of this document that statisfy the given predicate
  /// recurseOnMatch: If a match is found continues down the tree matching child elements
  /// predicate: The predicate by which to match the nodes to return
  /// doc: The given document
  val inline descendantsWithPath: recurseOnMatch: bool -> predicate: (HtmlNode -> bool) -> doc: HtmlDocument -> (HtmlNode * HtmlNode list) seq
  ///<summary>
  /// Returns the doctype of the document
  val docType: doc: HtmlDocument -> string
  val elements: doc: HtmlDocument -> HtmlNode list
  ///<summary>
  /// Returns all of the root elements of the document that match the set of names
  /// names: The set of names to match
  /// doc: The given document
  val inline elementsNamed: names: string seq -> doc: HtmlDocument -> HtmlNode list
  ///<summary>
  /// Finds the html element of the given document,
  /// this throws an exception if no html element exists.
  /// x: The given document
  val inline html: x: HtmlDocument -> HtmlNode
  ///<summary>
  /// Tries to find the body element of the given document.
  /// x: The given document
  val inline tryGetBody: x: HtmlDocument -> HtmlNode option
  ///<summary>
  /// Tries to find the html element of the given document.
  /// x: The given document
  val inline tryGetHtml: x: HtmlDocument -> HtmlNode option

```

### FSharp.Data.HtmlDocumentExtensions

```fsharp
namespace FSharp.Data
type HtmlDocumentExtensions =
  ///<summary>
  /// Finds the body element of the given document,
  /// this throws an exception if no body element exists.
  static member Body: doc: HtmlDocument -> HtmlNode
  ///<summary>
  /// Gets all of the descendants of this document
  /// Recurses on match
  static member Descendants: doc: HtmlDocument -> HtmlNode seq
  ///<summary>
  /// Gets all of the descendants of this document that statisfy the given predicate
  /// Recurses on match
  /// doc: The given document
  /// predicate: The predicate by which to match the nodes to return
  static member Descendants: doc: HtmlDocument * predicate: (HtmlNode -> bool) -> HtmlNode seq
  ///<summary>
  /// Finds all of the descendant nodes of this document that match the given set of names
  /// Recurses on match
  /// doc: The given document
  /// names: The set of names to match
  static member Descendants: doc: HtmlDocument * names: string seq -> HtmlNode seq
  ///<summary>
  /// Finds all of the descendant nodes of this document that match the given name
  /// Recurses on match
  /// doc: The given document
  /// name: The name to match
  static member Descendants: doc: HtmlDocument * name: string -> HtmlNode seq
  ///<summary>
  /// Gets all of the descendants of this document that statisfy the given predicate
  /// doc: The given document
  /// predicate: The predicate by which to match the nodes to return
  /// recurseOnMatch: If a match is found continues down the tree matching child elements
  static member Descendants: doc: HtmlDocument * predicate: (HtmlNode -> bool) * recurseOnMatch: bool -> HtmlNode seq
  ///<summary>
  /// Finds all of the descendant nodes of this document that match the given set of names
  /// doc: The given document
  /// names: The set of names to match
  /// recurseOnMatch: If a match is found continues down the tree matching child elements
  static member Descendants: doc: HtmlDocument * names: string seq * recurseOnMatch: bool -> HtmlNode seq
  ///<summary>
  /// Finds all of the descendant nodes of this document that match the given name
  /// doc: The given document
  /// name: The name to match
  /// recurseOnMatch: If a match is found continues down the tree matching child elements
  static member Descendants: doc: HtmlDocument * name: string * recurseOnMatch: bool -> HtmlNode seq
  ///<summary>
  /// Gets all of the descendants of this document
  /// Recurses on match
  static member DescendantsWithPath: doc: HtmlDocument -> (HtmlNode * HtmlNode list) seq
  ///<summary>
  /// Gets all of the descendants of this document that statisfy the given predicate
  /// Recurses on match
  /// doc: The given document
  /// predicate: The predicate by which to match the nodes to return
  static member DescendantsWithPath: doc: HtmlDocument * predicate: (HtmlNode -> bool) -> (HtmlNode * HtmlNode list) seq
  ///<summary>
  /// Finds all of the descendant nodes of this document that match the given set of names
  /// Recurses on match
  /// doc: The given document
  /// names: The set of names to match
  static member DescendantsWithPath: doc: HtmlDocument * names: string seq -> (HtmlNode * HtmlNode list) seq
  ///<summary>
  /// Finds all of the descendant nodes of this document that match the given name
  /// Recurses on match
  /// doc: The given document
  /// name: The name to match
  static member DescendantsWithPath: doc: HtmlDocument * name: string -> (HtmlNode * HtmlNode list) seq
  ///<summary>
  /// Gets all of the descendants of this document that statisfy the given predicate
  /// doc: The given document
  /// predicate: The predicate by which to match the nodes to return
  /// recurseOnMatch: If a match is found continues down the tree matching child elements
  static member DescendantsWithPath: doc: HtmlDocument * predicate: (HtmlNode -> bool) * recurseOnMatch: bool -> (HtmlNode * HtmlNode list) seq
  ///<summary>
  /// Finds all of the descendant nodes of this document that match the given set of names
  /// doc: The given document
  /// names: The set of names to match
  /// recurseOnMatch: If a match is found continues down the tree matching child elements
  static member DescendantsWithPath: doc: HtmlDocument * names: string seq * recurseOnMatch: bool -> (HtmlNode * HtmlNode list) seq
  ///<summary>
  /// Finds all of the descendant nodes of this document that match the given name
  /// doc: The given document
  /// name: The name to match
  /// recurseOnMatch: If a match is found continues down the tree matching child elements
  static member DescendantsWithPath: doc: HtmlDocument * name: string * recurseOnMatch: bool -> (HtmlNode * HtmlNode list) seq
  ///<summary>
  /// Returns all of the root elements of the current document
  /// doc: The given document
  static member Elements: doc: HtmlDocument -> HtmlNode list
  ///<summary>
  /// Returns all of the root elements in the current document that match the set of names
  /// doc: The given document
  /// names: The set of names to match
  static member Elements: doc: HtmlDocument * names: string seq -> HtmlNode list
  ///<summary>
  /// Returns all of the root elements in the current document that match the name
  /// doc: The given document
  /// name: The name to match
  static member Elements: doc: HtmlDocument * name: string -> HtmlNode list
  ///<summary>
  /// Finds the html element of the given document,
  /// this throws an exception if no html element exists.
  static member Html: doc: HtmlDocument -> HtmlNode
  ///<summary>
  /// Tries to find the body element of the given document.
  static member TryGetBody: doc: HtmlDocument -> HtmlNode option
  ///<summary>
  /// Tries to find the html element of the given document.
  static member TryGetHtml: doc: HtmlDocument -> HtmlNode option

```

### FSharp.Data.HtmlExtensionsModule

```fsharp
namespace FSharp.Data
[<CompilationRepresentation (enum<CompilationRepresentationFlags> (4))>]
module HtmlExtensions =
  ///<summary>
  /// Gets the value of an attribute from an HTML element
  val (?) : node: HtmlNode -> name: string -> string

```

### FSharp.Data.HtmlAttributeModule

```fsharp
namespace FSharp.Data
[<CompilationRepresentation (enum<CompilationRepresentationFlags> (4))>]
module HtmlAttribute =
  ///<summary>
  /// Gets the name of the given attribute
  val name: attr: HtmlAttribute -> string
  ///<summary>
  /// Gets the value of the given attribute
  val value: attr: HtmlAttribute -> string

```

### FSharp.Data.HtmlAttributeExtensions

```fsharp
namespace FSharp.Data
type HtmlAttributeExtensions =
  ///<summary>
  /// Gets the name of the current attribute
  static member Name: attr: HtmlAttribute -> string
  ///<summary>
  /// Gets the value of the current attribute
  static member Value: attr: HtmlAttribute -> string

```

### FSharp.Data.HtmlNodeModule

```fsharp
namespace FSharp.Data
[<CompilationRepresentation (enum<CompilationRepresentationFlags> (4))>]
module HtmlNode =
  ///<summary>
  /// Returns the attribute with the given name. If the
  /// attribute does not exist then this will throw an exception
  /// name: The name of the attribute to select
  /// n: The given node
  val inline attribute: name: string -> n: HtmlNode -> HtmlAttribute
  ///<summary>
  /// Return the value of the named attribute, or an empty string if not found.
  /// name: The name of the attribute to get the value from
  /// n: The given node
  val inline attributeValue: name: string -> n: HtmlNode -> string
  ///<summary>
  /// Gets all of the attributes of this node
  val attributes: n: HtmlNode -> HtmlAttribute list
  ///<summary>
  /// Gets descendants matched by Css selector
  val cssSelect: node: HtmlNode -> selector: string -> HtmlNode list
  ///<summary>
  /// Gets all of the descendants of this node that statisfy the given predicate
  /// recurseOnMatch: If a match is found continues down the tree matching child elements
  /// predicate: The predicate by which to match the nodes to return
  /// n: The given node
  val descendants: recurseOnMatch: bool -> predicate: (HtmlNode -> bool) -> n: HtmlNode -> HtmlNode seq
  ///<summary>
  /// Gets all of the descendants of this node that statisfy the given predicate
  /// The current node is also considered in the comparison
  /// recurseOnMatch: If a match is found continues down the tree matching child elements
  /// predicate: The predicate by which to match the nodes to return
  /// n: The given node
  val descendantsAndSelf: recurseOnMatch: bool -> predicate: (HtmlNode -> bool) -> n: HtmlNode -> HtmlNode seq
  ///<summary>
  /// Finds all of the descendant nodes of this nodes that match the given set of names
  /// The current node is also considered in the comparison
  /// recurseOnMatch: If a match is found continues down the tree matching child elements
  /// names: The set of names to match
  /// n: The given node
  val inline descendantsAndSelfNamed: recurseOnMatch: bool -> names: string seq -> n: HtmlNode -> HtmlNode seq
  ///<summary>
  /// Finds all of the descendant nodes of this nodes that match the given set of names
  /// The current node is also considered in the comparison
  /// recurseOnMatch: If a match is found continues down the tree matching child elements
  /// names: The set of names to match
  /// n: The given node
  val inline descendantsAndSelfNamedWithPath: recurseOnMatch: bool -> names: string seq -> n: HtmlNode -> (HtmlNode * HtmlNode list) seq
  ///<summary>
  /// Gets all of the descendants of this node that statisfy the given predicate
  /// The current node is also considered in the comparison
  /// recurseOnMatch: If a match is found continues down the tree matching child elements
  /// predicate: The predicate by which to match the nodes to return
  /// n: The given node
  val descendantsAndSelfWithPath: recurseOnMatch: bool -> predicate: (HtmlNode -> bool) -> n: HtmlNode -> (HtmlNode * HtmlNode list) seq
  ///<summary>
  /// Finds all of the descendant nodes of this nodes that match the given set of names
  /// recurseOnMatch: If a match is found continues down the tree matching child elements
  /// names: The set of names to match
  /// n: The given node
  val inline descendantsNamed: recurseOnMatch: bool -> names: string seq -> n: HtmlNode -> HtmlNode seq
  ///<summary>
  /// Finds all of the descendant nodes of this nodes that match the given set of names
  /// recurseOnMatch: If a match is found continues down the tree matching child elements
  /// names: The set of names to match
  /// n: The given node
  val inline descendantsNamedWithPath: recurseOnMatch: bool -> names: string seq -> n: HtmlNode -> (HtmlNode * HtmlNode list) seq
  ///<summary>
  /// Gets all of the descendants of this node that statisfy the given predicate
  /// recurseOnMatch: If a match is found continues down the tree matching child elements
  /// predicate: The predicate by which to match the nodes to return
  /// n: The given node
  val descendantsWithPath: recurseOnMatch: bool -> predicate: (HtmlNode -> bool) -> n: HtmlNode -> (HtmlNode * HtmlNode list) seq
  ///<summary>
  /// Returns the direct inner text of the current node
  /// n: The given node
  val directInnerText: n: HtmlNode -> string
  ///<summary>
  /// Gets all of the nodes immediately under this node
  val elements: n: HtmlNode -> HtmlNode list
  ///<summary>
  /// Finds all of the elements nodes of this node that match the given set of names
  /// names: The set of names to match
  /// n: The given node
  val inline elementsNamed: names: string seq -> n: HtmlNode -> HtmlNode list
  ///<summary>
  /// Returns true if the current node has an attribute that
  /// matches both the name and the value
  /// name: The name of the attribute
  /// value: The value of the attribute
  /// n: The given html node
  val inline hasAttribute: name: string -> value: string -> n: HtmlNode -> bool
  ///<summary>
  /// Returns true if the current node has the specified class
  val inline hasClass: cssClass: string -> n: HtmlNode -> bool
  ///<summary>
  /// Returns true if the current node has the specified id
  val inline hasId: id: string -> n: HtmlNode -> bool
  ///<summary>
  /// Returns true if the current node has the specified name
  val inline hasName: expectedName: string -> n: HtmlNode -> bool
  ///<summary>
  /// Returns the inner text of the current node
  /// n: The given node
  val inline innerText: n: HtmlNode -> string
  val innerTextExcluding: exclusions: string list -> n: HtmlNode -> string
  ///<summary>
  /// Gets the given nodes name
  val name: n: HtmlNode -> string
  ///<summary>
  /// Tries to return an attribute that exists on the current node
  /// name: The name of the attribute to return.
  /// n: The given node
  val inline tryGetAttribute: name: string -> n: HtmlNode -> HtmlAttribute option

```

### FSharp.Data.HtmlNodeExtensions

```fsharp
namespace FSharp.Data
type HtmlNodeExtensions =
  ///<summary>
  /// Returns the attribute with the given name. If the
  /// attribute does not exist then this will throw an exception
  /// n: The given node
  /// name: The name of the attribute to select
  static member Attribute: n: HtmlNode * name: string -> HtmlAttribute
  ///<summary>
  /// Return the value of the named attribute, or an empty string if not found.
  /// n: The given node
  /// name: The name of the attribute to get the value from
  static member AttributeValue: n: HtmlNode * name: string -> string
  ///<summary>
  /// Gets all of the attributes of this node
  static member Attributes: n: HtmlNode -> HtmlAttribute list
  ///<summary>
  /// Gets all of the descendants of the current node
  /// Recurses on match
  static member Descendants: n: HtmlNode -> HtmlNode seq
  ///<summary>
  /// Gets all of the descendants of the current node that satisfy the predicate
  /// Recurses on match
  /// n: The given node
  /// predicate: The predicate for which descendants to return
  static member Descendants: n: HtmlNode * predicate: (HtmlNode -> bool) -> HtmlNode seq
  ///<summary>
  /// Gets all of the descendants of the current node, which match the given set of names
  /// Recurses on match
  /// n: The given node
  /// names: The set of names by which to map the descendants
  static member Descendants: n: HtmlNode * names: string seq -> HtmlNode seq
  ///<summary>
  /// Gets all of the descendants of the current node, which match the given name
  /// Recurses on match
  /// n: The given node
  /// name: The name by which to map the descendants
  static member Descendants: n: HtmlNode * name: string -> HtmlNode seq
  ///<summary>
  /// Gets all of the descendants of the current node that satisfy the predicate
  /// n: The given node
  /// predicate: The predicate for which descendants to return
  /// recurseOnMatch: If a match is found continues down the tree matching child elements
  static member Descendants: n: HtmlNode * predicate: (HtmlNode -> bool) * recurseOnMatch: bool -> HtmlNode seq
  ///<summary>
  /// Gets all of the descendants of the current node, which match the given set of names
  /// n: The given node
  /// names: The set of names by which to map the descendants
  /// recurseOnMatch: If a match is found continues down the tree matching child elements
  static member Descendants: n: HtmlNode * names: string seq * recurseOnMatch: bool -> HtmlNode seq
  ///<summary>
  /// Gets all of the descendants of the current node, which match the given name
  /// n: The given node
  /// name: The name by which to map the descendants
  /// recurseOnMatch: If a match is found continues down the tree matching child elements
  static member Descendants: n: HtmlNode * name: string * recurseOnMatch: bool -> HtmlNode seq
  ///<summary>
  /// Gets all of the descendants of the current node
  /// The current node is also considered in the comparison
  /// Recurses on match
  static member DescendantsAndSelf: n: HtmlNode -> HtmlNode seq
  ///<summary>
  /// Gets all of the descendants of the current node that satisfy the predicate
  /// The current node is also considered in the comparison
  /// Recurses on match
  /// n: The given node
  /// predicate: The predicate for which descendants to return
  static member DescendantsAndSelf: n: HtmlNode * predicate: (HtmlNode -> bool) -> HtmlNode seq
  ///<summary>
  /// Gets all of the descendants of the current node, which match the given set of names
  /// The current node is also considered in the comparison
  /// Recurses on match
  /// n: The given node
  /// names: The set of names by which to map the descendants
  static member DescendantsAndSelf: n: HtmlNode * names: string seq -> HtmlNode seq
  ///<summary>
  /// Gets all of the descendants of the current node, which match the given name
  /// The current node is also considered in the comparison
  /// Recurses on match
  /// n: The given node
  /// name: The name by which to map the descendants
  static member DescendantsAndSelf: n: HtmlNode * name: string -> HtmlNode seq
  ///<summary>
  /// Gets all of the descendants of the current node that satisfy the predicate
  /// The current node is also considered in the comparison
  /// n: The given node
  /// predicate: The predicate for which descendants to return
  /// recurseOnMatch: If a match is found continues down the tree matching child elements
  static member DescendantsAndSelf: n: HtmlNode * predicate: (HtmlNode -> bool) * recurseOnMatch: bool -> HtmlNode seq
  ///<summary>
  /// Gets all of the descendants of the current node, which match the given set of names
  /// The current node is also considered in the comparison
  /// n: The given node
  /// names: The set of names by which to map the descendants
  /// recurseOnMatch: If a match is found continues down the tree matching child elements
  static member DescendantsAndSelf: n: HtmlNode * names: string seq * recurseOnMatch: bool -> HtmlNode seq
  ///<summary>
  /// Gets all of the descendants of the current node, which match the given name
  /// The current node is also considered in the comparison
  /// n: The given node
  /// name: The name by which to map the descendants
  /// recurseOnMatch: If a match is found continues down the tree matching child elements
  static member DescendantsAndSelf: n: HtmlNode * name: string * recurseOnMatch: bool -> HtmlNode seq
  ///<summary>
  /// Gets all of the descendants of the current node
  /// The current node is also considered in the comparison
  /// Recurses on match
  static member DescendantsAndSelfWithPath: n: HtmlNode -> (HtmlNode * HtmlNode list) seq
  ///<summary>
  /// Gets all of the descendants of the current node that satisfy the predicate
  /// The current node is also considered in the comparison
  /// Recurses on match
  /// n: The given node
  /// predicate: The predicate for which descendants to return
  static member DescendantsAndSelfWithPath: n: HtmlNode * predicate: (HtmlNode -> bool) -> (HtmlNode * HtmlNode list) seq
  ///<summary>
  /// Gets all of the descendants of the current node, which match the given set of names
  /// The current node is also considered in the comparison
  /// Recurses on match
  /// n: The given node
  /// names: The set of names by which to map the descendants
  static member DescendantsAndSelfWithPath: n: HtmlNode * names: string seq -> (HtmlNode * HtmlNode list) seq
  ///<summary>
  /// Gets all of the descendants of the current node, which match the given name
  /// The current node is also considered in the comparison
  /// Recurses on match
  /// n: The given node
  /// name: The names by which to map the descendants
  static member DescendantsAndSelfWithPath: n: HtmlNode * name: string -> (HtmlNode * HtmlNode list) seq
  ///<summary>
  /// Gets all of the descendants of the current node that satisfy the predicate
  /// The current node is also considered in the comparison
  /// n: The given node
  /// predicate: The predicate for which descendants to return
  /// recurseOnMatch: If a match is found continues down the tree matching child elements
  static member DescendantsAndSelfWithPath: n: HtmlNode * predicate: (HtmlNode -> bool) * recurseOnMatch: bool -> (HtmlNode * HtmlNode list) seq
  ///<summary>
  /// Gets all of the descendants of the current node, which match the given set of names
  /// The current node is also considered in the comparison
  /// n: The given node
  /// names: The set of names by which to map the descendants
  /// recurseOnMatch: If a match is found continues down the tree matching child elements
  static member DescendantsAndSelfWithPath: n: HtmlNode * names: string seq * recurseOnMatch: bool -> (HtmlNode * HtmlNode list) seq
  ///<summary>
  /// Gets all of the descendants of the current node, which match the given name
  /// The current node is also considered in the comparison
  /// n: The given node
  /// name: The name by which to map the descendants
  /// recurseOnMatch: If a match is found continues down the tree matching child elements
  static member DescendantsAndSelfWithPath: n: HtmlNode * name: string * recurseOnMatch: bool -> (HtmlNode * HtmlNode list) seq
  ///<summary>
  /// Gets all of the descendants of the current node
  /// Recurses on match
  static member DescendantsWithPath: n: HtmlNode -> (HtmlNode * HtmlNode list) seq
  ///<summary>
  /// Gets all of the descendants of the current node that satisfy the predicate
  /// Recurses on match
  /// n: The given node
  /// predicate: The predicate for which descendants to return
  static member DescendantsWithPath: n: HtmlNode * predicate: (HtmlNode -> bool) -> (HtmlNode * HtmlNode list) seq
  ///<summary>
  /// Gets all of the descendants of the current node, which match the given set of names
  /// Recurses on match
  /// n: The given node
  /// names: The set of names by which to map the descendants
  static member DescendantsWithPath: n: HtmlNode * names: string seq -> (HtmlNode * HtmlNode list) seq
  ///<summary>
  /// Gets all of the descendants of the current node, which match the given name
  /// Recurses on match
  /// n: The given node
  /// name: The names by which to map the descendants
  static member DescendantsWithPath: n: HtmlNode * name: string -> (HtmlNode * HtmlNode list) seq
  ///<summary>
  /// Gets all of the descendants of the current node that satisfy the predicate
  /// n: The given node
  /// predicate: The predicate for which descendants to return
  /// recurseOnMatch: If a match is found continues down the tree matching child elements
  static member DescendantsWithPath: n: HtmlNode * predicate: (HtmlNode -> bool) * recurseOnMatch: bool -> (HtmlNode * HtmlNode list) seq
  ///<summary>
  /// Gets all of the descendants of the current node, which match the given set of names
  /// n: The given node
  /// names: The set of names by which to map the descendants
  /// recurseOnMatch: If a match is found continues down the tree matching child elements
  static member DescendantsWithPath: n: HtmlNode * names: string seq * recurseOnMatch: bool -> (HtmlNode * HtmlNode list) seq
  ///<summary>
  /// Gets all of the descendants of the current node, which match the given name
  /// n: The given node
  /// name: The name by which to map the descendants
  /// recurseOnMatch: If a match is found continues down the tree matching child elements
  static member DescendantsWithPath: n: HtmlNode * name: string * recurseOnMatch: bool -> (HtmlNode * HtmlNode list) seq
  ///<summary>
  /// Returns the direct inner text of the current node
  static member DirectInnerText: n: HtmlNode -> string
  ///<summary>
  /// Gets all of the nodes immediately under this node
  static member Elements: n: HtmlNode -> HtmlNode list
  ///<summary>
  /// Gets all of the elements of the current node, which match the given set of names
  /// n: The given node
  /// names: The set of names by which to map the elements
  static member Elements: n: HtmlNode * names: string seq -> HtmlNode list
  ///<summary>
  /// Gets all of the elements of the current node, which match the given name
  /// n: The given node
  /// name: The name by which to map the elements
  static member Elements: n: HtmlNode * name: string -> HtmlNode list
  ///<summary>
  /// Returns true if the current node has an attribute that
  /// matches both the name and the value
  /// n: The given node
  /// name: The name of the attribute
  /// value: The value of the attribute
  static member HasAttribute: n: HtmlNode * name: string * value: string -> bool
  ///<summary>
  /// Returns true if the current node has the specified class
  static member HasClass: n: HtmlNode * cssClass: string -> bool
  ///<summary>
  /// Returns true if the current node has the specified id
  static member HasId: n: HtmlNode * id: string -> bool
  ///<summary>
  /// Returns true if the current node has the specified name
  static member HasName: n: HtmlNode * name: string -> bool
  ///<summary>
  /// Returns the inner text of the current node
  static member InnerText: n: HtmlNode -> string
  ///<summary>
  /// Gets the given nodes name
  static member Name: n: HtmlNode -> string
  ///<summary>
  /// Tries to select an attribute with the given name from the current node.
  /// n: The given node
  /// name: The name of the attribute to select
  static member TryGetAttribute: n: HtmlNode * name: string -> HtmlAttribute option

```

### FSharp.Data.HtmlAutoOpens

```fsharp
namespace FSharp.Data
[<AutoOpen>]
module HtmlAutoOpens =
  ///<summary>
  /// Loads HTML from the specified uri asynchronously
  static member AsyncLoad: uri: string * [<System.Runtime.InteropServices.Optional>] ?encoding: System.Text.Encoding -> Async<HtmlDocument>
  ///<summary>
  /// Loads HTML from the specified stream
  static member Load: stream: System.IO.Stream -> HtmlDocument
  ///<summary>
  /// Loads HTML from the specified reader
  static member Load: reader: System.IO.TextReader -> HtmlDocument
  ///<summary>
  /// Loads HTML from the specified uri
  static member Load: uri: string * [<System.Runtime.InteropServices.Optional>] ?encoding: System.Text.Encoding -> HtmlDocument
  ///<summary>
  /// Parses the specified HTML string
  static member Parse: text: string -> HtmlDocument
  ///<summary>
  /// Parses the specified HTML string to a list of HTML nodes
  static member Parse: text: string -> HtmlNode list
  ///<summary>
  /// Parses the specified HTML string to a list of HTML nodes
  static member ParseRooted: rootName: string * text: string -> HtmlNode

```

### FSharp.Data.HtmlAttribute

```fsharp
namespace FSharp.Data
/// Represents an HTML attribute. The name is always normalized to lowercase
/// Contains the primary types for the FSharp.Data package.
type HtmlAttribute =
  private | HtmlAttribute of name: string * value: string
  ///<summary>
  /// Creates an html attribute
  /// name: The name of the attribute
  /// value: The value of the attribute
  static member New: name: string * value: string -> HtmlAttribute

```

### FSharp.Data.HtmlNode

```fsharp
namespace FSharp.Data
[<StructuredFormatDisplay ("{_Print}"); RequireQualifiedAccess>]
type HtmlNode =
  private | HtmlElement of name: string * attributes: HtmlAttribute list * elements: HtmlNode list
          | HtmlText of content: string
          | HtmlComment of content: string
          | HtmlCData of content: string
  ///<summary>
  /// Creates a CData element
  /// content: The actual content
  static member NewCData: content: string -> HtmlNode
  ///<summary>
  /// Creates a comment element
  /// content: The actual content
  static member NewComment: content: string -> HtmlNode
  ///<summary>
  /// Creates an html element
  /// name: The name of the element
  static member NewElement: name: string -> HtmlNode
  ///<summary>
  /// Creates an html element
  /// name: The name of the element
  /// attrs: The HtmlAttribute(s) of the element
  static member NewElement: name: string * attrs: (string * string) seq -> HtmlNode
  ///<summary>
  /// Creates an html element
  /// name: The name of the element
  /// children: The children elements of this element
  static member NewElement: name: string * children: HtmlNode seq -> HtmlNode
  ///<summary>
  /// Creates an html element
  /// name: The name of the element
  /// attrs: The HtmlAttribute(s) of the element
  /// children: The children elements of this element
  static member NewElement: name: string * attrs: (string * string) seq * children: HtmlNode seq -> HtmlNode
  ///<summary>
  /// Creates a text content element
  /// content: The actual content
  static member NewText: content: string -> HtmlNode
  override ToString: unit -> string
  [<System.ComponentModel.EditorBrowsable (enum<System.ComponentModel.EditorBrowsableState> (1)); CompilerMessage ("This method is intended for use in generated code only.", 10001, IsHidden = true, IsError = false)>]
  member _Print: string

```

### FSharp.Data.HtmlDocument

```fsharp
namespace FSharp.Data
[<StructuredFormatDisplay ("{_Print}")>]
type HtmlDocument =
  private | HtmlDocument of docType: string * elements: HtmlNode list
  ///<summary>
  /// Creates an html document
  /// children: The child elements of this document
  static member New: children: HtmlNode seq -> HtmlDocument
  ///<summary>
  /// Creates an html document
  /// docType: The document type specifier string
  /// children: The child elements of this document
  static member New: docType: string * children: HtmlNode seq -> HtmlDocument
  override ToString: unit -> string
  [<System.ComponentModel.EditorBrowsable (enum<System.ComponentModel.EditorBrowsableState> (1)); CompilerMessage ("This method is intended for use in generated code only.", 10001, IsHidden = true, IsError = false)>]
  member _Print: string

```

### FSharp.Data.HttpMethod

```fsharp
namespace FSharp.Data
///<summary>
/// The method to use in an HTTP request
module HttpMethod =
  ///<summary>
  /// Reserved for use with a proxy that can dynamically switch to being a tunnel
  val Connect: string
  ///<summary>
  /// Creates a duplicate of the source resource, identified by the Request-URI, in the destination resource, identified by the URI in the Destination header
  val Copy: string
  ///<summary>
  /// Requests that the origin server deletes the resource identified by the Request-URI
  val Delete: string
  ///<summary>
  /// Retrieve whatever information (in the form of an entity) is identified by the URI
  val Get: string
  ///<summary>
  /// Identical to GET except that the server MUST NOT return a message-body in the response
  val Head: string
  ///<summary>
  /// Used to take out a lock of any access type on the resource identified by the request URI.
  val Lock: string
  ///<summary>
  /// Creates a new collection resource at the location specified by the Request URI
  val MkCol: string
  ///<summary>
  /// Logical equivalent of a copy, followed by consistency maintenance processing, followed by a delete of the source where all three actions are performed atomically
  val Move: string
  ///<summary>
  /// Request information about the communication options available on the request/response chain identified by the URI
  val Options: string
  ///<summary>
  /// Requests that the origin server applies partial modifications contained in the entity enclosed in the request to the resource identified by the request URI
  val Patch: string
  ///<summary>
  /// Requests that the server accepts the entity enclosed in the request as a
  /// new subordinate of the resource identified by the Request-URI in the Request-Line
  val Post: string
  ///<summary>
  /// Retrieves properties defined on the resource identified by the request URI
  val PropFind: string
  ///<summary>
  /// Processes instructions specified in the request body to set and/or remove properties defined on the resource identified by the request URI
  val PropPatch: string
  ///<summary>
  /// Requests that the enclosed entity be stored under the supplied Request-URI
  val Put: string
  ///<summary>
  /// Used to invoke a remote, application-layer loop- back of the request message
  val Trace: string
  ///<summary>
  /// Removes the lock identified by the lock token from the request URI, and all other resources included in the lock
  val Unlock: string

```

### FSharp.Data.HttpRequestHeaders

```fsharp
namespace FSharp.Data
///<summary>
/// Headers that can be sent in an HTTP request
module HttpRequestHeaders =
  ///<summary>
  /// Content-Types that are acceptable for the response
  val Accept: contentType: string -> string * string
  ///<summary>
  /// Character sets that are acceptable
  val AcceptCharset: characterSets: string -> string * string
  ///<summary>
  /// Acceptable version in time
  val AcceptDatetime: dateTime: System.DateTime -> string * string
  ///<summary>
  /// List of acceptable encodings. See HTTP compression.
  val AcceptEncoding: encoding: string -> string * string
  ///<summary>
  /// List of acceptable human languages for response
  val AcceptLanguage: language: string -> string * string
  ///<summary>
  /// The Allow header, which specifies the set of HTTP methods supported.
  val Allow: methods: string -> string * string
  ///<summary>
  /// Authentication credentials for HTTP authentication
  val Authorization: credentials: string -> string * string
  ///<summary>
  /// Authentication header using Basic Auth encoding
  val BasicAuth: username: string -> password: string -> string * string
  ///<summary>
  /// Used to specify directives that MUST be obeyed by all caching mechanisms along the request/response chain
  val CacheControl: control: string -> string * string
  ///<summary>
  /// What type of connection the user-agent would prefer
  val Connection: connection: string -> string * string
  ///<summary>
  /// Describes the placement of the content. Valid dispositions are: inline, attachment, form-data
  val ContentDisposition: placement: string * name: string option * fileName: string option -> string * string
  ///<summary>
  /// The type of encoding used on the data
  val ContentEncoding: encoding: string -> string * string
  ///<summary>
  /// The language the content is in
  val ContentLanguage: language: string -> string * string
  ///<summary>
  /// An alternate location for the returned data
  val ContentLocation: location: string -> string * string
  ///<summary>
  /// A Base64-encoded binary MD5 sum of the content of the request body
  val ContentMD5: md5sum: string -> string * string
  ///<summary>
  /// Where in a full body message this partial message belongs
  val ContentRange: range: string -> string * string
  ///<summary>
  /// The MIME type of the body of the request (used with POST and PUT requests)
  val ContentType: contentType: string -> string * string
  ///<summary>
  /// The MIME type of the body of the request (used with POST and PUT requests) with an explicit encoding
  val ContentTypeWithEncoding: contentType: string * charset: System.Text.Encoding -> string * string
  ///<summary>
  /// The date and time that the message was sent
  val Date: date: System.DateTime -> string * string
  ///<summary>
  /// Indicates that particular server behaviors are required by the client
  val Expect: behaviors: string -> string * string
  ///<summary>
  /// Gives the date/time after which the response is considered stale
  val Expires: dateTime: System.DateTime -> string * string
  ///<summary>
  /// The email address of the user making the request
  val From: email: string -> string * string
  ///<summary>
  /// The domain name of the server (for virtual hosting), and the TCP port number on which the server is listening.
  /// The port number may be omitted if the port is the standard port for the service requested.
  val Host: host: string -> string * string
  ///<summary>
  /// Only perform the action if the client supplied entity matches the same entity on the server.
  /// This is mainly for methods like PUT to only update a resource if it has not been modified since the user last updated it. If-Match: "737060cd8c284d8af7ad3082f209582d" Permanent
  val IfMatch: entity: string -> string * string
  ///<summary>
  /// Allows a 304 Not Modified to be returned if content is unchanged
  val IfModifiedSince: dateTime: System.DateTime -> string * string
  ///<summary>
  /// Allows a 304 Not Modified to be returned if content is unchanged
  val IfNoneMatch: etag: string -> string * string
  ///<summary>
  /// If the entity is unchanged, send me the part(s) that I am missing; otherwise, send me the entire new entity
  val IfRange: range: string -> string * string
  ///<summary>
  /// Only send the response if the entity has not been modified since a specific time
  val IfUnmodifiedSince: dateTime: System.DateTime -> string * string
  ///<summary>
  /// Specifies a parameter used into order to maintain a persistent connection
  val KeepAlive: keepAlive: string -> string * string
  ///<summary>
  /// Specifies the date and time at which the accompanying body data was last modified
  val LastModified: dateTime: System.DateTime -> string * string
  ///<summary>
  /// Limit the number of times the message can be forwarded through proxies or gateways
  val MaxForwards: count: int -> string * string
  ///<summary>
  /// Initiates a request for cross-origin resource sharing (asks server for an 'Access-Control-Allow-Origin' response header)
  val Origin: origin: string -> string * string
  ///<summary>
  /// Implementation-specific headers that may have various effects anywhere along the request-response chain.
  val Pragma: pragma: string -> string * string
  ///<summary>
  /// Optional instructions to the server to control request processing. See RFC https://tools.ietf.org/html/rfc7240 for more details
  val Prefer: prefer: string -> string * string
  ///<summary>
  /// Authorization credentials for connecting to a proxy.
  val ProxyAuthorization: credentials: string -> string * string
  ///<summary>
  /// Request only part of an entity. Bytes are numbered from 0
  val Range: start: int64 * finish: int64 -> string * string
  ///<summary>
  /// This is the address of the previous web page from which a link to the currently requested page was followed. (The word "referrer" is misspelled in the RFC as well as in most implementations.)
  val Referer: referer: string -> string * string
  ///<summary>
  /// The transfer encodings the user agent is willing to accept: the same values as for the response header
  /// Transfer-Encoding can be used, plus the "trailers" value (related to the "chunked" transfer method) to
  /// notify the server it expects to receive additional headers (the trailers) after the last, zero-sized, chunk.
  val TE: te: string -> string * string
  ///<summary>
  /// The Trailer general field value indicates that the given set of header fields is present in the trailer of a message encoded with chunked transfer-coding
  val Trailer: trailer: string -> string * string
  ///<summary>
  /// The TransferEncoding header indicates the form of encoding used to safely transfer the entity to the user.  The valid directives are one of: chunked, compress, deflate, gzip, or identity.
  val TransferEncoding: directive: string -> string * string
  ///<summary>
  /// Microsoft extension to the HTTP specification used in conjunction with WebDAV functionality.
  val Translate: translate: string -> string * string
  ///<summary>
  /// Specifies additional communications protocols that the client supports.
  val Upgrade: upgrade: string -> string * string
  ///<summary>
  /// The user agent string of the user agent
  val UserAgent: userAgent: string -> string * string
  ///<summary>
  /// Informs the server of proxies through which the request was sent
  val Via: server: string -> string * string
  ///<summary>
  /// A general warning about possible problems with the entity body
  val Warning: message: string -> string * string
  ///<summary>
  /// Override HTTP method.
  val XHTTPMethodOverride: httpMethod: string -> string * string

```

### FSharp.Data.HttpResponseHeaders

```fsharp
namespace FSharp.Data
///<summary>
/// Headers that can be received in an HTTP response
module HttpResponseHeaders =
  ///<summary>
  /// What partial content range types this server supports
  [<Literal>]
  val AcceptRanges: string = "Accept-Ranges"
  ///<summary>
  /// Specifying which web sites can participate in cross-origin resource sharing
  [<Literal>]
  val AccessControlAllowOrigin: string = "Access-Control-Allow-Origin"
  ///<summary>
  /// The age the object has been in a proxy cache in seconds
  [<Literal>]
  val Age: string = "Age"
  ///<summary>
  /// Valid actions for a specified resource. To be used for a 405 Method not allowed
  [<Literal>]
  val Allow: string = "Allow"
  ///<summary>
  /// Tells all caching mechanisms from server to client whether they may cache this object. It is measured in seconds
  [<Literal>]
  val CacheControl: string = "Cache-Control"
  ///<summary>
  /// Options that are desired for the connection
  [<Literal>]
  val Connection: string = "Connection"
  ///<summary>
  /// An opportunity to raise a "File Download" dialogue box for a known MIME type with binary format or suggest a filename for dynamic content. Quotes are necessary with special characters.
  [<Literal>]
  val ContentDisposition: string = "Content-Disposition"
  ///<summary>
  /// The type of encoding used on the data. See HTTP compression.
  [<Literal>]
  val ContentEncoding: string = "Content-Encoding"
  ///<summary>
  /// The language the content is in
  [<Literal>]
  val ContentLanguage: string = "Content-Language"
  ///<summary>
  /// The length of the response body in octets (8-bit bytes)
  [<Literal>]
  val ContentLength: string = "Content-Length"
  ///<summary>
  /// An alternate location for the returned data
  [<Literal>]
  val ContentLocation: string = "Content-Location"
  ///<summary>
  /// A Base64-encoded binary MD5 sum of the content of the response
  [<Literal>]
  val ContentMD5: string = "Content-MD5"
  ///<summary>
  /// Where in a full body message this partial message belongs
  [<Literal>]
  val ContentRange: string = "Content-Range"
  ///<summary>
  /// The MIME type of this content
  [<Literal>]
  val ContentType: string = "Content-Type"
  ///<summary>
  /// The date and time that the message was sent (in "HTTP-date" format as defined by RFC 2616)
  [<Literal>]
  val Date: string = "Date"
  ///<summary>
  /// An identifier for a specific version of a resource, often a message digest
  [<Literal>]
  val ETag: string = "ETag"
  ///<summary>
  /// Gives the date/time after which the response is considered stale
  [<Literal>]
  val Expires: string = "Expires"
  ///<summary>
  /// The last modified date for the requested object
  [<Literal>]
  val LastModified: string = "Last-Modified"
  ///<summary>
  /// Used to express a typed relationship with another resource, where the relation type is defined by RFC 5988
  [<Literal>]
  val Link: string = "Link"
  ///<summary>
  /// Used in redirection, or when a new resource has been created.
  [<Literal>]
  val Location: string = "Location"
  ///<summary>
  /// This header is supposed to set P3P policy
  [<Literal>]
  val P3P: string = "P3P"
  ///<summary>
  /// Implementation-specific headers that may have various effects anywhere along the request-response chain.
  [<Literal>]
  val Pragma: string = "Pragma"
  ///<summary>
  /// Request authentication to access the proxy.
  [<Literal>]
  val ProxyAuthenticate: string = "Proxy-Authenticate"
  ///<summary>
  /// Used in redirection, or when a new resource has been created. This refresh redirects after 5 seconds.
  [<Literal>]
  val Refresh: string = "Refresh"
  ///<summary>
  /// If an entity is temporarily unavailable, this instructs the client to try again later. Value could be a specified period of time (in seconds) or a HTTP-date.[28]
  [<Literal>]
  val RetryAfter: string = "Retry-After"
  ///<summary>
  /// A name for the server
  [<Literal>]
  val Server: string = "Server"
  ///<summary>
  /// An HTTP cookie
  [<Literal>]
  val SetCookie: string = "Set-Cookie"
  ///<summary>
  /// The HTTP status of the response
  [<Literal>]
  val Status: string = "Status"
  ///<summary>
  /// A HSTS Policy informing the HTTP client how long to cache the HTTPS only policy and whether this applies to subdomains.
  [<Literal>]
  val StrictTransportSecurity: string = "Strict-Transport-Security"
  ///<summary>
  /// The Trailer general field value indicates that the given set of header fields is present in the trailer of a message encoded with chunked transfer-coding.
  [<Literal>]
  val Trailer: string = "Trailer"
  ///<summary>
  /// The form of encoding used to safely transfer the entity to the user. Currently defined methods are: chunked, compress, deflate, gzip, identity.
  [<Literal>]
  val TransferEncoding: string = "Transfer-Encoding"
  ///<summary>
  /// Tells downstream proxies how to match future request headers to decide whether the cached response can be used rather than requesting a fresh one from the origin server.
  [<Literal>]
  val Vary: string = "Vary"
  ///<summary>
  /// Informs the client of proxies through which the response was sent.
  [<Literal>]
  val Via: string = "Via"
  ///<summary>
  /// Indicates the authentication scheme that should be used to access the requested entity.
  [<Literal>]
  val WWWAuthenticate: string = "WWW-Authenticate"
  ///<summary>
  /// A general warning about possible problems with the entity body.
  [<Literal>]
  val Warning: string = "Warning"

```

### FSharp.Data.HttpStatusCodes

```fsharp
namespace FSharp.Data
///<summary>
/// Status codes that can be received in an HTTP response
module HttpStatusCodes =
  ///<summary>
  /// The request has been accepted for processing, but the processing has not been completed.
  [<Literal>]
  val Accepted: int = 202
  ///<summary>
  /// The members of a DAV binding have already been enumerated in a preceding part of the (multistatus) response, and are not being included again.
  [<Literal>]
  val AlreadyReported: int = 208
  ///<summary>
  /// The server was acting as a gateway or proxy and received an invalid response from the upstream server.
  [<Literal>]
  val BadGateway: int = 502
  ///<summary>
  /// The server cannot or will not process the request due to an apparent client error.
  [<Literal>]
  val BadRequest: int = 400
  ///<summary>
  /// Indicates that the request could not be processed because of conflict in the request, such as an edit conflict between multiple simultaneous updates.
  [<Literal>]
  val Conflict: int = 409
  ///<summary>
  /// The server has received the request headers and the client should proceed to send the request body.
  [<Literal>]
  val Continue: int = 100
  ///<summary>
  /// The request has been fulfilled, resulting in the creation of a new resource.
  [<Literal>]
  val Created: int = 201
  ///<summary>
  /// Used to return some response headers before final HTTP message.
  [<Literal>]
  val EarlyHints: int = 103
  ///<summary>
  /// The server cannot meet the requirements of the Expect request-header field.
  [<Literal>]
  val ExpectationFailed: int = 417
  ///<summary>
  /// The request failed because it depended on another request and that request failed (e.g., a PROPPATCH).
  [<Literal>]
  val FailedDependency: int = 424
  ///<summary>
  /// The request was valid, but the server is refusing action. The user might not have the necessary permissions for a resource, or may need an account of some sort.
  [<Literal>]
  val Forbidden: int = 403
  ///<summary>
  /// Tells the client to look at (browse to) another url. 302 has been superseded by 303 and 307.
  [<Literal>]
  val Found: int = 302
  ///<summary>
  /// The server was acting as a gateway or proxy and did not receive a timely response from the upstream server.
  [<Literal>]
  val GatewayTimeout: int = 504
  ///<summary>
  /// Indicates that the resource requested is no longer available and will not be available again.
  [<Literal>]
  val Gone: int = 410
  ///<summary>
  /// The server does not support the HTTP protocol version used in the request.
  [<Literal>]
  val HTTPVersionNotSupported: int = 505
  ///<summary>
  /// The server has fulfilled a request for the resource, and the response is a representation of the result of one or more instance-manipulations applied to the current instance.
  [<Literal>]
  val IMUsed: int = 226
  ///<summary>
  /// The server is unable to store the representation needed to complete the request.
  [<Literal>]
  val InsufficientStorage: int = 507
  ///<summary>
  /// A generic error message, given when an unexpected condition was encountered and no more specific message is suitable.
  [<Literal>]
  val InternalServerError: int = 500
  ///<summary>
  /// The request did not specify the length of its content, which is required by the requested resource.
  [<Literal>]
  val LengthRequired: int = 411
  ///<summary>
  /// The resource that is being accessed is locked.
  [<Literal>]
  val Locked: int = 423
  ///<summary>
  /// The server detected an infinite loop while processing the request.
  [<Literal>]
  val LoopDetected: int = 508
  ///<summary>
  /// A request method is not supported for the requested resource.
  [<Literal>]
  val MethodNotAllowed: int = 405
  ///<summary>
  /// The request was directed at a server that is not able to produce a response.
  [<Literal>]
  val MisdirectedRequest: int = 421
  ///<summary>
  /// This and all future requests should be directed to the given URI.
  [<Literal>]
  val MovedPermanently: int = 301
  ///<summary>
  /// The message body that follows is by default an XML message and can contain a number of separate response codes, depending on how many sub-requests were made.
  [<Literal>]
  val MultiStatus: int = 207
  ///<summary>
  /// Indicates multiple options for the resource from which the client may choose (via agent-driven content negotiation).
  [<Literal>]
  val MultipleChoices: int = 300
  ///<summary>
  /// The client needs to authenticate to gain network access.
  [<Literal>]
  val NetworkAuthenticationRequired: int = 511
  ///<summary>
  /// The server successfully processed the request and is not returning any content.
  [<Literal>]
  val NoContent: int = 204
  ///<summary>
  /// The server is a transforming proxy (e.g. a Web accelerator) that received a 200 OK from its origin, but is returning a modified version of the origin's response.
  [<Literal>]
  val NonAuthoritativeInformation: int = 203
  ///<summary>
  /// The requested resource is capable of generating only content not acceptable according to the Accept headers sent in the request.
  [<Literal>]
  val NotAcceptable: int = 406
  ///<summary>
  /// Further extensions to the request are required for the server to fulfil it.
  [<Literal>]
  val NotExtended: int = 510
  ///<summary>
  /// The requested resource could not be found but may be available in the future. Subsequent requests by the client are permissible.
  [<Literal>]
  val NotFound: int = 404
  ///<summary>
  /// The server either does not recognize the request method, or it lacks the ability to fulfil the request.
  [<Literal>]
  val NotImplemented: int = 501
  ///<summary>
  /// Indicates that the resource has not been modified since the version specified by the request headers If-Modified-Since or If-None-Match.
  [<Literal>]
  val NotModified: int = 304
  ///<summary>
  /// Standard response for successful HTTP requests.
  [<Literal>]
  val OK: int = 200
  ///<summary>
  /// The server is delivering only part of the resource (byte serving) due to a range header sent by the client.
  [<Literal>]
  val PartialContent: int = 206
  ///<summary>
  /// The request is larger than the server is willing or able to process.
  [<Literal>]
  val PayloadTooLarge: int = 413
  ///<summary>
  /// Reserved for future use.
  [<Literal>]
  val PaymentRequired: int = 402
  ///<summary>
  /// The request and all future requests should be repeated using another URI.
  [<Literal>]
  val PermanentRedirect: int = 308
  ///<summary>
  /// The server does not meet one of the preconditions that the requester put on the request.
  [<Literal>]
  val PreconditionFailed: int = 412
  ///<summary>
  /// The origin server requires the request to be conditional.
  [<Literal>]
  val PreconditionRequired: int = 428
  ///<summary>
  /// This code indicates that the server has received and is processing the request, but no response is available yet.
  [<Literal>]
  val Processing: int = 102
  ///<summary>
  /// The client must first authenticate itself with the proxy.
  [<Literal>]
  val ProxyAuthenticationRequired: int = 407
  ///<summary>
  /// The client has asked for a portion of the file (byte serving), but the server cannot supply that portion.
  [<Literal>]
  val RangeNotSatisfiable: int = 416
  ///<summary>
  /// The server is unwilling to process the request because either an individual header field, or all the header fields collectively, are too large.
  [<Literal>]
  val RequestHeaderFieldsTooLarge: int = 431
  ///<summary>
  /// The server timed out waiting for the request.
  [<Literal>]
  val RequestTimeout: int = 408
  ///<summary>
  /// The server successfully processed the request, but is not returning any content.
  [<Literal>]
  val ResetContent: int = 205
  ///<summary>
  /// The response to the request can be found under another URI using the GET method.
  [<Literal>]
  val SeeOther: int = 303
  ///<summary>
  /// The server is currently unavailable (because it is overloaded or down for maintenance).
  [<Literal>]
  val ServiceUnavailable: int = 503
  ///<summary>
  /// No longer used. Originally meant "Subsequent requests should use the specified proxy."
  [<Literal>]
  val SwitchProxy: int = 306
  ///<summary>
  /// The requester has asked the server to switch protocols and the server has agreed to do so.
  [<Literal>]
  val SwitchingProtocols: int = 101
  ///<summary>
  /// In this case, the request should be repeated with another URI; however, future requests should still use the original URI.
  [<Literal>]
  val TemporaryRedirect: int = 307
  ///<summary>
  /// The user has sent too many requests in a given amount of time.
  [<Literal>]
  val TooManyRequests: int = 429
  ///<summary>
  /// The URI provided was too long for the server to process.
  [<Literal>]
  val URITooLong: int = 414
  ///<summary>
  /// Similar to 403 Forbidden, but specifically for use when authentication is required and has failed or has not yet been provided.
  [<Literal>]
  val Unauthorized: int = 401
  ///<summary>
  /// A server operator has received a legal demand to deny access to a resource or to a set of resources that includes the requested resource.
  [<Literal>]
  val UnavailableForLegalReasons: int = 451
  ///<summary>
  /// The request was well-formed but was unable to be followed due to semantic errors.
  [<Literal>]
  val UnprocessableEntity: int = 422
  ///<summary>
  /// The request entity has a media type which the server or resource does not support.
  [<Literal>]
  val UnsupportedMediaType: int = 415
  ///<summary>
  /// The client should switch to a different protocol such as TLS/1.0, given in the Upgrade header field.
  [<Literal>]
  val UpgradeRequired: int = 426
  ///<summary>
  /// The requested resource is available only through a proxy, the address for which is provided in the response.
  [<Literal>]
  val UseProxy: int = 305
  ///<summary>
  /// Transparent content negotiation for the request results in a circular reference.
  [<Literal>]
  val VariantAlsoNegotiates: int = 506

```

### FSharp.Data.MultipartItem

```fsharp
namespace FSharp.Data
type MultipartItem = | MultipartItem of formField: string * filename: string * content: System.IO.Stream

```

### FSharp.Data.MultipartFileItem

```fsharp
namespace FSharp.Data
type MultipartFileItem = | MultipartFileItem of formField: string * filename: string option * contentType: string option * content: System.IO.Stream

```

### FSharp.Data.MultipartFormDataItem

```fsharp
namespace FSharp.Data
type MultipartFormDataItem =
  | FileValue of MultipartFileItem
  | FormValue of string * string

```

### FSharp.Data.HttpRequestBody

```fsharp
namespace FSharp.Data
///<summary>
/// The body to send in an HTTP request
type HttpRequestBody =
  | TextRequest of string
  | BinaryUpload of byte array
  | FormValues of (string * string) seq
  ///<summary>
  /// A sequence of formParamName * fileName * fileContent groups
  | Multipart of boundary: string * parts: MultipartItem seq
  ///<summary>
  /// A sequence of formParamName * fileName * fileContent groups
  | MultipartFormData of boundary: string * parts: MultipartFormDataItem seq

```

### FSharp.Data.HttpResponseBody

```fsharp
namespace FSharp.Data
///<summary>
/// The response body returned by an HTTP request
type HttpResponseBody =
  | Text of string
  | Binary of byte array

```

### FSharp.Data.HttpResponse

```fsharp
namespace FSharp.Data
///<summary>
/// The response returned by an HTTP request
type HttpResponse =
  {
    Body: HttpResponseBody
    StatusCode: int
    ResponseUrl: string
    ///<summary>
    /// If the same header is present multiple times, the values will be concatenated with comma as the separator
    Headers: Map<string,string>
    Cookies: Map<string,string>
  }

```

### FSharp.Data.HttpResponseWithStream

```fsharp
namespace FSharp.Data
///<summary>
/// The response returned by an HTTP request with direct access to the response stream
type HttpResponseWithStream =
  {
    ResponseStream: System.IO.Stream
    StatusCode: int
    ResponseUrl: string
    ///<summary>
    /// If the same header is present multiple times, the values will be concatenated with comma as the separator
    Headers: Map<string,string>
    Cookies: Map<string,string>
  }

```

### FSharp.Data.HttpContentTypes

```fsharp
namespace FSharp.Data
///<summary>
/// Constants for common HTTP content types
module HttpContentTypes =
  ///<summary>
  /// */*
  [<Literal>]
  val Any: string = "*/*"
  ///<summary>
  /// application/atom+xml
  [<Literal>]
  val Atom: string = "application/atom+xml"
  ///<summary>
  /// application/octet-stream
  [<Literal>]
  val Binary: string = "application/octet-stream"
  ///<summary>
  /// text/csv
  [<Literal>]
  val Csv: string = "text/csv"
  ///<summary>
  /// application/x-www-form-urlencoded
  [<Literal>]
  val FormValues: string = "application/x-www-form-urlencoded"
  ///<summary>
  /// application/octet-stream
  [<Literal>]
  val GZip: string = "application/gzip"
  ///<summary>
  /// text/html
  [<Literal>]
  val Html: string = "text/html"
  ///<summary>
  /// application/javascript
  [<Literal>]
  val JavaScript: string = "application/javascript"
  ///<summary>
  /// application/json
  [<Literal>]
  val Json: string = "application/json"
  ///<summary>
  /// application/json-rpc
  [<Literal>]
  val JsonRpc: string = "application/json-rpc"
  ///<summary>
  /// multipart/form-data
  val Multipart: boundary: string -> string
  ///<summary>
  /// application/rdf+xml
  [<Literal>]
  val Rdf: string = "application/rdf+xml"
  ///<summary>
  /// application/rss+xml
  [<Literal>]
  val Rss: string = "application/rss+xml"
  ///<summary>
  /// application/soap+xml
  [<Literal>]
  val Soap: string = "application/soap+xml"
  ///<summary>
  /// plain/text
  [<Literal>]
  val Text: string = "text/plain"
  ///<summary>
  /// application/xhtml+xml
  [<Literal>]
  val XHtml: string = "application/xhtml+xml"
  ///<summary>
  /// application/xml
  [<Literal>]
  val Xml: string = "application/xml"
  ///<summary>
  /// application/octet-stream
  [<Literal>]
  val Zip: string = "application/zip"

```

### FSharp.Data.MimeTypes

```fsharp
namespace FSharp.Data
module MimeTypes =
  val tryFind: ext: string -> string option

```

### FSharp.Data.HttpEncodings

```fsharp
namespace FSharp.Data
///<summary>
/// Constants for common HTTP encodings
module HttpEncodings =
  ///<summary>
  /// ISO-8859-1
  val PostDefaultEncoding: System.Text.Encoding
  ///<summary>
  /// ISO-8859-1
  val ResponseDefaultEncoding: System.Text.Encoding
```

### FSharp.Data.Http

```fsharp
namespace FSharp.Data
///<summary>
/// Utilities for working with network via HTTP. Includes methods for downloading
/// resources with specified headers, query parameters and HTTP body
[<AbstractClass>]
type Http =
  ///<summary>
  /// Appends the query parameters to the url, taking care of proper escaping
  static member AppendQueryToUrl: url: string * query: (string * string) list -> string
  ///<summary>
  /// Download an HTTP web resource from the specified URL asynchronously
  /// (allows specifying query string parameters and HTTP headers including
  /// headers that have to be handled specially - such as Accept, Content-Type &amp; Referer)
  /// The body for POST request can be specified either as text or as a list of parameters
  /// that will be encoded, and the method will automatically be set if not specified
  static member AsyncRequest: url: string * [<System.Runtime.InteropServices.Optional>] ?query: (string * string) list * [<System.Runtime.InteropServices.Optional>] ?headers: (string * string) seq * [<System.Runtime.InteropServices.Optional>] ?httpMethod: string * [<System.Runtime.InteropServices.Optional>] ?body: HttpRequestBody * [<System.Runtime.InteropServices.Optional>] ?cookies: (string * string) seq * [<System.Runtime.InteropServices.Optional>] ?cookieContainer: System.Net.CookieContainer * [<System.Runtime.InteropServices.Optional>] ?silentHttpErrors: bool * [<System.Runtime.InteropServices.Optional>] ?silentCookieErrors: bool * [<System.Runtime.InteropServices.Optional>] ?responseEncodingOverride: string * [<System.Runtime.InteropServices.Optional>] ?customizeHttpRequest: (System.Net.HttpWebRequest -> System.Net.HttpWebRequest) * [<System.Runtime.InteropServices.Optional>] ?timeout: int -> Async<HttpResponse>
  ///<summary>
  /// Download an HTTP web resource from the specified URL asynchronously
  /// (allows specifying query string parameters and HTTP headers including
  /// headers that have to be handled specially - such as Accept, Content-Type &amp; Referer)
  /// The body for POST request can be specified either as text or as a list of parameters
  /// that will be encoded, and the method will automatically be set if not specified
  static member AsyncRequestStream: url: string * [<System.Runtime.InteropServices.Optional>] ?query: (string * string) list * [<System.Runtime.InteropServices.Optional>] ?headers: (string * string) seq * [<System.Runtime.InteropServices.Optional>] ?httpMethod: string * [<System.Runtime.InteropServices.Optional>] ?body: HttpRequestBody * [<System.Runtime.InteropServices.Optional>] ?cookies: (string * string) seq * [<System.Runtime.InteropServices.Optional>] ?cookieContainer: System.Net.CookieContainer * [<System.Runtime.InteropServices.Optional>] ?silentHttpErrors: bool * [<System.Runtime.InteropServices.Optional>] ?silentCookieErrors: bool * [<System.Runtime.InteropServices.Optional>] ?customizeHttpRequest: (System.Net.HttpWebRequest -> System.Net.HttpWebRequest) * [<System.Runtime.InteropServices.Optional>] ?timeout: int -> Async<HttpResponseWithStream>
  ///<summary>
  /// Download an HTTP web resource from the specified URL asynchronously
  /// (allows specifying query string parameters and HTTP headers including
  /// headers that have to be handled specially - such as Accept, Content-Type &amp; Referer)
  /// The body for POST request can be specified either as text or as a list of parameters
  /// that will be encoded, and the method will automatically be set if not specified
  static member AsyncRequestString: url: string * [<System.Runtime.InteropServices.Optional>] ?query: (string * string) list * [<System.Runtime.InteropServices.Optional>] ?headers: (string * string) seq * [<System.Runtime.InteropServices.Optional>] ?httpMethod: string * [<System.Runtime.InteropServices.Optional>] ?body: HttpRequestBody * [<System.Runtime.InteropServices.Optional>] ?cookies: (string * string) seq * [<System.Runtime.InteropServices.Optional>] ?cookieContainer: System.Net.CookieContainer * [<System.Runtime.InteropServices.Optional>] ?silentHttpErrors: bool * [<System.Runtime.InteropServices.Optional>] ?silentCookieErrors: bool * [<System.Runtime.InteropServices.Optional>] ?responseEncodingOverride: string * [<System.Runtime.InteropServices.Optional>] ?customizeHttpRequest: (System.Net.HttpWebRequest -> System.Net.HttpWebRequest) * [<System.Runtime.InteropServices.Optional>] ?timeout: int -> Async<string>
  ///<summary>
  /// Parses an RFC 5988 Link header value (e.g. from a GitHub or other paginated API response)
  /// and returns a map from relation type to URL.
  ///
  /// For example, given the header value:
  ///   &amp;lt;https://api.github.com/repos/.../releases?page=2&amp;gt;; rel="next", &amp;lt;...&amp;gt;; rel="last"
  /// this returns: Map [ "next", "https://..."; "last", "https://..." ]
  static member ParseLinkHeader: linkHeader: string -> Map<string,string>
  ///<summary>
  /// Download an HTTP web resource from the specified URL synchronously
  /// (allows specifying query string parameters and HTTP headers including
  /// headers that have to be handled specially - such as Accept, Content-Type &amp; Referer)
  /// The body for POST request can be specified either as text or as a list of parameters
  /// that will be encoded, and the method will automatically be set if not specified
  static member Request: url: string * [<System.Runtime.InteropServices.Optional>] ?query: (string * string) list * [<System.Runtime.InteropServices.Optional>] ?headers: (string * string) seq * [<System.Runtime.InteropServices.Optional>] ?httpMethod: string * [<System.Runtime.InteropServices.Optional>] ?body: HttpRequestBody * [<System.Runtime.InteropServices.Optional>] ?cookies: (string * string) seq * [<System.Runtime.InteropServices.Optional>] ?cookieContainer: System.Net.CookieContainer * [<System.Runtime.InteropServices.Optional>] ?silentHttpErrors: bool * [<System.Runtime.InteropServices.Optional>] ?silentCookieErrors: bool * [<System.Runtime.InteropServices.Optional>] ?responseEncodingOverride: string * [<System.Runtime.InteropServices.Optional>] ?customizeHttpRequest: (System.Net.HttpWebRequest -> System.Net.HttpWebRequest) * [<System.Runtime.InteropServices.Optional>] ?timeout: int -> HttpResponse
  ///<summary>
  /// Download an HTTP web resource from the specified URL synchronously
  /// (allows specifying query string parameters and HTTP headers including
  /// headers that have to be handled specially - such as Accept, Content-Type &amp; Referer)
  /// The body for POST request can be specified either as text or as a list of parameters
  /// that will be encoded, and the method will automatically be set if not specified
  static member RequestStream: url: string * [<System.Runtime.InteropServices.Optional>] ?query: (string * string) list * [<System.Runtime.InteropServices.Optional>] ?headers: (string * string) seq * [<System.Runtime.InteropServices.Optional>] ?httpMethod: string * [<System.Runtime.InteropServices.Optional>] ?body: HttpRequestBody * [<System.Runtime.InteropServices.Optional>] ?cookies: (string * string) seq * [<System.Runtime.InteropServices.Optional>] ?cookieContainer: System.Net.CookieContainer * [<System.Runtime.InteropServices.Optional>] ?silentHttpErrors: bool * [<System.Runtime.InteropServices.Optional>] ?silentCookieErrors: bool * [<System.Runtime.InteropServices.Optional>] ?customizeHttpRequest: (System.Net.HttpWebRequest -> System.Net.HttpWebRequest) * [<System.Runtime.InteropServices.Optional>] ?timeout: int -> HttpResponseWithStream
  ///<summary>
  /// Download an HTTP web resource from the specified URL synchronously
  /// (allows specifying query string parameters and HTTP headers including
  /// headers that have to be handled specially - such as Accept, Content-Type &amp; Referer)
  /// The body for POST request can be specified either as text or as a list of parameters
  /// that will be encoded, and the method will automatically be set if not specified
  static member RequestString: url: string * [<System.Runtime.InteropServices.Optional>] ?query: (string * string) list * [<System.Runtime.InteropServices.Optional>] ?headers: (string * string) seq * [<System.Runtime.InteropServices.Optional>] ?httpMethod: string * [<System.Runtime.InteropServices.Optional>] ?body: HttpRequestBody * [<System.Runtime.InteropServices.Optional>] ?cookies: (string * string) seq * [<System.Runtime.InteropServices.Optional>] ?cookieContainer: System.Net.CookieContainer * [<System.Runtime.InteropServices.Optional>] ?silentHttpErrors: bool * [<System.Runtime.InteropServices.Optional>] ?silentCookieErrors: bool * [<System.Runtime.InteropServices.Optional>] ?responseEncodingOverride: string * [<System.Runtime.InteropServices.Optional>] ?customizeHttpRequest: (System.Net.HttpWebRequest -> System.Net.HttpWebRequest) * [<System.Runtime.InteropServices.Optional>] ?timeout: int -> string

```

### FSharp.Data.TextConversions

```fsharp
namespace FSharp.Data
///<summary>
/// Conversions from string to string/int/int64/decimal/float/boolean/datetime/timespan/guid options
type TextConversions =
  /// Attempts to parse the string as a boolean. Accepts "true", "false", "yes", "no", "1", "0" (case-insensitive).
  /// text: The string to parse.
  static member AsBoolean: text: string -> bool option
  ///<summary>Attempts to parse the string as a DateOnly using the given culture.
  /// Strings that also parse as a DateTime with a non-zero time component are rejected.
  /// cultureInfo: The culture to use for parsing.
  /// text: The string to parse.
  static member AsDateOnly: cultureInfo: System.Globalization.CultureInfo -> text: string -> System.DateOnly option
  /// Attempts to parse the string as a DateTime using ISO 8601 format or MSFT JSON date format.
  /// cultureInfo: The culture to use for parsing.
  /// text: The string to parse. Accepts e.g. `2013-01-28T00:37Z` or `/Date(1234567890)/`.
  static member AsDateTime: cultureInfo: System.IFormatProvider -> text: string -> System.DateTime option
  /// Attempts to parse the string as a DateTimeOffset using ISO 8601 format or MSFT JSON date with offset.
  /// cultureInfo: The culture to use for parsing.
  /// text: The string to parse. The timezone offset must be present.
  static member AsDateTimeOffset: cultureInfo: System.IFormatProvider -> text: string -> System.DateTimeOffset option
  /// Attempts to parse the string as a decimal using the given culture.
  /// cultureInfo: The culture to use for parsing.
  /// text: The string to parse. Currency and percentage adorners are removed before parsing.
  static member AsDecimal: cultureInfo: System.IFormatProvider -> text: string -> decimal option
  /// Attempts to parse the string as a float using the given culture.
  /// missingValues: Values to treat as missing. If matched, returns None or Some NaN depending on `useNoneForMissingValues`.
  /// useNoneForMissingValues: If true, missing values and NaN are returned as None; otherwise Some Double.NaN is used.
  /// cultureInfo: The culture to use for parsing.
  /// text: The string to parse.
  static member AsFloat: missingValues: string array -> useNoneForMissingValues: bool -> cultureInfo: System.IFormatProvider -> text: string -> float option
  /// Attempts to parse the string as a Guid.
  /// text: The string to parse. Leading and trailing whitespace is trimmed before parsing.
  static member AsGuid: text: string -> System.Guid option
  /// Attempts to parse the string as an integer using the given culture.
  /// cultureInfo: The culture to use for parsing.
  /// text: The string to parse. Currency and percentage adorners are removed before parsing.
  static member AsInteger: cultureInfo: System.IFormatProvider -> text: string -> int option
  /// Attempts to parse the string as a 64-bit integer using the given culture.
  /// cultureInfo: The culture to use for parsing.
  /// text: The string to parse. Currency and percentage adorners are removed before parsing.
  static member AsInteger64: cultureInfo: System.IFormatProvider -> text: string -> int64 option
  ///<summary>
  /// Turns empty or null string value into None, otherwise returns Some
  static member AsString: str: string -> string option
  ///<summary>Attempts to parse the string as a TimeOnly using the given culture.
  /// Strings that also parse as a DateTime with a specific non-today date are rejected.
  /// cultureInfo: The culture to use for parsing.
  /// text: The string to parse.
  static member AsTimeOnly: cultureInfo: System.Globalization.CultureInfo -> text: string -> System.TimeOnly option
  /// Attempts to parse the string as a TimeSpan using the given culture.
  /// cultureInfo: The culture to use for parsing.
  /// text: The string to parse.
  static member AsTimeSpan: cultureInfo: System.Globalization.CultureInfo -> text: string -> System.TimeSpan option
  ///<summary>
  /// `¤` `$` `¢` `£` `¥` `₱` `﷼` `₤` `₭` `₦` `₨` `₩` `₮` `€` `฿` `₡` `៛` `؋` `₴` `₪` `₫` `₹` `ƒ`
  static member DefaultCurrencyAdorners: Set<char>
  ///<summary>
  /// `NaN` `NA` `N/A` `#N/A` `:` `-` `TBA` `TBD`
  static member DefaultMissingValues: string array
  ///<summary>
  /// `%` `‰` `‱`
  static member DefaultNonCurrencyAdorners: Set<char>
```

### FSharp.Data.InferenceMode

```fsharp
namespace FSharp.Data
///<summary>
/// This is the public inference mode enum used when initializing a type provider,
/// with backward compatibility.
[<Struct>]
type InferenceMode =
  | BackwardCompatible = 0
  | NoInference = 1
  | ValuesOnly = 2
  | ValuesAndInlineSchemasHints = 3
  | ValuesAndInlineSchemasOverrides = 4

```
