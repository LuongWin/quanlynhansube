FROM mcr.microsoft.com/dotnet/sdk:8.0 AS bien-dich
WORKDIR /nguon
COPY src/DichVu/Gateway.Api/Gateway.Api.csproj src/DichVu/Gateway.Api/
RUN dotnet restore src/DichVu/Gateway.Api/Gateway.Api.csproj
COPY src/DichVu/Gateway.Api/ src/DichVu/Gateway.Api/
RUN dotnet publish src/DichVu/Gateway.Api/Gateway.Api.csproj -c Release --no-restore -o /xuat

FROM mcr.microsoft.com/dotnet/aspnet:8.0
WORKDIR /ung-dung
COPY --from=bien-dich /xuat .
RUN apt-get update && apt-get install -y --no-install-recommends curl && rm -rf /var/lib/apt/lists/*
ENV ASPNETCORE_URLS=http://+:8080
USER $APP_UID
ENTRYPOINT ["dotnet", "Gateway.Api.dll"]
