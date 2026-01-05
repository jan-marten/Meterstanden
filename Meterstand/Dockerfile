FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Copy csproj and restore as a separate layer
COPY ["Meterstand.csproj", "./"]
RUN dotnet restore "Meterstand.csproj"

# Copy everything else and publish
COPY . .
RUN dotnet publish "Meterstand.csproj" -c Release -o /app/publish /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app
EXPOSE 80
ENV ASPNETCORE_URLS=http://+:80

COPY --from=build /app/publish .
ENTRYPOINT ["dotnet", "Meterstand.dll"]
