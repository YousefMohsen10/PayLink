FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY AquaCo.csproj .
RUN dotnet restore AquaCo.csproj
COPY . .
RUN dotnet publish AquaCo.csproj -c Release -o /app/publish --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app
ENV ASPNETCORE_HTTP_PORTS=5102
EXPOSE 5102
COPY --from=build /app/publish .
ENTRYPOINT ["dotnet", "AquaCo.dll"]
