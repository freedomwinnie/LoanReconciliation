FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY LoanReconciliation.Core/LoanReconciliation.Core.csproj LoanReconciliation.Core/
COPY LoanReconciliation.Api/LoanReconciliation.Api.csproj LoanReconciliation.Api/
RUN dotnet restore LoanReconciliation.Api/LoanReconciliation.Api.csproj
COPY . .
RUN dotnet publish LoanReconciliation.Api/LoanReconciliation.Api.csproj -c Release -o /app

FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
COPY --from=build /app .
EXPOSE 8080
ENTRYPOINT ["dotnet", "LoanReconciliation.Api.dll"]