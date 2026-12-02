# ---- build ----
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src
COPY global.json Directory.Build.props ./
COPY src/AppointmentBooking.Domain/AppointmentBooking.Domain.csproj src/AppointmentBooking.Domain/
COPY src/AppointmentBooking.Application/AppointmentBooking.Application.csproj src/AppointmentBooking.Application/
COPY src/AppointmentBooking.Infrastructure/AppointmentBooking.Infrastructure.csproj src/AppointmentBooking.Infrastructure/
COPY src/AppointmentBooking.Api/AppointmentBooking.Api.csproj src/AppointmentBooking.Api/
RUN dotnet restore src/AppointmentBooking.Api/AppointmentBooking.Api.csproj
COPY src/ src/
RUN dotnet publish src/AppointmentBooking.Api/AppointmentBooking.Api.csproj -c Release -o /app --no-restore

# ---- runtime ----
FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS runtime
WORKDIR /app
COPY --from=build --chown=app:app /app .
EXPOSE 8080
USER app
ENTRYPOINT ["dotnet", "AppointmentBooking.Api.dll"]
