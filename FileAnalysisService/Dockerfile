FROM mcr.microsoft.com/dotnet/sdk:9.0 AS builder
WORKDIR /buildroot

COPY ["FileAnalysisService.csproj", "./"]
RUN dotnet restore "./FileAnalysisService.csproj"

COPY . .
RUN dotnet build "FileAnalysisService.csproj" --configuration Release --output /output/build

FROM builder AS publisher
RUN dotnet publish "FileAnalysisService.csproj" --configuration Release --output /output/publish --property:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:9.0 AS runner
WORKDIR /run

RUN groupadd --system --gid 1001 appgroup \
    && useradd --system --uid 1001 --gid appgroup appuser

COPY --from=publisher /output/publish .

RUN chown --recursive appuser:appgroup /run
USER appuser

EXPOSE 8080

ENV ASPNETCORE_URLS=http://+:8080
ENV ASPNETCORE_ENVIRONMENT=Production
ENV DOTNET_RUNNING_IN_CONTAINER=true

ENTRYPOINT ["dotnet", "FileAnalysisService.dll"]