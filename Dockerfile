FROM mcr.microsoft.com/dotnet/sdk:9.0 AS build
WORKDIR /src

COPY Mem0.sln .
COPY src/Mem0.Api/Mem0.Api.csproj src/Mem0.Api/
COPY src/Mem0.Core/Mem0.Core.csproj src/Mem0.Core/
COPY src/Mem0.Client/Mem0.Client.csproj src/Mem0.Client/
COPY tests/Mem0.Api.Tests/Mem0.Api.Tests.csproj tests/Mem0.Api.Tests/

RUN dotnet restore

COPY . .
RUN dotnet publish src/Mem0.Api/Mem0.Api.csproj -c Release -o /app/publish

FROM mcr.microsoft.com/dotnet/aspnet:9.0
WORKDIR /app
COPY --from=build /app/publish .
EXPOSE 8080
ENTRYPOINT ["dotnet", "Mem0.Api.dll"]
