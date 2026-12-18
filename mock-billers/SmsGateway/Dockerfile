FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY SmsGateway.csproj .
RUN dotnet restore SmsGateway.csproj
COPY . .
RUN dotnet publish SmsGateway.csproj -c Release -o /app/publish --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app
ENV ASPNETCORE_HTTP_PORTS=5104
EXPOSE 5104
COPY --from=build /app/publish .
ENTRYPOINT ["dotnet", "SmsGateway.dll"]
