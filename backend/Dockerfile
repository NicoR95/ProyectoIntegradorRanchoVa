# API de RanchoVa! — imagen para el servidor (Anexo de despliegue)
# 1) Compila y publica con el SDK de .NET 10
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS compilacion
WORKDIR /src
COPY Directory.Build.props RanchoVa.slnx ./
COPY src/RanchoVa.Domain/RanchoVa.Domain.csproj src/RanchoVa.Domain/
COPY src/RanchoVa.Application/RanchoVa.Application.csproj src/RanchoVa.Application/
COPY src/RanchoVa.Infrastructure/RanchoVa.Infrastructure.csproj src/RanchoVa.Infrastructure/
COPY src/RanchoVa.Api/RanchoVa.Api.csproj src/RanchoVa.Api/
RUN dotnet restore src/RanchoVa.Api/RanchoVa.Api.csproj
COPY src/ src/
RUN dotnet publish src/RanchoVa.Api/RanchoVa.Api.csproj -c Release -o /app --no-restore

# 2) Imagen final, solo con el runtime de ASP.NET Core
FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
COPY --from=compilacion /app .
# Adjuntos de facturas: se montan en un volumen para que no se pierdan al actualizar
RUN mkdir -p /app/Archivos && chown -R app:app /app/Archivos
USER app
ENV ASPNETCORE_URLS=http://+:8080 \
    ASPNETCORE_ENVIRONMENT=Production \
    TZ=America/Montevideo
EXPOSE 8080
ENTRYPOINT ["dotnet", "RanchoVa.Api.dll"]
