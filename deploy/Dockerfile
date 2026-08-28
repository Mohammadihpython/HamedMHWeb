FROM docker.arvancloud.ir/bitnami/aspnet-core:10.0

USER root
ENV ACCEPT_EULA=Y
ENV DEBIAN_FRONTEND=noninteractive
ENV ASPNETCORE_URLS=http://+:8080
ENV DOTNET_ENVIRONMENT=Production

WORKDIR /app

COPY ./publish/ .

RUN mkdir -p App_Data

VOLUME ["/app/App_Data"]

EXPOSE 8080

ENTRYPOINT ["dotnet", "PersonalSite.dll"]
