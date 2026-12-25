module Contract

open Given
open Solution

let common = [ env "LOG" "info"; port 80 ]

let mail: Service =
    service "mail" {
        image "shared/mail:4"
        yield! common
    }

let monitoring: Service list = [
    service "metrics" { port 9090 }
    service "logs" { port 3100 }
]

let shop (debug: bool) (workers: int) : Deployment =
    deployment "shop" {
        mail
        yield! monitoring

        service "api" {
            yield! common
            image "shop/api:2"

            if debug then
                env "LOG" "debug"
                port 9229
        }

        for number in 1..workers do
            let name = $"worker-{number}"

            service name {
                match number with
                | 1 -> env "ROLE" "first"
                | _ -> port (9000 + number)
            }

        if debug then
            region "test"
            service "console" { env "COLOR" "on" }
        else
            region "us"
    }
