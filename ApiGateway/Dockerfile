FROM mcr.microsoft.com/dotnet/sdk:9.0 AS build-stage
WORKDIR /source

COPY ["ApiGateway.csproj", "./"]
RUN dotnet restore "./ApiGateway.csproj"

COPY . .
RUN dotnet build "ApiGateway.csproj" --configuration Release --output /application/build

FROM build-stage AS publish-stage
RUN dotnet publish "ApiGateway.csproj" --configuration Release --output /application/publish --property:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:9.0 AS runtime-stage
WORKDIR /application

RUN groupadd --system --gid 1001 dotnetgroup \
    && useradd --system --uid 1001 --gid dotnetgroup dotnetuser

COPY --from=publish-stage /application/publish .

RUN chown --recursive dotnetuser:dotnetgroup /application
USER dotnetuser

EXPOSE 8080

ENV ASPNETCORE_URLS=http://+:8080
ENV ASPNETCORE_ENVIRONMENT=Production
ENV DOTNET_RUNNING_IN_CONTAINER=true

ENTRYPOINT ["dotnet", "ApiGateway.dll"]