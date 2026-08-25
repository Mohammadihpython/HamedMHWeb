# Build stage
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY ["src/PersonalSite/PersonalSite.csproj", "src/PersonalSite/"]
RUN dotnet restore "src/PersonalSite/PersonalSite.csproj"
COPY src/PersonalSite/ src/PersonalSite/
RUN dotnet publish "src/PersonalSite/PersonalSite.csproj" -c Release -o /app/publish /p:UseAppHost=false

# Runtime stage
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app
COPY --from=build /app/publish .
ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080
ENTRYPOINT ["dotnet", "PersonalSite.dll"]
