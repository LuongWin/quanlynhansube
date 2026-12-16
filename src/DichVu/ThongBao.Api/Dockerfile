FROM mcr.microsoft.com/dotnet/sdk:8.0 AS bien-dich
WORKDIR /nguon
COPY src/DichVu/BoNhoDem.DungChung/BoNhoDem.DungChung.csproj src/DichVu/BoNhoDem.DungChung/
COPY src/DichVu/TepTin.DungChung/TepTin.DungChung.csproj src/DichVu/TepTin.DungChung/
COPY src/DichVu/HopDong.LienService/HopDong.LienService.csproj src/DichVu/HopDong.LienService/
COPY src/DichVu/ThongBao.Api/ThongBao.Api.csproj src/DichVu/ThongBao.Api/
RUN dotnet restore src/DichVu/ThongBao.Api/ThongBao.Api.csproj
COPY src/DichVu/HopDong.LienService/ src/DichVu/HopDong.LienService/
COPY src/DichVu/ThongBao.Api/ src/DichVu/ThongBao.Api/
COPY src/DichVu/TepTin.DungChung/ src/DichVu/TepTin.DungChung/
COPY src/DichVu/BoNhoDem.DungChung/ src/DichVu/BoNhoDem.DungChung/
RUN dotnet publish src/DichVu/ThongBao.Api/ThongBao.Api.csproj -c Release --no-restore -o /xuat

FROM mcr.microsoft.com/dotnet/aspnet:8.0
WORKDIR /ung-dung
COPY --from=bien-dich /xuat .
RUN apt-get update && apt-get install -y --no-install-recommends curl && rm -rf /var/lib/apt/lists/*
RUN mkdir -p /ung-dung/DuLieuTep && chown -R $APP_UID:$APP_UID /ung-dung/DuLieuTep
ENV ASPNETCORE_URLS=http://+:8080
USER $APP_UID
ENTRYPOINT ["sh", "-c", "exec dotnet ThongBao.Api.dll $THAM_SO"]
