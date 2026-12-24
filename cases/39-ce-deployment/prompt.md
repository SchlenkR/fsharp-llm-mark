Write two computation expressions that describe what to deploy. They can be nested: deployment "shop" { ... } contains region and any number of service "api" { ... }, and a service contains image, port and env. The value of a deployment block is a Deployment, the value of a service block a Service.

- region sets the region. If it appears several times, the last one counts. Without it the region is "eu".
- image sets the image. If it appears several times, the last one counts. Without it the image is the name of the service.
- port adds a port, env a variable with a key and a value. Ports keep their order, duplicates included. If a key appears several times, the last value counts.
- Services keep the order in which they appear.
- Both blocks support if with and without else, match, for over any sequence, let, and any nesting of these. Everything above can stand inside of them, in any order.
- A service that has been built elsewhere can be placed in a deployment block by its name. The entries of a block can also be placed in another block with yield!: yield! takes a list of whatever region, image, port, env and service give back.
- A block has at least one entry. service "api" can be stored and used for several blocks. No block sees anything of another one.

Every line in a block works without yield. How the entries of the blocks are represented is up to you.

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
