FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY src ./src

RUN dotnet restore src/Hosts/Worker.Outbox/Worker.Outbox.csproj
RUN dotnet publish src/Hosts/Worker.Outbox/Worker.Outbox.csproj -c Release -o /app/publish --no-restore /p:UseAppHost=false

# Worker.Outbox host tham chiếu Microsoft.AspNetCore.App (IWebHostEnvironment, EndpointDataSource...)
# nên cần shared framework ASP.NET Core ở runtime -> dùng base aspnet, không phải runtime.
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app

COPY --from=build /app/publish .
ENTRYPOINT ["dotnet", "Worker.Outbox.dll"]
