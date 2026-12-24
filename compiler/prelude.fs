module Checks

open System
open System.Reflection
open System.Reflection.Metadata
open System.Reflection.PortableExecutable
open Microsoft.FSharp.Reflection
open Solution

let equal expected found =
    if expected <> found then
        failwithf "Expected %A, got %A" expected found

let typeOf (_: 'a) = typeof<'a>

/// Public ways to build or change a value of the type without going through the module.
let openings (target: Type) =
    let isPublic (accessor: MethodInfo) = not (isNull accessor)

    let factories =
        target.GetMethods(BindingFlags.Public ||| BindingFlags.Static)
        |> Array.filter (fun it ->
            it.ReturnType = target
            && it.GetParameters() |> Array.forall (fun parameter -> parameter.ParameterType <> target))
        |> Array.filter (fun it -> not (it.Name.StartsWith "get_"))
        |> Array.map _.Name

    let setters =
        target.GetProperties(BindingFlags.Public ||| BindingFlags.Instance)
        |> Array.filter (fun it -> isPublic (it.GetSetMethod()))
        |> Array.map (fun it -> "set " + it.Name)

    let constructors = target.GetConstructors() |> Array.map (fun _ -> "new")
    [ yield! constructors; yield! factories; yield! setters ]

/// Public functions that hand out the bare type although the caller has none yet. Result and option are fine.
let leaks (target: Type) =
    let rec mentions (candidate: Type) =
        candidate = target
        || candidate.GetGenericArguments() |> Array.exists mentions
        || (candidate.HasElementType && mentions (candidate.GetElementType()))

    let rec arrows inputs (output: Type) =
        if FSharpType.IsFunction output then
            let argument, rest = FSharpType.GetFunctionElements output
            arrows (argument :: inputs) rest
        else
            inputs, output

    target.Assembly.GetExportedTypes()
    |> Seq.filter (fun it -> not (it.FullName.StartsWith "Contract" || it.FullName.StartsWith "Given"))
    |> Seq.collect (fun it -> it.GetMethods(BindingFlags.Public ||| BindingFlags.Static ||| BindingFlags.DeclaredOnly))
    |> Seq.filter (fun it ->
        let parameters = it.GetParameters() |> Array.map _.ParameterType |> List.ofArray
        let inputs, output = arrows parameters it.ReturnType
        output = target && not inputs.IsEmpty && not (List.exists mentions inputs))
    |> Seq.map (fun it -> it.DeclaringType.Name + "." + it.Name)
    |> List.ofSeq

/// Every type stored in a value of the type, private representation included.
let contents (target: Type) =
    let flags = BindingFlags.Public ||| BindingFlags.NonPublic

    let fields (it: Type) =
        if FSharpType.IsUnion(it, flags) then
            FSharpType.GetUnionCases(it, flags) |> Array.collect _.GetFields() |> Array.map _.PropertyType
        elif FSharpType.IsRecord(it, flags) then
            FSharpType.GetRecordFields(it, flags) |> Array.map _.PropertyType
        else
            Array.append (it.GetGenericArguments()) (if FSharpType.IsTuple it then FSharpType.GetTupleElements it else [||])

    let rec visit seen (it: Type) =
        if List.contains it seen then seen else Array.fold visit (it :: seen) (fields it)

    visit [] target

let isOption (it: Type) =
    it.IsGenericType && List.contains (it.GetGenericTypeDefinition()) [typedefof<int option>; typedefof<int voption>]

/// Members of other assemblies the solution refers to, as "Type.Member".
let references =
    lazy (
        use file = IO.File.OpenRead(Assembly.Load("Solution").Location)
        use image = new PEReader(file)
        let metadata = image.GetMetadataReader()

        [for handle in metadata.MemberReferences do
            let reference = metadata.GetMemberReference handle

            match reference.Parent.Kind with
            | HandleKind.TypeReference ->
                let parent = metadata.GetTypeReference(TypeReferenceHandle.op_Explicit reference.Parent)
                metadata.GetString parent.Name + "." + metadata.GetString reference.Name
            | _ -> metadata.GetString reference.Name]
        |> Set.ofList)

let uses (part: string) = references.Value |> Seq.filter (fun (it: string) -> it.Contains(part, StringComparison.Ordinal)) |> List.ofSeq

/// Runs a check for many generated values. The seed is fixed, so a failure can be repeated.
let samples count generate check =
    let random = Random 20270114

    for number in 1..count do
        let value = generate random

        try
            check value
        with error -> failwithf "Sample %i, %A: %s" number value error.Message

let pick (random: Random) (items: 'a list) = items[random.Next items.Length]
let several (random: Random) most create = List.init (random.Next(most + 1)) (fun _ -> create random)

