FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Copy all source files
COPY . .

# Restore and publish
RUN dotnet restore "Finox/Finox.csproj"
RUN dotnet publish "Finox/Finox.csproj" -c Release -o /app/publish /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app
COPY --from=build /app/publish .

ENV ASPNETCORE_ENVIRONMENT=Production
EXPOSE 8080 10000

ENTRYPOINT ["sh", "-c", "exec dotnet Finox.dll --urls http://+:${PORT:-8080}"]
