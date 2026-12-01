FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

# Restore en capa separada para aprovechar la caché de Docker
COPY Foll-IAM.csproj ./
RUN dotnet restore Foll-IAM.csproj

COPY . .
RUN dotnet publish Foll-IAM.csproj -c Release -o /app/publish --no-restore /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS final
WORKDIR /app

ENV ASPNETCORE_ENVIRONMENT=Production \
    DOTNET_RUNNING_IN_CONTAINER=true \
    DOTNET_EnableDiagnostics=0

COPY --from=build /app/publish .

# Usuario no root (incluido en las imágenes oficiales de .NET 8)
USER app

EXPOSE 8080
ENTRYPOINT ["dotnet", "Foll-IAM.dll"]
