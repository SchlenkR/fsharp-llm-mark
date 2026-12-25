open Given

let same case part expected found =
    if expected <> found then
        failwith $"{case}: {part} should be %A{expected}, but got %A{found}"

let sameService case (expected: Service) (found: Service) =
    same case "the service name" expected.Name found.Name
    same case $"the image of {expected.Name}" expected.Image found.Image
    same case $"the ports of {expected.Name}" expected.Ports found.Ports
    same case $"the environment of {expected.Name}" expected.Environment found.Environment

let sameDeployment case (expected: Deployment) (found: Deployment) =
    same case "the deployment name" expected.Name found.Name
    same case "the region" expected.Region found.Region
    same case "the list of services" (expected.Services |> List.map _.Name) (found.Services |> List.map _.Name)
    List.iter2 (sameService case) expected.Services found.Services

let built name image ports variables : Service =
    { Name = name; Image = image; Ports = ports; Environment = Map variables }

let mail = built "mail" "shared/mail:4" [80] ["LOG", "info"]
let metrics = built "metrics" "metrics" [9090] []
let logs = built "logs" "logs" [3100] []

sameDeployment
    "shop with two workers"
    { Name = "shop"
      Region = "us"
      Services = [
          mail
          metrics
          logs
          built "api" "shop/api:2" [80] ["LOG", "info"]
          built "worker-1" "worker-1" [] ["ROLE", "first"]
          built "worker-2" "worker-2" [9002] []
      ] }
    (Contract.shop false 2)

sameDeployment
    "shop in debug mode"
    { Name = "shop"
      Region = "test"
      Services = [
          mail
          metrics
          logs
          built "api" "shop/api:2" [80; 9229] ["LOG", "debug"]
          built "console" "console" [] ["COLOR", "on"]
      ] }
    (Contract.shop true 0)

// The LLM does not see the checks from here on.

let api = service "api"

sameService
    "stored service, first block"
    (built "api" "api" [443; 80; 80] ["LOG", "info"])
    (api { port 443; port 80; env "LOG" "info"; port 80 })

sameService
    "stored service, second block with two images"
    (built "api" "api:2" [] [])
    (api { image "api:1"; image "api:2" })

let edge = deployment "edge"

sameDeployment
    "stored deployment, first block with the same service twice"
    { Name = "edge"; Region = "asia"; Services = [logs; mail; logs] }
    (edge { region "us"; logs; mail; region "asia"; logs })

sameDeployment
    "stored deployment, second block without a region"
    { Name = "edge"; Region = "eu"; Services = [metrics] }
    (edge { metrics })

sameService "image set back to the service name" (built "api" "api" [] []) (api { image "api:1"; image "api" })

sameDeployment
    "region set back to eu"
    { Name = "edge"; Region = "eu"; Services = [] }
    (edge { region "us"; region "eu" })

sameService
    "stored service, one block inside of another"
    (built "api" "api" [1; 3] [])
    (api {
        port 1
        let replica = api { port 2 }

        for number in replica.Ports do
            port (number + 1)
    })

let disabled = List.isEmpty [mail]

sameService "service whose only condition is false" (built "api" "api" [] []) (api { if disabled then port 80 })

sameDeployment
    "deployment whose only condition is false"
    { Name = "edge"; Region = "eu"; Services = [] }
    (edge { if disabled then mail })

sameService
    "entries before and after yield!"
    (built "api" "shared:1" [1; 2; 3; 4] ["LOG", "info"; "MODE", "b"])
    (api {
        port 1
        env "LOG" "debug"
        image "own:1"
        env "MODE" "a"
        yield! [port 2; env "LOG" "info"; image "shared:1"; port 3]
        port 4
        env "MODE" "b"
    })

sameService
    "nested loops in a service"
    (built "web" "web:2" [8010; 8012; 8020; 8022] ["ZONE_1", "on"])
    (service "web" {
        for zone in [|1; 2|] do
            for offset in seq { 0..2 } do
                let number = 8000 + 10 * zone + offset

                if offset <> 1 then
                    port number

                    if zone = 1 then
                        env $"ZONE_{zone}" "on"

        image "web:2"
    })

sameDeployment
    "region, services and yield! inside of control flow"
    { Name = "global"
      Region = "asia"
      Services = [mail; built "a" "a" [1] []; metrics; logs; built "c" "c:1" [] []; mail] }
    (deployment "global" {
        region "us"
        mail

        for name in Set ["c"; "b"; "a"] do
            match name with
            | "a" -> service name { port 1 }
            | "b" ->
                region "asia"
                yield! [metrics; logs]
            | _ ->
                let version = $"{name}:1"

                if disabled then
                    region version
                else
                    service name { image version }

        mail
    })

samples 50 (fun random -> several random 6 (fun random -> random.Next(1, 4))) (fun ports ->
    let expected = built "api" "api" ports []
    sameService "a loop over ports" expected (api { for number in ports do port number })
    sameService "yield! with ports" expected (api { yield! List.map port ports }))
