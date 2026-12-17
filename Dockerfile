FROM mcr.microsoft.com/dotnet/sdk:10.0.403 AS build
WORKDIR /src

COPY MeuFinanceiro.sln ./
COPY global.json ./
COPY src/MeuFinanceiro.Domain/MeuFinanceiro.Domain.csproj ./src/MeuFinanceiro.Domain/
COPY src/MeuFinanceiro.Application/MeuFinanceiro.Application.csproj ./src/MeuFinanceiro.Application/
COPY src/MeuFinanceiro.Infrastructure/MeuFinanceiro.Infrastructure.csproj ./src/MeuFinanceiro.Infrastructure/
COPY src/MeuFinanceiro.API/MeuFinanceiro.API.csproj ./src/MeuFinanceiro.API/

RUN dotnet restore src/MeuFinanceiro.API/MeuFinanceiro.API.csproj

COPY src/ ./src/
RUN dotnet publish src/MeuFinanceiro.API/MeuFinanceiro.API.csproj -c Release -o /app/publish /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:10.0.403 AS final
WORKDIR /app

ENV ASPNETCORE_URLS=http://0.0.0.0:8080

EXPOSE 8080

COPY --from=build /app/publish .

ENTRYPOINT ["dotnet", "MeuFinanceiro.API.dll"]