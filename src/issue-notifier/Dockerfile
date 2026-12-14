FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY ["Gems.TechSupport/", "Gems.TechSupport/"]
COPY ["Gems.TechSupport.Application/", "Gems.TechSupport.Application/"]
COPY ["Gems.TechSupport.Domain/", "Gems.TechSupport.Domain/"]
COPY ["Gems.TechSupport.Infrastructure/", "Gems.TechSupport.Infrastructure/"]
COPY ["Gems.TechSupport.Persistence/", "Gems.TechSupport.Persistence/"]

WORKDIR "/src/Gems.TechSupport"

RUN dotnet restore "Gems.TechSupport.csproj"

FROM build AS publish
RUN dotnet publish "Gems.TechSupport.csproj" -c Release -o /app/publish

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS finale

WORKDIR /app

RUN apt-get update \
    && apt-get install -y --no-install-recommends libgssapi-krb5-2 \
    && rm -rf /var/lib/apt/lists/*

COPY --from=publish /app/publish .

ENTRYPOINT ["dotnet", "Gems.TechSupport.dll"]
