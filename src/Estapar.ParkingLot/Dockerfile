# Build stage
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

COPY src/Estapar.ParkingLot/Estapar.ParkingLot.csproj ./Estapar.ParkingLot/
RUN dotnet restore ./Estapar.ParkingLot/Estapar.ParkingLot.csproj

COPY src/Estapar.ParkingLot/ ./Estapar.ParkingLot/
RUN dotnet publish ./Estapar.ParkingLot/Estapar.ParkingLot.csproj -c Release -o /app/publish --no-restore

# Runtime stage
FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS runtime
WORKDIR /app

COPY --from=build /app/publish .

EXPOSE 8080
ENTRYPOINT ["dotnet", "Estapar.ParkingLot.dll"]
