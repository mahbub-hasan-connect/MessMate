# One image for the whole app: the API also serves the built React client.

FROM node:24-alpine AS client
WORKDIR /client
COPY client/package.json client/package-lock.json ./
RUN npm ci
COPY client/ ./
RUN npm run build

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS api
WORKDIR /repo
COPY Directory.Build.props ./
COPY src/ src/
RUN dotnet publish src/MessMate.Api -c Release -o /app
COPY --from=client /client/dist /app/wwwroot

FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
COPY --from=api /app ./
# Workstation garbage collection needs far less memory, which matters on a 512 MB host.
ENV DOTNET_gcServer=0
# The image has no Kerberos library; without this the driver looks for it and logs an error.
ENV PGGSSENCMODE=disable
USER $APP_UID
# The host chooses the port in PORT; 8080 is used when it does not.
CMD ["sh", "-c", "ASPNETCORE_HTTP_PORTS=${PORT:-8080} exec dotnet MessMate.Api.dll"]
