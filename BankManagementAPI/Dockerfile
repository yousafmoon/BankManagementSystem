
# Stage 1: Build the application
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build

WORKDIR /src

# Copy project file
COPY ["BankManagementAPI.csproj", "./"]

# Restore NuGet packages
RUN dotnet restore "BankManagementAPI.csproj"

# Copy application source code
COPY . .

# Publish application
RUN dotnet publish "BankManagementAPI.csproj" \
    -c Release \
    -o /app/publish \
    /p:UseAppHost=false


# Stage 2: Run the application
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final

WORKDIR /app

# Configure HTTP port
ENV ASPNETCORE_HTTP_PORTS=8080

# Expose application port
EXPOSE 8080

# Copy published application
COPY --from=build /app/publish .

# Start the API
ENTRYPOINT ["dotnet", "BankManagementAPI.dll"]
