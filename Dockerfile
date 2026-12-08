# Stage 1: Build minified Tailwind CSS
FROM node:20-alpine AS css-build
WORKDIR /src
COPY package.json package-lock.json ./
RUN npm ci
COPY tailwind.config.js ./
COPY Styles ./Styles
COPY Components ./Components
COPY wwwroot ./wwwroot
RUN npm run build:css

# Stage 2: Build and publish the .NET 8 Blazor app
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS dotnet-build
WORKDIR /src
COPY SmartOlympics.csproj ./
RUN dotnet restore
COPY . ./
COPY --from=css-build /src/wwwroot/css/tailwind.output.css ./wwwroot/css/tailwind.output.css
RUN dotnet publish SmartOlympics.csproj -c Release -o /app/publish /p:UseAppHost=false /p:SkipTailwind=true

# Stage 3: Minimal ASP.NET Core 8 runtime image
FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS runtime
WORKDIR /app
ENV ASPNETCORE_ENVIRONMENT=Production
ENV PORT=10000
EXPOSE 10000
COPY --from=dotnet-build /app/publish .
ENTRYPOINT ["dotnet", "SmartOlympics.dll"]
