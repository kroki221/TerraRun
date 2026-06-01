FROM mcr.microsoft.com/dotnet/sdk:9.0 AS build
WORKDIR /src

COPY TerraRun.Api/TerraRun.Api.csproj TerraRun.Api/
RUN dotnet restore TerraRun.Api/TerraRun.Api.csproj

COPY . .
RUN dotnet publish TerraRun.Api/TerraRun.Api.csproj -c Release -o /app/publish

FROM mcr.microsoft.com/dotnet/aspnet:9.0
WORKDIR /app

COPY --from=build /app/publish .

ENV ASPNETCORE_URLS=http://+:5000
EXPOSE 5000

ENTRYPOINT ["dotnet", "TerraRun.Api.dll"]