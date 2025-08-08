# Base runtime image
FROM mcr.microsoft.com/dotnet/aspnet:9.0 AS base
WORKDIR /app
EXPOSE 8080

# Create directory for data protection keys
RUN mkdir -p /app/keys && chmod 755 /app/keys

# Build image with Node.js for Tailwind
FROM mcr.microsoft.com/dotnet/sdk:9.0 AS build
ARG BUILD_CONFIGURATION=Release
WORKDIR /src

# Install Node.js for Tailwind CSS
RUN curl -fsSL https://deb.nodesource.com/setup_18.x | bash - \
    && apt-get install -y nodejs

# Copy package.json and install dependencies
COPY ["package.json", "tailwind.config.js", "./"]
RUN npm install

# Copy CSS source files
COPY ["wwwroot/css/input.css", "./wwwroot/css/"]

# Copy csproj and restore
COPY ["InventoryApp.csproj", "./"]
RUN dotnet restore "InventoryApp.csproj"

# Copy everything else
COPY . .

# Build Tailwind CSS
RUN npm run build-css-prod

# Build .NET application
RUN dotnet build "InventoryApp.csproj" -c $BUILD_CONFIGURATION -o /app/build

# Publish
FROM build AS publish
ARG BUILD_CONFIGURATION=Release
RUN dotnet publish "InventoryApp.csproj" -c $BUILD_CONFIGURATION -o /app/publish /p:UseAppHost=false

# Final runtime image
FROM base AS final
WORKDIR /app

# Copy published application
COPY --from=publish /app/publish .

# Set environment variables
ENV ASPNETCORE_ENVIRONMENT=Production
ENV ASPNETCORE_URLS=http://+:8080
ENV DATA_PROTECTION_PATH=/app/keys

# Create non-root user for security
RUN adduser --disabled-password --gecos '' appuser && \
    chown -R appuser:appuser /app
USER appuser

ENTRYPOINT ["dotnet", "InventoryApp.dll"]