FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY TopUpNet.csproj .
RUN dotnet restore TopUpNet.csproj
COPY . .
RUN dotnet publish TopUpNet.csproj -c Release -o /app/publish --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app
ENV ASPNETCORE_HTTP_PORTS=5103
EXPOSE 5103
COPY --from=build /app/publish .
ENTRYPOINT ["dotnet", "TopUpNet.dll"]
