#!/bin/bash
set -e

echo "Aplicando migraciones EF Core..."
MAX_RETRIES=30
RETRY=0
until /app/efbundle --connection "${ConnectionStrings__DefaultConnection}"; do
    RETRY=$((RETRY + 1))
    if [ "$RETRY" -ge "$MAX_RETRIES" ]; then
        echo "Error: migraciones fallaron después de $MAX_RETRIES intentos. Abortando."
        exit 1
    fi
    echo "Migraciones fallaron (intento $RETRY/$MAX_RETRIES), reintentando en 5s..."
    sleep 5
done

echo "Iniciando ATM API..."
exec dotnet AtmApi.Api.dll
