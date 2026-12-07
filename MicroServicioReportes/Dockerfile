# syntax=docker/dockerfile:1
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

RUN echo 'precedence ::ffff:0:0/96  100' >> /etc/gai.conf

COPY MicroServicioReportes.csproj ./
RUN dotnet restore MicroServicioReportes.csproj

COPY . .
RUN dotnet publish MicroServicioReportes.csproj -c Release -o /app/publish /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final

RUN echo 'precedence ::ffff:0:0/96  100' >> /etc/gai.conf

RUN apt-get update \
    && apt-get install -y --no-install-recommends curl libfontconfig1 \
    && rm -rf /var/lib/apt/lists/*

WORKDIR /app
ENV ASPNETCORE_URLS=http://+:8080
ENV ASPNETCORE_ENVIRONMENT=Docker
EXPOSE 8080

COPY --from=build /app/publish .

ENTRYPOINT ["dotnet", "MicroServicioReportes.dll"]
