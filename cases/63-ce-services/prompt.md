Write a small F# library for describing deployments in code. It consists of two computation expressions that can be nested. The value of a service "api" { ... } block is a Service, the value of a deployment "shop" { ... } block is a Deployment.

A service block contains image, port and env:

- image sets the image. If it appears several times, the last one counts. Without it, the image is the name of the service.
- port adds a port. Ports keep their order, duplicates included.
- env sets a variable, given its key and its value. If a key appears several times, the last value counts.
- yield! adds a list of image, port and env entries, in any mixture.

A deployment block contains region and services:

- region sets the region. If it appears several times, the last one counts. Without it, the region is "eu".
- A service is a nested service block or the name of a Service that was built elsewhere. Services keep their order, duplicates included.
- yield! adds a list of finished services.

This applies to both blocks:

- Every line works without yield.
- let, if with and without else, match, and for over any sequence work, nested in any way. All of the above can stand inside them, in any order.
- A block has at least one line, but it may add nothing, for example if a condition is false.
- service "api" and deployment "shop" can be stored and used for several blocks. No block sees anything of another one.
- An entry in the wrong block is a compile error: no image, port or env directly in a deployment, no region and no service in a service. The same is true for lists passed to yield!.

How the entries of a block are represented is up to you.

This file is compiled before yours. Open it and do not repeat its types:

```fsharp
module Given

type Service = {
    Name: string
    Image: string
    Ports: int list
    Environment: Map<string, string>
}

type Deployment = {
    Name: string
    Region: string
    Services: Service list
}
```
