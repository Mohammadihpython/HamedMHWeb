#!/bin/bash
set -e

echo "-cleaning old database..."
rm -f ./publish/App_Data/*.db ./publish/App_Data/*.db-shm ./publish/App_Data/*.db-wal

echo "-publishing project..."
dotnet publish src/PersonalSite/PersonalSite.csproj -c Release -o ./publish --self-contained false

echo "Building Docker image..."
docker build -t personal-site .

echo "Done! Run with:"
echo "  docker run -d -p 8080:8080 -v personal-site-data:/app/App_Data --name mysite personal-site"
