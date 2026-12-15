FROM mcr.microsoft.com/dotnet/sdk:8.0 AS bien-dich
WORKDIR /nguon
COPY src/DichVu/TepTin.DungChung/TepTin.DungChung.csproj src/DichVu/TepTin.DungChung/
COPY src/DichVu/HopDong.LienService/HopDong.LienService.csproj src/DichVu/HopDong.LienService/
COPY src/DichVu/NhanSu.Api/NhanSu.Api.csproj src/DichVu/NhanSu.Api/
RUN dotnet restore src/DichVu/NhanSu.Api/NhanSu.Api.csproj
COPY src/DichVu/HopDong.LienService/ src/DichVu/HopDong.LienService/
COPY src/DichVu/NhanSu.Api/ src/DichVu/NhanSu.Api/
COPY src/DichVu/TepTin.DungChung/ src/DichVu/TepTin.DungChung/
RUN dotnet publish src/DichVu/NhanSu.Api/NhanSu.Api.csproj -c Release --no-restore -o /xuat

FROM mcr.microsoft.com/dotnet/aspnet:8.0
WORKDIR /ung-dung
COPY --from=bien-dich /xuat .
RUN apt-get update && apt-get install -y --no-install-recommends curl && rm -rf /var/lib/apt/lists/*
RUN mkdir -p /ung-dung/wwwroot/uploads && chown -R $APP_UID:$APP_UID /ung-dung
RUN mkdir -p /ung-dung/DuLieuTep && chown -R $APP_UID:$APP_UID /ung-dung/DuLieuTep
ENV ASPNETCORE_URLS=http://+:8080
USER $APP_UID
ENTRYPOINT ["sh", "-c", "exec dotnet NhanSu.Api.dll $THAM_SO"]
