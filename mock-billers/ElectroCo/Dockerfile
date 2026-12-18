FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY ElectroCo.csproj .
RUN dotnet restore ElectroCo.csproj
COPY . .
RUN dotnet publish ElectroCo.csproj -c Release -o /app/publish --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app
ENV ASPNETCORE_HTTP_PORTS=5101
EXPOSE 5101
COPY --from=build /app/publish .
ENTRYPOINT ["dotnet", "ElectroCo.dll"]
