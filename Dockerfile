#Build only image.
FROM mcr.microsoft.com/dotnet/sdk:8.0-noble AS build
ENV PATH="/root/.dotnet/tools:${PATH}"

WORKDIR /app

# copy csproj and restore as distinct layers
COPY *.sln ./
COPY ./appsec-fake-api/appsec-fake-api.csproj ./appsec-fake-api/appsec-fake-api.csproj
RUN dotnet restore 

# copy everything else and build app
COPY ./appsec-fake-api/ ./appsec-fake-api/


WORKDIR /app
RUN dotnet test && dotnet publish -c Release -o out


#Runtime IMAGE
FROM mcr.microsoft.com/dotnet/aspnet:8.0-noble-amd64


USER root
#Image update
RUN apt-get clean && apt-get update && apt-get install -y tini unzip curl &&\
    rm -rf /var/lib/apt/lists/*

#Create user to run application as non root.
RUN groupadd -r faker && useradd -r -s /bin/false -g faker faker

ENV ASPNETCORE_ENVIRONMENT=Development
ENV ASPNETCORE_HTTP_PORT=5005
ENV ASPNETCORE_URLS="http://+:5005"

EXPOSE 5005

#Copy build artifacts feom build image
COPY --from=build /app/out /app

RUN chown -R faker:faker /app/ /opt/appdynamics/ /tmp/appd/
WORKDIR  /app

ENTRYPOINT ["tini", "--", "/usr/bin/dotnet", "appsec-fake-api.dll"]