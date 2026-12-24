FROM mcr.microsoft.com/dotnet/sdk:10.0.403@sha256:212fe4cb74627d5adf9817a4088906ae3edff1bd853bb27565d4b46731efe61e
ENV DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1 NUGET_PACKAGES=/packages
WORKDIR /bench
COPY . .
RUN dotnet restore checks/Checks.fsproj -p:NuGetAudit=false --locked-mode
ENV HOME=/tmp DOTNET_CLI_HOME=/tmp
USER app
ENTRYPOINT ["sh", "/bench/check.sh", "/bench", "/input"]
