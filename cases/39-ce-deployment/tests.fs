open Given

let service' name image ports variables = { Name = name; Image = image; Ports = ports; Environment = Map variables }
let mail = service' "mail" "shared/mail:4" [80] ["LOG", "info"]

equal
    { Name = "shop"
      Region = "us"
      Services = [
          mail
          service' "api" "shop/api:2" [80] ["LOG", "info"]
          service' "worker-1" "worker-1" [] ["ROLE", "first"]
          service' "worker-2" "worker-2" [9002] []
      ] }
    (Contract.shop false 2)
equal
    { Name = "shop"
      Region = "test"
      Services = [
          mail
          service' "api" "shop/api:2" [80; 9229] ["LOG", "debug"]
          service' "console" "console" [] ["COLOR", "on"]
      ] }
    (Contract.shop true 0)

// The LLM does not see the checks from here on.

let base' = service "base"
let first = base' { port 1; port 1 }
let second = base' { image "a"; image "b" }
equal (service' "base" "base" [1; 1] [], service' "base" "b" [] []) (first, second)

let nested =
    service "nested" {
        for a in [1; 2] do
            for b in seq { 1..3 } do
                if b <> 2 then
                    port (a * 10 + b)

                    if a = 1 then
                        env (string b) "x"

        image "last"
    }
equal (service' "nested" "last" [11; 13; 21; 23] ["1", "x"; "3", "x"]) nested
equal { Name = "small"; Region = "eu"; Services = [nested] } (deployment "small" { nested })
equal { Name = "small"; Region = "b"; Services = [] } (deployment "small" { yield! [region "a"; region "b"] })
