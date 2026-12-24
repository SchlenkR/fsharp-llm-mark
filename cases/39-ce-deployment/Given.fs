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
